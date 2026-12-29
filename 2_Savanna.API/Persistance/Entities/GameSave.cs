using Microsoft.AspNetCore.Identity;

namespace Savanna.API.Persistence.Entities;

public sealed class GameSave
{
    public const int NameMaxLength = 100;
    public Guid Id { get; set; }
    public required string UserId { get; set; }
    public required string Name { get; set; }
    public long Iteration { get; set; }
    public required string StateJson { get; set; }
    public int StateVersion { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public IdentityUser? User { get; set; }
    public List<SaveAnimalCount> AnimalCounts { get; set; } = [];
}
