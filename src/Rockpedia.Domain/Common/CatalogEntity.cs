namespace Rockpedia.Domain.Common;

/// <summary>
/// Base for shared catalog records with the Draft/Published/Archived
/// lifecycle (P2-13) and soft-delete orthogonal to that lifecycle (P1-C).
/// New records always start as <see cref="CatalogStatus.Draft"/>; there is
/// no direct creation as Published, no unpublish, and no Draft to Archived.
/// </summary>
public abstract class CatalogEntity
{
    protected CatalogEntity()
    {
    }

    protected CatalogEntity(DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        Status = CatalogStatus.Draft;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public CatalogStatus Status { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>First publication instant; preserved across archive/republish cycles.</summary>
    public DateTimeOffset? FirstPublishedAt { get; private set; }

    /// <summary>Instant of the current (or most recent) publication.</summary>
    public DateTimeOffset? PublishedAt { get; private set; }

    public void Publish(DateTimeOffset now)
    {
        EnsureNotDeleted(nameof(Publish));
        if (Status != CatalogStatus.Draft)
        {
            throw new DomainException(
                $"Only a Draft record can be published; current status is {Status}.");
        }

        Status = CatalogStatus.Published;
        FirstPublishedAt ??= now;
        PublishedAt = now;
        UpdatedAt = now;
    }

    public void Archive(DateTimeOffset now)
    {
        EnsureNotDeleted(nameof(Archive));
        if (Status != CatalogStatus.Published)
        {
            throw new DomainException(
                $"Only a Published record can be archived; current status is {Status}.");
        }

        Status = CatalogStatus.Archived;
        UpdatedAt = now;
    }

    /// <summary>Restores an Archived record to Published (P2-13).</summary>
    public void Republish(DateTimeOffset now)
    {
        EnsureNotDeleted(nameof(Republish));
        if (Status != CatalogStatus.Archived)
        {
            throw new DomainException(
                $"Only an Archived record can be republished; current status is {Status}.");
        }

        Status = CatalogStatus.Published;
        FirstPublishedAt ??= now;
        PublishedAt = now;
        UpdatedAt = now;
    }

    /// <summary>
    /// Soft-deletes the record from any lifecycle state. The status is kept,
    /// so restoring returns the record to its pre-delete state.
    /// </summary>
    public void SoftDelete(DateTimeOffset now)
    {
        if (IsDeleted)
        {
            throw new DomainException("The record is already soft-deleted.");
        }

        IsDeleted = true;
        UpdatedAt = now;
    }

    /// <summary>True when this record was merged into a survivor (P1-C);
    /// only Artist, Person, Title and Song can be merged in V1.</summary>
    public virtual bool IsMerged => false;

    public void Restore(DateTimeOffset now)
    {
        if (IsMerged)
        {
            throw new DomainException(
                "A merged record cannot be restored; the survivor is canonical.");
        }

        if (!IsDeleted)
        {
            throw new DomainException("The record is not soft-deleted.");
        }

        IsDeleted = false;
        UpdatedAt = now;
    }

    protected void Touch(DateTimeOffset now) => UpdatedAt = now;

    private void EnsureNotDeleted(string operation)
    {
        if (IsDeleted)
        {
            throw new DomainException($"A soft-deleted record cannot perform {operation}.");
        }
    }
}
