using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;
using Rockpedia.Domain.Community;

namespace Rockpedia.Application.Merge;

/// <summary>
/// Builds the merge plan shared by preview and execution, so what the
/// Admin previews is exactly what runs. Resolution rules (P1-C, recorded
/// in PROJECT_MEMORY.md): survivor fields never change; duplicate joins
/// keep the survivor-side row and soft-delete (or hard-remove pure
/// associations) the loser-side row, with evidence following the kept
/// fact; the survivor's primary image, rating and collection item win;
/// unresolvable identity conflicts block the merge instead of guessing.
/// </summary>
internal sealed class MergePlanner(MergeWorkspace workspace)
{
    private readonly List<MergeAction> _actions = [];
    private readonly List<string> _conflicts = [];
    private readonly List<string> _blockers = [];

    private sealed record MergeAction(
        string Relation, bool Deduplicated, Action<DateTimeOffset> Apply);

    public sealed record Plan(
        string EntityType,
        Guid SurvivorId,
        string SurvivorName,
        string SurvivorStatus,
        Guid LoserId,
        string LoserName,
        string LoserStatus,
        IReadOnlyList<MergeRelationCount> Relations,
        IReadOnlyList<string> Conflicts,
        IReadOnlyList<string> Blockers,
        IReadOnlyList<Action<DateTimeOffset>> Actions);

    public static Plan? TryPlan(
        MergeWorkspace workspace,
        string entityType,
        Guid survivorId,
        Guid loserId,
        out string? error)
    {
        error = null;
        var planner = new MergePlanner(workspace);
        return entityType.Trim().ToLowerInvariant() switch
        {
            "artist" => planner.PlanArtist(survivorId, loserId, out error),
            "person" => planner.PlanPerson(survivorId, loserId, out error),
            "title" => planner.PlanTitle(survivorId, loserId, out error),
            "song" => planner.PlanSong(survivorId, loserId, out error),
            _ => Fail(out error),
        };

        static Plan? Fail(out string? error)
        {
            error = "Entity type must be artist, person, title or song.";
            return null;
        }
    }

    // ---- shared helpers -------------------------------------------------

    private void Repoint(string relation, Action<DateTimeOffset> apply) =>
        _actions.Add(new MergeAction(relation, Deduplicated: false, apply));

    private void Deduplicate(string relation, Action<DateTimeOffset> apply) =>
        _actions.Add(new MergeAction(relation, Deduplicated: true, apply));

    private Plan Finish(
        string entityType,
        CatalogEntity survivor,
        string survivorName,
        CatalogEntity loser,
        string loserName,
        Action<DateTimeOffset> markMerged)
    {
        if (!string.Equals(
                NameNormalization.Normalize(survivorName),
                NameNormalization.Normalize(loserName),
                StringComparison.Ordinal))
        {
            _conflicts.Add(
                $"Names differ ('{loserName}' merges into '{survivorName}'); " +
                "the survivor name is kept and the loser name is not added " +
                "as an alias automatically.");
        }

        if (loser.Status == CatalogStatus.Published &&
            survivor.Status != CatalogStatus.Published)
        {
            _conflicts.Add(
                "The loser is Published and the survivor is not; after the " +
                "merge the old id inherits the survivor visibility " +
                "(P2-18), so the record leaves the public catalog until " +
                "the survivor is published.");
        }

        Repoint("record", markMerged);
        var relations = _actions
            .GroupBy(action => action.Relation)
            .Select(group => new MergeRelationCount(
                group.Key,
                group.Count(action => !action.Deduplicated),
                group.Count(action => action.Deduplicated)))
            .OrderBy(relation => relation.Relation, StringComparer.Ordinal)
            .ToList();
        return new Plan(
            entityType,
            survivor.Id,
            survivorName,
            survivor.Status.ToStorageValue(),
            loser.Id,
            loserName,
            loser.Status.ToStorageValue(),
            relations,
            _conflicts,
            _blockers,
            _actions.Select(action => action.Apply).ToList());
    }

