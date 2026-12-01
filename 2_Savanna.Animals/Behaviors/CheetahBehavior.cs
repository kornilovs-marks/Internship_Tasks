using Savanna.AnimalsBase.Behaviors;
using Savanna.AnimalsBase.Interfaces;
using Savanna.AnimalsBase.Models;

namespace Savanna.Animals.Behaviors;

public class CheetahBehavior(Random random) : IAnimalBehavior
{
    public AnimalActions ChooseAction(AnimalView animal, IWorldView world)
    {
        var food = world.FindNearby(animal.Position, animal.VisionRange)
            .Where(other => other.Id != animal.Id && world.CanEat(animal.Species, other.Species))
            .OrderBy(other => other.Health)
            .ThenBy(other => animal.Position.DistanceTo(other.Position))
            .FirstOrDefault();

        if (food.Id == Guid.Empty)
            return new AnimalActions(DirectionChoices.Wander(animal.Position, world, random));

        if (food.Position == animal.Position)
            return new AnimalActions(default, food.Id);

        var direction = DirectionChoices.TowardOrAway(animal.Position, food.Position, world, random, away: false);
        return new AnimalActions(direction, food.Id);
    }
}
