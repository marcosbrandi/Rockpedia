using Rockpedia.Shared.Models.Enums;

namespace Rockpedia.Shared.Models.Entities;

public class Release : BaseEntity
{
    public Guid TitleId { get; set; }
    public ReleaseType ReleaseType { get; set; }
    public int? Year { get; set; }
    public int? Month { get; set; }
    public int? Day { get; set; }
    public Format? Format { get; set; }
    public string? CoverPath { get; set; }
    public string? ThumbnailPath { get; set; }
    public string? Notes { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    // Navigation properties
    public virtual Title Title { get; set; } = null!;
    public virtual ICollection<Track> Tracks { get; set; } = new List<Track>();
    public virtual ICollection<Rating> Ratings { get; set; } = new List<Rating>();
    public virtual ICollection<UserCollection> UserCollections { get; set; } = new List<UserCollection>();
}
