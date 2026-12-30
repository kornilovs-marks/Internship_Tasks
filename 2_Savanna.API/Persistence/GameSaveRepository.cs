using Microsoft.EntityFrameworkCore;
using Savanna.API.Persistence.Entities;

namespace Savanna.API.Persistence;

public sealed class GameSaveRepository(SavannaDbContext db, TimeProvider clock) : IGameSaveRepository
{
    public async Task<List<GameSaveSummary>> ListAsync(string userId, CancellationToken cancellationToken = default)
    {
        var saves = await db.GameSaves
            .AsNoTracking()
            .Where(save => save.UserId == userId)
            .OrderByDescending(static save => save.UpdatedAt)
            .Select(static save => new
            {
                save.Id,
                save.Name,
                save.Iteration,
                save.UpdatedAt,
                Counts = save.AnimalCounts.Select(static count => new { count.SpeciesId, count.Count }).ToList()
            })
            .ToListAsync(cancellationToken);

        return saves
            .Select(static save => new GameSaveSummary(
                save.Id, save.Name, save.Iteration, save.UpdatedAt,
                save.Counts.ToDictionary(static count => count.SpeciesId, static count => count.Count)))
            .ToList();
    }

    public Task<GameSave?> GetAsync(string userId, Guid saveId, CancellationToken cancellationToken = default) =>
        db.GameSaves
            .AsNoTracking()
            .FirstOrDefaultAsync(save => save.UserId == userId && save.Id == saveId, cancellationToken);

    public async Task<GameSaveSummary> SaveAsync(string userId, GameSaveData data, CancellationToken cancellationToken = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;

        var save = await FindForUpdateAsync(userId, data, cancellationToken);
        if (save is null)
        {
            save = new GameSave
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Name = data.Name ?? $"Game {now:yyyy-MM-dd HH:mm:ss}",
                StateJson = data.StateJson,
                CreatedAt = now
            };
            db.GameSaves.Add(save);
        }

        save.Iteration = data.Iteration;
        save.StateJson = data.StateJson;
        save.StateVersion = data.StateVersion;
        save.UpdatedAt = now;
        ReplaceCounts(save, data.AnimalCounts);

        await db.SaveChangesAsync(cancellationToken);

        return new GameSaveSummary(save.Id, save.Name, save.Iteration, save.UpdatedAt,
            save.AnimalCounts.ToDictionary(static count => count.SpeciesId, static count => count.Count));
    }

    public async Task<bool> DeleteAsync(string userId, Guid saveId, CancellationToken cancellationToken = default)
    {
        // The count rows go with it (cascade delete)
        var deleted = await db.GameSaves
            .Where(save => save.UserId == userId && save.Id == saveId)
            .ExecuteDeleteAsync(cancellationToken);

        return deleted > 0;
    }

    private async Task<GameSave?> FindForUpdateAsync(string userId, GameSaveData data, CancellationToken cancellationToken)
    {
        var saves = db.GameSaves.Include(static save => save.AnimalCounts).Where(save => save.UserId == userId);

        return await saves.FirstOrDefaultAsync(save => save.Id == data.Id, cancellationToken)
            ?? (data.Name is null ? null : await saves.FirstOrDefaultAsync(save => save.Name == data.Name, cancellationToken));
    }

    private static void ReplaceCounts(GameSave save, IReadOnlyDictionary<string, int> counts)
    {
        save.AnimalCounts.RemoveAll(row => counts.GetValueOrDefault(row.SpeciesId) <= 0);

        foreach (var (speciesId, count) in counts.Where(static pair => pair.Value > 0))
        {
            var row = save.AnimalCounts.Find(existing => existing.SpeciesId == speciesId);
            if (row is null)
                save.AnimalCounts.Add(new SaveAnimalCount { SaveId = save.Id, SpeciesId = speciesId, Count = count });
            else
                row.Count = count;
        }
    }
}