    private static string? ValidatePair<T>(
        T? survivor, T? loser, Guid survivorId, Guid loserId, string label)
        where T : CatalogEntity
    {
        if (survivorId == loserId)
        {
            return "Survivor and loser must be different records.";
        }

        if (survivor is null || loser is null)
        {
            return $"{label} not found.";
        }

        if (survivor.IsDeleted || loser.IsDeleted)
        {
            return "Both records must be live (not soft-deleted) to merge.";
        }

        return null;
    }

    private void PlanChain<T>(
        IEnumerable<T> records, Guid loserId, Guid survivorId)
        where T : CatalogEntity
    {
        foreach (var record in records.Where(
                     candidate => MergedIntoIdOf(candidate) == loserId))
        {
            var captured = record;
            Repoint("merged_redirects", now => RepointMergedInto(captured, survivorId, now));
        }
    }

    private static Guid? MergedIntoIdOf(CatalogEntity entity) => entity switch
    {
        Artist artist => artist.MergedIntoId,
        Person person => person.MergedIntoId,
        Title title => title.MergedIntoId,
        Song song => song.MergedIntoId,
        _ => null,
    };

    private static void RepointMergedInto(
        CatalogEntity entity, Guid survivorId, DateTimeOffset now)
    {
        switch (entity)
        {
            case Artist artist: artist.RepointMergedInto(survivorId, now); break;
            case Person person: person.RepointMergedInto(survivorId, now); break;
            case Title title: title.RepointMergedInto(survivorId, now); break;
            case Song song: song.RepointMergedInto(survivorId, now); break;
        }
    }

    /// <summary>Gallery merge (owner design 2026-12-13, survivor-wins
    /// as in PR #25): the survivor keeps its primary image; live loser
    /// images are appended after the survivor gallery in their own
    /// order with the primary flag cleared. When the survivor has no
    /// live image, the loser gallery moves over unchanged, primary
    /// included. Soft-deleted loser images are repointed as history.</summary>
    private void PlanImage(
        Func<CatalogImage, Guid?> ownerOf, Guid survivorId, Guid loserId)
    {
        var survivorLive = workspace.CatalogImages
            .Where(image => !image.IsDeleted && ownerOf(image) == survivorId)
            .ToList();
        var loserImages = workspace.CatalogImages
            .Where(image => ownerOf(image) == loserId)
            .OrderBy(image => image.Position)
            .ThenBy(image => image.UploadedAt)
            .ToList();
        var loserLive = loserImages.Where(image => !image.IsDeleted).ToList();
        if (survivorLive.Count > 0 && loserLive.Count > 0)
        {
            _conflicts.Add(
                "Both records have a primary image; the survivor primary " +
                "image is kept and the loser gallery is appended after " +
                "the survivor gallery.");
        }

        var nextPosition = survivorLive.Count == 0
            ? 0
            : survivorLive.Max(image => image.Position);
        foreach (var image in loserImages)
        {
            var captured = image;
            if (!image.IsDeleted && survivorLive.Count > 0)
            {
                var position = ++nextPosition;
                Repoint("catalog_images", now =>
                {
                    captured.ClearPrimary(now);
                    captured.SetPosition(position, now);
                    captured.RepointOwner(survivorId, now);
                });
            }
            else
            {
                Repoint("catalog_images",
                    now => captured.RepointOwner(survivorId, now));
            }
        }
    }

    private void PlanComments(
        Func<Comment, Guid?> targetOf, Guid survivorId, Guid loserId)
    {
        foreach (var comment in workspace.Comments.Where(
                     comment => targetOf(comment) == loserId))
        {
            var captured = comment;
            Repoint("comments", now => captured.RepointTarget(survivorId, now));
        }
    }

