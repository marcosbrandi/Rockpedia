namespace Rockpedia.Shared.Models.Entities;

public class Artist : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Country { get; set; }

    // Navigation properties
    public virtual ICollection<Title> Titles { get; set; } = new List<Title>();
}
