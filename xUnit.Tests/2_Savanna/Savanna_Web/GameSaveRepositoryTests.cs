using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Savanna.API.Persistence;

namespace xUnit.Tests.Savanna.Web;

// Runs against an in-memory SQLite database, so the real keys, foreign keys and unique indexes apply.
// Every repository call gets a new DbContext, like one HTTP request does in the API
[Trait("Category", "Persistence")]
public class GameSaveRepositoryTests : IDisposable
{
    private const string FirstUser = "user-1";
    private const string SecondUser = "user-2";

    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public GameSaveRepositoryTests()
    {
        _connection.Open();

        using SavannaDbContext db = CreateContext();
        db.Database.EnsureCreated();
        db.Users.AddRange(CreateUser(FirstUser), CreateUser(SecondUser));
        db.SaveChanges();
    }

    [Fact]
    public async Task SaveAsync_WhenSameGameIsSavedAgain_ShouldUpdateItsSaveAndCounts()
    {
        // Arrange
        var gameId = Guid.NewGuid();
        long laterIteration = 25;

        await CreateRepository().SaveAsync(FirstUser, CreateSaveData(gameId, 10, new() { ["Lion"] = 2, ["Antelope"] = 5 }));

        // Act
        await CreateRepository().SaveAsync(FirstUser, CreateSaveData(gameId, laterIteration, new() { ["Lion"] = 3, ["Antelope"] = 0 }));

        // Assert
        List<GameSaveSummary> saves = await CreateRepository().ListAsync(FirstUser);

        GameSaveSummary save = saves.Should().ContainSingle().Subject;
        save.Id.Should().Be(gameId);
        save.Iteration.Should().Be(laterIteration);
        save.AnimalCounts.Should().Equal(new Dictionary<string, int> { ["Lion"] = 3 });
    }

    [Fact]
    public async Task GetListAndDelete_WhenSaveBelongsToAnotherUser_ShouldNotSeeOrDeleteIt()
    {
        // Arrange
        var gameId = Guid.NewGuid();
        await CreateRepository().SaveAsync(FirstUser, CreateSaveData(gameId, 10, new() { ["Lion"] = 1 }));

        // Act
        var found = await CreateRepository().GetAsync(SecondUser, gameId);
        List<GameSaveSummary> listed = await CreateRepository().ListAsync(SecondUser);
        bool deleted = await CreateRepository().DeleteAsync(SecondUser, gameId);

        // Assert
        found.Should().BeNull();
        listed.Should().BeEmpty();
        deleted.Should().BeFalse();
        (await CreateRepository().GetAsync(FirstUser, gameId)).Should().NotBeNull();
    }

    [Fact]
    public async Task SaveAsync_WhenAnotherUserAlreadySavedSameGameId_ShouldKeepBothSaves()
    {
        // Arrange
        var gameId = Guid.NewGuid();
        await CreateRepository().SaveAsync(FirstUser, CreateSaveData(gameId, 10, new() { ["Lion"] = 1 }));

        // Act
        Func<Task> act = () => CreateRepository().SaveAsync(SecondUser, CreateSaveData(gameId, 20, new() { ["Antelope"] = 2 }));

        // Assert
        await act.Should().NotThrowAsync();
        (await CreateRepository().ListAsync(FirstUser)).Should().ContainSingle();
        (await CreateRepository().ListAsync(SecondUser)).Should().ContainSingle();
    }

    public void Dispose() => _connection.Dispose();

    // Initialize a context on the shared open connection; the in-memory database lives as long as the connection
    private SavannaDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<SavannaDbContext>().UseSqlite(_connection).Options);

    private GameSaveRepository CreateRepository() => new(CreateContext(), TimeProvider.System);

    // GameSaves.UserId is a foreign key to AspNetUsers, so every save needs a real user row
    private static IdentityUser CreateUser(string id) => new() { Id = id, UserName = $"{id}@test.com" };

    private static GameSaveData CreateSaveData(Guid gameId, long iteration, Dictionary<string, int> counts) =>
        new(gameId, null, iteration, "{}", 1, counts);
}
