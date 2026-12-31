namespace Rockpedia.Web.Catalog;

// DTO records mirroring the catalog API responses (camelCase JSON).
public sealed record PartialDateDto(string Value, string Precision)
{
    public override string ToString() =>
        Precision == "exact" ? Value : $"{Value} ({Precision.Replace('_', ' ')})";
}

public sealed record PagedResult<T>(List<T> Items, int Page, int PageSize, int TotalCount);

public sealed record ArtistDto(Guid Id, string Name, string Type, string? OriginCountryCode,
    string? OriginCity, PartialDateDto? FormedDate, PartialDateDto? EndedDate,
    string? Biography, bool HasChronologyWarning, string Status, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    DateTimeOffset? FirstPublishedAt, DateTimeOffset? PublishedAt,
    Guid? MergedIntoId = null);

public sealed record LineUpDto(Guid Id, Guid ArtistId, string Name, string? Differentiator,
    string DisplayName, PartialDateDto? StartDate, PartialDateDto? EndDate,
    bool HasChronologyWarning, string Status, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    DateTimeOffset? FirstPublishedAt, DateTimeOffset? PublishedAt);

public sealed record LineUpDiscographyItemDto(Guid Id, string Name, Guid TitleTypeId,
    PartialDateDto? OriginalReleaseDate, string Status);

public sealed record LineUpSongbookTitleAppearanceDto(Guid Id, string Name, string Status);

public sealed record LineUpSongbookItemDto(Guid Id, string Name, string Status,
    List<LineUpSongbookTitleAppearanceDto> AppearsOn);

public sealed record LineUpMemberDto(Guid Id, Guid LineUpId, Guid PersonId, string PersonBirthName,
    PartialDateDto? StartDate, PartialDateDto? EndDate, bool HasChronologyWarning,
    List<Guid> RoleIds, bool IsDeleted, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    string? PersonStatus = null);

public sealed record ArtistDiscographyItemDto(Guid Id, string Name, Guid TitleTypeId,
    PartialDateDto? OriginalReleaseDate, string Status);

public sealed record PersonDiscographyItemDto(Guid Id, string Name, Guid TitleTypeId,
    PartialDateDto? OriginalReleaseDate, string Status);

public sealed record PersonSongbookRoleDto(Guid RoleId, string RoleName,
    string? CreditedAs, string? CreditDetail, int? DisplayOrder);

public sealed record PersonSongbookTitleAppearanceDto(Guid Id, string Name,
    string Status, Guid ArtistId);

public sealed record PersonSongbookItemDto(Guid Id, string Name, string Status,
    List<PersonSongbookRoleDto> Roles, List<PersonSongbookTitleAppearanceDto> AppearsOn);

public sealed record ArtistSongbookTitleAppearanceDto(Guid Id, string Name, string Status);

public sealed record ArtistSongbookItemDto(Guid Id, string Name, string Status,
    List<ArtistSongbookTitleAppearanceDto> AppearsOn);

public sealed record PersonArtistItemDto(Guid ArtistId, string ArtistName,
    string ArtistStatus, string Relationship, Guid? LineUpId, string? LineUpName);

public sealed record PersonArtistsResultDto(List<PersonArtistItemDto> Items);

public sealed record TitleReleaseFormatItemDto(Guid MediumId, string FormatCode,
    string FormatName, int Position, string? Identifier);

public sealed record TitleReleaseItemDto(Guid Id, string? EditionName,
    PartialDateDto? ReleaseDate, string? CountryCode, string? RecordLabel,
    string? CatalogNumber, string? Barcode, string Status,
    List<TitleReleaseFormatItemDto> Formats);

public sealed record SongTitleItemDto(Guid Id, string Name, Guid ArtistId,
    string ArtistName, string ArtistStatus, int DefaultPosition,
    PartialDateDto? OriginalReleaseDate, string Status);

public sealed record TitleDto(Guid Id, Guid ArtistId, Guid TitleTypeId, string Name,
    PartialDateDto? OriginalReleaseDate, string? Description, string Status,
    bool IsDeleted, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    DateTimeOffset? FirstPublishedAt, DateTimeOffset? PublishedAt,
    Guid? MergedIntoId = null, Guid? LineUpId = null);

public sealed record TitleSongDto(Guid Id, Guid TitleId, Guid SongId, int DefaultPosition,
    bool IsDeleted, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    string? SongName = null);

