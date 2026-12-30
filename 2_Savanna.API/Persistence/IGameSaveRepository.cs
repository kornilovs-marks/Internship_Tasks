using Savanna.API.Persistence.Entities;

namespace Savanna.API.Persistence;

public interface IGameSaveRepository
{
    Task<List<GameSaveSummary>> ListAsync(string userId, CancellationToken cancellationToken = default);

    Task<GameSave?> GetAsync(string userId, Guid saveId, CancellationToken cancellationToken = default);

    Task<GameSaveSummary> SaveAsync(string userId, GameSaveData save, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(string userId, Guid saveId, CancellationToken cancellationToken = default);
}

public sealed record GameSaveData(
    Guid Id,
    string? Name,
    long Iteration,
    string StateJson,
    int StateVersion,
    IReadOnlyDictionary<string, int> AnimalCounts);

public sealed record GameSaveSummary(
    Guid Id,
    string Name,
    long Iteration,
    DateTime UpdatedAt,
    IReadOnlyDictionary<string, int> AnimalCounts);
