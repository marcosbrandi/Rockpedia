using System.Text.Json;
using Rockpedia.Application.Artists;
using Rockpedia.Application.Common;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Auditing;
using Rockpedia.Domain.Common;

namespace Rockpedia.Application.Persons;

public sealed record PersonResult(
    Guid Id, string BirthName, Guid? ArtistId,
    PartialDateResult? BirthDate, string? BirthPlace,
    PartialDateResult? DeathDate, string? DeathPlace, string? Biography,
    bool HasChronologyWarning, string Status, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    DateTimeOffset? FirstPublishedAt, DateTimeOffset? PublishedAt,
    Guid? MergedIntoId = null)
{
    public static PersonResult From(Person person) => new(
        person.Id, person.BirthName, person.ArtistId,
        PartialDateResult.From(person.BirthDate), person.BirthPlace,
        PartialDateResult.From(person.DeathDate), person.DeathPlace,
        person.Biography, person.HasDefiniteChronologyWarning,
        person.Status.ToStorageValue(), person.IsDeleted,
        person.CreatedAt, person.UpdatedAt,
        person.FirstPublishedAt, person.PublishedAt, person.MergedIntoId);
}

public sealed record CreatePersonCommand(
    ActorContext Actor, string BirthName, Guid? ArtistId = null,
    PartialDateInput? BirthDate = null, string? BirthPlace = null,
    PartialDateInput? DeathDate = null, string? DeathPlace = null,
    string? Biography = null, string? SoloArtistName = null);
public sealed record RenamePersonCommand(ActorContext Actor, Guid PersonId, string BirthName);
public sealed record UpdatePersonDetailsCommand(
    ActorContext Actor, Guid PersonId,
    PartialDateInput? BirthDate, string? BirthPlace,
    PartialDateInput? DeathDate, string? DeathPlace, string? Biography);
public sealed record LinkPersonArtistCommand(ActorContext Actor, Guid PersonId, Guid ArtistId);
public sealed record UnlinkPersonArtistCommand(ActorContext Actor, Guid PersonId);
public sealed record ReplacePersonArtistLinkCommand(
    ActorContext Actor, Guid PersonId, Guid ArtistId);
public sealed record PublishPersonCommand(ActorContext Actor, Guid PersonId);
public sealed record ArchivePersonCommand(ActorContext Actor, Guid PersonId);
public sealed record RepublishPersonCommand(ActorContext Actor, Guid PersonId);
public sealed record SoftDeletePersonCommand(ActorContext Actor, Guid PersonId);
public sealed record RestorePersonCommand(ActorContext Actor, Guid PersonId);
public sealed record GetPersonQuery(ActorContext? Actor, Guid PersonId);
public sealed record SearchPersonsQuery(
    ActorContext? Actor, string? SearchTerm, int Page, int PageSize);
public sealed record SearchPersonsResult(
    IReadOnlyList<PersonResult> Items, int Page, int PageSize, int TotalCount);

public interface IPersonStore
{
    Task<Person?> FindByIdAsync(
        Guid personId, bool includeDeleted, CancellationToken cancellationToken);
    void Add(Person person);
    Task<(IReadOnlyList<Person> Items, int TotalCount)> SearchAsync(
        string? searchTerm, bool includeUnpublished, int page, int pageSize,
        CancellationToken cancellationToken);

