using Savanna.Animals.Behaviors;
using Savanna.Animals.Configuration;
using Savanna.AnimalsBase.Factories;
using Savanna.AnimalsBase.Interfaces;
using Savanna.AnimalsBase.Models;

namespace Savanna.Animals.Factories;

public class CheetahFactory(Random random) : AnimalFactoryBase
{
    public static readonly SpeciesId Id = new("Cheetah");

    public override SpeciesDescriptor Species { get; } = new(
        Id, "Cheetah", "🐆", 'C',
        Constants.CheetahSpeed, Constants.CheetahVisionRange, Constants.CheetahHealth,
        new HashSet<SpeciesId> { AntelopeFactory.Id });

    public override IAnimalBehavior CreateBehavior() => new CheetahBehavior(random);
}
