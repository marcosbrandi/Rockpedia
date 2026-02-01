namespace Rockpedia.Shared.Models.Entities;

public class TitleSong
{
    public Guid TitleId { get; set; }
    public Guid SongId { get; set; }
    public int TrackNumber { get; set; }
    public string? Notes { get; set; }

    // Navigation properties
    public virtual Title Title { get; set; } = null!;
    public virtual Song Song { get; set; } = null!;
}
