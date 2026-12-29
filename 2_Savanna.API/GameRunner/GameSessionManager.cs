using System.Collections.Concurrent;
using Savanna.API.Persistence;

namespace Savanna.API.GameRunner;

// Keeps every running game in memory
public sealed class GameSessionManager(IServiceScopeFactory scopes)
{
    private readonly ConcurrentDictionary<Guid, GameSession> _games = new();

    public IEnumerable<GameSession> All => _games.Values;

    public GameSession Start() => Add(new GameSession(scopes.CreateScope(), Guid.NewGuid()));

    public GameSession Restore(Guid gameId, string stateJson)
    {
        var state = GameStateSerializer.Deserialize(stateJson);
        Stop(gameId);

        var session = new GameSession(scopes.CreateScope(), gameId);
        session.Load(state);
        return Add(session);
    }

    public GameSession? Get(Guid gameId) => _games.GetValueOrDefault(gameId);

    public void Stop(Guid gameId)
    {
        if (_games.TryRemove(gameId, out var session))
            session.Dispose();
    }

    private GameSession Add(GameSession session)
    {
        _games[session.Id] = session;
        return session;
    }
}
