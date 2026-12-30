using Microsoft.AspNetCore.SignalR;
using Savanna.API.GameRunner;
using Savanna.AnimalsBase.Models;
using Savanna.Core.Services;

namespace Savanna.API.GameHub;

public sealed class GameHub(GameSessionManager sessions, SpeciesRegistry species) : Hub
{
    private const string GameIdKey = "gameId";

    // Starts a new empty game
    public Task<GameSnapshot> CreateGame() => SwitchToAsync(sessions.Start());

    // Joins an existing game by its ID
    public Task<GameSnapshot> JoinGame(Guid gameId)
    {
        var session = sessions.Get(gameId) ?? throw new HubException("That game is not running anymore.");
        return SwitchToAsync(session);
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
        if (CurrentGameId is { } gameId)
            StopIfOwned(gameId);

        return base.OnDisconnectedAsync(exception);
    }

    private Guid? CurrentGameId => Context.Items.TryGetValue(GameIdKey, out var value) ? value as Guid? : null;

    private GameSession CurrentGame() =>
        CurrentGameId is { } gameId && sessions.Get(gameId) is { } session && session.IsOwnedBy(Context.ConnectionId)
            ? session
            : throw new HubException("No game is running. Call CreateGame first.");

    // Claims the new game before leaving the previous one, so a refused join keeps the current game running
    private async Task<GameSnapshot> SwitchToAsync(GameSession session)
    {
        if (!session.TryClaim(Context.ConnectionId))
            throw new HubException("That game belongs to another player.");

        if (CurrentGameId is { } previousId && previousId != session.Id)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, GameBroadcaster.GroupFor(previousId));
            StopIfOwned(previousId);
        }

        Context.Items[GameIdKey] = session.Id;
        await Groups.AddToGroupAsync(Context.ConnectionId, GameBroadcaster.GroupFor(session.Id));
        return session.Snapshot();
    }

    // Loading the same save in another tab replaces the game under the same ID; that new game is not ours to stop
    private void StopIfOwned(Guid gameId)
    {
        if (sessions.Get(gameId) is { } session && session.IsOwnedBy(Context.ConnectionId))
            sessions.Stop(gameId);
    }
}
