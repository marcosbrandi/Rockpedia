using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Rockpedia.Domain.Auditing;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Community;
using Rockpedia.Domain.Ingestion;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Tests.Persistence;

public sealed class CatalogDbContextTests
{
    private static CatalogDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<CatalogDbContext>()
            .UseNpgsql(
                "Host=localhost;Database=rockpedia-db;Username=postgres",
                npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history"))
            .Options;
        return new CatalogDbContext(options);
    }

    [Fact]
    public void Catalog_tables_use_default_schema_and_audit_uses_audit_schema()
    {
        using var context = CreateContext();

        Assert.Equal("artists", TableName(context, typeof(Artist)));
        Assert.Equal("line_ups", TableName(context, typeof(LineUp)));
        Assert.Equal("titles", TableName(context, typeof(Title)));
        Assert.Equal("songs", TableName(context, typeof(Song)));
        Assert.Equal("title_songs", TableName(context, typeof(TitleSong)));
        Assert.Equal("title_types", TableName(context, typeof(TitleType)));
        Assert.Equal("persons", TableName(context, typeof(Person)));
        Assert.Equal("roles", TableName(context, typeof(Role)));
        Assert.Equal("role_contexts", TableName(context, typeof(RoleContext)));
        Assert.Equal("role_aliases", TableName(context, typeof(RoleAlias)));
        Assert.Equal("line_up_members", TableName(context, typeof(LineUpMember)));
        Assert.Equal(
            "line_up_member_roles", TableName(context, typeof(LineUpMemberRole)));
        Assert.Equal("title_credits", TableName(context, typeof(TitleCredit)));
        Assert.Equal("song_credits", TableName(context, typeof(SongCredit)));
        Assert.Equal(
            "person_activity_types", TableName(context, typeof(PersonActivityType)));
        Assert.Equal(
            "person_activity_periods",
            TableName(context, typeof(PersonActivityPeriod)));
        Assert.Equal(
            "person_default_roles", TableName(context, typeof(PersonDefaultRole)));
        Assert.Equal("person_aliases", TableName(context, typeof(PersonAlias)));
        Assert.Equal("artist_aliases", TableName(context, typeof(ArtistAlias)));
        Assert.Equal("genres", TableName(context, typeof(Genre)));
        Assert.Equal("genre_aliases", TableName(context, typeof(GenreAlias)));
        Assert.Equal("title_genres", TableName(context, typeof(TitleGenre)));
        Assert.Equal("song_genres", TableName(context, typeof(SongGenre)));
        Assert.Equal("recordings", TableName(context, typeof(Recording)));
        Assert.Equal(
            "recording_artists", TableName(context, typeof(RecordingArtist)));
        Assert.Equal(
            "recording_versions", TableName(context, typeof(RecordingVersion)));
        Assert.Equal(
            "recording_credits", TableName(context, typeof(RecordingCredit)));
        Assert.Equal("release_formats", TableName(context, typeof(ReleaseFormat)));
        Assert.Equal("releases", TableName(context, typeof(Release)));
        Assert.Equal("release_titles", TableName(context, typeof(ReleaseTitle)));
        Assert.Equal("release_media", TableName(context, typeof(ReleaseMedium)));
        Assert.Equal("tracks", TableName(context, typeof(Track)));
        Assert.Equal("track_artists", TableName(context, typeof(TrackArtist)));
        Assert.Equal("users", TableName(context, typeof(LocalUser)));
        Assert.Equal("title_ratings", TableName(context, typeof(TitleRating)));
        Assert.Equal("collection_items", TableName(context, typeof(CollectionItem)));
        Assert.Equal("comments", TableName(context, typeof(Comment)));
        Assert.Equal("sources", TableName(context, typeof(Source)));
        Assert.Equal("evidence", TableName(context, typeof(Evidence)));
        Assert.Equal(
            "catalog_images", TableName(context, typeof(CatalogImage)));
        Assert.Null(Schema(context, typeof(Artist)));

        Assert.Equal("audit_events", TableName(context, typeof(AuditEvent)));
        Assert.Equal("audit", Schema(context, typeof(AuditEvent)));
        Assert.Equal("access_logs", TableName(context, typeof(AccessLogEntry)));
        Assert.Equal("audit", Schema(context, typeof(AccessLogEntry)));
        Assert.Equal(
            "agent_definitions", TableName(context, typeof(AgentDefinition)));
        Assert.Equal(
            "agent_definition_versions",
            TableName(context, typeof(AgentDefinitionVersion)));
        Assert.Equal(
            "ingestion_runs", TableName(context, typeof(IngestionRun)));
        Assert.Equal(
            "ingestion_run_events",
            TableName(context, typeof(IngestionRunEvent)));
        Assert.Equal(
            "ingestion_proposal_items",
            TableName(context, typeof(IngestionProposalItem)));
    }