    /// <summary>The live Person linked to an Artist, if any (step 3.1 one-to-one).</summary>
    Task<Person?> FindLiveByArtistIdAsync(
        Guid artistId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Person>> ListByIdsAsync(
        IReadOnlyCollection<Guid> personIds, CancellationToken cancellationToken);
}

internal static class PersonSnapshot
{
    public static string Serialize(Person person) => JsonSerializer.Serialize(new
    {
        id = person.Id, birthName = person.BirthName, artistId = person.ArtistId,
        birthDate = person.BirthDate?.Value,
        birthDatePrecision = person.BirthDate?.PrecisionStorageValue,
        birthPlace = person.BirthPlace,
        deathDate = person.DeathDate?.Value,
        deathDatePrecision = person.DeathDate?.PrecisionStorageValue,
        deathPlace = person.DeathPlace,
        // Q9 redaction: long text is audited by length only.
        biographyLength = person.Biography?.Length,
        status = person.Status.ToStorageValue(), isDeleted = person.IsDeleted,
        createdAt = person.CreatedAt, updatedAt = person.UpdatedAt,
        firstPublishedAt = person.FirstPublishedAt, publishedAt = person.PublishedAt,
    });
}

/// <summary>
/// Person write use cases, including the descriptive fields approved on
/// 2026-12-12. The Artist link
/// is one-to-one among live rows and never merges identities (step 3.1).
/// </summary>
public sealed class PersonCommandHandlers(
    IPersonStore personStore,
    IArtistStore artistStore,
    ICatalogUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task<UseCaseResult<PersonResult>> HandleAsync(
        CreatePersonCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsAdmin)
        {
            return UseCaseResult<PersonResult>.Forbidden(
                "Only an Admin can create catalog records.");
        }

        if (command.ArtistId is not null && command.SoloArtistName is not null)
        {
            return UseCaseResult<PersonResult>.ValidationFailed(
                "Choose an existing artist or create a solo artist, not both.");
        }

        if (command.ArtistId is not null)
        {
            var linkError = await ValidateLinkTargetAsync(
                command.ArtistId.Value, excludePersonId: null, cancellationToken);
            if (linkError is not null)
            {
                return linkError;
            }
        }

        Person person;
        Artist? soloArtist = null;
        try
        {
            if (command.SoloArtistName is not null)
            {
                soloArtist = Artist.Create(command.SoloArtistName, timeProvider.GetUtcNow(), type: ArtistType.SoloArtist);
            }
            person = Person.Create(
                command.BirthName, soloArtist?.Id ?? command.ArtistId, timeProvider.GetUtcNow(),
                command.BirthDate?.ToPartialDate(), command.BirthPlace,
                command.DeathDate?.ToPartialDate(), command.DeathPlace,
                command.Biography);
        }
        catch (DomainException exception)
        {
            return UseCaseResult<PersonResult>.ValidationFailed(exception.Message);
        }

        if (soloArtist is not null)
        {
            artistStore.Add(soloArtist);
            personStore.Add(person);
            var now = timeProvider.GetUtcNow();
            try
            {
                await unitOfWork.CommitAsync(new[]
                {
                    new AuditEntry(command.Actor, now, nameof(Artist), soloArtist.Id,
                        "create", null, ArtistSnapshot.Serialize(soloArtist),
                        AuditOutcome.Succeeded, null),
                    new AuditEntry(command.Actor, now, nameof(Person), person.Id,
                        "create", null, PersonSnapshot.Serialize(person),
                        AuditOutcome.Succeeded, null)
                }, cancellationToken);
            }
            catch (ConcurrencyConflictException exception)
            {
                return UseCaseResult<PersonResult>.Conflict(exception.Message);
            }
            catch (CatalogConflictException exception)
            {
                return UseCaseResult<PersonResult>.Conflict(exception.Message);
            }
            return UseCaseResult<PersonResult>.Success(PersonResult.From(person));
        }

        personStore.Add(person);
        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, command.Actor, timeProvider.GetUtcNow(), nameof(Person),
            person.Id, "create", beforeJson: null, PersonSnapshot.Serialize(person),
            () => PersonResult.From(person), cancellationToken);
    }

    public Task<UseCaseResult<PersonResult>> HandleAsync(
        RenamePersonCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.PersonId, "rename",
            (person, now) => person.Rename(command.BirthName, now), cancellationToken);

    public Task<UseCaseResult<PersonResult>> HandleAsync(
        UpdatePersonDetailsCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.PersonId, "update_details",
            (person, now) => person.UpdateDescriptiveFields(
                command.BirthDate?.ToPartialDate(), command.BirthPlace,
                command.DeathDate?.ToPartialDate(), command.DeathPlace,
                command.Biography, now),
            cancellationToken);

    public Task<UseCaseResult<PersonResult>> HandleAsync(
        LinkPersonArtistCommand command, CancellationToken cancellationToken) =>
        ExecuteLinkAsync(command.Actor, command.PersonId, command.ArtistId, "link_artist",
            (person, now) => person.LinkArtist(command.ArtistId, now), cancellationToken);

    public Task<UseCaseResult<PersonResult>> HandleAsync(
        ReplacePersonArtistLinkCommand command, CancellationToken cancellationToken) =>
        ExecuteLinkAsync(command.Actor, command.PersonId, command.ArtistId,
            "replace_artist_link",
            (person, now) => person.ReplaceArtistLink(command.ArtistId, now),
            cancellationToken);

    public Task<UseCaseResult<PersonResult>> HandleAsync(
        UnlinkPersonArtistCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.PersonId, "unlink_artist",
            (person, now) => person.UnlinkArtist(now), cancellationToken);

    public Task<UseCaseResult<PersonResult>> HandleAsync(
        PublishPersonCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.PersonId, "publish",
            (person, now) => person.Publish(now), cancellationToken);

    public Task<UseCaseResult<PersonResult>> HandleAsync(
        ArchivePersonCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.PersonId, "archive",
            (person, now) => person.Archive(now), cancellationToken);

    public Task<UseCaseResult<PersonResult>> HandleAsync(
        RepublishPersonCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.PersonId, "republish",
            (person, now) => person.Republish(now), cancellationToken);

    public Task<UseCaseResult<PersonResult>> HandleAsync(
        SoftDeletePersonCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.PersonId, "soft_delete",
            (person, now) =>
            {
                // Step 3.1: a linked Person must be unlinked first.
                if (person.ArtistId is not null)
                {
                    throw new DomainException(
                        "Unlink the person from the artist before soft-deleting.");
                }

                person.SoftDelete(now);
            },
            cancellationToken);

    public Task<UseCaseResult<PersonResult>> HandleAsync(
        RestorePersonCommand command, CancellationToken cancellationToken) =>
        ExecuteAsync(command.Actor, command.PersonId, "restore",
            (person, now) => person.Restore(now), cancellationToken);

    private async Task<UseCaseResult<PersonResult>?> ValidateLinkTargetAsync(
        Guid artistId, Guid? excludePersonId, CancellationToken cancellationToken)
    {
        var artist = await artistStore.FindByIdAsync(
            artistId, includeDeleted: false, cancellationToken);
        if (artist is null)
        {
            return UseCaseResult<PersonResult>.NotFound("Artist not found.");
        }

        var linked = await personStore.FindLiveByArtistIdAsync(artistId, cancellationToken);
        if (linked is not null && linked.Id != excludePersonId)
        {
            return UseCaseResult<PersonResult>.Conflict(
                "The artist is already linked to another person.");
        }

        return null;
    }

    private async Task<UseCaseResult<PersonResult>> ExecuteLinkAsync(
        ActorContext actor, Guid personId, Guid artistId, string operation,
        Action<Person, DateTimeOffset> mutate, CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Person), personId,
                operation, "Forbidden: Admin required.", cancellationToken);
            return UseCaseResult<PersonResult>.Forbidden(
                "Only an Admin can change catalog records.");
        }

        var linkError = await ValidateLinkTargetAsync(artistId, personId, cancellationToken);
        if (linkError is not null)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Person), personId,
                operation, linkError.Error ?? "Invalid artist link.", cancellationToken);
            return linkError;
        }

        return await ExecuteAsync(actor, personId, operation, mutate, cancellationToken);
    }

    private async Task<UseCaseResult<PersonResult>> ExecuteAsync(
        ActorContext actor, Guid personId, string operation,
        Action<Person, DateTimeOffset> mutate, CancellationToken cancellationToken)
    {
        if (!actor.IsAdmin)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Person), personId,
                operation, "Forbidden: Admin required.", cancellationToken);
            return UseCaseResult<PersonResult>.Forbidden(
                "Only an Admin can change catalog records.");
        }

        var person = await personStore.FindByIdAsync(
            personId, includeDeleted: true, cancellationToken);
        if (person is null)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Person), personId,
                operation, "Person not found.", cancellationToken);
            return UseCaseResult<PersonResult>.NotFound("Person not found.");
        }

        var beforeJson = PersonSnapshot.Serialize(person);
        try
        {
            mutate(person, timeProvider.GetUtcNow());
        }
        catch (DomainException exception)
        {
            await CatalogUseCaseSupport.RecordFailureAsync(
                unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Person), personId,
                operation, exception.Message, cancellationToken);
            return UseCaseResult<PersonResult>.ValidationFailed(exception.Message);
        }

        return await CatalogUseCaseSupport.CommitAsync(
            unitOfWork, actor, timeProvider.GetUtcNow(), nameof(Person), person.Id,
            operation, beforeJson, PersonSnapshot.Serialize(person),
            () => PersonResult.From(person), cancellationToken);
    }
}

