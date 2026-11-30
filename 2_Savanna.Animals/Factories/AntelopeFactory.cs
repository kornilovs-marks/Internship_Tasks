using Savanna.Animals.Behaviors;
using Savanna.AnimalsBase.Factories;
using Savanna.AnimalsBase.Interfaces;
using Savanna.AnimalsBase.Models;
using Savanna.Animals.Configuration;

namespace Savanna.Animals.Factories;

public class AntelopeFactory(Random random) : AnimalFactoryBase
{
    public static readonly SpeciesId Id = new("Antelope");
    public override SpeciesDescriptor Species { get; } = new(
        Id, "Antelope", "🦌", 'A',
        Constants.AntelopeSpeed, Constants.AntelopeVisionRange, Constants.AntelopeHealth,
        new HashSet<SpeciesId>());

    public override IAnimalBehavior CreateBehavior() => new AntelopeBehavior(random);
}
