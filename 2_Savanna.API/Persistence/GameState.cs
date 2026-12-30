namespace Savanna.API.Persistence;

public sealed record GameState(int Version, int Width, int Height, long Iteration, IReadOnlyList<SavedAnimal> Animals)
{
    public const int CurrentVersion = 1;
}

public sealed record SavedAnimal(string Species, int X, int Y, double Health, long Age = 0, int OffspringCount = 0);
