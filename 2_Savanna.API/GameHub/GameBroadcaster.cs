using Microsoft.AspNetCore.SignalR;
using Savanna.API.GameRunner;

namespace Savanna.API.GameHub;

public sealed class GameBroadcaster(IHubContext<GameHub> hub)
{
    // Name of the client-side handler: connection.on('snapshot', ...)
    public const string SnapshotMessage = "snapshot";

    public static string GroupFor(Guid gameId) => $"game-{gameId}";

    public Task SendSnapshotAsync(GameSnapshot snapshot, CancellationToken cancellationToken = default) =>
        hub.Clients.Group(GroupFor(snapshot.GameId)).SendAsync(SnapshotMessage, snapshot, cancellationToken);
}