public sealed class PersonQueryHandlers(IPersonStore personStore)
{
    public async Task<UseCaseResult<PersonResult>> HandleAsync(
        GetPersonQuery query, CancellationToken cancellationToken)
    {
        var person = await personStore.FindByIdAsync(
            query.PersonId, includeDeleted: true, cancellationToken);
        if (person is null)
        {
            return UseCaseResult<PersonResult>.NotFound("Person not found.");
        }

        if (person.MergedIntoId is not null)
        {
            var redirect = await CatalogUseCaseSupport.ResolveMergeRedirectAsync(
                person,
                candidate => candidate.MergedIntoId,
                id => personStore.FindByIdAsync(id, includeDeleted: true, cancellationToken),
                cancellationToken);
            if (redirect is null || redirect.Value.Survivor.IsDeleted ||
                (query.Actor?.IsAdmin != true &&
                 redirect.Value.Survivor.Status != CatalogStatus.Published))
            {
                return UseCaseResult<PersonResult>.NotFound("Person not found.");
            }

            return UseCaseResult<PersonResult>.Success(
                PersonResult.From(person) with
                {
                    MergedIntoId = redirect.Value.SurvivorId,
                });
        }

        if (person.IsDeleted ||
            (query.Actor?.IsAdmin != true && person.Status != CatalogStatus.Published))
        {
            return UseCaseResult<PersonResult>.NotFound("Person not found.");
        }

        return UseCaseResult<PersonResult>.Success(PersonResult.From(person));
    }

    public async Task<UseCaseResult<SearchPersonsResult>> HandleAsync(
        SearchPersonsQuery query, CancellationToken cancellationToken)
    {
        if (!CatalogUseCaseSupport.IsValidPage(query.Page, query.PageSize))
        {
            return UseCaseResult<SearchPersonsResult>.ValidationFailed(
                "Page must be at least 1 and page size between 1 and 100.");
        }

        var (items, totalCount) = await personStore.SearchAsync(
            string.IsNullOrWhiteSpace(query.SearchTerm) ? null : query.SearchTerm.Trim(),
            includeUnpublished: query.Actor?.IsAdmin == true,
            query.Page, query.PageSize, cancellationToken);
        return UseCaseResult<SearchPersonsResult>.Success(new SearchPersonsResult(
            items.Select(PersonResult.From).ToList(),
            query.Page, query.PageSize, totalCount));
    }
}
