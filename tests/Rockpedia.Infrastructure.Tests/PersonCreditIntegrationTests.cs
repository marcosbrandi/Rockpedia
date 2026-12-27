using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.Artists;
using Rockpedia.Application.Common;
using Rockpedia.Application.Credits;
using Rockpedia.Application.LineUps;
using Rockpedia.Application.Persons;
using Rockpedia.Application.Roles;
using Rockpedia.Application.Songs;
using Rockpedia.Application.Titles;
using Rockpedia.Application.TitleTypes;
using Rockpedia.Infrastructure.Catalog;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Tests;

/// <summary>
/// Person/credits slice against the real EF stores and unit of work:
/// seeded roles/contexts, membership, credits with context validation,
/// aliases with Q7 collision rules, activity periods and default roles.
/// </summary>
public sealed class PersonCreditIntegrationTests
{
    private static readonly ActorContext Admin =
        ActorContext.Admin("admin-1", Guid.CreateVersion7());

    private static CatalogDbContext CreateContext() => new(
        new DbContextOptionsBuilder<CatalogDbContext>()
            .UseInMemoryDatabase(Guid.CreateVersion7().ToString())
            .Options);

    [Fact]
    public async Task FullPersonCreditFlow_PublishesAndListsWithVisibility()
    {
        await using var dbContext = CreateContext();
        await dbContext.Database.EnsureCreatedAsync();
        var unitOfWork = new CatalogUnitOfWork(dbContext);
        var artistCommands = new ArtistCommandHandlers(
            new ArtistStore(dbContext), unitOfWork, TimeProvider.System);
        var personCommands = new PersonCommandHandlers(
            new PersonStore(dbContext), new ArtistStore(dbContext),
            unitOfWork, TimeProvider.System);
        var personQueries = new PersonQueryHandlers(new PersonStore(dbContext));
        var roleQueries = new RoleQueryHandlers(new RoleStore(dbContext));
        var lineUpCommands = new LineUpCommandHandlers(
            new LineUpStore(dbContext), new ArtistStore(dbContext),
            unitOfWork, TimeProvider.System);
        var creditCommands = new CreditCommandHandlers(
            new CreditStore(dbContext), new LineUpStore(dbContext),
            new PersonStore(dbContext), new RoleStore(dbContext),
            new TitleStore(dbContext), new SongStore(dbContext),
            unitOfWork, TimeProvider.System);
        var creditQueries = new CreditQueryHandlers(
            new CreditStore(dbContext), new LineUpStore(dbContext),
            new PersonStore(dbContext), new RoleStore(dbContext),
            new TitleStore(dbContext), new SongStore(dbContext));
        var titleCommands = new TitleCommandHandlers(
            new TitleStore(dbContext), new ArtistStore(dbContext),
            new TitleTypeStore(dbContext), new LineUpStore(dbContext), unitOfWork, TimeProvider.System);
        var songCommands = new SongCommandHandlers(
            new SongStore(dbContext), unitOfWork, TimeProvider.System);

        var roles = await roleQueries.HandleAsync(
            new ListRolesQuery(null), CancellationToken.None);
        Assert.Equal(30, roles.Value!.Count);
        var leadVocals = roles.Value.Single(role => role.CanonicalName == "lead vocals");
        Assert.Contains("line_up_member", leadVocals.Contexts);
        var producer = roles.Value.Single(role => role.CanonicalName == "producer");
        Assert.DoesNotContain("line_up_member", producer.Contexts);
        var lineUpRoles = await roleQueries.HandleAsync(
            new ListRolesQuery(null, "line_up_member"), CancellationToken.None);
        Assert.DoesNotContain(lineUpRoles.Value!,
            role => role.CanonicalName == "producer");

        var artist = await artistCommands.HandleAsync(
            new CreateArtistCommand(Admin, "Black Sabbath"), CancellationToken.None);
        await artistCommands.HandleAsync(
            new PublishArtistCommand(Admin, artist.Value!.Id), CancellationToken.None);
        var person = await personCommands.HandleAsync(
            new CreatePersonCommand(Admin, "John Michael Osbourne"),
            CancellationToken.None);
        Assert.True(person.IsSuccess);
        Assert.Equal("draft", person.Value!.Status);

        var publicPersonBefore = await personQueries.HandleAsync(
            new GetPersonQuery(null, person.Value.Id), CancellationToken.None);
        Assert.Equal(UseCaseStatus.NotFound, publicPersonBefore.Status);
        await personCommands.HandleAsync(
            new PublishPersonCommand(Admin, person.Value.Id), CancellationToken.None);
        var publicPersonAfter = await personQueries.HandleAsync(
            new GetPersonQuery(null, person.Value.Id), CancellationToken.None);
        Assert.True(publicPersonAfter.IsSuccess);

        var lineUp = await lineUpCommands.HandleAsync(
            new CreateLineUpCommand(
                Admin, artist.Value.Id, Name: null,
                new PartialDateInput("1968"), new PartialDateInput("1979")),
            CancellationToken.None);
        await lineUpCommands.HandleAsync(
            new PublishLineUpCommand(Admin, lineUp.Value!.Id), CancellationToken.None);

        var member = await creditCommands.HandleAsync(
            new AddLineUpMemberCommand(
                Admin, lineUp.Value.Id, person.Value.Id,
                new PartialDateInput("1968"), new PartialDateInput("1979")),
            CancellationToken.None);
        Assert.True(member.IsSuccess);

        var duplicateMember = await creditCommands.HandleAsync(
            new AddLineUpMemberCommand(
                Admin, lineUp.Value.Id, person.Value.Id, null, null),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.Conflict, duplicateMember.Status);

        var memberRole = await creditCommands.HandleAsync(
            new AddLineUpMemberRoleCommand(Admin, member.Value!.Id, leadVocals.Id),
            CancellationToken.None);
        Assert.True(memberRole.IsSuccess);
        Assert.Contains(leadVocals.Id, memberRole.Value!.RoleIds);

        var invalidMemberRole = await creditCommands.HandleAsync(
            new AddLineUpMemberRoleCommand(Admin, member.Value.Id, producer.Id),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, invalidMemberRole.Status);

        var publicMembers = await creditQueries.HandleAsync(
            new ListLineUpMembersQuery(null, lineUp.Value.Id), CancellationToken.None);
        Assert.Single(publicMembers.Value!);
        Assert.Equal("John Michael Osbourne", publicMembers.Value![0].PersonBirthName);

        var albumType = (await new TitleTypeQueryHandlers(new TitleTypeStore(dbContext))
                .HandleAsync(new ListTitleTypesQuery(null), CancellationToken.None))
            .Value!.Single(type => type.Code == "album");
        var title = await titleCommands.HandleAsync(
            new CreateTitleCommand(Admin, artist.Value.Id, albumType.Id, "Paranoid"),
            CancellationToken.None);
        await titleCommands.HandleAsync(
            new PublishTitleCommand(Admin, title.Value!.Id), CancellationToken.None);
        var song = await songCommands.HandleAsync(
            new CreateSongCommand(Admin, "War Pigs"), CancellationToken.None);
        await songCommands.HandleAsync(
            new PublishSongCommand(Admin, song.Value!.Id), CancellationToken.None);

        var titleCredit = await creditCommands.HandleAsync(
            new AddTitleCreditCommand(
                Admin, title.Value.Id, person.Value.Id, leadVocals.Id,
                CreditedAs: "Ozzy Osbourne", CreditDetail: null, DisplayOrder: 1),
            CancellationToken.None);
        Assert.True(titleCredit.IsSuccess);
        var duplicateCredit = await creditCommands.HandleAsync(
            new AddTitleCreditCommand(
                Admin, title.Value.Id, person.Value.Id, leadVocals.Id,
                CreditedAs: null, CreditDetail: " ", DisplayOrder: null),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.Conflict, duplicateCredit.Status);
        var detailedCredit = await creditCommands.HandleAsync(
            new AddTitleCreditCommand(
                Admin, title.Value.Id, person.Value.Id, leadVocals.Id,
                CreditedAs: null, CreditDetail: "harmonica intro", DisplayOrder: 2),
            CancellationToken.None);
        Assert.True(detailedCredit.IsSuccess);

        var composer = roles.Value.Single(role => role.CanonicalName == "composer");
        var invalidTitleCredit = await creditCommands.HandleAsync(
            new AddTitleCreditCommand(
                Admin, title.Value.Id, person.Value.Id, composer.Id,
                CreditedAs: null, CreditDetail: null, DisplayOrder: null),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, invalidTitleCredit.Status);

        var songCredit = await creditCommands.HandleAsync(
            new AddSongCreditCommand(
                Admin, song.Value.Id, person.Value.Id, composer.Id,
                CreditedAs: null, CreditDetail: null, DisplayOrder: 1),
            CancellationToken.None);
        Assert.True(songCredit.IsSuccess);

        var publicTitleCredits = await creditQueries.HandleAsync(
            new ListTitleCreditsQuery(null, title.Value.Id), CancellationToken.None);
        Assert.Equal(2, publicTitleCredits.Value!.Count);
        var publicSongCredits = await creditQueries.HandleAsync(
            new ListSongCreditsQuery(null, song.Value.Id), CancellationToken.None);
        Assert.Single(publicSongCredits.Value!);

        var auditEvents = await dbContext.AuditEvents.AsNoTracking()
            .OrderBy(auditEvent => auditEvent.Sequence).ToListAsync();
        Assert.All(auditEvents, auditEvent => Assert.True(auditEvent.HasValidRowHash()));
        Assert.Contains(auditEvents, auditEvent => auditEvent.EntityType == "Person");
        Assert.Contains(auditEvents,
            auditEvent => auditEvent.EntityType == "LineUpMember");
        Assert.Contains(auditEvents,
            auditEvent => auditEvent.EntityType == "TitleCredit");
        Assert.Contains(auditEvents,
            auditEvent => auditEvent.EntityType == "SongCredit");
    }

