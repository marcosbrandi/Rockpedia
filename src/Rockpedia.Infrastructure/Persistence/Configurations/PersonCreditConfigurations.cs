using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Infrastructure.Persistence.Configurations;

/// <summary>Deterministic seed identifiers for this slice, following the
/// title_types fixed-UUIDv7 pattern.</summary>
internal static class PersonCreditSeedIds
{
    public static Guid RoleId(int index) =>
        Guid.Parse($"01910000-0000-7000-8000-{index + 1:D12}");

    public static Guid RoleContextId(int index) =>
        Guid.Parse($"01920000-0000-7000-8000-{index + 1:D12}");

    public static Guid ActivityTypeId(int index) =>
        Guid.Parse($"01930000-0000-7000-8000-{index + 1:D12}");

    public static readonly DateTimeOffset SeedTimestamp =
        new(2026, 12, 12, 0, 0, 0, TimeSpan.Zero);
}

/// <summary>Shared mapping for soft-deleted association/catalog rows (P1-A).</summary>
internal static class AssociationConfiguration
{
    public static void Configure<TEntity>(EntityTypeBuilder<TEntity> builder, string tableName)
        where TEntity : class
    {
        builder.ToTable(tableName);
        CatalogEntityConfiguration.ConfigureConcurrencyToken(builder);
        builder.HasKey("Id");
        builder.Property<Guid>("Id").HasColumnName("id").ValueGeneratedNever();
        builder.Property<bool>("IsDeleted")
            .HasColumnName("is_deleted")
            .HasDefaultValue(false)
            .IsRequired();
        builder.Property<DateTimeOffset>("CreatedAt")
            .HasColumnName("created_at_utc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
        builder.Property<DateTimeOffset>("UpdatedAt")
            .HasColumnName("updated_at_utc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
    }
}

internal sealed class PersonConfiguration : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> builder)
    {
        CatalogEntityConfiguration.Configure(builder, "persons");
        builder.ToTable(table => table.HasCheckConstraint(
            "ck_persons_birth_name_length",
            "char_length(birth_name) BETWEEN 1 AND 200"));
        builder.Property(person => person.BirthName)
            .HasColumnName("birth_name")
            .HasMaxLength(Person.BirthNameMaxLength)
            .IsRequired();
        builder.Property(person => person.ArtistId).HasColumnName("artist_id");
        PartialDateConfiguration.Configure(
            builder, person => person.BirthDate, "persons", "birth_date");
        builder.Property(person => person.BirthPlace)
            .HasColumnName("birth_place")
            .HasMaxLength(DescriptiveText.ShortTextMaxLength);
        PartialDateConfiguration.Configure(
            builder, person => person.DeathDate, "persons", "death_date");
        builder.Property(person => person.DeathPlace)
            .HasColumnName("death_place")
            .HasMaxLength(DescriptiveText.ShortTextMaxLength);
        builder.Property(person => person.Biography)
            .HasColumnName("biography")
            .HasMaxLength(DescriptiveText.LongTextMaxLength);
        builder.HasOne<Artist>()
            .WithMany()
            .HasForeignKey(person => person.ArtistId)
            .OnDelete(DeleteBehavior.Restrict);
        // Step 3.1: one-to-one Person-Artist link among live rows.
        builder.HasIndex(person => person.ArtistId)
            .IsUnique()
            .HasFilter("artist_id IS NOT NULL AND NOT is_deleted")
            .HasDatabaseName("ux_persons_artist_id");