    [Fact]
    public void Physical_status_column_and_soft_delete_are_mapped()
    {
        using var context = CreateContext();
        var artist = Entity(context, typeof(Artist));

        Assert.Equal("status", artist.FindProperty(nameof(Artist.Status))!.GetColumnName());
        Assert.Equal("is_deleted", artist.FindProperty(nameof(Artist.IsDeleted))!.GetColumnName());
        Assert.Contains(
            artist.GetCheckConstraints(),
            constraint => constraint.Name == "ck_artists_status");
    }

    [Fact]
    public void All_foreign_keys_restrict_deletes()
    {
        using var context = CreateContext();

        // Owned types share the owner's table; their owner relationship is
        // not a catalog foreign key and is excluded here.
        var foreignKeys = context.GetService<IDesignTimeModel>().Model.GetEntityTypes()
            .Where(entity => !entity.IsOwned())
            .SelectMany(entity => entity.GetForeignKeys())
            .ToList();
        Assert.NotEmpty(foreignKeys);
        Assert.All(
            foreignKeys,
            foreignKey => Assert.Equal(DeleteBehavior.Restrict, foreignKey.DeleteBehavior));
    }

    [Fact]
    public void Live_row_unique_indexes_are_partial()
    {
        using var context = CreateContext();

        Assert.Equal(
            "NOT is_deleted",
            Index(context, typeof(TitleType), "ux_title_types_code").GetFilter());
        Assert.Equal(
            "NOT is_deleted",
            Index(context, typeof(TitleSong), "ux_title_songs_title_song").GetFilter());
        Assert.Equal(
            "NOT is_deleted",
            Index(context, typeof(TitleSong), "ux_title_songs_title_default_position").GetFilter());
        Assert.Equal(
            "differentiator IS NOT NULL AND NOT is_deleted",
            Index(context, typeof(LineUp), "ux_line_ups_artist_name_differentiator").GetFilter());
        Assert.Equal(
            "artist_id IS NOT NULL AND NOT is_deleted",
            Index(context, typeof(Person), "ux_persons_artist_id").GetFilter());
        Assert.Equal(
            "NOT is_deleted",
            Index(context, typeof(Role), "ux_roles_slug").GetFilter());
        Assert.Equal(
            "NOT is_deleted",
            Index(context, typeof(TitleCredit),
                "ux_title_credits_target_person_role_detail").GetFilter());
        Assert.Equal(
            "NOT is_deleted",
            Index(context, typeof(PersonAlias),
                "ux_person_aliases_person_normalized_alias").GetFilter());
        Assert.Equal(
            "is_default AND NOT is_deleted",
            Index(context, typeof(RecordingVersion),
                "ux_recording_versions_default").GetFilter());
        Assert.Equal(
            "NOT is_deleted",
            Index(context, typeof(Track), "ux_tracks_medium_position").GetFilter());
        Assert.Equal(
            "NOT is_deleted",
            Index(context, typeof(ReleaseMedium),
                "ux_release_media_release_position").GetFilter());
    }

    [Fact]
    public void Title_type_seed_has_nine_rows_and_other_is_ineligible()
    {
        using var context = CreateContext();
        var seed = Entity(context, typeof(TitleType)).GetSeedData().ToList();

        Assert.Equal(9, seed.Count);
        var other = Assert.Single(seed, row => (string)row["Code"]! == "other");
        Assert.False((bool)other["IsCollectionEligible"]!);
        Assert.False((bool)other["IsRatingEligible"]!);
        Assert.All(
            seed.Where(row => (string)row["Code"]! != "other"),
            row =>
            {
                Assert.True((bool)row["IsCollectionEligible"]!);
                Assert.True((bool)row["IsRatingEligible"]!);
            });
    }

    [Fact]
    public void Role_and_activity_type_seeds_are_complete()
    {
        using var context = CreateContext();

        var roleSeed = Entity(context, typeof(Role)).GetSeedData().ToList();
        Assert.Equal(30, roleSeed.Count);
        Assert.Contains(roleSeed,
            row => (string)row["CanonicalName"]! == "lead vocals");
        Assert.Contains(roleSeed,
            row => (string)row["CanonicalName"]! == "vocals");

        var contextSeed = Entity(context, typeof(RoleContext)).GetSeedData().ToList();
        Assert.Equal(95, contextSeed.Count);
        Assert.All(contextSeed, row => Assert.Contains(
            (string)row["Context"]!,
            new[]
            {
                "line_up_member", "title_credit", "song_credit",
                "recording_credit",
            }));

        var activitySeed =
            Entity(context, typeof(PersonActivityType)).GetSeedData().ToList();
        Assert.Equal(5, activitySeed.Count);
        Assert.Contains(activitySeed,
            row => (string)row["Code"]! == "performing");
    }