    [Fact]
    public async Task AliasCollisionRules_RequireOverrideWithNote()
    {
        await using var dbContext = CreateContext();
        await dbContext.Database.EnsureCreatedAsync();
        var unitOfWork = new CatalogUnitOfWork(dbContext);
        var personCommands = new PersonCommandHandlers(
            new PersonStore(dbContext), new ArtistStore(dbContext),
            unitOfWork, TimeProvider.System);
        var aliasCommands = new AliasCommandHandlers(
            new AliasStore(dbContext), new PersonStore(dbContext),
            new ArtistStore(dbContext), unitOfWork, TimeProvider.System);
        var roleCommands = new RoleCommandHandlers(
            new RoleStore(dbContext), unitOfWork, TimeProvider.System);
        var roleQueries = new RoleQueryHandlers(new RoleStore(dbContext));

        var ozzy = await personCommands.HandleAsync(
            new CreatePersonCommand(Admin, "John Michael Osbourne"),
            CancellationToken.None);
        var alias = await aliasCommands.HandleAsync(
            new AddPersonAliasCommand(
                Admin, ozzy.Value!.Id, "Ozzy", "stage_name",
                null, null, null, null),
            CancellationToken.None);
        Assert.True(alias.IsSuccess);
        Assert.False(alias.Value!.IsAmbiguous);

        var duplicate = await aliasCommands.HandleAsync(
            new AddPersonAliasCommand(
                Admin, ozzy.Value.Id, " ozzy ", "stage_name",
                null, null, null, null),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.Conflict, duplicate.Status);

        var other = await personCommands.HandleAsync(
            new CreatePersonCommand(Admin, "Another Singer"), CancellationToken.None);
        var ambiguous = await aliasCommands.HandleAsync(
            new AddPersonAliasCommand(
                Admin, other.Value!.Id, "Ozzy", "stage_name",
                null, null, null, null),
            CancellationToken.None);
        Assert.True(ambiguous.IsSuccess);
        Assert.True(ambiguous.Value!.IsAmbiguous);

        var canonicalCollision = await aliasCommands.HandleAsync(
            new AddPersonAliasCommand(
                Admin, other.Value.Id, "John Michael Osbourne", "former_name",
                null, null, null, null),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.Conflict, canonicalCollision.Status);

        var overridden = await aliasCommands.HandleAsync(
            new AddPersonAliasCommand(
                Admin, other.Value.Id, "John Michael Osbourne", "former_name",
                null, null, "Documented stage billing collision.", null,
                OverrideCanonicalCollision: true),
            CancellationToken.None);
        Assert.True(overridden.IsSuccess);

        var roles = await roleQueries.HandleAsync(
            new ListRolesQuery(null), CancellationToken.None);
        var vocals = roles.Value!.Single(role => role.CanonicalName == "vocals");
        var roleAliasCollision = await roleCommands.HandleAsync(
            new AddRoleAliasCommand(Admin, vocals.Id, "lead vocals", null),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.Conflict, roleAliasCollision.Status);
        var roleAlias = await roleCommands.HandleAsync(
            new AddRoleAliasCommand(Admin, vocals.Id, "singing", null),
            CancellationToken.None);
        Assert.True(roleAlias.IsSuccess);
    }

