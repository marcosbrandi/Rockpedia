using System.Text.Json;
using System.Text.Json.Nodes;
using Rockpedia.Application.Agents;
using Rockpedia.Application.Common;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;
using Rockpedia.Domain.Ingestion;

namespace Rockpedia.Application.Ingestion;

/// <summary>
/// Robot-button ingestion use cases (owner design 2026-12-13): start a run
/// for an existing record, poll progress/items, then Save promotes the
/// checked items as Draft records in one audited transaction or Cancel
/// rejects everything. Admin-only; endpoints additionally fail closed
/// outside Development.
/// </summary>
public sealed class IngestionHandlers(
    IIngestionStore store, IAgentDefinitionStore agentStore,
    ICatalogUnitOfWork unitOfWork, IngestionLlmOptions llmOptions,
    TimeProvider timeProvider)
{
    private const string ForbiddenMessage = "Only an Admin can run ingestion agents.";

    public async Task<UseCaseResult<IngestionRunResult>> HandleAsync(
        StartIngestionRunCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
            return UseCaseResult<IngestionRunResult>.Forbidden(ForbiddenMessage);
        if (!llmOptions.IsConfigured)
            return UseCaseResult<IngestionRunResult>.ValidationFailed(
                IngestionLlmOptions.NotConfiguredMessage);

        await agentStore.EnsureSeededAsync(
            AgentSeedCatalog.Load(), timeProvider.GetUtcNow(), cancellationToken);
        var definition = await agentStore.FindByKeyAsync(command.AgentKey, cancellationToken);
        if (definition is null)
            return UseCaseResult<IngestionRunResult>.NotFound("Agent definition not found.");
        if (!definition.IsActive)
            return UseCaseResult<IngestionRunResult>.ValidationFailed(
                $"Agent '{definition.Key}' is deactivated in the Agents tab.");

        AgentTarget targetType;
        try { targetType = AgentTargetExtensions.ParseAgentTarget(command.TargetType); }
        catch (DomainException ex)
        { return UseCaseResult<IngestionRunResult>.ValidationFailed(ex.Message); }
        if (definition.Target != targetType)
            return UseCaseResult<IngestionRunResult>.ValidationFailed(
                $"Agent '{definition.Key}' targets {definition.Target.ToStorageValue()}, " +
                $"not {targetType.ToStorageValue()}.");

        var now = timeProvider.GetUtcNow();
        IngestionRun run;
        try
        {
            run = IngestionRun.Create(definition.Key, definition.CurrentVersion,
                targetType, command.TargetId, command.TargetName,
                command.Actor.ActorId, now);
        }
        catch (DomainException ex)
        { return UseCaseResult<IngestionRunResult>.ValidationFailed(ex.Message); }

        store.AddRun(run);
        store.AddEvent(IngestionRunEvent.Create(run.Id, 1,
            $"Queued {definition.Key} v{definition.CurrentVersion} for " +
            $"{targetType.ToStorageValue()} '{run.TargetName}'.", now));
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, now, nameof(IngestionRun), run.Id, "start",
            null, Snapshot(run), () => IngestionRunResult.From(run), cancellationToken);
    }

    public async Task<UseCaseResult<IngestionRunDetailResult>> HandleAsync(
        GetIngestionRunQuery query, CancellationToken cancellationToken)
    {
        if (!query.Actor.IsAdmin)
            return UseCaseResult<IngestionRunDetailResult>.Forbidden(ForbiddenMessage);
        var run = await store.FindRunAsync(query.RunId, cancellationToken);
        return run is null
            ? UseCaseResult<IngestionRunDetailResult>.NotFound("Ingestion run not found.")
            : UseCaseResult<IngestionRunDetailResult>.Success(
                await DetailAsync(run, cancellationToken));
    }

    public async Task<UseCaseResult<IngestionRunDetailResult>> HandleAsync(
        CancelIngestionRunCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
            return UseCaseResult<IngestionRunDetailResult>.Forbidden(ForbiddenMessage);
        var run = await store.FindRunAsync(command.RunId, cancellationToken);
        if (run is null)
            return UseCaseResult<IngestionRunDetailResult>.NotFound("Ingestion run not found.");
        var now = timeProvider.GetUtcNow();
        var before = Snapshot(run);
        try { run.MarkCancelled(now); }
        catch (DomainException ex)
        { return UseCaseResult<IngestionRunDetailResult>.Conflict(ex.Message); }
        foreach (var item in await store.ListItemsAsync(run.Id, cancellationToken))
            item.MarkRejected(now);
        await AddEventAsync(run.Id, "Cancelled by administrator; nothing was promoted.",
            now, cancellationToken);
        var result = await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, now, nameof(IngestionRun), run.Id, "cancel",
            before, Snapshot(run), () => run, cancellationToken);
        return result.IsSuccess
            ? UseCaseResult<IngestionRunDetailResult>.Success(
                await DetailAsync(run, cancellationToken))
            : UseCaseResult<IngestionRunDetailResult>.Conflict(result.Error!);
    }

    /// <summary>Save: promotes checked items transactionally as Draft
    /// records (details update the existing target), rejects the rest.
    /// Retrying with already-promoted items is idempotent.</summary>
    public async Task<UseCaseResult<IngestionRunDetailResult>> HandleAsync(
        PromoteIngestionRunCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
            return UseCaseResult<IngestionRunDetailResult>.Forbidden(ForbiddenMessage);
        var run = await store.FindRunAsync(command.RunId, cancellationToken);
        if (run is null)
            return UseCaseResult<IngestionRunDetailResult>.NotFound("Ingestion run not found.");
        if (run.Status is not (IngestionRunStatus.Completed or IngestionRunStatus.Promoted))
            return UseCaseResult<IngestionRunDetailResult>.Conflict(
                $"Run is {run.Status.ToStorageValue()}; only a completed run can be saved.");

        var items = await store.ListItemsAsync(run.Id, cancellationToken);
        var selectedIds = command.SelectedItemIds.ToHashSet();
        var unknown = selectedIds.Except(items.Select(i => i.Id)).ToList();
        if (unknown.Count > 0)
            return UseCaseResult<IngestionRunDetailResult>.ValidationFailed(
                "Selected items do not belong to this run.");

        var now = timeProvider.GetUtcNow();
        var before = Snapshot(run);
        var promoter = new IngestionPromoter(store, run, items, selectedIds, now);
        try { await promoter.PromoteAsync(cancellationToken); }
        catch (DomainException ex)
        { return UseCaseResult<IngestionRunDetailResult>.ValidationFailed(ex.Message); }

        foreach (var item in items.Where(i =>
                     i.Status == IngestionItemStatus.Pending && !selectedIds.Contains(i.Id)))
            item.MarkRejected(now);
        run.MarkPromoted(now);
        await AddEventAsync(run.Id,
            $"Saved by administrator: {promoter.PromotedCount} item(s) promoted as Draft, " +
            $"{items.Count(i => i.Status == IngestionItemStatus.Rejected)} rejected.",
            now, cancellationToken);

        var after = JsonSerializer.Serialize(new
        {
            runId = run.Id, agentKey = run.AgentKey, agentVersion = run.AgentVersion,
            status = run.Status.ToStorageValue(),
            promoted = items.Where(i => i.Status == IngestionItemStatus.Promoted)
                .Select(i => new
                {
                    itemId = i.Id, clientRef = i.ClientRef,
                    kind = i.Kind.ToStorageValue(), promotedEntityId = i.PromotedEntityId,
                    sourceUrl = i.SourceUrl,
                }),
            rejectedItemIds = items
                .Where(i => i.Status == IngestionItemStatus.Rejected).Select(i => i.Id),
        });
        var result = await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, now, nameof(IngestionRun), run.Id, "promote",
            before, after, () => run, cancellationToken);
        return result.IsSuccess
            ? UseCaseResult<IngestionRunDetailResult>.Success(
                await DetailAsync(run, cancellationToken))
            : UseCaseResult<IngestionRunDetailResult>.Conflict(result.Error!);
    }

    private async Task<IngestionRunDetailResult> DetailAsync(
        IngestionRun run, CancellationToken cancellationToken) => new(
        IngestionRunResult.From(run),
        (await store.ListEventsAsync(run.Id, cancellationToken))
            .Select(IngestionRunEventResult.From).ToList(),
        (await store.ListItemsAsync(run.Id, cancellationToken))
            .Select(IngestionProposalItemResult.From).ToList());

    private async Task AddEventAsync(Guid runId, string message, DateTimeOffset now,
        CancellationToken cancellationToken) =>
        store.AddEvent(IngestionRunEvent.Create(runId,
            await store.NextEventSequenceAsync(runId, cancellationToken), message, now));

    internal static string Snapshot(IngestionRun run) => JsonSerializer.Serialize(new
    {
        id = run.Id, agentKey = run.AgentKey, agentVersion = run.AgentVersion,
        targetType = run.TargetType.ToStorageValue(), targetId = run.TargetId,
        targetName = run.TargetName, status = run.Status.ToStorageValue(),
        actor = run.Actor, error = run.Error,
    });
}

