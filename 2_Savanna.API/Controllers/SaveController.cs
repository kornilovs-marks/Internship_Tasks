using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Savanna.API.GameRunner;
using Savanna.API.Persistence;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.Json;
using Savanna.API.Persistence.Entities;

namespace Savanna.API.Controllers;

[ApiController]
[Authorize]
[Route("api/saves")]
public sealed class SavesController(IGameSaveRepository saves, GameSessionManager sessions) : ControllerBase
{
    // GET /api/saves: the user's saves, newest first
    [HttpGet]
    public Task<List<GameSaveSummary>> List(CancellationToken cancellationToken) =>
        saves.ListAsync(CurrentUserId, cancellationToken);

    // POST /api/saves: saves the running game under its game ID (creates the save or updates it)
    [HttpPost]
    public async Task<ActionResult<GameSaveSummary>> Save(SaveGameRequest request, CancellationToken cancellationToken)
    {
        if (sessions.Get(request.GameId) is not { } session)
            return Problem("That game is not running anymore.", statusCode: StatusCodes.Status404NotFound);

        var snapshot = session.Snapshot();
        var counts = snapshot.Animals
            .GroupBy(static animal => animal.Species)
            .ToDictionary(static group => group.Key, static group => group.Count());

        var data = new GameSaveData(snapshot.GameId, request.Name, snapshot.Iteration,
            GameStateSerializer.Serialize(snapshot), GameState.CurrentVersion, counts);

        var summary = await saves.SaveAsync(CurrentUserId, data, cancellationToken);
        session.SaveId = summary.Id;
        return summary;
    }

    // POST /api/saves/{id}/load: starts the save as a new running game (paused) and returns its game ID
    // for GameHub.JoinGame. A save that belongs to another user is not found
    [HttpPost("{id:guid}/load")]
    public async Task<ActionResult<LoadGameResponse>> Load(Guid id, CancellationToken cancellationToken)
    {
        if (await saves.GetAsync(CurrentUserId, id, cancellationToken) is not { } save)
            return NotFound();

        try
        {
            var session = sessions.Restore(save.Id, save.StateJson);
            return new LoadGameResponse(session.Id);
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            return Problem($"This save cannot be loaded: {exception.Message}", statusCode: StatusCodes.Status422UnprocessableEntity);
        }
    }

    // DELETE /api/saves/{id}
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await saves.DeleteAsync(CurrentUserId, id, cancellationToken) ? NoContent() : NotFound();

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Signed-in user has no ID claim.");
}

public sealed record SaveGameRequest(Guid GameId, [StringLength(GameSave.NameMaxLength, MinimumLength = 1)] string? Name = null);

public sealed record LoadGameResponse(Guid GameId);
