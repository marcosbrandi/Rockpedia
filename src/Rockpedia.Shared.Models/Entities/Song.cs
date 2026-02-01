namespace Rockpedia.Shared.Models.Entities;

public class Song : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public int? DurationSeconds { get; set; }

    // Navigation properties
    public virtual ICollection<TitleSong> TitleSongs { get; set; } = new List<TitleSong>();
    public virtual ICollection<Track> Tracks { get; set; } = new List<Track>();
}