    private void PlanAliases<TAlias>(
        IEnumerable<TAlias> aliases,
        Func<TAlias, Guid> ownerOf,
        Func<TAlias, string> normalizedOf,
        Func<TAlias, bool> isDeletedOf,
        Action<TAlias, DateTimeOffset> repoint,
        Action<TAlias, DateTimeOffset> softDelete,
        Guid survivorId,
        Guid loserId,
        string survivorName,
        string relation)
    {
        var survivorAliases = aliases
            .Where(alias => ownerOf(alias) == survivorId && !isDeletedOf(alias))
            .Select(normalizedOf)
            .ToHashSet(StringComparer.Ordinal);
        var survivorNormalizedName = NameNormalization.Normalize(survivorName);
        foreach (var alias in aliases.Where(alias => ownerOf(alias) == loserId))
        {
            var captured = alias;
            if (!isDeletedOf(alias) &&
                (survivorAliases.Contains(normalizedOf(alias)) ||
                 normalizedOf(alias) == survivorNormalizedName))
            {
                _conflicts.Add(
                    "A loser alias duplicates a survivor alias or the " +
                    "survivor name; the duplicate alias is soft-deleted.");
                Deduplicate(relation, now => softDelete(captured, now));
            }
            else
            {
                Repoint(relation, now => repoint(captured, now));
            }
        }
    }

    private void PlanEvidenceRepoint(Guid duplicateFactId, Guid keptFactId)
    {
        foreach (var evidence in workspace.Evidence.Where(
                     evidence => evidence.TargetId == duplicateFactId))
        {
            var captured = evidence;
            Repoint("evidence", now => captured.RepointTarget(keptFactId, now));
        }
    }

    /// <summary>Merges the roles of a deduplicated member into the kept
    /// member, deduplicating roles the kept member already has.</summary>
    private void PlanMemberRoles(LineUpMember kept, LineUpMember duplicate)
    {
        var keptRoles = workspace.LineUpMemberRoles
            .Where(role => role.LineUpMemberId == kept.Id && !role.IsDeleted)
            .Select(role => role.RoleId)
            .ToHashSet();
        foreach (var role in workspace.LineUpMemberRoles.Where(
                     role => role.LineUpMemberId == duplicate.Id))
        {
            var captured = role;
            if (!role.IsDeleted && keptRoles.Contains(role.RoleId))
            {
                Deduplicate(
                    "line_up_member_roles", now => captured.SoftDelete(now));
            }
            else
            {
                Repoint(
                    "line_up_member_roles",
                    now => captured.RepointMember(kept.Id, now));
            }
        }
    }

    // ---- Artist ---------------------------------------------------------

    private Plan? PlanArtist(Guid survivorId, Guid loserId, out string? error)
    {
        var survivor = workspace.Artists.FirstOrDefault(a => a.Id == survivorId);
        var loser = workspace.Artists.FirstOrDefault(a => a.Id == loserId);
        error = ValidatePair(survivor, loser, survivorId, loserId, "Artist");
        if (error is not null)
        {
            return null;
        }

        // Person link: one live person per artist (step 3.1).
        var survivorLinked = workspace.Persons.Any(person =>
            !person.IsDeleted && person.ArtistId == survivorId);
        foreach (var person in workspace.Persons.Where(
                     person => person.ArtistId == loserId))
        {
            var captured = person;
            if (!person.IsDeleted && survivorLinked)
            {
                _blockers.Add(
                    "A live person is linked to each artist; merge the " +
                    "persons or unlink one side before merging the artists.");
            }
            else
            {
                Repoint(
                    "person_artist_links",
                    now => captured.ReplaceArtistLink(survivorId, now));
            }
        }

        // Line-ups, merging homonymous differentiated duplicates.
        var survivorLineUps = workspace.LineUps
            .Where(lineUp => lineUp.ArtistId == survivorId && !lineUp.IsDeleted &&
                             lineUp.Differentiator is not null)
            .ToDictionary(
                lineUp => (lineUp.Name, lineUp.Differentiator!),
                lineUp => lineUp);
        foreach (var lineUp in workspace.LineUps.Where(
                     lineUp => lineUp.ArtistId == loserId))
        {
            var captured = lineUp;
            if (!lineUp.IsDeleted && lineUp.Differentiator is not null &&
                survivorLineUps.TryGetValue(
                    (lineUp.Name, lineUp.Differentiator), out var keptLineUp))
            {
                _conflicts.Add(
                    $"Line-up '{lineUp.DisplayName}' exists on both artists; " +
                    "its members merge into the survivor line-up and the " +
                    "duplicate line-up is soft-deleted.");
                PlanLineUpMembersInto(keptLineUp, lineUp);
                Deduplicate("line_ups", now => captured.SoftDelete(now));
            }
            else
            {
                Repoint("line_ups", now => captured.RepointArtist(survivorId, now));
            }
        }

        foreach (var title in workspace.Titles.Where(
                     title => title.ArtistId == loserId))
        {
            var captured = title;
            Repoint("titles", now => captured.RepointArtist(survivorId, now));
        }

        PlanAliases(
            workspace.ArtistAliases,
            alias => alias.ArtistId,
            alias => alias.NormalizedAlias,
            alias => alias.IsDeleted,
            (alias, now) => alias.RepointArtist(survivorId, now),
            (alias, now) => alias.SoftDelete(now),
            survivorId, loserId, survivor!.Name, "artist_aliases");

        PlanPureArtistJoins(
            workspace.RecordingArtists,
            join => join.ArtistId,
            join => join.RecordingId,
            (join, now) => join.RepointArtist(survivorId, now),
            "recording_artists", survivorId, loserId);
        PlanPureArtistJoins(
            workspace.TrackArtists,
            join => join.ArtistId,
            join => join.TrackId,
            (join, now) => join.RepointArtist(survivorId, now),
            "track_artists", survivorId, loserId);

        PlanComments(comment => comment.ArtistId, survivorId, loserId);
        PlanImage(image => image.ArtistId, survivorId, loserId);
        PlanChain(workspace.Artists, loserId, survivorId);
        return Finish(
            "artist", survivor!, survivor!.Name, loser!, loser!.Name,
            now => loser.MarkMergedInto(survivorId, now));
    }