public sealed record TitleTypeDto(Guid Id, string Code, string Name, bool IsActive,
    bool IsCollectionEligible, bool IsRatingEligible, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record RankingThresholdTierDto(
    Guid Id, int Order, int MinimumRegisteredUsers, int MinimumGlobalVotes,
    int MinimumItemVotes, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
public sealed record RankingChangeDto(
    Guid Id, string Name, string Change, int? CurrentPosition, int? ProposedPosition,
    decimal? CurrentAverageScore, decimal? ProposedAverageScore);
public sealed record RankingExcludedItemDto(Guid Id, string Name, int VoteCount);
public sealed record RankingPreviewSectionDto(
    string RankingName, List<DashboardRankedDto> Current, List<DashboardRankedDto> Proposed,
    List<RankingChangeDto> Changes, List<RankingExcludedItemDto> CurrentExcluded,
    List<RankingExcludedItemDto> ProposedExcluded)
{
    public int CurrentExcludedForInsufficientVotes => CurrentExcluded.Count;
    public int ProposedExcludedForInsufficientVotes => ProposedExcluded.Count;
}
public sealed record RankingSettingsPreviewDto(
    int CurrentMinimumVotes, int ProposedMinimumVotes,
    RankingPreviewSectionDto Titles, RankingPreviewSectionDto Artists,
    RankingPreviewSectionDto Songs);

public sealed record SongRatingSummaryDto(Guid SongId, decimal? AverageScore, int RatingCount, decimal? MyScore);
public sealed record SongRatingDto(Guid Id, Guid UserId, Guid SongId, decimal Score, bool IsDeleted, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record SongDto(Guid Id, string Name, string? Description,
    string Status, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    DateTimeOffset? FirstPublishedAt, DateTimeOffset? PublishedAt,
    Guid? MergedIntoId = null);

public sealed record PersonDto(Guid Id, string BirthName, Guid? ArtistId,
    PartialDateDto? BirthDate, string? BirthPlace, PartialDateDto? DeathDate,
    string? DeathPlace, string? Biography, bool HasChronologyWarning,
    string Status,
    bool IsDeleted, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    DateTimeOffset? FirstPublishedAt, DateTimeOffset? PublishedAt,
    Guid? MergedIntoId = null);

public sealed record AliasDto(Guid Id, Guid OwnerId, string Alias, string AliasType,
    PartialDateDto? ValidFrom, PartialDateDto? ValidTo, string? Note, int? DisplayOrder,
    bool HasChronologyWarning, bool IsAmbiguous, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record PersonActivityTypeDto(Guid Id, string Code, string Name, bool IsActive,
    bool IsDeleted, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record PersonActivityPeriodDto(Guid Id, Guid PersonId, Guid? ActivityTypeId,
    PartialDateDto? StartDate, PartialDateDto? EndDate, bool IsOngoing, string? Note,
    bool HasChronologyWarning, bool IsDeleted, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record PersonDefaultRoleDto(Guid Id, Guid PersonId, Guid RoleId,
    string RoleCanonicalName, int? DisplayOrder, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record RoleDto(Guid Id, string CanonicalName, string Slug, string Category,
    string? Description, int DisplayOrder, bool IsActive, bool IsDeleted, List<string> Contexts,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record RoleAliasDto(Guid Id, Guid RoleId, string Alias, string? Note,
    bool IsAmbiguous, bool IsDeleted, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record CreditDto(Guid Id, Guid TargetId, Guid PersonId, string PersonBirthName,
    Guid RoleId, string RoleCanonicalName, string? CreditedAs, string? CreditDetail,
    int? DisplayOrder, bool IsDeleted, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    string? PersonStatus = null);

public sealed record GenreDto(Guid Id, string CanonicalName, string Slug, Guid? ParentGenreId,
    string? Description, int DisplayOrder, bool IsActive, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record GenreAliasDto(Guid Id, Guid GenreId, string Alias, string AliasType,
    string? Note, bool IsAmbiguous, bool IsDeleted, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record TitleGenreDto(Guid Id, Guid TitleId, Guid GenreId, string GenreName,
    string GenreSlug, bool IsDeleted, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record SongGenreDto(Guid Id, Guid SongId, Guid GenreId, string GenreName,
    string GenreSlug, bool IsDeleted, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record RecordingDto(Guid Id, Guid SongId, string? DisplayName,
    PartialDateDto? RecordingDate, string? RecordingLocation, string Status,
    bool IsDeleted, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    DateTimeOffset? FirstPublishedAt, DateTimeOffset? PublishedAt);

public sealed record RecordingArtistDto(Guid Id, Guid RecordingId, Guid ArtistId, string ArtistName,
    int? DisplayPosition, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    string? ArtistStatus = null);

public sealed record RecordingVersionDto(Guid Id, Guid RecordingId, string Name, string Kind,
    bool IsDefault, bool IsDeleted, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record ReleaseFormatDto(Guid Id, string Code, string Name, int DisplayOrder,
    bool IsActive, bool IsDeleted, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record ReleaseDto(Guid Id, string? EditionName, PartialDateDto? ReleaseDate,
    string? CountryCode, string? RecordLabel, string? CatalogNumber,
    string? Barcode, string Status, bool IsDeleted, DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt, DateTimeOffset? FirstPublishedAt, DateTimeOffset? PublishedAt);

public sealed record ReleaseTitleDto(Guid Id, Guid ReleaseId, Guid TitleId, string TitleName,
    int? DisplayPosition, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    string? TitleStatus = null);

public sealed record ReleaseMediumDto(Guid Id, Guid ReleaseId, Guid ReleaseFormatId,
    string ReleaseFormatCode, int Position, string? Identifier, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record TrackArtistDto(Guid Id, Guid TrackId, Guid ArtistId, string ArtistName,
    int? DisplayPosition, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    string? ArtistStatus = null);

public sealed record TrackDto(Guid Id, Guid ReleaseMediumId, Guid ReleaseId, Guid TitleId,
    Guid RecordingVersionId, Guid RecordingId, Guid SongId, int Position,
    List<TrackArtistDto> Artists, bool IsDeleted, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    string? RecordingStatus = null);

public sealed record TitleRatingSummaryDto(Guid TitleId, decimal? AverageScore,
    int RatingCount, decimal? MyScore, bool IsRatingEligible,
    bool IsCollectionEligible);

public sealed record TitleRatingDto(Guid Id, Guid UserId, Guid TitleId, decimal Score,
    bool IsDeleted, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record RankingEntryDto(Guid TitleId, string TitleName, Guid ArtistId,
    string ArtistName, decimal AverageScore, int RatingCount);

public sealed record CollectionItemDto(Guid Id, Guid UserId, Guid TitleId,
    string? TitleName, Guid? ArtistId, string? ArtistName, string Status,
    string? PersonalNote, DateTimeOffset AddedAt, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record CommentDto(Guid Id, string TargetType, Guid TargetId,
    Guid AuthorUserId, string AuthorDisplayName, string Body,
    string ModerationState, bool IsMine, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, DateTimeOffset? EditedAt);

public sealed record SourceDto(Guid Id, string Title, string Type,
    string? AuthorOrPublisher, int? Year, string? Url, bool IsActive,
    bool IsDeleted, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record CatalogReferenceDto(Guid Id, Guid SourceId, string SourceTitle,
    string SourceType, string? SourceAuthorOrPublisher, int? SourceYear, string? SourceUrl,
    bool SourceIsActive, bool SourceIsDeleted, string TargetType, Guid TargetId, string? Note, string? Locator, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record EvidenceDto(Guid Id, Guid SourceId, string SourceTitle,
    string SourceType, string? SourceAuthorOrPublisher, int? SourceYear,
    string? SourceUrl, bool SourceIsActive, string TargetType, Guid TargetId,
    string? Note, string? Locator, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record DashboardTotalsDto(int Artists, int People, int Titles,
    int Songs, int Releases, int Recordings);

public sealed record TitlesByTypeDto(Guid TitleTypeId, string Code, string Name,
    int Count);

public sealed record CommunityTotalsDto(int Ratings, int VisibleComments,
    int Collectors);

public sealed record RatingDistributionDto(decimal Score, int Count);

public sealed record DashboardRankedDto(Guid Id, string Name, Guid? ArtistId,
    string? ArtistName, decimal AverageScore, int VoteCount);

public sealed record MostCollectedDto(Guid TitleId, string TitleName,
    Guid ArtistId, string ArtistName, int CollectorCount);

public sealed record MostCommentedDto(string TargetType, Guid TargetId,
    string Name, int CommentCount);

public sealed record LatestAdditionDto(Guid TitleId, string TitleName,
    Guid ArtistId, string ArtistName, DateTimeOffset? PublishedAt);

public sealed record TitlesByDecadeDto(int Decade, int Count);

public sealed record TopGenreDto(Guid GenreId, string Name, string Slug,
    Guid? ParentGenreId, int TitleCount);

public sealed record DashboardDto(
    DashboardTotalsDto Totals,
    List<TitlesByTypeDto> TitlesByType,
    CommunityTotalsDto Community,
    List<RatingDistributionDto> RatingDistribution,
    List<DashboardRankedDto> TopTitles,
    List<DashboardRankedDto> TopArtists,
    List<DashboardRankedDto> TopSongs,
    List<MostCollectedDto> MostCollected,
    List<MostCommentedDto> MostCommented,
    List<LatestAdditionDto> LatestAdditions,
    List<TitlesByDecadeDto> TitlesByDecade,
    int TitlesWithUnknownYear,
    List<TopGenreDto> TopGenres,
    int EffectiveMinVotes);

public sealed record CatalogImageDto(Guid Id, string OwnerType, Guid OwnerId,
    string ContentType, long SizeBytes, int? Width, int? Height,
    string? CreditNote, string UploadedBy, DateTimeOffset UploadedAt,
    string ETag, string ContentUrl, bool IsDeleted,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    int Position, string? Caption, bool IsPrimary);


public sealed record MergeRelationCountDto(
    string Relation, int Repointed, int Deduplicated);

public sealed record MergePreviewDto(
    string EntityType, Guid SurvivorId, string SurvivorName,
    string SurvivorStatus, Guid LoserId, string LoserName, string LoserStatus,
    bool CanMerge, List<MergeRelationCountDto> Relations,
    List<string> Conflicts, List<string> Blockers);

public sealed record MergeResultDto(
    string EntityType, Guid SurvivorId, string SurvivorName,
    Guid LoserId, string LoserName, List<MergeRelationCountDto> Relations,
    List<string> Conflicts, DateTimeOffset MergedAt);

public sealed record AuditEventDto(
    Guid Id, long Sequence, DateTimeOffset OccurredAtUtc, string ActorType,
    string ActorId, Guid CorrelationId, string EntityType, Guid EntityId,
    string Operation, string Outcome, string? FailureReason,
    string PreviousHash, string RowHash);

public sealed record AuditDiffFieldDto(
    string Field, string? Before, string? After, bool Changed);

public sealed record AuditEventDetailDto(
    AuditEventDto Event, string? BeforeJson, string? AfterJson,
    List<AuditDiffFieldDto> Diff);

public sealed record AuditPageDto(
    List<AuditEventDto> Items, int TotalCount, int Page, int PageSize);

public sealed record AuditIntegrityDto(
    bool IsValid, long EventCount, long? FirstSequence, long? LastSequence,
    string? CheckpointHash, long? FirstBrokenSequence, string? Problem,
    DateTimeOffset VerifiedAtUtc);

public sealed record AccessLogDto(
    Guid Id, DateTimeOffset OccurredAtUtc, string Method, string PathTemplate,
    int StatusCode, long DurationMilliseconds, string? ActorType,
    string? ActorId, string? MaskedIp, string? MaskedUserAgent,
    Guid? CorrelationId);

public sealed record AccessLogPageDto(
    List<AccessLogDto> Items, int TotalCount, int Page, int PageSize);

public sealed record AccessLogRevealDto(
    Guid Id, string? ResolvedIp, string? ForwardedForRaw, string? UserAgent,
    string? Referer);

public sealed record AccessDayDto(DateOnly Day, int Requests, int Errors);

public sealed record AccessPathDto(
    string PathTemplate, int Requests, int Errors,
    double AverageDurationMilliseconds);

public sealed record AccessStatusDto(int StatusCode, int Requests);

public sealed record AccessStatisticsDto(
    DateTimeOffset FromUtc, DateTimeOffset ToUtc, int TotalRequests,
    int ErrorRequests, int ServerErrorRequests, double ErrorRatePercent,
    double AverageDurationMilliseconds, List<AccessDayDto> ByDay,
    List<AccessPathDto> TopPaths, List<AccessStatusDto> ByStatus);

public sealed record AgentDefinitionDto(
    Guid Id, string Key, string Name, string Target, bool IsActive,
    int CurrentVersion, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record AgentDefinitionVersionDto(
    Guid Id, int VersionNumber, string MarkdownContent, string ContentHash,
    string CreatedBy, string? ChangeNote, DateTimeOffset CreatedAt);

public sealed record AgentDefinitionVersionSummaryDto(
    Guid Id, int VersionNumber, string ContentHash, int ContentLength,
    string CreatedBy, string? ChangeNote, DateTimeOffset CreatedAt);

public sealed record AgentDefinitionDetailDto(
    AgentDefinitionDto Definition, AgentDefinitionVersionDto Current,
    List<AgentDefinitionVersionSummaryDto> History);

// Robot-button ingestion (owner design 2026-12-13).
public sealed record IngestionRunDto(Guid Id, string AgentKey, int AgentVersion,
    string TargetType, Guid TargetId, string TargetName, string Status,
    string Actor, string? Error, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    DateTimeOffset? StartedAt, DateTimeOffset? CompletedAt);

public sealed record IngestionRunEventDto(Guid Id, int Sequence, string Message,
    DateTimeOffset CreatedAt);

public sealed record IngestionProposalItemDto(Guid Id, string ClientRef, string Kind,
    string Summary, System.Text.Json.JsonElement Payload, string? SourceTitle,
    string? SourceUrl, DateOnly? SourceAccessedDate, string? Confidence,
    Guid? DuplicateOfId, string? Conflict, string Status, Guid? PromotedEntityId);

public sealed record IngestionRunDetailDto(IngestionRunDto Run,
    List<IngestionRunEventDto> Events, List<IngestionProposalItemDto> Items);
