namespace Rockpedia.Shared.Models.Entities;

public class Rating
{
    public Guid Id { get; set; }
    public Guid ReleaseId { get; set; }
    public Guid UserId { get; set; }
    public int Score { get; set; }
    public string? Review { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation properties
    public virtual Release Release { get; set; } = null!;
    public virtual User User { get; set; } = null!;
}