        // P1-C record merge: merged_into_id self-FK with redirect.
        builder.Property(person => person.MergedIntoId).HasColumnName("merged_into_id");
        builder.HasOne<Person>()
            .WithMany()
            .HasForeignKey(person => person.MergedIntoId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(person => person.MergedIntoId)
            .HasDatabaseName("ix_persons_merged_into_id");
        builder.ToTable(table => table.HasCheckConstraint(
            "ck_persons_merged_into_not_self",
            "merged_into_id IS NULL OR merged_into_id <> id"));
    }
}

internal sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        AssociationConfiguration.Configure(builder, "roles");
        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_roles_category",
                "category IN ('performance', 'composition', 'production', " +
                "'technical', 'other')");
            table.HasCheckConstraint(
                "ck_roles_display_order", "display_order >= 0");
        });
        builder.Property(role => role.CanonicalName)
            .HasColumnName("canonical_name").IsRequired();
        builder.Property(role => role.NormalizedCanonicalName)
            .HasColumnName("normalized_canonical_name").IsRequired();
        builder.Property(role => role.Slug).HasColumnName("slug").IsRequired();
        builder.Property(role => role.Category).HasColumnName("category").IsRequired();
        builder.Property(role => role.Description).HasColumnName("description");
        builder.Property(role => role.DisplayOrder)
            .HasColumnName("display_order").IsRequired();
        builder.Property(role => role.IsActive)
            .HasColumnName("is_active").HasDefaultValue(true).IsRequired();
        builder.HasIndex(role => role.NormalizedCanonicalName)
            .IsUnique()
            .HasFilter("NOT is_deleted")
            .HasDatabaseName("ux_roles_normalized_canonical_name");
        builder.HasIndex(role => role.Slug)
            .IsUnique()
            .HasFilter("NOT is_deleted")
            .HasDatabaseName("ux_roles_slug");
        builder.HasData(Seed());
    }

    private static object[] Seed() =>
        Role.Seeds
            .Select((seed, index) => (object)new
            {
                Id = PersonCreditSeedIds.RoleId(index),
                CanonicalName = seed.CanonicalName,
                NormalizedCanonicalName =
                    Rockpedia.Domain.Common.NameNormalization.Normalize(seed.CanonicalName),
                Slug = Role.Slugify(seed.CanonicalName),
                Category = seed.Category.ToStorageValue(),
                Description = (string?)null,
                DisplayOrder = index + 1,
                IsActive = true,
                IsDeleted = false,
                CreatedAt = PersonCreditSeedIds.SeedTimestamp,
                UpdatedAt = PersonCreditSeedIds.SeedTimestamp,
            })
            .ToArray();
}

