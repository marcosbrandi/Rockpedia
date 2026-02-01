namespace Rockpedia.Shared.Models.Entities;

public class Track : BaseEntity
{
    public Guid ReleaseId { get; set; }
    public Guid SongId { get; set; }
    public int? TrackNumber { get; set; }
    public string? Notes { get; set; }

    // Navigation properties
    public virtual Release Release { get; set; } = null!;
    public virtual Song Song { get; set; } = null!;
}