    private void PlanPureArtistJoins<TJoin>(
        IEnumerable<TJoin> joins,
        Func<TJoin, Guid> artistOf,
        Func<TJoin, Guid> otherOf,
        Action<TJoin, DateTimeOffset> repoint,
        string relation,
        Guid survivorId,
        Guid loserId)
        where TJoin : class
    {
        var survivorOthers = joins
            .Where(join => artistOf(join) == survivorId)
            .Select(otherOf)
            .ToHashSet();
        foreach (var join in joins.Where(join => artistOf(join) == loserId))
        {
            var captured = join;
            if (survivorOthers.Contains(otherOf(join)))
            {
                Deduplicate(relation, _ => workspace.Remove(captured));
            }
            else
            {
                Repoint(relation, now => repoint(captured, now));
            }
        }
    }

    private void PlanLineUpMembersInto(LineUp kept, LineUp duplicate)
    {
        var keptMembers = workspace.LineUpMembers
            .Where(member => member.LineUpId == kept.Id && !member.IsDeleted)
            .ToDictionary(member => member.PersonId, member => member);
        foreach (var member in workspace.LineUpMembers.Where(
                     member => member.LineUpId == duplicate.Id))
        {
            var captured = member;
            if (!member.IsDeleted &&
                keptMembers.TryGetValue(member.PersonId, out var keptMember))
            {
                PlanMemberRoles(keptMember, member);
                PlanEvidenceRepoint(member.Id, keptMember.Id);
                Deduplicate(
                    "line_up_members", now => captured.SoftDelete(now));
            }
            else
            {
                Repoint(
                    "line_up_members",
                    now => captured.RepointLineUp(kept.Id, now));
            }
        }
    }

    // ---- Person ---------------------------------------------------------