    [Fact]
    public void Genre_seed_has_twelve_roots_and_named_subgenres()
    {
        using var context = CreateContext();
        var seed = Entity(context, typeof(Genre)).GetSeedData().ToList();

        Assert.Equal(36, seed.Count);
        Assert.Equal(12, seed.Count(row => row["ParentGenreId"] is null));
        var heavyMetal = Assert.Single(
            seed, row => (string)row["CanonicalName"]! == "Heavy Metal");
        var doomMetal = Assert.Single(
            seed, row => (string)row["CanonicalName"]! == "Doom Metal");
        Assert.Equal(heavyMetal["Id"], doomMetal["ParentGenreId"]);
        Assert.Contains(seed, row => (string)row["Slug"]! == "nwobhm");
        Assert.All(seed, row => Assert.True((bool)row["IsActive"]!));
    }

    [Fact]
    public void Release_format_seed_has_six_rows()
    {
        using var context = CreateContext();
        var seed = Entity(context, typeof(ReleaseFormat)).GetSeedData().ToList();

        Assert.Equal(6, seed.Count);
        Assert.Contains(seed, row => (string)row["Code"]! == "lp");
        Assert.Contains(seed, row => (string)row["Code"]! == "cassette");
        Assert.All(seed, row => Assert.True((bool)row["IsActive"]!));
    }

    [Fact]
    public void Create_script_contains_audit_schema_and_seed()
    {
        using var context = CreateContext();
        var script = context.Database.GenerateCreateScript();

        Assert.Contains("CREATE SCHEMA", script);
        Assert.Contains("audit", script);
        Assert.Contains("audit.audit_events", script);
        Assert.Contains("INSERT INTO title_types", script);
        Assert.Contains("INSERT INTO roles", script);
        Assert.Contains("lead vocals", script);
        Assert.Contains("INSERT INTO person_activity_types", script);
        Assert.Contains("INSERT INTO genres", script);
        Assert.Contains("INSERT INTO release_formats", script);
        Assert.Contains("Heavy Metal", script);
        Assert.Contains("'other'", script);
    }

    [Fact]
    public void Descriptive_field_columns_are_mapped()
    {
        using var context = CreateContext();

        Assert.Equal(
            "origin_country_code",
            ColumnName(context, typeof(Artist), nameof(Artist.OriginCountryCode)));
        Assert.Equal(
            "biography",
            ColumnName(context, typeof(Person), nameof(Person.Biography)));
        Assert.Equal(
            "description",
            ColumnName(context, typeof(Title), nameof(Title.Description)));
        Assert.Equal(
            "description",
            ColumnName(context, typeof(Song), nameof(Song.Description)));
        Assert.Equal(
            "record_label",
            ColumnName(context, typeof(Release), nameof(Release.RecordLabel)));
        Assert.Equal(
            "barcode",
            ColumnName(context, typeof(Release), nameof(Release.Barcode)));
        Assert.Equal(
            "recording_location",
            ColumnName(
                context, typeof(Recording), nameof(Recording.RecordingLocation)));
        var genreDescription = Entity(context, typeof(Genre))
            .FindProperty(nameof(Genre.Description))!;
        Assert.Equal(Genre.DescriptionMaxLength, genreDescription.GetMaxLength());
    }

