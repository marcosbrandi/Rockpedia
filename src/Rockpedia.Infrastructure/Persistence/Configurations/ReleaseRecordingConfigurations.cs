using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Common;

namespace Rockpedia.Infrastructure.Persistence.Configurations;

/// <summary>Deterministic seed identifiers for release formats, following
/// the title_types fixed-UUIDv7 pattern.</summary>
internal static class ReleaseFormatSeedIds
{
    public static Guid FormatId(int index) =>
        Guid.Parse($"01950000-0000-7000-8000-{index + 1:D12}");

    public static readonly DateTimeOffset SeedTimestamp =
        new(2026, 12, 12, 0, 0, 0, TimeSpan.Zero);
}

/// <summary>
/// Shared mapping for pure association rows (P1-A): no is_deleted column;
/// rows are hard-deleted when the association is removed and history is
/// preserved by the audit log.
/// </summary>
internal static class PureAssociationConfiguration
{
    public static void Configure<TEntity>(EntityTypeBuilder<TEntity> builder, string tableName)
        where TEntity : class
    {
        builder.ToTable(tableName);
        CatalogEntityConfiguration.ConfigureConcurrencyToken(builder);
        builder.HasKey("Id");
        builder.Property<Guid>("Id").HasColumnName("id").ValueGeneratedNever();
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

internal sealed class RecordingConfiguration : IEntityTypeConfiguration<Recording>
{
    public void Configure(EntityTypeBuilder<Recording> builder)
    {
        CatalogEntityConfiguration.Configure(builder, "recordings");
        builder.ToTable(table => table.HasCheckConstraint(
            "ck_recordings_display_name_length",
            "display_name IS NULL OR char_length(display_name) <= 200"));
        builder.Property(recording => recording.SongId)
            .HasColumnName("song_id").IsRequired();
        builder.Property(recording => recording.DisplayName)
            .HasColumnName("display_name")
            .HasMaxLength(Recording.DisplayNameMaxLength);
        PartialDateConfiguration.Configure(
            builder, recording => recording.RecordingDate, "recordings",
            "recording_date");
        builder.Property(recording => recording.RecordingLocation)
            .HasColumnName("recording_location")
            .HasMaxLength(DescriptiveText.ShortTextMaxLength);
        builder.HasOne<Song>()
            .WithMany()
            .HasForeignKey(recording => recording.SongId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(recording => recording.SongId)
            .HasDatabaseName("ix_recordings_song_id");
    }
}

internal sealed class RecordingArtistConfiguration
    : IEntityTypeConfiguration<RecordingArtist>
{
    public void Configure(EntityTypeBuilder<RecordingArtist> builder)
    {
        PureAssociationConfiguration.Configure(builder, "recording_artists");
        builder.ToTable(table => table.HasCheckConstraint(
            "ck_recording_artists_display_position",
            "display_position IS NULL OR display_position > 0"));
        builder.Property(artist => artist.RecordingId)
            .HasColumnName("recording_id").IsRequired();
        builder.Property(artist => artist.ArtistId)
            .HasColumnName("artist_id").IsRequired();
        builder.Property(artist => artist.DisplayPosition)
            .HasColumnName("display_position");
        builder.HasOne<Recording>()
            .WithMany()
            .HasForeignKey(artist => artist.RecordingId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Artist>()
            .WithMany()
            .HasForeignKey(artist => artist.ArtistId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(artist => new { artist.RecordingId, artist.ArtistId })
            .IsUnique()
            .HasDatabaseName("ux_recording_artists_recording_artist");
        builder.HasIndex(artist => artist.ArtistId)
            .HasDatabaseName("ix_recording_artists_artist_id");
    }
}

internal sealed class RecordingVersionConfiguration
    : IEntityTypeConfiguration<RecordingVersion>
{
    public void Configure(EntityTypeBuilder<RecordingVersion> builder)
    {
        AssociationConfiguration.Configure(builder, "recording_versions");
        builder.ToTable(table => table.HasCheckConstraint(
            "ck_recording_versions_kind",
            "kind IN ('original', 'mix', 'edit', 'remaster', 'other')"));
        builder.Property(version => version.RecordingId)
            .HasColumnName("recording_id").IsRequired();
        builder.Property(version => version.Name)
            .HasColumnName("name")
            .HasMaxLength(RecordingVersion.NameMaxLength)
            .IsRequired();
        builder.Property(version => version.Kind)
            .HasColumnName("kind").IsRequired();
        builder.Property(version => version.IsDefault)
            .HasColumnName("is_default")
            .HasDefaultValue(false)
            .IsRequired();
        builder.HasOne<Recording>()
            .WithMany()
            .HasForeignKey(version => version.RecordingId)
            .OnDelete(DeleteBehavior.Restrict);
        // P1-B: at most one live default per Recording, database-enforced;
        // at least one is guaranteed transactionally by the use cases.
        builder.HasIndex(version => version.RecordingId, "ux_recording_versions_default")
            .IsUnique()
            .HasFilter("is_default AND NOT is_deleted");
        builder.HasIndex(version => version.RecordingId, "ix_recording_versions_recording_id");
    }
}

internal sealed class RecordingCreditConfiguration
    : IEntityTypeConfiguration<RecordingCredit>
{
    public void Configure(EntityTypeBuilder<RecordingCredit> builder)
    {
        AssociationConfiguration.Configure(builder, "recording_credits");
        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_recording_credits_credited_as_length",
                "credited_as IS NULL OR char_length(credited_as) <= 200");
            table.HasCheckConstraint(
                "ck_recording_credits_credit_detail_length",
                "credit_detail IS NULL OR char_length(credit_detail) <= 500");
            table.HasCheckConstraint(
                "ck_recording_credits_display_order",
                "display_order IS NULL OR display_order > 0");
        });
        builder.Property(credit => credit.RecordingId)
            .HasColumnName("recording_id").IsRequired();
        builder.Property(credit => credit.PersonId)
            .HasColumnName("person_id").IsRequired();
        builder.Property(credit => credit.RoleId)
            .HasColumnName("role_id").IsRequired();
        builder.Property(credit => credit.CreditedAs)
            .HasColumnName("credited_as")
            .HasMaxLength(CreditBase.CreditedAsMaxLength);
        builder.Property(credit => credit.CreditDetail)
            .HasColumnName("credit_detail")
            .HasMaxLength(CreditBase.CreditDetailMaxLength);
        builder.Property(credit => credit.NormalizedCreditDetail)
            .HasColumnName("normalized_credit_detail").IsRequired();
        builder.Property(credit => credit.DisplayOrder)
            .HasColumnName("display_order");
        builder.HasOne<Recording>()
            .WithMany()
            .HasForeignKey(credit => credit.RecordingId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Person>()
            .WithMany()
            .HasForeignKey(credit => credit.PersonId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Role>()
            .WithMany()
            .HasForeignKey(credit => credit.RoleId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(credit => new
            {
                credit.RecordingId, credit.PersonId, credit.RoleId,
                credit.NormalizedCreditDetail,
            })
            .IsUnique()
            .HasFilter("NOT is_deleted")
            .HasDatabaseName("ux_recording_credits_target_person_role_detail");
        builder.HasIndex(credit => credit.PersonId)
            .HasDatabaseName("ix_recording_credits_person_id");
        builder.HasIndex(credit => credit.RoleId)
            .HasDatabaseName("ix_recording_credits_role_id");
    }
}

internal sealed class ReleaseFormatConfiguration
    : IEntityTypeConfiguration<ReleaseFormat>
{
    public void Configure(EntityTypeBuilder<ReleaseFormat> builder)
    {
        AssociationConfiguration.Configure(builder, "release_formats");
        builder.ToTable(table => table.HasCheckConstraint(
            "ck_release_formats_display_order", "display_order >= 0"));
        builder.Property(format => format.Code).HasColumnName("code").IsRequired();
        builder.Property(format => format.Name).HasColumnName("name").IsRequired();
        builder.Property(format => format.DisplayOrder)
            .HasColumnName("display_order").IsRequired();
        builder.Property(format => format.IsActive)
            .HasColumnName("is_active").HasDefaultValue(true).IsRequired();
        builder.HasIndex(format => format.Code)
            .IsUnique()
            .HasFilter("NOT is_deleted")
            .HasDatabaseName("ux_release_formats_code");
        builder.HasData(Seed());
    }

    private static object[] Seed() =>
        ReleaseFormat.Seeds
            .Select((seed, index) => (object)new
            {
                Id = ReleaseFormatSeedIds.FormatId(index),
                seed.Code,
                seed.Name,
                DisplayOrder = index + 1,
                IsActive = true,
                IsDeleted = false,
                CreatedAt = ReleaseFormatSeedIds.SeedTimestamp,
                UpdatedAt = ReleaseFormatSeedIds.SeedTimestamp,
            })
            .ToArray();
}

internal sealed class ReleaseConfiguration : IEntityTypeConfiguration<Release>
{
    public void Configure(EntityTypeBuilder<Release> builder)
    {
        CatalogEntityConfiguration.Configure(builder, "releases");
        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_releases_edition_name_length",
                "edition_name IS NULL OR char_length(edition_name) <= 200");
            table.HasCheckConstraint(
                "ck_releases_country_code",
                "country_code IS NULL OR country_code ~ '^[A-Z]{2}$'");
        });
        builder.Property(release => release.EditionName)
            .HasColumnName("edition_name")
            .HasMaxLength(Release.EditionNameMaxLength);
        PartialDateConfiguration.Configure(
            builder, release => release.ReleaseDate, "releases", "release_date");
        builder.Property(release => release.CountryCode)
            .HasColumnName("country_code")
            .HasMaxLength(2);
        builder.Property(release => release.RecordLabel)
            .HasColumnName("record_label")
            .HasMaxLength(Release.RecordLabelMaxLength);
        builder.Property(release => release.CatalogNumber)
            .HasColumnName("catalog_number")
            .HasMaxLength(Release.CatalogNumberMaxLength);
        builder.Property(release => release.Barcode)
            .HasColumnName("barcode")
            .HasMaxLength(Release.BarcodeMaxLength);
    }
}

internal sealed class ReleaseTitleConfiguration
    : IEntityTypeConfiguration<ReleaseTitle>
{
    public void Configure(EntityTypeBuilder<ReleaseTitle> builder)
    {
        PureAssociationConfiguration.Configure(builder, "release_titles");
        builder.ToTable(table => table.HasCheckConstraint(
            "ck_release_titles_display_position",
            "display_position IS NULL OR display_position > 0"));
        builder.Property(title => title.ReleaseId)
            .HasColumnName("release_id").IsRequired();
        builder.Property(title => title.TitleId)
            .HasColumnName("title_id").IsRequired();
        builder.Property(title => title.DisplayPosition)
            .HasColumnName("display_position");
        builder.HasOne<Release>()
            .WithMany()
            .HasForeignKey(title => title.ReleaseId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Title>()
            .WithMany()
            .HasForeignKey(title => title.TitleId)
            .OnDelete(DeleteBehavior.Restrict);
        // Unique pair doubles as the composite-FK target for Tracks (P1-A).
        builder.HasIndex(title => new { title.ReleaseId, title.TitleId })
            .IsUnique()
            .HasDatabaseName("ux_release_titles_release_title");
        builder.HasIndex(title => title.TitleId)
            .HasDatabaseName("ix_release_titles_title_id");
    }
}

internal sealed class ReleaseMediumConfiguration
    : IEntityTypeConfiguration<ReleaseMedium>
{
    public void Configure(EntityTypeBuilder<ReleaseMedium> builder)
    {
        AssociationConfiguration.Configure(builder, "release_media");
        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_release_media_position", "position > 0");
            table.HasCheckConstraint(
                "ck_release_media_identifier_length",
                "identifier IS NULL OR char_length(identifier) <= 100");
        });
        builder.Property(medium => medium.ReleaseId)
            .HasColumnName("release_id").IsRequired();
        builder.Property(medium => medium.ReleaseFormatId)
            .HasColumnName("release_format_id").IsRequired();
        builder.Property(medium => medium.Position)
            .HasColumnName("position").IsRequired();
        builder.Property(medium => medium.Identifier)
            .HasColumnName("identifier")
            .HasMaxLength(ReleaseMedium.IdentifierMaxLength);
        builder.HasOne<Release>()
            .WithMany()
            .HasForeignKey(medium => medium.ReleaseId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ReleaseFormat>()
            .WithMany()
            .HasForeignKey(medium => medium.ReleaseFormatId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(medium => new { medium.ReleaseId, medium.Position })
            .IsUnique()
            .HasFilter("NOT is_deleted")
            .HasDatabaseName("ux_release_media_release_position");
        // Composite-FK target for Tracks (P1-A); not partial, because a
        // foreign key cannot reference a partial unique index.
        builder.HasIndex(medium => new { medium.Id, medium.ReleaseId })
            .IsUnique()
            .HasDatabaseName("ux_release_media_id_release");
        builder.HasIndex(medium => medium.ReleaseFormatId)
            .HasDatabaseName("ix_release_media_release_format_id");
    }
}

internal sealed class TrackConfiguration : IEntityTypeConfiguration<Track>
{
    public void Configure(EntityTypeBuilder<Track> builder)
    {
        AssociationConfiguration.Configure(builder, "tracks");
        builder.ToTable(table => table.HasCheckConstraint(
            "ck_tracks_position", "position > 0"));
        builder.Property(track => track.ReleaseMediumId)
            .HasColumnName("release_medium_id").IsRequired();
        builder.Property(track => track.ReleaseId)
            .HasColumnName("release_id").IsRequired();
        builder.Property(track => track.TitleId)
            .HasColumnName("title_id").IsRequired();
        builder.Property(track => track.RecordingVersionId)
            .HasColumnName("recording_version_id").IsRequired();
        builder.Property(track => track.Position)
            .HasColumnName("position").IsRequired();
        // Composite FKs (P1-A): the medium must belong to the redundant
        // Release, and the Title must be associated with that Release.
        builder.HasOne<ReleaseMedium>()
            .WithMany()
            .HasForeignKey(track => new { track.ReleaseMediumId, track.ReleaseId })
            .HasPrincipalKey(medium => new { medium.Id, medium.ReleaseId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ReleaseTitle>()
            .WithMany()
            .HasForeignKey(track => new { track.ReleaseId, track.TitleId })
            .HasPrincipalKey(title => new { title.ReleaseId, title.TitleId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<RecordingVersion>()
            .WithMany()
            .HasForeignKey(track => track.RecordingVersionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(track => new { track.ReleaseMediumId, track.Position })
            .IsUnique()
            .HasFilter("NOT is_deleted")
            .HasDatabaseName("ux_tracks_medium_position");
        builder.HasIndex(track => new { track.ReleaseMediumId, track.ReleaseId })
            .HasDatabaseName("ix_tracks_medium_release");
        builder.HasIndex(track => new { track.ReleaseId, track.TitleId })
            .HasDatabaseName("ix_tracks_release_title");
        builder.HasIndex(track => track.RecordingVersionId)
            .HasDatabaseName("ix_tracks_recording_version_id");
    }
}

internal sealed class TrackArtistConfiguration : IEntityTypeConfiguration<TrackArtist>
{
    public void Configure(EntityTypeBuilder<TrackArtist> builder)
    {
        PureAssociationConfiguration.Configure(builder, "track_artists");
        builder.ToTable(table => table.HasCheckConstraint(
            "ck_track_artists_display_position",
            "display_position IS NULL OR display_position > 0"));
        builder.Property(artist => artist.TrackId)
            .HasColumnName("track_id").IsRequired();
        builder.Property(artist => artist.ArtistId)
            .HasColumnName("artist_id").IsRequired();
        builder.Property(artist => artist.DisplayPosition)
            .HasColumnName("display_position");
        builder.HasOne<Track>()
            .WithMany()
            .HasForeignKey(artist => artist.TrackId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Artist>()
            .WithMany()
            .HasForeignKey(artist => artist.ArtistId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(artist => new { artist.TrackId, artist.ArtistId })
            .IsUnique()
            .HasDatabaseName("ux_track_artists_track_artist");
        builder.HasIndex(artist => artist.ArtistId)
            .HasDatabaseName("ix_track_artists_artist_id");
    }
}