    private Plan? PlanPerson(Guid survivorId, Guid loserId, out string? error)
    {
        var survivor = workspace.Persons.FirstOrDefault(p => p.Id == survivorId);
        var loser = workspace.Persons.FirstOrDefault(p => p.Id == loserId);
        error = ValidatePair(survivor, loser, survivorId, loserId, "Person");
        if (error is not null)
        {
            return null;
        }

        if (survivor!.ArtistId is not null && loser!.ArtistId is not null &&
            survivor.ArtistId != loser.ArtistId)
        {
            _blockers.Add(
                "Both persons are linked to different artists; unlink one " +
                "side before merging the persons.");
        }
        else if (survivor.ArtistId is null && loser!.ArtistId is not null)
        {
            // The link does not move automatically: setting it on the
            // survivor while the loser still holds it would race the
            // one-to-one partial unique index inside one SaveChanges.
            // The preview says so; the Admin relinks the survivor after.
            _conflicts.Add(
                "Only the loser person is linked to an artist; the link " +
                "is removed with the loser and the survivor can be " +
                "relinked after the merge.");
            Repoint("person_artist_links", now => loser.UnlinkArtist(now));
        }
        else if (loser!.ArtistId is not null)
        {
            Repoint("person_artist_links", now => loser.UnlinkArtist(now));
        }

        // Line-up members, deduplicating per line-up.
        var survivorMembers = workspace.LineUpMembers
            .Where(member => member.PersonId == survivorId && !member.IsDeleted)
            .ToDictionary(member => member.LineUpId, member => member);
        foreach (var member in workspace.LineUpMembers.Where(
                     member => member.PersonId == loserId))
        {
            var captured = member;
            if (!member.IsDeleted &&
                survivorMembers.TryGetValue(member.LineUpId, out var keptMember))
            {
                _conflicts.Add(
                    "Both persons are members of the same line-up; the " +
                    "duplicate membership merges into the survivor " +
                    "membership (roles and evidence follow).");
                PlanMemberRoles(keptMember, member);
                PlanEvidenceRepoint(member.Id, keptMember.Id);
                Deduplicate(
                    "line_up_members", now => captured.SoftDelete(now));
            }
            else
            {
                Repoint(
                    "line_up_members",
                    now => captured.RepointPerson(survivorId, now));
            }
        }

        PlanPersonCredits(
            workspace.TitleCredits, credit => credit.TitleId,
            (credit, now) => credit.RepointPerson(survivorId, now),
            "title_credits", survivorId, loserId);
        PlanPersonCredits(
            workspace.SongCredits, credit => credit.SongId,
            (credit, now) => credit.RepointPerson(survivorId, now),
            "song_credits", survivorId, loserId);
        PlanPersonCredits(
            workspace.RecordingCredits, credit => credit.RecordingId,
            (credit, now) => credit.RepointPerson(survivorId, now),
            "recording_credits", survivorId, loserId);

        // Activity periods, deduplicating exact duplicates.
        string PeriodKey(PersonActivityPeriod period) => string.Join(
            "|",
            period.ActivityTypeId,
            period.StartDate?.Value, period.StartDate?.PrecisionStorageValue,
            period.EndDate?.Value, period.EndDate?.PrecisionStorageValue,
            period.IsOngoing, period.Note);
        var survivorPeriods = workspace.PersonActivityPeriods
            .Where(period => period.PersonId == survivorId && !period.IsDeleted)
            .ToDictionary(PeriodKey, period => period);
        foreach (var period in workspace.PersonActivityPeriods.Where(
                     period => period.PersonId == loserId))
        {
            var captured = period;
            if (!period.IsDeleted &&
                survivorPeriods.TryGetValue(PeriodKey(period), out var keptPeriod))
            {
                PlanEvidenceRepoint(period.Id, keptPeriod.Id);
                Deduplicate(
                    "person_activity_periods", now => captured.SoftDelete(now));
            }
            else
            {
                Repoint(
                    "person_activity_periods",
                    now => captured.RepointPerson(survivorId, now));
            }
        }

        var survivorDefaultRoles = workspace.PersonDefaultRoles
            .Where(role => role.PersonId == survivorId && !role.IsDeleted)
            .Select(role => role.RoleId)
            .ToHashSet();
        foreach (var role in workspace.PersonDefaultRoles.Where(
                     role => role.PersonId == loserId))
        {
            var captured = role;
            if (!role.IsDeleted && survivorDefaultRoles.Contains(role.RoleId))
            {
                Deduplicate(
                    "person_default_roles", now => captured.SoftDelete(now));
            }
            else
            {
                Repoint(
                    "person_default_roles",
                    now => captured.RepointPerson(survivorId, now));
            }
        }

        PlanAliases(
            workspace.PersonAliases,
            alias => alias.PersonId,
            alias => alias.NormalizedAlias,
            alias => alias.IsDeleted,
            (alias, now) => alias.RepointPerson(survivorId, now),
            (alias, now) => alias.SoftDelete(now),
            survivorId, loserId, survivor.BirthName, "person_aliases");

        PlanImage(image => image.PersonId, survivorId, loserId);
        PlanChain(workspace.Persons, loserId, survivorId);
        return Finish(
            "person", survivor, survivor.BirthName, loser, loser.BirthName,
            now => loser.MarkMergedInto(survivorId, now));
    }

