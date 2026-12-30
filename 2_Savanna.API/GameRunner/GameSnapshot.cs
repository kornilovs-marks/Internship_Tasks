namespace Savanna.API.GameRunner;

public sealed record GameSnapshot(
    Guid GameId,
    int Width,
    int Height,
    long Iteration,
    bool IsRunning,
    IReadOnlyList<AnimalSnapshot> Animals);

public sealed record AnimalSnapshot(
    Guid Id,
    string Species,
    int X,
    int Y,
    double Health,
    double maxHealth,
    long Age,
    int OffspringCount);