/// <summary>Promotion mapping for proposal items. Dependency order: details,
/// persons, line-ups, titles, songs, members, credits, evidence. Existing
/// duplicates are linked, never recreated; new catalog records are Draft
/// by construction (CatalogEntity starts Draft).</summary>
internal sealed class IngestionPromoter(
    IIngestionStore store, IngestionRun run,
    IReadOnlyList<IngestionProposalItem> items, HashSet<Guid> selectedIds,
    DateTimeOffset now)
{
    private readonly Dictionary<string, Guid> _byRef = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Source> _sourcesByUrl = new(StringComparer.OrdinalIgnoreCase);
    public int PromotedCount { get; private set; }

    public async Task PromoteAsync(CancellationToken cancellationToken)
    {
        foreach (var item in items.Where(i => i.Status == IngestionItemStatus.Promoted))
            if (item.PromotedEntityId is { } id) _byRef[item.ClientRef] = id;

        var order = new[]
        {
            IngestionItemKind.ArtistDetails, IngestionItemKind.Person,
            IngestionItemKind.LineUp, IngestionItemKind.Title, IngestionItemKind.Song,
            IngestionItemKind.LineUpMember, IngestionItemKind.Credit,
            IngestionItemKind.Evidence,
        };
        foreach (var kind in order)
            foreach (var item in items.Where(i => i.Kind == kind &&
                         selectedIds.Contains(i.Id) &&
                         i.Status == IngestionItemStatus.Pending))
                await PromoteItemAsync(item, cancellationToken);
    }

    private async Task PromoteItemAsync(IngestionProposalItem item, CancellationToken ct)
    {
        var payload = JsonNode.Parse(item.PayloadJson) as JsonObject
            ?? throw new DomainException($"Item '{item.ClientRef}' payload is invalid.");
        Guid promotedId = item.Kind switch
        {
            IngestionItemKind.ArtistDetails => await PromoteDetailsAsync(item, payload, ct),
            IngestionItemKind.Person => await PromotePersonAsync(item, payload, ct),
            IngestionItemKind.LineUp => await PromoteLineUpAsync(item, payload, ct),
            IngestionItemKind.Title => await PromoteTitleAsync(item, payload, ct),
            IngestionItemKind.Song => await PromoteSongAsync(item, payload, ct),
            IngestionItemKind.LineUpMember => await PromoteMemberAsync(item, payload, ct),
            IngestionItemKind.Credit => await PromoteCreditAsync(item, payload, ct),
            IngestionItemKind.Evidence => await PromoteEvidenceAsync(item, payload, ct),
            _ => throw new DomainException($"Unsupported item kind '{item.Kind}'."),
        };
        item.MarkPromoted(promotedId, now);
        _byRef[item.ClientRef] = promotedId;
        PromotedCount++;
    }

    private async Task<Guid> PromoteDetailsAsync(
        IngestionProposalItem item, JsonObject payload, CancellationToken ct)
    {
        // artist_details is the generic descriptive-fields item; the target
        // type decides which record it updates (non-null fields only, so a
        // proposal never blanks existing data).
        switch (run.TargetType)
        {
            case AgentTarget.Artist:
            {
                var artist = await RequireArtist(run.TargetId, ct);
                artist.UpdateDescriptiveFields(
                    Str(payload, "originCountryCode") ?? artist.OriginCountryCode,
                    Str(payload, "originCity") ?? artist.OriginCity,
                    Date(payload, "formedDate", item) ?? artist.FormedDate,
                    Date(payload, "endedDate", item) ?? artist.EndedDate,
                    Str(payload, "biography") ?? artist.Biography, now);
                return artist.Id;
            }
            case AgentTarget.Person:
            {
                var person = await store.FindPersonAsync(run.TargetId, ct)
                    ?? throw new DomainException("Target person not found.");
                person.UpdateDescriptiveFields(
                    Date(payload, "birthDate", item) ?? person.BirthDate,
                    Str(payload, "birthPlace") ?? person.BirthPlace,
                    Date(payload, "deathDate", item) ?? person.DeathDate,
                    Str(payload, "deathPlace") ?? person.DeathPlace,
                    Str(payload, "biography") ?? person.Biography, now);
                return person.Id;
            }
            case AgentTarget.Title:
            {
                var title = await store.FindTitleAsync(run.TargetId, ct)
                    ?? throw new DomainException("Target title not found.");
                title.UpdateDescriptiveFields(
                    Date(payload, "originalReleaseDate", item) ?? title.OriginalReleaseDate,
                    Str(payload, "description") ?? title.Description, now);
                return title.Id;
            }
            default:
            {
                var song = await store.FindSongAsync(run.TargetId, ct)
                    ?? throw new DomainException("Target song not found.");
                song.UpdateDescriptiveFields(
                    Str(payload, "description") ?? song.Description, now);
                return song.Id;
            }
        }
    }

    private async Task<Guid> PromotePersonAsync(
        IngestionProposalItem item, JsonObject payload, CancellationToken ct)
    {
        if (item.DuplicateOfId is { } duplicate)
        {
            var existing = await store.FindPersonAsync(duplicate, ct);
            if (existing is not null) return existing.Id;
        }
        var birthName = Str(payload, "birthName") ?? Str(payload, "name")!;
        var matches = await store.SearchCatalogAsync("person", birthName, ct);
        var exact = matches.FirstOrDefault(m =>
            NameNormalization.Normalize(m.Name) == NameNormalization.Normalize(birthName));
        if (exact is not null) return exact.Id;
        var person = Person.Create(birthName, null, now,
            Date(payload, "birthDate", item), Str(payload, "birthPlace"),
            Date(payload, "deathDate", item), Str(payload, "deathPlace"),
            Str(payload, "biography"));
        store.AddPerson(person);
        return person.Id;
    }

    private async Task<Guid> PromoteLineUpAsync(
        IngestionProposalItem item, JsonObject payload, CancellationToken ct)
    {
        var artistId = GuidOf(payload, "artistId", item) ??
            (run.TargetType == AgentTarget.Artist ? run.TargetId
                : throw new DomainException(
                    $"Item '{item.ClientRef}': line-up needs an artistId outside an artist run."));
        await RequireArtist(artistId, ct);
        var name = Str(payload, "name")!;
        var existing = await store.FindLineUpByArtistAndNameAsync(artistId, name, ct);
        if (existing is not null) return existing.Id;
        var lineUp = LineUp.Create(artistId, name,
            Date(payload, "startDate", item), Date(payload, "endDate", item), now);
        store.AddLineUp(lineUp);
        return lineUp.Id;
    }

    private async Task<Guid> PromoteTitleAsync(
        IngestionProposalItem item, JsonObject payload, CancellationToken ct)
    {
        if (item.DuplicateOfId is { } duplicate &&
            await store.FindTitleAsync(duplicate, ct) is { } existingTitle)
            return existingTitle.Id;
        var artistId = GuidOf(payload, "artistId", item) ??
            (run.TargetType == AgentTarget.Artist ? run.TargetId
                : throw new DomainException(
                    $"Item '{item.ClientRef}': title needs an artistId outside an artist run."));
        await RequireArtist(artistId, ct);
        var name = Str(payload, "name")!;
        var matches = await store.SearchCatalogAsync("title", name, ct);
        // Title duplicate only counts for the same artist; search matches
        // carry no artist, so verify through the title row.
        foreach (var match in matches.Where(m =>
                     NameNormalization.Normalize(m.Name) == NameNormalization.Normalize(name)))
        {
            var candidate = await store.FindTitleAsync(match.Id, ct);
            if (candidate is not null && candidate.ArtistId == artistId)
                return candidate.Id;
        }
        var typeCode = Str(payload, "titleTypeCode")!;
        var titleType = await store.FindTitleTypeByCodeAsync(typeCode, ct)
            ?? throw new DomainException(
                $"Item '{item.ClientRef}': unknown title type code '{typeCode}'.");
        var title = Title.Create(artistId, titleType.Id, name, now,
            Date(payload, "originalReleaseDate", item), Str(payload, "description"));
        store.AddTitle(title);
        return title.Id;
    }

    private async Task<Guid> PromoteSongAsync(
        IngestionProposalItem item, JsonObject payload, CancellationToken ct)
    {
        if (item.DuplicateOfId is { } duplicate &&
            await store.FindSongAsync(duplicate, ct) is { } existingSong)
            return existingSong.Id;
        var name = Str(payload, "name")!;
        var matches = await store.SearchCatalogAsync("song", name, ct);
        var exact = matches.FirstOrDefault(m =>
            NameNormalization.Normalize(m.Name) == NameNormalization.Normalize(name));
        if (exact is not null) return exact.Id;
        var song = Song.Create(name, now, Str(payload, "description"));
        store.AddSong(song);
        return song.Id;
    }

    private async Task<Guid> PromoteMemberAsync(
        IngestionProposalItem item, JsonObject payload, CancellationToken ct)
    {
        var lineUpId = RefOf(payload, "lineUpRef", item) ?? GuidOf(payload, "lineUpId", item)
            ?? throw new DomainException($"Item '{item.ClientRef}': line-up not selected or unknown.");
        var personId = await ResolvePersonAsync(item, payload, ct);
        var member = await store.FindLineUpMemberAsync(lineUpId, personId, ct);
        if (member is null)
        {
            member = LineUpMember.Create(lineUpId, personId,
                Date(payload, "startDate", item), Date(payload, "endDate", item), now);
            store.AddLineUpMember(member);
        }
        foreach (var roleName in RoleNames(payload))
        {
            var role = await RequireRole(roleName, item, ct);
            if (!await store.MemberRoleExistsAsync(member.Id, role.Id, ct))
                store.AddLineUpMemberRole(LineUpMemberRole.Create(member.Id, role.Id, now));
        }
        await AddEvidenceAsync(item, EvidenceTargetType.LineUpMember, member.Id, ct);
        return member.Id;
    }

    private async Task<Guid> PromoteCreditAsync(
        IngestionProposalItem item, JsonObject payload, CancellationToken ct)
    {
        var personId = await ResolvePersonAsync(item, payload, ct);
        var role = await RequireRole(Str(payload, "roleName")!, item, ct);
        var titleId = RefOf(payload, "titleRef", item) ?? GuidOf(payload, "titleId", item) ??
            (run.TargetType == AgentTarget.Title ? run.TargetId : null);
        var songId = RefOf(payload, "songRef", item) ?? GuidOf(payload, "songId", item) ??
            (run.TargetType == AgentTarget.Song ? run.TargetId : null);
        if (titleId is { } tid)
        {
            if (await store.TitleCreditExistsAsync(tid, personId, role.Id, ct))
                throw new DomainException(
                    $"Item '{item.ClientRef}': this title credit already exists.");
            var credit = TitleCredit.Create(tid, personId, role.Id,
                Str(payload, "creditedAs"), Str(payload, "creditDetail"), null, now);
            store.AddTitleCredit(credit);
            await AddEvidenceAsync(item, EvidenceTargetType.TitleCredit, credit.Id, ct);
            return credit.Id;
        }
        if (songId is { } sid)
        {
            if (await store.SongCreditExistsAsync(sid, personId, role.Id, ct))
                throw new DomainException(
                    $"Item '{item.ClientRef}': this song credit already exists.");
            var credit = SongCredit.Create(sid, personId, role.Id,
                Str(payload, "creditedAs"), Str(payload, "creditDetail"), null, now);
            store.AddSongCredit(credit);
            await AddEvidenceAsync(item, EvidenceTargetType.SongCredit, credit.Id, ct);
            return credit.Id;
        }
        throw new DomainException(
            $"Item '{item.ClientRef}': credit target title/song not selected or unknown.");
    }

    private async Task<Guid> PromoteEvidenceAsync(
        IngestionProposalItem item, JsonObject payload, CancellationToken ct)
    {
        var targetRef = Str(payload, "targetRef");
        var targetItem = targetRef is null ? null
            : items.FirstOrDefault(i => string.Equals(
                i.ClientRef, targetRef, StringComparison.OrdinalIgnoreCase));
        if (targetItem is null || !_byRef.TryGetValue(targetRef!, out var targetId))
            throw new DomainException(
                $"Item '{item.ClientRef}': evidence target '{targetRef}' must be a " +
                "selected line-up member or credit item.");
        var targetType = targetItem.Kind switch
        {
            IngestionItemKind.LineUpMember => EvidenceTargetType.LineUpMember,
            IngestionItemKind.Credit => IsSongCredit(targetItem)
                ? EvidenceTargetType.SongCredit : EvidenceTargetType.TitleCredit,
            _ => throw new DomainException(
                $"Item '{item.ClientRef}': evidence can only support a line-up " +
                "member or credit fact."),
        };
        var evidence = await AddEvidenceAsync(item, targetType, targetId, ct,
            Str(payload, "note"), Str(payload, "locator"));
        return evidence.Id;
    }

    private bool IsSongCredit(IngestionProposalItem creditItem)
    {
        var payload = JsonNode.Parse(creditItem.PayloadJson) as JsonObject;
        return payload is not null &&
            (Str(payload, "songRef") is not null || Str(payload, "songId") is not null ||
             run.TargetType == AgentTarget.Song);
    }

    private async Task<Evidence> AddEvidenceAsync(
        IngestionProposalItem item, EvidenceTargetType targetType, Guid targetId,
        CancellationToken ct, string? note = null, string? locator = null)
    {
        var source = await ResolveSourceAsync(item, ct);
        var evidence = Evidence.Create(source.Id, targetType, targetId,
            note ?? $"Proposed by {run.AgentKey} v{run.AgentVersion} " +
                    $"(run {run.Id}, item {item.ClientRef}).",
            locator, now);
        store.AddEvidence(evidence);
        return evidence;
    }

    private async Task<Source> ResolveSourceAsync(IngestionProposalItem item, CancellationToken ct)
    {
        var url = item.SourceUrl!;
        if (_sourcesByUrl.TryGetValue(url, out var cached)) return cached;
        var existing = await store.FindSourceByUrlAsync(url, ct);
        if (existing is not null) { _sourcesByUrl[url] = existing; return existing; }
        var title = item.SourceTitle ?? new Uri(url).Host;
        var source = Source.Create(title, SourceType.Website, null, null, url, now);
        store.AddSource(source);
        _sourcesByUrl[url] = source;
        return source;
    }

    private async Task<Guid> ResolvePersonAsync(
        IngestionProposalItem item, JsonObject payload, CancellationToken ct)
    {
        if (RefOf(payload, "personRef", item) is { } byRef) return byRef;
        if (GuidOf(payload, "personId", item) is { } byId)
        {
            _ = await store.FindPersonAsync(byId, ct)
                ?? throw new DomainException($"Item '{item.ClientRef}': person not found.");
            return byId;
        }
        var name = Str(payload, "personName")
            ?? throw new DomainException($"Item '{item.ClientRef}': person is required.");
        var matches = await store.SearchCatalogAsync("person", name, ct);
        var exact = matches.FirstOrDefault(m =>
            NameNormalization.Normalize(m.Name) == NameNormalization.Normalize(name));
        return exact?.Id ?? throw new DomainException(
            $"Item '{item.ClientRef}': person '{name}' is not in the catalog; " +
            "select the proposed person item as well.");
    }

    private async Task<Artist> RequireArtist(Guid id, CancellationToken ct) =>
        await store.FindArtistAsync(id, ct)
        ?? throw new DomainException("Artist not found for promotion.");

    private async Task<Role> RequireRole(string name, IngestionProposalItem item, CancellationToken ct) =>
        await store.FindRoleAsync(name, ct)
        ?? throw new DomainException(
            $"Item '{item.ClientRef}': unknown role '{name}'. Add it in Roles first.");

    private Guid? RefOf(JsonObject payload, string field, IngestionProposalItem item)
    {
        var reference = Str(payload, field);
        if (reference is null) return null;
        return _byRef.TryGetValue(reference, out var id) ? id
            : throw new DomainException(
                $"Item '{item.ClientRef}': referenced item '{reference}' was not selected.");
    }

    private static IEnumerable<string> RoleNames(JsonObject payload)
    {
        if (payload["roleNames"] is JsonArray array)
            foreach (var node in array)
                if (node is JsonValue v && v.TryGetValue<string>(out var name) &&
                    !string.IsNullOrWhiteSpace(name))
                    yield return name.Trim();
        if (Str(payload, "roleName") is { } single) yield return single;
    }

    private static string? Str(JsonObject payload, string name) =>
        IngestionProposalValidator.OptionalString(payload, name);
    private static Guid? GuidOf(JsonObject payload, string name, IngestionProposalItem item) =>
        IngestionProposalValidator.OptionalGuid(payload, name, item.ClientRef);
    private static PartialDate? Date(JsonObject payload, string name, IngestionProposalItem item) =>
        IngestionProposalValidator.ParsePartialDate(payload[name], item.ClientRef, name);
}