    private void PlanPersonCredits<TCredit>(
        IEnumerable<TCredit> credits,
        Func<TCredit, Guid> targetOf,
        Action<TCredit, DateTimeOffset> repoint,
        string relation,
        Guid survivorId,
        Guid loserId)
        where TCredit : CreditBase
    {
        var survivorCredits = credits
            .Where(credit => credit.PersonId == survivorId && !credit.IsDeleted)
            .ToDictionary(
                credit => (targetOf(credit), credit.RoleId,
                    credit.NormalizedCreditDetail),
                credit => credit);
        foreach (var credit in credits.Where(
                     credit => credit.PersonId == loserId))
        {
            var captured = credit;
            var key = (targetOf(credit), credit.RoleId,
                credit.NormalizedCreditDetail);
            if (!credit.IsDeleted &&
                survivorCredits.TryGetValue(key, out var keptCredit))
            {
                _conflicts.Add(
                    "A duplicate credit (same target, role and detail) " +
                    "merges into the survivor credit; evidence follows.");
                PlanEvidenceRepoint(credit.Id, keptCredit.Id);
                Deduplicate(relation, now => captured.SoftDelete(now));
            }
            else
            {
                Repoint(relation, now => repoint(captured, now));
            }
        }
    }

    // ---- Title ----------------------------------------------------------