    [Fact]
    public void Community_reports_have_typed_restrictive_foreign_keys_and_private_history_tables()
    {
        using var context = CreateContext();

        Assert.Equal("comment_moderation_actions", TableName(context, typeof(CommentModerationAction)));
        Assert.Equal("comment_reports", TableName(context, typeof(CommentReport)));
        Assert.Equal("comment_report_review_actions", TableName(context, typeof(CommentReportReviewAction)));
        Assert.Equal("catalog_information_reports", TableName(context, typeof(CatalogInformationReport)));
        Assert.Equal(
            "catalog_information_report_review_actions",
            TableName(context, typeof(CatalogInformationReportReviewAction)));

        var catalogReport = Entity(context, typeof(CatalogInformationReport));
        Assert.Null(catalogReport.FindProperty(nameof(CatalogInformationReport.TargetType)));
        Assert.Null(catalogReport.FindProperty(nameof(CatalogInformationReport.TargetId)));
        Assert.Equal(
            "artist_id",
            ColumnName(context, typeof(CatalogInformationReport), nameof(CatalogInformationReport.ArtistId)));
        Assert.Equal(
            "recording_version_id",
            ColumnName(context, typeof(CatalogInformationReport), nameof(CatalogInformationReport.RecordingVersionId)));

        var targetTypes = new[]
        {
            typeof(Artist), typeof(Person), typeof(Title), typeof(Song),
            typeof(LineUp), typeof(LineUpMember), typeof(TitleCredit), typeof(SongCredit),
            typeof(Release), typeof(ReleaseMedium), typeof(Track), typeof(Recording),
            typeof(RecordingVersion),
        };
        var targetForeignKeys = catalogReport.GetForeignKeys()
            .Where(foreignKey => targetTypes.Contains(foreignKey.PrincipalEntityType.ClrType))
            .ToList();
        Assert.Equal(13, targetForeignKeys.Count);
        Assert.All(
            targetForeignKeys,
            foreignKey => Assert.Equal(DeleteBehavior.Restrict, foreignKey.DeleteBehavior));

        var commentReport = Entity(context, typeof(CommentReport));
        Assert.Contains(
            commentReport.GetForeignKeys(),
            foreignKey => foreignKey.Properties.Select(property => property.Name)
                .SequenceEqual(new[] { nameof(CommentReport.ModerationActionId), nameof(CommentReport.CommentId) }));
        Assert.Contains(
            commentReport.GetForeignKeys(),
            foreignKey => foreignKey.Properties.Select(property => property.Name)
                .SequenceEqual(new[] { nameof(CommentReport.DuplicateOfReportId), nameof(CommentReport.CommentId) }));

        Assert.Contains(
            catalogReport.GetCheckConstraints(),
            constraint => constraint.Name == "ck_catalog_information_reports_exactly_one_target");
        Assert.Contains(
            catalogReport.GetCheckConstraints(),
            constraint => constraint.Name == "ck_catalog_information_reports_corrected_audit_link");
        Assert.Contains(
            catalogReport.GetCheckConstraints(),
            constraint => constraint.Name == "ck_catalog_information_reports_duplicate_status_link");
        Assert.Contains(
            catalogReport.GetCheckConstraints(),
            constraint => constraint.Name == "ck_catalog_information_reports_resolution_required");
        Assert.Contains(
            Entity(context, typeof(CommentReport)).GetCheckConstraints(),
            constraint => constraint.Name == "ck_comment_reports_duplicate_status_link");
        Assert.Contains(
            Entity(context, typeof(CommentReport)).GetCheckConstraints(),
            constraint => constraint.Name == "ck_comment_reports_resolution_required");
        Assert.Equal("audit", Schema(context, typeof(AuditEvent)));
    }

    [Fact]
    public void Model_has_no_pending_changes_against_snapshot()
    {
        using var context = CreateContext();
        if (!context.Database.HasPendingModelChanges())
        {
            return;
        }

        var differ = context.GetService<
            Microsoft.EntityFrameworkCore.Migrations.IMigrationsModelDiffer>();
        var snapshot = context.GetService<
            Microsoft.EntityFrameworkCore.Migrations.IMigrationsAssembly>()
            .ModelSnapshot!.Model;
        var operations = differ.GetDifferences(
            snapshot.GetRelationalModel(),
            context.GetService<IDesignTimeModel>().Model.GetRelationalModel());
        Assert.Fail(
            "Pending model changes: " +
            string.Join(", ", operations.Select(DescribeOperation)));

        static string DescribeOperation(
            Microsoft.EntityFrameworkCore.Migrations.Operations.MigrationOperation operation)
        {
            var details = operation.GetType().GetProperties()
                .Where(property => property.Name is "Name" or "Table" or "Column" or "NewName")
                .Select(property => $"{property.Name}={property.GetValue(operation)}");
            return $"{operation.GetType().Name}({string.Join(" ", details)})";
        }
    }

    private static IEntityType Entity(CatalogDbContext context, Type type) =>
        context.GetService<IDesignTimeModel>().Model.FindEntityType(type)
        ?? throw new InvalidOperationException($"Entity {type.Name} is not mapped.");

    private static string? ColumnName(
        CatalogDbContext context, Type type, string propertyName) =>
        Entity(context, type).FindProperty(propertyName)?.GetColumnName();

    private static string? TableName(CatalogDbContext context, Type type) =>
        Entity(context, type).GetTableName();

    private static string? Schema(CatalogDbContext context, Type type) =>
        Entity(context, type).GetSchema();

    private static IIndex Index(CatalogDbContext context, Type type, string databaseName) =>
        Entity(context, type).GetIndexes()
            .Single(index => index.GetDatabaseName() == databaseName);
}
