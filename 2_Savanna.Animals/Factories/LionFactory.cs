using Savanna.Animals.Behaviors;
using Savanna.AnimalsBase.Factories;
using Savanna.AnimalsBase.Interfaces;
using Savanna.AnimalsBase.Models;
using Savanna.Animals.Configuration;
namespace Savanna.Animals.Factories;

public class LionFactory(Random random) : AnimalFactoryBase
{
    public static readonly SpeciesId Id = new("Lion");

    public override SpeciesDescriptor Species { get; } = new(
        Id, "Lion", "🦁", 'L',
        Constants.LionSpeed, Constants.LionVisionRange, Constants.LionHealth,
        new HashSet<SpeciesId> { AntelopeFactory.Id });

    public override IAnimalBehavior CreateBehavior() => new LionBehavior(random);
}
