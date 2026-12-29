namespace Savanna.API.Persistence.Entities;

public sealed class SaveAnimalCount
{
    public const int SpeciesIdMaxLength = 100;
    public Guid SaveId { get; set; }
    public required string SpeciesId { get; set; }
    public int Count { get; set; }
    public GameSave? Save { get; set; }
}
