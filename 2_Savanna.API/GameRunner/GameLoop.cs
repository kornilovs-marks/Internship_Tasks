using Savanna.API.GameHub;
using Savanna.Core.Configuration;

namespace Savanna.API.GameRunner;

// Keeps the browser in step with game time: every tick it advances each running game and sends the new state to its players
public sealed class GameLoop(GameSessionManager sessions, GameBroadcaster broadcaster, GameOptions options, ILogger<GameLoop> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var tick = TimeSpan.FromMilliseconds(options.TickMilliseconds);
        using var timer = new PeriodicTimer(tick);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                foreach (var session in sessions.All)
                    await TickAsync(session, tick, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The server is shutting down
        }
    }

    // A game that fails is paused, so one broken game cannot stop the others
    private async Task TickAsync(GameSession session, TimeSpan tick, CancellationToken stoppingToken)
    {
        try
        {
            if (session.TryTick(tick))
                await broadcaster.SendSnapshotAsync(session.Snapshot(), stoppingToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            session.Pause();
            logger.LogError(exception, "Game {GameId} failed and was paused", session.Id);
        }
    }
}
