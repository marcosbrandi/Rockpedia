using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Tests.Catalog;

public sealed class PersonCreditTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Name_normalization_collapses_whitespace_and_strips_diacritics()
    {
        Assert.Equal("joao  gilberto".Replace("  ", " "),
            NameNormalization.Normalize("  João   Gilberto "));
        Assert.Equal("lead vocals", NameNormalization.Normalize("Lead\tVocals"));
    }

    [Fact]
    public void Person_starts_as_draft_and_link_lifecycle_is_explicit()
    {
        var artistId = Guid.CreateVersion7();
        var person = Person.Create("  John   Michael Osbourne ", null, Now);

        Assert.Equal("John Michael Osbourne", person.BirthName);
        Assert.Equal(CatalogStatus.Draft, person.Status);
        Assert.Null(person.ArtistId);

        person.LinkArtist(artistId, Now);
        Assert.Equal(artistId, person.ArtistId);
        Assert.Throws<DomainException>(() =>
            person.LinkArtist(Guid.CreateVersion7(), Now));

        var replacement = Guid.CreateVersion7();
        person.ReplaceArtistLink(replacement, Now);
        Assert.Equal(replacement, person.ArtistId);

        person.UnlinkArtist(Now);
        Assert.Null(person.ArtistId);
        Assert.Throws<DomainException>(() => person.UnlinkArtist(Now));
    }

    [Fact]
    public void Person_birth_name_is_required_and_limited()
    {
        Assert.Throws<DomainException>(() => Person.Create(" ", null, Now));
        Assert.Throws<DomainException>(() =>
            Person.Create(new string('a', 201), null, Now));
    }

    [Fact]
    public void Role_seed_vocabulary_is_extended_and_lead_vocals_is_distinct()
    {
        Assert.Equal(30, Role.Seeds.Count);
        Assert.Contains(Role.Seeds, seed => seed.CanonicalName == "lead vocals");
        Assert.Contains(Role.Seeds, seed => seed.CanonicalName == "vocals");
        Assert.Contains(Role.Seeds, seed => seed.CanonicalName == "bass guitar");
        Assert.All(Role.Seeds, seed => Assert.NotEmpty(seed.Contexts));
        var producer = Role.Seeds.Single(seed => seed.CanonicalName == "producer");
        Assert.DoesNotContain(RoleContextKind.LineUpMember, producer.Contexts);
        Assert.Contains(RoleContextKind.TitleCredit, producer.Contexts);
    }

    [Fact]
    public void Role_rename_keeps_slug_and_updates_normalized_name()
    {
        var role = Role.Create(
            "Lead Guitar", RoleCategory.Performance, null, 1, Now);
        Assert.Equal("lead-guitar", role.Slug);
        Assert.Equal("lead guitar", role.NormalizedCanonicalName);

        role.Rename("Principal Guitar", Now);
        Assert.Equal("lead-guitar", role.Slug);
        Assert.Equal("principal guitar", role.NormalizedCanonicalName);
    }

    [Fact]
    public void Credit_detail_is_normalized_and_empty_detail_is_one_value()
    {
        var credit = SongCredit.Create(
            Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(),
            creditedAs: null, creditDetail: "  12-String   Guitar ",
            displayOrder: 1, Now);
        Assert.Equal("12-String Guitar", credit.CreditDetail);
        Assert.Equal("12-string guitar", credit.NormalizedCreditDetail);

        var empty = SongCredit.Create(
            Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(),
            creditedAs: null, creditDetail: "  ", displayOrder: null, Now);
        Assert.Null(empty.CreditDetail);
        Assert.Equal(string.Empty, empty.NormalizedCreditDetail);
    }

    [Fact]
    public void Credit_field_limits_are_enforced()
    {
        Assert.Throws<DomainException>(() => TitleCredit.Create(
            Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(),
            new string('a', 201), null, null, Now));
        Assert.Throws<DomainException>(() => TitleCredit.Create(
            Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(),
            null, new string('a', 501), null, Now));
        Assert.Throws<DomainException>(() => TitleCredit.Create(
            Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(),
            null, null, 0, Now));
    }

    [Fact]
    public void Activity_period_ongoing_must_not_have_end_date()
    {
        Assert.Throws<DomainException>(() => PersonActivityPeriod.Create(
            Guid.CreateVersion7(), null, PartialDate.Parse("1968"),
            PartialDate.Parse("1979"), isOngoing: true, note: null, Now));

        var ongoing = PersonActivityPeriod.Create(
            Guid.CreateVersion7(), null, PartialDate.Parse("1968"),
            endDate: null, isOngoing: true, note: null, Now);
        Assert.True(ongoing.IsOngoing);
        Assert.Null(ongoing.EndDate);

        var unknownEnd = PersonActivityPeriod.Create(
            Guid.CreateVersion7(), null, PartialDate.Parse("1968"),
            endDate: null, isOngoing: false, note: null, Now);
        Assert.False(unknownEnd.IsOngoing);
    }

    [Fact]
    public void Activity_type_seed_has_five_types()
    {
        Assert.Equal(
            ["performing", "songwriting", "recording", "production", "other"],
            PersonActivityType.Seeds.Select(seed => seed.Code).ToList());
    }

    [Fact]
    public void Alias_normalizes_and_warns_on_definite_chronology()
    {
        var alias = PersonAlias.Create(
            Guid.CreateVersion7(), "  Ozzy ", PersonAliasType.StageName,
            PartialDate.Parse("1980"), PartialDate.Parse("1970"), null, null, Now);
        Assert.Equal("Ozzy", alias.Alias);
        Assert.Equal("ozzy", alias.NormalizedAlias);
        Assert.Equal("stage_name", alias.AliasType);
        Assert.True(alias.HasDefiniteChronologyWarning);
    }

    [Fact]
    public void Line_up_member_chronology_warns_without_blocking()
    {
        var member = LineUpMember.Create(
            Guid.CreateVersion7(), Guid.CreateVersion7(),
            PartialDate.Parse("1980"), PartialDate.Parse("1970"), Now);
        Assert.True(member.HasDefiniteChronologyWarning);
    }
}
