using Savanna.AnimalsBase.Behaviors;
using Savanna.AnimalsBase.Interfaces;
using Savanna.AnimalsBase.Models;

namespace Savanna.Animals.Behaviors;

public class AntelopeBehavior(Random random) : IAnimalBehavior
{
    // Flees from the nearest animal that can eat it, otherwise wanders
    public AnimalActions ChooseAction(AnimalView animal, IWorldView world)
    {
        var threat = world.FindNearby(animal.Position, animal.VisionRange)
            .Where(other => world.CanEat(other.Species, animal.Species))
            .OrderBy(other => animal.Position.DistanceTo(other.Position))
            .FirstOrDefault();

        var direction = threat.Id == Guid.Empty
            ? DirectionChoices.Wander(animal.Position, world, random)
            : DirectionChoices.TowardOrAway(animal.Position, threat.Position, world, random, away: true);

        return new AnimalActions(direction);
    }
}
