namespace Rockpedia.Shared.Models.Entities;

public class Title : BaseEntity
{
    public Guid ArtistId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int? Year { get; set; }
    public int? Month { get; set; }
    public int? Day { get; set; }
    public int[]? Genres { get; set; }

    // Navigation properties
    public virtual Artist Artist { get; set; } = null!;
    public virtual ICollection<TitleSong> TitleSongs { get; set; } = new List<TitleSong>();
    public virtual ICollection<Release> Releases { get; set; } = new List<Release>();
}