    private Plan? PlanTitle(Guid survivorId, Guid loserId, out string? error)
    {
        var survivor = workspace.Titles.FirstOrDefault(t => t.Id == survivorId);
        var loser = workspace.Titles.FirstOrDefault(t => t.Id == loserId);
        error = ValidatePair(survivor, loser, survivorId, loserId, "Title");
        if (error is not null)
        {
            return null;
        }

        if (survivor!.ArtistId != loser!.ArtistId)
        {
            _blockers.Add(
                "The titles belong to different artists; merge the " +
                "artists first or correct the owning artist.");
        }

        if (survivor.TitleTypeId != loser.TitleTypeId)
        {
            _blockers.Add(
                "The titles have different title types (rating and " +
                "collection eligibility differ); align the type first.");
        }

        // Title songs, deduplicating songs and resolving position clashes
        // by appending after the survivor's last position.
        var survivorSongs = workspace.TitleSongs
            .Where(row => row.TitleId == survivorId && !row.IsDeleted)
            .Select(row => row.SongId)
            .ToHashSet();
        var usedPositions = workspace.TitleSongs
            .Where(row => row.TitleId == survivorId && !row.IsDeleted)
            .Select(row => row.DefaultPosition)
            .ToHashSet();
        var nextPosition = usedPositions.Count == 0 ? 1 : usedPositions.Max() + 1;
        foreach (var row in workspace.TitleSongs
                     .Where(row => row.TitleId == loserId)
                     .OrderBy(row => row.DefaultPosition))
        {
            var captured = row;
            if (!row.IsDeleted && survivorSongs.Contains(row.SongId))
            {
                _conflicts.Add(
                    "A song appears on both titles; the duplicate " +
                    "title-song row is soft-deleted.");
                Deduplicate("title_songs", now => captured.SoftDelete(now));
            }
            else if (!row.IsDeleted && usedPositions.Contains(row.DefaultPosition))
            {
                var position = nextPosition++;
                usedPositions.Add(position);
                _conflicts.Add(
                    "A title-song position collides with the survivor " +
                    "tracklist; the moved song is appended after the " +
                    "survivor positions, preserving loser order.");
                Repoint("title_songs", now =>
                {
                    captured.ChangeDefaultPosition(position, now);
                    captured.RepointTitle(survivorId, now);
                });
            }
            else
            {
                if (!row.IsDeleted)
                {
                    usedPositions.Add(row.DefaultPosition);
                }

                Repoint(
                    "title_songs", now => captured.RepointTitle(survivorId, now));
            }
        }

        PlanTargetCredits(
            workspace.TitleCredits, credit => credit.TitleId,
            (credit, now) => credit.RepointTitle(survivorId, now),
            "title_credits", survivorId, loserId);

        var survivorGenres = workspace.TitleGenres
            .Where(row => row.TitleId == survivorId && !row.IsDeleted)
            .Select(row => row.GenreId)
            .ToHashSet();
        foreach (var row in workspace.TitleGenres.Where(
                     row => row.TitleId == loserId))
        {
            var captured = row;
            if (!row.IsDeleted && survivorGenres.Contains(row.GenreId))
            {
                Deduplicate("title_genres", now => captured.SoftDelete(now));
            }
            else
            {
                Repoint(
                    "title_genres", now => captured.RepointTitle(survivorId, now));
            }
        }

        // Release titles and their tracks (composite FK): a duplicate
        // release-title is removed after its tracks move; a non-duplicate
        // is replaced by a new row because TitleId is part of the
        // alternate key the track FK references.
        var survivorReleases = workspace.ReleaseTitles
            .Where(row => row.TitleId == survivorId)
            .Select(row => row.ReleaseId)
            .ToHashSet();
        foreach (var row in workspace.ReleaseTitles.Where(
                     row => row.TitleId == loserId))
        {
            var captured = row;
            foreach (var track in workspace.Tracks.Where(track =>
                         track.ReleaseId == row.ReleaseId &&
                         track.TitleId == loserId))
            {
                var capturedTrack = track;
                Repoint(
                    "tracks",
                    now => capturedTrack.RepointTitle(survivorId, now));
            }

            if (survivorReleases.Contains(row.ReleaseId))
            {
                Deduplicate(
                    "release_titles", _ => workspace.Remove(captured));
            }
            else
            {
                Repoint("release_titles", now =>
                {
                    workspace.Remove(captured);
                    workspace.Add(ReleaseTitle.Create(
                        captured.ReleaseId, survivorId,
                        captured.DisplayPosition, now));
                });
            }
        }

        PlanUserTitleRows(
            workspace.TitleRatings,
            rating => rating.TitleId, rating => rating.UserId,
            rating => rating.IsDeleted,
            (rating, now) => rating.RepointTitle(survivorId, now),
            (rating, now) => rating.SoftDelete(now),
            "title_ratings", survivorId, loserId,
            "A user rated both titles; the survivor rating is kept and " +
            "the loser rating is soft-deleted.");
        PlanUserTitleRows(
            workspace.CollectionItems,
            item => item.TitleId, item => item.UserId,
            item => item.IsDeleted,
            (item, now) => item.RepointTitle(survivorId, now),
            (item, now) => item.SoftDelete(now),
            "collection_items", survivorId, loserId,
            "A user collected both titles; the survivor collection item " +
            "is kept and the loser item is soft-deleted.");

        PlanComments(comment => comment.TitleId, survivorId, loserId);
        PlanImage(image => image.TitleId, survivorId, loserId);
        PlanChain(workspace.Titles, loserId, survivorId);
        return Finish(
            "title", survivor, survivor.Name, loser, loser.Name,
            now => loser.MarkMergedInto(survivorId, now));
    }

    private void PlanUserTitleRows<TRow>(
        IEnumerable<TRow> rows,
        Func<TRow, Guid> titleOf,
        Func<TRow, Guid> userOf,
        Func<TRow, bool> isDeletedOf,
        Action<TRow, DateTimeOffset> repoint,
        Action<TRow, DateTimeOffset> softDelete,
        string relation,
        Guid survivorId,
        Guid loserId,
        string conflict)
    {
        var survivorUsers = rows
            .Where(row => titleOf(row) == survivorId && !isDeletedOf(row))
            .Select(userOf)
            .ToHashSet();
        foreach (var row in rows.Where(row => titleOf(row) == loserId))
        {
            var captured = row;
            if (!isDeletedOf(row) && survivorUsers.Contains(userOf(row)))
            {
                _conflicts.Add(conflict);
                Deduplicate(relation, now => softDelete(captured, now));
            }
            else
            {
                Repoint(relation, now => repoint(captured, now));
            }
        }
    }