    [Fact]
    public async Task ActivityPeriodsAndDefaultRoles_FollowP1D()
    {
        await using var dbContext = CreateContext();
        await dbContext.Database.EnsureCreatedAsync();
        var unitOfWork = new CatalogUnitOfWork(dbContext);
        var personCommands = new PersonCommandHandlers(
            new PersonStore(dbContext), new ArtistStore(dbContext),
            unitOfWork, TimeProvider.System);
        var activityCommands = new PersonActivityCommandHandlers(
            new PersonActivityStore(dbContext), new PersonStore(dbContext),
            new RoleStore(dbContext), unitOfWork, TimeProvider.System);
        var activityQueries = new PersonActivityQueryHandlers(
            new PersonActivityStore(dbContext), new PersonStore(dbContext),
            new RoleStore(dbContext));
        var roleQueries = new RoleQueryHandlers(new RoleStore(dbContext));

        var types = await activityQueries.HandleAsync(
            new ListPersonActivityTypesQuery(null), CancellationToken.None);
        Assert.Equal(5, types.Value!.Count);
        var performing = types.Value.Single(type => type.Code == "performing");

        var person = await personCommands.HandleAsync(
            new CreatePersonCommand(Admin, "Tony Iommi"), CancellationToken.None);
        await personCommands.HandleAsync(
            new PublishPersonCommand(Admin, person.Value!.Id), CancellationToken.None);

        var period = await activityCommands.HandleAsync(
            new AddPersonActivityPeriodCommand(
                Admin, person.Value.Id, performing.Id,
                new PartialDateInput("1968"), EndDate: null, IsOngoing: true,
                Note: null),
            CancellationToken.None);
        Assert.True(period.IsSuccess);
        Assert.True(period.Value!.IsOngoing);

        var invalidPeriod = await activityCommands.HandleAsync(
            new AddPersonActivityPeriodCommand(
                Admin, person.Value.Id, performing.Id,
                new PartialDateInput("1968"), new PartialDateInput("1979"),
                IsOngoing: true, Note: null),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, invalidPeriod.Status);

        var roles = await roleQueries.HandleAsync(
            new ListRolesQuery(null), CancellationToken.None);
        var leadGuitar = roles.Value!.Single(
            role => role.CanonicalName == "lead guitar");
        var defaultRole = await activityCommands.HandleAsync(
            new AddPersonDefaultRoleCommand(
                Admin, person.Value.Id, leadGuitar.Id, DisplayOrder: 1),
            CancellationToken.None);
        Assert.True(defaultRole.IsSuccess);

        var publicPeriods = await activityQueries.HandleAsync(
            new ListPersonActivityPeriodsQuery(null, person.Value.Id),
            CancellationToken.None);
        Assert.Single(publicPeriods.Value!);
        var publicDefaults = await activityQueries.HandleAsync(
            new ListPersonDefaultRolesQuery(null, person.Value.Id),
            CancellationToken.None);
        Assert.Single(publicDefaults.Value!);
        Assert.Equal("lead guitar", publicDefaults.Value![0].RoleCanonicalName);
    }

