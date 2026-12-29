using Microsoft.AspNetCore.SignalR;
using Savanna.API.GameRunner;
using Savanna.AnimalsBase.Models;
using Savanna.Core.Services;

namespace Savanna.API.GameHub;

public sealed class GameHub(GameSessionManager sessions, SpeciesRegistry species) : Hub
{
    private const string GameIdKey = "gameId";

    // Starts a new empty game for this connection and returns its first state
    public async Task<GameSnapshot> CreateGame()
    {
        StopCurrentGame();

        var session = sessions.Start();
        Context.Items[GameIdKey] = session.Id;
        await Groups.AddToGroupAsync(Context.ConnectionId, GameBroadcaster.GroupFor(session.Id));

        return session.Snapshot();
    }

    public async Task<GameSnapshot> JoinGame(Guid gameId)
    {
        var session = sessions.Get(gameId) ?? throw new HubException("That game is not running anymore.");

        if (Context.Items.TryGetValue(GameIdKey, out var value) && value is Guid currentId && currentId != gameId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, GameBroadcaster.GroupFor(currentId));
            sessions.Stop(currentId);
        }

        Context.Items[GameIdKey] = session.Id;
        await Groups.AddToGroupAsync(Context.ConnectionId, GameBroadcaster.GroupFor(session.Id));
        return session.Snapshot();
    }

    public GameSnapshot Start()
    {
        var session = CurrentGame();
        session.Start();
        return session.Snapshot();
    }

    public GameSnapshot Pause()
    {
        var session = CurrentGame();
        session.Pause();
        return session.Snapshot();
    }

    // Adds one animal on a random free cell; when the field is full nothing is added
    public GameSnapshot AddAnimal(string speciesId)
    {
        var id = new SpeciesId(speciesId);
        if (!species.TryGet(id, out _))
            throw new HubException($"Unknown species '{speciesId}'.");

        var session = CurrentGame();
        session.TryAddAnimal(id);
        return session.Snapshot();
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        StopCurrentGame();
        return base.OnDisconnectedAsync(exception);
    }

    private GameSession CurrentGame() =>
        Context.Items.TryGetValue(GameIdKey, out var value) && value is Guid gameId && sessions.Get(gameId) is { } session
            ? session
            : throw new HubException("No game is running. Call CreateGame first.");

    private void StopCurrentGame()
    {
        if (Context.Items.Remove(GameIdKey, out var value) && value is Guid gameId)
            sessions.Stop(gameId);
    }
}
