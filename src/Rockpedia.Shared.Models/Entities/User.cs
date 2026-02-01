using Rockpedia.Shared.Models.Enums;

namespace Rockpedia.Shared.Models.Entities;

public class User
{
    public Guid Id { get; set; }
    public string? Email { get; set; }
    public string? DisplayName { get; set; }
    public Role Role { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }

    // Navigation properties
    public virtual ICollection<Rating> Ratings { get; set; } = new List<Rating>();
    public virtual ICollection<UserCollection> UserCollections { get; set; } = new List<UserCollection>();
}
