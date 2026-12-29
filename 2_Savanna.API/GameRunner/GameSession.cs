using Savanna.AnimalsBase.Models;
using Savanna.Core.Interfaces;
using Savanna.Core.Services;

namespace Savanna.API.GameRunner;

// One running game held in server memory. The game loop ticks it while hub calls change it,
// so every access goes through the same lock
public sealed class GameSession : IDisposable
{
    private readonly Lock _gate = new();
    private readonly IServiceScope _scope;
    private readonly GameEngine _engine;

    public Guid Id { get; }
    public long Iteration { get; private set; }
    public bool IsRunning { get; private set; }

    // A loaded game keeps the ID of its save, so saving it again updates that save
    public GameSession(IServiceScope scope, Guid id)
    {
        Id = id;
        _scope = scope;
        _engine = scope.ServiceProvider.GetRequiredService<GameEngine>();
    }

    public void Start()
    {
        lock (_gate)
            IsRunning = true;
    }

    public void Pause()
    {
        lock (_gate)
            IsRunning = false;
    }

    // Returns false when the field has no free cell left
    public bool TryAddAnimal(SpeciesId species)
    {
        lock (_gate)
            return _engine.TryAddAnimal(species);
    }

    // Advances the game by one tick; a paused game does not move and returns false
    public bool TryTick(TimeSpan elapsed)
    {
        lock (_gate)
        {
            if (!IsRunning)
                return false;

            _engine.Tick(elapsed);
            Iteration++;
            return true;
        }
    }

    public GameSnapshot Snapshot()
    {
        lock (_gate)
        {
            var world = _engine.World.Snapshot();
            var animals = world.Animals
                .Select(static animal => new AnimalSnapshot(animal.Id, animal.Species.Value, animal.Position.x, animal.Position.y, animal.Health))
                .ToArray();

            return new GameSnapshot(Id, world.Width, world.Height, Iteration, IsRunning, animals);
        }
    }

    public void Dispose() => _scope.Dispose();
}