    [Fact]
    public async Task PersonArtistLink_IsOneToOneAmongLiveRows()
    {
        await using var dbContext = CreateContext();
        await dbContext.Database.EnsureCreatedAsync();
        var unitOfWork = new CatalogUnitOfWork(dbContext);
        var artistCommands = new ArtistCommandHandlers(
            new ArtistStore(dbContext), unitOfWork, TimeProvider.System);
        var personCommands = new PersonCommandHandlers(
            new PersonStore(dbContext), new ArtistStore(dbContext),
            unitOfWork, TimeProvider.System);

        var artist = await artistCommands.HandleAsync(
            new CreateArtistCommand(Admin, "Ozzy Osbourne"), CancellationToken.None);
        var person = await personCommands.HandleAsync(
            new CreatePersonCommand(Admin, "John Michael Osbourne", artist.Value!.Id),
            CancellationToken.None);
        Assert.True(person.IsSuccess);
        Assert.Equal(artist.Value.Id, person.Value!.ArtistId);

        var second = await personCommands.HandleAsync(
            new CreatePersonCommand(Admin, "Impostor", artist.Value.Id),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.Conflict, second.Status);

        var deleteLinked = await personCommands.HandleAsync(
            new SoftDeletePersonCommand(Admin, person.Value.Id),
            CancellationToken.None);
        Assert.Equal(UseCaseStatus.ValidationFailed, deleteLinked.Status);

        var unlinked = await personCommands.HandleAsync(
            new UnlinkPersonArtistCommand(Admin, person.Value.Id),
            CancellationToken.None);
        Assert.True(unlinked.IsSuccess);
        Assert.Null(unlinked.Value!.ArtistId);
    }
    [Fact]
    public async Task AliasLists_BatchAmbiguityAcrossPersonArtistAndRoleOwners()
    {
        await using var dbContext = CreateContext();
        await dbContext.Database.EnsureCreatedAsync();
        var unitOfWork = new CatalogUnitOfWork(dbContext);
        var personStore = new PersonStore(dbContext);
        var artistStore = new ArtistStore(dbContext);
        var aliasStore = new AliasStore(dbContext);
        var roleStore = new RoleStore(dbContext);
        var personCommands = new PersonCommandHandlers(
            personStore, artistStore, unitOfWork, TimeProvider.System);
        var artistCommands = new ArtistCommandHandlers(
            artistStore, unitOfWork, TimeProvider.System);
        var aliasCommands = new AliasCommandHandlers(
            aliasStore, personStore, artistStore, unitOfWork, TimeProvider.System);
        var aliasQueries = new AliasQueryHandlers(aliasStore, personStore, artistStore);
        var roleCommands = new RoleCommandHandlers(
            roleStore, unitOfWork, TimeProvider.System);
        var roleQueries = new RoleQueryHandlers(roleStore);

        var personA = await personCommands.HandleAsync(
            new CreatePersonCommand(Admin, "Alias Person A"), CancellationToken.None);
        var personB = await personCommands.HandleAsync(
            new CreatePersonCommand(Admin, "Alias Person B"), CancellationToken.None);
        Assert.True(personA.IsSuccess);
        Assert.True(personB.IsSuccess);
        var personAliasA = await aliasCommands.HandleAsync(
            new AddPersonAliasCommand(
                Admin, personA.Value!.Id, "Shared Person Alias", "stage_name",
                null, null, null, null), CancellationToken.None);
        var personAliasB = await aliasCommands.HandleAsync(
            new AddPersonAliasCommand(
                Admin, personB.Value!.Id, "Shared Person Alias", "stage_name",
                null, null, null, null), CancellationToken.None);
        Assert.True(personAliasA.IsSuccess);
        Assert.True(personAliasB.IsSuccess);
        var personAliasList = await aliasQueries.HandleAsync(
            new ListPersonAliasesQuery(Admin, personA.Value.Id), CancellationToken.None);
        Assert.True(personAliasList.IsSuccess);
        Assert.Contains(personAliasList.Value!, item =>
            item.Id == personAliasA.Value!.Id && item.IsAmbiguous);

        var artistA = await artistCommands.HandleAsync(
            new CreateArtistCommand(Admin, "Alias Artist A"), CancellationToken.None);
        var artistB = await artistCommands.HandleAsync(
            new CreateArtistCommand(Admin, "Alias Artist B"), CancellationToken.None);
        Assert.True(artistA.IsSuccess);
        Assert.True(artistB.IsSuccess);
        var artistAliasA = await aliasCommands.HandleAsync(
            new AddArtistAliasCommand(
                Admin, artistA.Value!.Id, "Shared Artist Alias", "former_name",
                null, null, null, null), CancellationToken.None);
        var artistAliasB = await aliasCommands.HandleAsync(
            new AddArtistAliasCommand(
                Admin, artistB.Value!.Id, "Shared Artist Alias", "former_name",
                null, null, null, null), CancellationToken.None);
        Assert.True(artistAliasA.IsSuccess);
        Assert.True(artistAliasB.IsSuccess);
        var artistAliasList = await aliasQueries.HandleAsync(
            new ListArtistAliasesQuery(Admin, artistA.Value.Id), CancellationToken.None);
        Assert.True(artistAliasList.IsSuccess);
        Assert.Contains(artistAliasList.Value!, item =>
            item.Id == artistAliasA.Value!.Id && item.IsAmbiguous);

        var roleA = await roleCommands.HandleAsync(
            new CreateRoleCommand(Admin, "Alias Role A", "performance", null, 0),
            CancellationToken.None);
        var roleB = await roleCommands.HandleAsync(
            new CreateRoleCommand(Admin, "Alias Role B", "performance", null, 0),
            CancellationToken.None);
        Assert.True(roleA.IsSuccess);
        Assert.True(roleB.IsSuccess);
        var roleAliasA = await roleCommands.HandleAsync(
            new AddRoleAliasCommand(Admin, roleA.Value!.Id, "Shared Role Alias", null),
            CancellationToken.None);
        var roleAliasB = await roleCommands.HandleAsync(
            new AddRoleAliasCommand(Admin, roleB.Value!.Id, "Shared Role Alias", null),
            CancellationToken.None);
        Assert.True(roleAliasA.IsSuccess);
        Assert.True(roleAliasB.IsSuccess);
        var roleAliasList = await roleQueries.HandleAsync(
            new ListRoleAliasesQuery(Admin, roleA.Value.Id), CancellationToken.None);
        Assert.True(roleAliasList.IsSuccess);
        Assert.Contains(roleAliasList.Value!, item =>
            item.Id == roleAliasA.Value!.Id && item.IsAmbiguous);
    }

}
