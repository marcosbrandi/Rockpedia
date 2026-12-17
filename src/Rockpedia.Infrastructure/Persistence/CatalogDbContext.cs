using Microsoft.EntityFrameworkCore;
using Rockpedia.Domain.Auditing;
using Rockpedia.Domain.Catalog;
using Rockpedia.Domain.Community;
using Rockpedia.Domain.Ingestion;

namespace Rockpedia.Infrastructure.Persistence;

/// <summary>
/// Persistence for the new catalog model. This context targets the
/// <c>rockpedia-db</c> database (owner decision 2026-12-12); the legacy Api
/// context stays untouched on the existing <c>rockpedia</c> database, so
/// same-named legacy tables never collide with these. Catalog tables use
/// the default schema; audit events live in the <c>audit</c> schema (Q9).
/// There is deliberately no global soft-delete query filter: Admin
/// restore/merge workflows must be able to see soft-deleted records, so
/// use cases filter explicitly.
/// </summary>
public sealed class CatalogDbContext(DbContextOptions<CatalogDbContext> options)
    : DbContext(options)
{
    public DbSet<Artist> Artists => Set<Artist>();

    public DbSet<LineUp> LineUps => Set<LineUp>();

    public DbSet<Title> Titles => Set<Title>();

    public DbSet<Song> Songs => Set<Song>();

    public DbSet<TitleSong> TitleSongs => Set<TitleSong>();

    public DbSet<TitleType> TitleTypes => Set<TitleType>();

    public DbSet<Person> Persons => Set<Person>();

    public DbSet<Role> Roles => Set<Role>();

    public DbSet<RoleContext> RoleContexts => Set<RoleContext>();

    public DbSet<RoleAlias> RoleAliases => Set<RoleAlias>();

    public DbSet<LineUpMember> LineUpMembers => Set<LineUpMember>();

    public DbSet<LineUpMemberRole> LineUpMemberRoles => Set<LineUpMemberRole>();

    public DbSet<TitleCredit> TitleCredits => Set<TitleCredit>();

    public DbSet<SongCredit> SongCredits => Set<SongCredit>();

    public DbSet<PersonActivityType> PersonActivityTypes =>
        Set<PersonActivityType>();

    public DbSet<PersonActivityPeriod> PersonActivityPeriods =>
        Set<PersonActivityPeriod>();

    public DbSet<PersonDefaultRole> PersonDefaultRoles => Set<PersonDefaultRole>();

    public DbSet<PersonAlias> PersonAliases => Set<PersonAlias>();

    public DbSet<ArtistAlias> ArtistAliases => Set<ArtistAlias>();

    public DbSet<Genre> Genres => Set<Genre>();

    public DbSet<GenreAlias> GenreAliases => Set<GenreAlias>();

    public DbSet<TitleGenre> TitleGenres => Set<TitleGenre>();

    public DbSet<SongGenre> SongGenres => Set<SongGenre>();

    public DbSet<Recording> Recordings => Set<Recording>();

    public DbSet<RecordingArtist> RecordingArtists => Set<RecordingArtist>();

    public DbSet<RecordingVersion> RecordingVersions => Set<RecordingVersion>();

    public DbSet<RecordingCredit> RecordingCredits => Set<RecordingCredit>();

    public DbSet<ReleaseFormat> ReleaseFormats => Set<ReleaseFormat>();

    public DbSet<Release> Releases => Set<Release>();

    public DbSet<ReleaseTitle> ReleaseTitles => Set<ReleaseTitle>();

    public DbSet<ReleaseMedium> ReleaseMedia => Set<ReleaseMedium>();

    public DbSet<Track> Tracks => Set<Track>();

    public DbSet<TrackArtist> TrackArtists => Set<TrackArtist>();

    public DbSet<LocalUser> Users => Set<LocalUser>();

    public DbSet<TitleRating> TitleRatings => Set<TitleRating>();

    public DbSet<SongRating> SongRatings => Set<SongRating>();

    public DbSet<RankingThresholdTier> RankingThresholdTiers => Set<RankingThresholdTier>();

    public DbSet<CollectionItem> CollectionItems => Set<CollectionItem>();

    public DbSet<Comment> Comments => Set<Comment>();

    public DbSet<CommentModerationAction> CommentModerationActions => Set<CommentModerationAction>();

    public DbSet<CommentReport> CommentReports => Set<CommentReport>();

    public DbSet<CommentReportReviewAction> CommentReportReviewActions => Set<CommentReportReviewAction>();

    public DbSet<CatalogInformationReport> CatalogInformationReports => Set<CatalogInformationReport>();

    public DbSet<CatalogInformationReportReviewAction> CatalogInformationReportReviewActions => Set<CatalogInformationReportReviewAction>();

    public DbSet<Source> Sources => Set<Source>();

    public DbSet<Evidence> Evidence => Set<Evidence>();

    public DbSet<CatalogImage> CatalogImages => Set<CatalogImage>();

    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();

    public DbSet<AccessLogEntry> AccessLogs => Set<AccessLogEntry>();

    public DbSet<AgentDefinition> AgentDefinitions => Set<AgentDefinition>();

    public DbSet<AgentDefinitionVersion> AgentDefinitionVersions =>
        Set<AgentDefinitionVersion>();

    public DbSet<IngestionRun> IngestionRuns => Set<IngestionRun>();

    public DbSet<IngestionRunEvent> IngestionRunEvents => Set<IngestionRunEvent>();

    public DbSet<IngestionProposalItem> IngestionProposalItems =>
        Set<IngestionProposalItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CatalogDbContext).Assembly);
    }
}
