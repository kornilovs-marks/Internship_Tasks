using Savanna.AnimalsBase.Models;
using Savanna.API.Persistence;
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
    private string? _ownerConnectionId;

    public Guid Id { get; }
    public long Iteration { get; set; }
    public bool IsRunning { get; set; }
    public Guid? SaveId { get; set; }


    // A loaded game keeps the ID of its save, so saving it again updates that save
    public GameSession(IServiceScope scope, Guid id)
    {
        Id = id;
        _scope = scope;
        _engine = scope.ServiceProvider.GetRequiredService<GameEngine>();
    }

    // The first connection to claim a game owns it; returns false when another connection already does
    public bool TryClaim(string connectionId)
    {
        lock (_gate)
        {
            _ownerConnectionId ??= connectionId;
            return _ownerConnectionId == connectionId;
        }
    }

    public bool IsOwnedBy(string connectionId)
    {
        lock (_gate)
            return _ownerConnectionId == connectionId;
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
            var world = _engine.World;
            var animals = world.Animals
                .Select(static animal => new AnimalSnapshot(
                    animal.Id,
                    animal.SpeciesId.Value,
                    animal.Position.x,
                    animal.Position.y,
                    animal.Health,
                    animal.MaxHealth,
                    animal.Age,
                    animal.OffspringCount))
                .ToArray();

            return new GameSnapshot(Id, world.Width, world.Height, Iteration, IsRunning, animals);
        }
    }


    // Puts the animals of a saved game on the field; species that are no longer installed and positions outside the field are skipped
    public void Load(GameState state)
    {
        var factory = _scope.ServiceProvider.GetRequiredService<IAnimalFactory>();
        var species = _scope.ServiceProvider.GetRequiredService<SpeciesRegistry>();

        lock (_gate)
        {
            Iteration = state.Iteration;

            foreach (var saved in state.Animals)
            {
                var id = new SpeciesId(saved.Species);
                var position = new Position(saved.X, saved.Y);

                if (!species.TryGet(id, out _) || !_engine.World.Contains(position))
                    continue;

                var animal = factory.Create(id, position);
                animal.Health = Math.Clamp(saved.Health, 0, animal.MaxHealth);
                animal.Age = saved.Age;
                animal.OffspringCount = saved.OffspringCount;
                _engine.World.Add(animal);
            }
        }
    }

    public void Dispose() => _scope.Dispose();
}