internal sealed class RoleContextConfiguration : IEntityTypeConfiguration<RoleContext>
{
    public void Configure(EntityTypeBuilder<RoleContext> builder)
    {
        AssociationConfiguration.Configure(builder, "role_contexts");
        builder.ToTable(table => table.HasCheckConstraint(
            "ck_role_contexts_context",
            "context IN ('line_up_member', 'title_credit', 'song_credit', " +
            "'recording_credit')"));
        builder.Property(roleContext => roleContext.RoleId)
            .HasColumnName("role_id").IsRequired();
        builder.Property(roleContext => roleContext.Context)
            .HasColumnName("context").IsRequired();
        builder.HasOne<Role>()
            .WithMany()
            .HasForeignKey(roleContext => roleContext.RoleId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(roleContext => new { roleContext.RoleId, roleContext.Context })
            .IsUnique()
            .HasFilter("NOT is_deleted")
            .HasDatabaseName("ux_role_contexts_role_context");
        builder.HasData(Seed());
    }

    private static object[] Seed()
    {
        var rows = new List<object>();
        var index = 0;
        for (var roleIndex = 0; roleIndex < Role.Seeds.Count; roleIndex++)
        {
            foreach (var context in Role.Seeds[roleIndex].Contexts)
            {
                rows.Add(new
                {
                    Id = PersonCreditSeedIds.RoleContextId(index++),
                    RoleId = PersonCreditSeedIds.RoleId(roleIndex),
                    Context = context.ToStorageValue(),
                    IsDeleted = false,
                    CreatedAt = PersonCreditSeedIds.SeedTimestamp,
                    UpdatedAt = PersonCreditSeedIds.SeedTimestamp,
                });
            }
        }

        return rows.ToArray();
    }
}

internal sealed class RoleAliasConfiguration : IEntityTypeConfiguration<RoleAlias>
{
    public void Configure(EntityTypeBuilder<RoleAlias> builder)
    {
        AssociationConfiguration.Configure(builder, "role_aliases");
        builder.Property(alias => alias.RoleId).HasColumnName("role_id").IsRequired();
        builder.Property(alias => alias.Alias).HasColumnName("alias").IsRequired();
        builder.Property(alias => alias.NormalizedAlias)
            .HasColumnName("normalized_alias").IsRequired();
        builder.Property(alias => alias.Note).HasColumnName("note");
        builder.HasOne<Role>()
            .WithMany()
            .HasForeignKey(alias => alias.RoleId)
            .OnDelete(DeleteBehavior.Restrict);
        // Q7: normalized alias unique per Role among live rows.
        builder.HasIndex(alias => new { alias.RoleId, alias.NormalizedAlias })
            .IsUnique()
            .HasFilter("NOT is_deleted")
            .HasDatabaseName("ux_role_aliases_role_normalized_alias");
        builder.HasIndex(alias => alias.NormalizedAlias)
            .HasDatabaseName("ix_role_aliases_normalized_alias");
    }
}

internal sealed class LineUpMemberConfiguration : IEntityTypeConfiguration<LineUpMember>
{
    public void Configure(EntityTypeBuilder<LineUpMember> builder)
    {
        AssociationConfiguration.Configure(builder, "line_up_members");
        builder.Property(member => member.LineUpId)
            .HasColumnName("line_up_id").IsRequired();
        builder.Property(member => member.PersonId)
            .HasColumnName("person_id").IsRequired();
        PartialDateConfiguration.Configure(
            builder, member => member.StartDate, "line_up_members", "start_date");
        PartialDateConfiguration.Configure(
            builder, member => member.EndDate, "line_up_members", "end_date");
        builder.HasOne<LineUp>()
            .WithMany()
            .HasForeignKey(member => member.LineUpId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Person>()
            .WithMany()
            .HasForeignKey(member => member.PersonId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(member => new { member.LineUpId, member.PersonId })
            .IsUnique()
            .HasFilter("NOT is_deleted")
            .HasDatabaseName("ux_line_up_members_line_up_person");
        builder.HasIndex(member => member.PersonId)
            .HasDatabaseName("ix_line_up_members_person_id");
    }
}

internal sealed class LineUpMemberRoleConfiguration
    : IEntityTypeConfiguration<LineUpMemberRole>
{
    public void Configure(EntityTypeBuilder<LineUpMemberRole> builder)
    {
        AssociationConfiguration.Configure(builder, "line_up_member_roles");
        builder.Property(memberRole => memberRole.LineUpMemberId)
            .HasColumnName("line_up_member_id").IsRequired();
        builder.Property(memberRole => memberRole.RoleId)
            .HasColumnName("role_id").IsRequired();
        builder.HasOne<LineUpMember>()
            .WithMany()
            .HasForeignKey(memberRole => memberRole.LineUpMemberId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Role>()
            .WithMany()
            .HasForeignKey(memberRole => memberRole.RoleId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(memberRole => new { memberRole.LineUpMemberId, memberRole.RoleId })
            .IsUnique()
            .HasFilter("NOT is_deleted")
            .HasDatabaseName("ux_line_up_member_roles_member_role");
    }
}

/// <summary>Shared credit mapping (step 3.1 uniqueness and field limits).</summary>
internal static class CreditConfiguration
{
    public static void Configure<TCredit>(EntityTypeBuilder<TCredit> builder, string tableName)
        where TCredit : CreditBase
    {
        AssociationConfiguration.Configure(builder, tableName);
        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                $"ck_{tableName}_credited_as_length",
                "credited_as IS NULL OR char_length(credited_as) <= 200");
            table.HasCheckConstraint(
                $"ck_{tableName}_credit_detail_length",
                "credit_detail IS NULL OR char_length(credit_detail) <= 500");
            table.HasCheckConstraint(
                $"ck_{tableName}_display_order",
                "display_order IS NULL OR display_order > 0");
        });
        builder.Property(credit => credit.PersonId)
            .HasColumnName("person_id").IsRequired();
        builder.Property(credit => credit.RoleId)
            .HasColumnName("role_id").IsRequired();
        builder.Property(credit => credit.CreditedAs)
            .HasColumnName("credited_as").HasMaxLength(CreditBase.CreditedAsMaxLength);
        builder.Property(credit => credit.CreditDetail)
            .HasColumnName("credit_detail").HasMaxLength(CreditBase.CreditDetailMaxLength);
        builder.Property(credit => credit.NormalizedCreditDetail)
            .HasColumnName("normalized_credit_detail").IsRequired();
        builder.Property(credit => credit.DisplayOrder).HasColumnName("display_order");
        builder.HasOne<Person>()
            .WithMany()
            .HasForeignKey(credit => credit.PersonId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Role>()
            .WithMany()
            .HasForeignKey(credit => credit.RoleId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(credit => credit.PersonId)
            .HasDatabaseName($"ix_{tableName}_person_id");
    }
}

internal sealed class TitleCreditConfiguration : IEntityTypeConfiguration<TitleCredit>
{
    public void Configure(EntityTypeBuilder<TitleCredit> builder)
    {
        CreditConfiguration.Configure(builder, "title_credits");
        builder.Property(credit => credit.TitleId)
            .HasColumnName("title_id").IsRequired();
        builder.HasOne<Title>()
            .WithMany()
            .HasForeignKey(credit => credit.TitleId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(credit => new
            {
                credit.TitleId, credit.PersonId, credit.RoleId,
                credit.NormalizedCreditDetail,
            })
            .IsUnique()
            .HasFilter("NOT is_deleted")
            .HasDatabaseName("ux_title_credits_target_person_role_detail");
    }
}

internal sealed class SongCreditConfiguration : IEntityTypeConfiguration<SongCredit>
{
    public void Configure(EntityTypeBuilder<SongCredit> builder)
    {
        CreditConfiguration.Configure(builder, "song_credits");
        builder.Property(credit => credit.SongId)
            .HasColumnName("song_id").IsRequired();
        builder.HasOne<Song>()
            .WithMany()
            .HasForeignKey(credit => credit.SongId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(credit => new
            {
                credit.SongId, credit.PersonId, credit.RoleId,
                credit.NormalizedCreditDetail,
            })
            .IsUnique()
            .HasFilter("NOT is_deleted")
            .HasDatabaseName("ux_song_credits_target_person_role_detail");
    }
}

internal sealed class PersonActivityTypeConfiguration
    : IEntityTypeConfiguration<PersonActivityType>
{
    public void Configure(EntityTypeBuilder<PersonActivityType> builder)
    {
        AssociationConfiguration.Configure(builder, "person_activity_types");
        builder.Property(type => type.Code).HasColumnName("code").IsRequired();
        builder.Property(type => type.Name).HasColumnName("name").IsRequired();
        builder.Property(type => type.IsActive)
            .HasColumnName("is_active").HasDefaultValue(true).IsRequired();
        builder.HasIndex(type => type.Code)
            .IsUnique()
            .HasFilter("NOT is_deleted")
            .HasDatabaseName("ux_person_activity_types_code");
        builder.HasData(Seed());
    }

    private static object[] Seed() =>
        PersonActivityType.Seeds
            .Select((seed, index) => (object)new
            {
                Id = PersonCreditSeedIds.ActivityTypeId(index),
                seed.Code,
                seed.Name,
                IsActive = true,
                IsDeleted = false,
                CreatedAt = PersonCreditSeedIds.SeedTimestamp,
                UpdatedAt = PersonCreditSeedIds.SeedTimestamp,
            })
            .ToArray();
}

internal sealed class PersonActivityPeriodConfiguration
    : IEntityTypeConfiguration<PersonActivityPeriod>
{
    public void Configure(EntityTypeBuilder<PersonActivityPeriod> builder)
    {
        AssociationConfiguration.Configure(builder, "person_activity_periods");
        builder.ToTable(table => table.HasCheckConstraint(
            "ck_person_activity_periods_ongoing",
            "NOT is_ongoing OR end_date IS NULL"));
        builder.Property(period => period.PersonId)
            .HasColumnName("person_id").IsRequired();
        builder.Property(period => period.ActivityTypeId)
            .HasColumnName("activity_type_id");
        PartialDateConfiguration.Configure(
            builder, period => period.StartDate,
            "person_activity_periods", "start_date");
        PartialDateConfiguration.Configure(
            builder, period => period.EndDate,
            "person_activity_periods", "end_date");
        builder.Property(period => period.IsOngoing)
            .HasColumnName("is_ongoing").HasDefaultValue(false).IsRequired();
        builder.Property(period => period.Note).HasColumnName("note");
        builder.HasOne<Person>()
            .WithMany()
            .HasForeignKey(period => period.PersonId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PersonActivityType>()
            .WithMany()
            .HasForeignKey(period => period.ActivityTypeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(period => period.PersonId)
            .HasDatabaseName("ix_person_activity_periods_person_id");
    }
}

internal sealed class PersonDefaultRoleConfiguration
    : IEntityTypeConfiguration<PersonDefaultRole>
{
    public void Configure(EntityTypeBuilder<PersonDefaultRole> builder)
    {
        AssociationConfiguration.Configure(builder, "person_default_roles");
        builder.ToTable(table => table.HasCheckConstraint(
            "ck_person_default_roles_display_order",
            "display_order IS NULL OR display_order > 0"));
        builder.Property(defaultRole => defaultRole.PersonId)
            .HasColumnName("person_id").IsRequired();
        builder.Property(defaultRole => defaultRole.RoleId)
            .HasColumnName("role_id").IsRequired();
        builder.Property(defaultRole => defaultRole.DisplayOrder)
            .HasColumnName("display_order");
        builder.HasOne<Person>()
            .WithMany()
            .HasForeignKey(defaultRole => defaultRole.PersonId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Role>()
            .WithMany()
            .HasForeignKey(defaultRole => defaultRole.RoleId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(defaultRole => new { defaultRole.PersonId, defaultRole.RoleId })
            .IsUnique()
            .HasFilter("NOT is_deleted")
            .HasDatabaseName("ux_person_default_roles_person_role");
    }
}

/// <summary>Shared typed-alias mapping (step 3.1).</summary>
internal static class AliasConfiguration
{
    public static void Configure<TAlias>(EntityTypeBuilder<TAlias> builder, string tableName)
        where TAlias : AliasBase
    {
        AssociationConfiguration.Configure(builder, tableName);
        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                $"ck_{tableName}_alias_length",
                "char_length(alias) BETWEEN 1 AND 200");
            table.HasCheckConstraint(
                $"ck_{tableName}_display_order",
                "display_order IS NULL OR display_order > 0");
        });
        builder.Property(alias => alias.Alias)
            .HasColumnName("alias").HasMaxLength(AliasBase.AliasMaxLength).IsRequired();
        builder.Property(alias => alias.NormalizedAlias)
            .HasColumnName("normalized_alias").IsRequired();
        PartialDateConfiguration.Configure(
            builder, alias => alias.ValidFrom, tableName, "valid_from");
        PartialDateConfiguration.Configure(
            builder, alias => alias.ValidTo, tableName, "valid_to");
        builder.Property(alias => alias.Note).HasColumnName("note");
        builder.Property(alias => alias.DisplayOrder).HasColumnName("display_order");
        builder.HasIndex(alias => alias.NormalizedAlias)
            .HasDatabaseName($"ix_{tableName}_normalized_alias");
    }
}

internal sealed class PersonAliasConfiguration : IEntityTypeConfiguration<PersonAlias>
{
    public void Configure(EntityTypeBuilder<PersonAlias> builder)
    {
        AliasConfiguration.Configure(builder, "person_aliases");
        builder.ToTable(table => table.HasCheckConstraint(
            "ck_person_aliases_alias_type",
            "alias_type IN ('stage_name', 'pseudonym', 'former_name', " +
            "'spelling_variant', 'other')"));
        builder.Property(alias => alias.PersonId)
            .HasColumnName("person_id").IsRequired();
        builder.Property(alias => alias.AliasType)
            .HasColumnName("alias_type").IsRequired();
        builder.HasOne<Person>()
            .WithMany()
            .HasForeignKey(alias => alias.PersonId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(alias => new { alias.PersonId, alias.NormalizedAlias })
            .IsUnique()
            .HasFilter("NOT is_deleted")
            .HasDatabaseName("ux_person_aliases_person_normalized_alias");
    }
}

internal sealed class ArtistAliasConfiguration : IEntityTypeConfiguration<ArtistAlias>
{
    public void Configure(EntityTypeBuilder<ArtistAlias> builder)
    {
        AliasConfiguration.Configure(builder, "artist_aliases");
        builder.ToTable(table => table.HasCheckConstraint(
            "ck_artist_aliases_alias_type",
            "alias_type IN ('former_name', 'abbreviation', 'spelling_variant', " +
            "'alternate_billing', 'other')"));
        builder.Property(alias => alias.ArtistId)
            .HasColumnName("artist_id").IsRequired();
        builder.Property(alias => alias.AliasType)
            .HasColumnName("alias_type").IsRequired();
        builder.HasOne<Artist>()
            .WithMany()
            .HasForeignKey(alias => alias.ArtistId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(alias => new { alias.ArtistId, alias.NormalizedAlias })
            .IsUnique()
            .HasFilter("NOT is_deleted")
            .HasDatabaseName("ux_artist_aliases_artist_normalized_alias");
    }
}
