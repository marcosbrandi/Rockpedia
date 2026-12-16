using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Community;

/// <summary>One ordered threshold tier used by all three public rankings.</summary>
public sealed class RankingThresholdTier
{
    private RankingThresholdTier() { }

    private RankingThresholdTier(
        Guid id, int order, int minimumRegisteredUsers,
        int minimumGlobalVotes, int minimumItemVotes, DateTimeOffset now)
    {
        Id = id;
        Order = order;
        MinimumRegisteredUsers = minimumRegisteredUsers;
        MinimumGlobalVotes = minimumGlobalVotes;
        MinimumItemVotes = minimumItemVotes;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public Guid Id { get; private set; }
    public int Order { get; private set; }
    public int MinimumRegisteredUsers { get; private set; }
    public int MinimumGlobalVotes { get; private set; }
    public int MinimumItemVotes { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static RankingThresholdTier Create(
        int order, int minimumRegisteredUsers, int minimumGlobalVotes,
        int minimumItemVotes, DateTimeOffset now, Guid? id = null)
    {
        Validate(order, minimumRegisteredUsers, minimumGlobalVotes, minimumItemVotes);
        return new RankingThresholdTier(
            id ?? Guid.CreateVersion7(), order, minimumRegisteredUsers,
            minimumGlobalVotes, minimumItemVotes, now);
    }

    public void Update(
        int order, int minimumRegisteredUsers, int minimumGlobalVotes,
        int minimumItemVotes, DateTimeOffset now)
    {
        Validate(order, minimumRegisteredUsers, minimumGlobalVotes, minimumItemVotes);
        Order = order;
        MinimumRegisteredUsers = minimumRegisteredUsers;
        MinimumGlobalVotes = minimumGlobalVotes;
        MinimumItemVotes = minimumItemVotes;
        UpdatedAt = now;
    }

    private static void Validate(
        int order, int minimumRegisteredUsers, int minimumGlobalVotes, int minimumItemVotes)
    {
        if (order is < 1 or > 5)
            throw new DomainException("Tier order must be between 1 and 5.");
        if (minimumRegisteredUsers < 0 || minimumGlobalVotes < 0)
            throw new DomainException("Global thresholds cannot be negative.");
        if (minimumItemVotes is < 1 or > 10)
            throw new DomainException("Minimum item votes must be between 1 and 10.");
    }
}
