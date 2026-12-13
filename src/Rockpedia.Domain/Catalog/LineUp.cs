using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Catalog;

/// <summary>
/// One formation period of an Artist. Homonymous line-ups of the same
/// Artist are disambiguated by the Q8 differentiator; assigning generated
/// differentiators across a homonym group is a use-case/persistence concern,
/// this entity only enforces the differentiator's own shape.
/// </summary>
public sealed class LineUp : CatalogEntity
{
    /// <summary>Maximum differentiator length (owner decision Q8).</summary>
    public const int DifferentiatorMaxLength = 32;

    private LineUp()
    {
    }

    private LineUp(
        Guid artistId,
        string name,
        PartialDate? startDate,
        PartialDate? endDate,
        DateTimeOffset createdAt)
        : base(createdAt)
    {
        ArtistId = artistId;
        Name = name;
        StartDate = startDate;
        EndDate = endDate;
    }

    public Guid ArtistId { get; private set; }

    /// <summary>Record merge repointing.</summary>
    public void RepointArtist(Guid artistId, DateTimeOffset now)
    {
        ArtistId = Guard.RequiredId(artistId, "Artist id");
        Touch(now);
    }

    public string Name { get; private set; } = string.Empty;

    /// <summary>Nullable Q8 differentiator; display is name plus differentiator.</summary>
    public string? Differentiator { get; private set; }

    public PartialDate? StartDate { get; private set; }

    public PartialDate? EndDate { get; private set; }

    public string DisplayName => Differentiator is null ? Name : $"{Name} {Differentiator}";

    /// <summary>
    /// True when the end date is definitely before the start date (Q6).
    /// This is a warning for the Admin, never a save blocker.
    /// </summary>
    public bool HasDefiniteChronologyWarning =>
        StartDate is not null && EndDate is not null && EndDate.IsDefinitelyBefore(StartDate);

    public static LineUp Create(
        Guid artistId,
        string name,
        PartialDate? startDate,
        PartialDate? endDate,
        DateTimeOffset now) =>
        new(
            Guard.RequiredId(artistId, "Artist id"),
            Guard.RequiredText(name, "Line-up name"),
            startDate,
            endDate,
            now);

    /// <summary>
    /// Creates an undesignated line-up whose default name is formed from its
    /// start and end dates (slice-2 owner answer 2).
    /// </summary>
    public static LineUp CreateUndesignated(
        Guid artistId,
        PartialDate startDate,
        PartialDate endDate,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(startDate);
        ArgumentNullException.ThrowIfNull(endDate);
        return Create(
            artistId,
            $"{startDate.ToStorageValue()} – {endDate.ToStorageValue()}",
            startDate,
            endDate,
            now);
    }

    public void Rename(string name, DateTimeOffset now)
    {
        Name = Guard.RequiredText(name, "Line-up name");
        Touch(now);
    }

    public void SetDates(PartialDate? startDate, PartialDate? endDate, DateTimeOffset now)
    {
        StartDate = startDate;
        EndDate = endDate;
        Touch(now);
    }

    public void SetDifferentiator(string differentiator, DateTimeOffset now)
    {
        var value = Guard.RequiredText(differentiator, "Line-up differentiator");
        if (value.Length > DifferentiatorMaxLength)
        {
            throw new DomainException(
                $"Line-up differentiator must be at most {DifferentiatorMaxLength} characters.");
        }

        Differentiator = value;
        Touch(now);
    }

    public void ClearDifferentiator(DateTimeOffset now)
    {
        Differentiator = null;
        Touch(now);
    }
}