    private void PlanTargetCredits<TCredit>(
        IEnumerable<TCredit> credits,
        Func<TCredit, Guid> targetOf,
        Action<TCredit, DateTimeOffset> repoint,
        string relation,
        Guid survivorId,
        Guid loserId)
        where TCredit : CreditBase
    {
        var survivorCredits = credits
            .Where(credit => targetOf(credit) == survivorId && !credit.IsDeleted)
            .ToDictionary(
                credit => (credit.PersonId, credit.RoleId,
                    credit.NormalizedCreditDetail),
                credit => credit);
        foreach (var credit in credits.Where(
                     credit => targetOf(credit) == loserId))
        {
            var captured = credit;
            var key = (credit.PersonId, credit.RoleId,
                credit.NormalizedCreditDetail);
            if (!credit.IsDeleted &&
                survivorCredits.TryGetValue(key, out var keptCredit))
            {
                _conflicts.Add(
                    "A duplicate credit (same person, role and detail) " +
                    "merges into the survivor credit; evidence follows.");
                PlanEvidenceRepoint(credit.Id, keptCredit.Id);
                Deduplicate(relation, now => captured.SoftDelete(now));
            }
            else
            {
                Repoint(relation, now => repoint(captured, now));
            }
        }
    }

    // ---- Song -----------------------------------------------------------

    private Plan? PlanSong(Guid survivorId, Guid loserId, out string? error)
    {
        var survivor = workspace.Songs.FirstOrDefault(s => s.Id == survivorId);
        var loser = workspace.Songs.FirstOrDefault(s => s.Id == loserId);
        error = ValidatePair(survivor, loser, survivorId, loserId, "Song");
        if (error is not null)
        {
            return null;
        }

        var survivorTitles = workspace.TitleSongs
            .Where(row => row.SongId == survivorId && !row.IsDeleted)
            .Select(row => row.TitleId)
            .ToHashSet();
        foreach (var row in workspace.TitleSongs.Where(
                     row => row.SongId == loserId))
        {
            var captured = row;
            if (!row.IsDeleted && survivorTitles.Contains(row.TitleId))
            {
                _conflicts.Add(
                    "Both songs appear on the same title; the duplicate " +
                    "title-song row is soft-deleted.");
                Deduplicate("title_songs", now => captured.SoftDelete(now));
            }
            else
            {
                Repoint(
                    "title_songs", now => captured.RepointSong(survivorId, now));
            }
        }

        PlanTargetCredits(
            workspace.SongCredits, credit => credit.SongId,
            (credit, now) => credit.RepointSong(survivorId, now),
            "song_credits", survivorId, loserId);

        var survivorGenres = workspace.SongGenres
            .Where(row => row.SongId == survivorId && !row.IsDeleted)
            .Select(row => row.GenreId)
            .ToHashSet();
        foreach (var row in workspace.SongGenres.Where(
                     row => row.SongId == loserId))
        {
            var captured = row;
            if (!row.IsDeleted && survivorGenres.Contains(row.GenreId))
            {
                Deduplicate("song_genres", now => captured.SoftDelete(now));
            }
            else
            {
                Repoint(
                    "song_genres", now => captured.RepointSong(survivorId, now));
            }
        }

        foreach (var recording in workspace.Recordings.Where(
                     recording => recording.SongId == loserId))
        {
            var captured = recording;
            Repoint("recordings", now => captured.RepointSong(survivorId, now));
        }

        PlanUserTitleRows(
            workspace.SongRatings,
            rating => rating.SongId, rating => rating.UserId,
            rating => rating.IsDeleted,
            (rating, now) => rating.RepointSong(survivorId, now),
            (rating, now) => rating.SoftDelete(now),
            "song_ratings", survivorId, loserId,
            "A user rated both songs; the survivor rating is kept and " +
            "the loser rating is soft-deleted.");

        PlanComments(comment => comment.SongId, survivorId, loserId);
        PlanChain(workspace.Songs, loserId, survivorId);
        return Finish(
            "song", survivor!, survivor!.Name, loser!, loser!.Name,
            now => loser.MarkMergedInto(survivorId, now));
    }
}
