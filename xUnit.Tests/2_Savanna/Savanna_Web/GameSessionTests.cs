using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Savanna.API.GameRunner;
using Savanna.API.Persistence;
using xUnit.Tests.Savanna.TestDoubles;
using xUnit.Tests.Savanna.Web.TestDoubles;

namespace xUnit.Tests.Savanna.Web;

// One game held in server memory: ticking only while running, and loading a save back onto the field
[Trait("Category", "GameRunner")]
public class GameSessionTests
{
    private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(100);

    [Theory]
    [InlineData(false, false, 0)]
    [InlineData(true, true, 1)]
    public void TryTick_WhenRunningOrPaused_ShouldOnlyAdvanceRunningGame(bool isRunning, bool expectedTicked, long expectedIteration)
    {
        // Arrange
        using GameSession session = CreateSession();

        if (isRunning)
            session.Start();

        // Act
        bool ticked = session.TryTick(Tick);

        // Assert
        ticked.Should().Be(expectedTicked);
        session.Iteration.Should().Be(expectedIteration);
    }

    [Fact]
    public void Load_WhenStateHasUnknownSpeciesOrPositionsOutsideField_ShouldSkipThem()
    {
        // Arrange
        long iteration = 12;
        var kept = new SavedAnimal(TestSpecies.PreyId.Value, 1, 1, 10);

        var state = new GameState(GameState.CurrentVersion, 5, 5, iteration,
        [
            kept,
            new SavedAnimal("RemovedPlugin", 2, 2, 10),
            new SavedAnimal(TestSpecies.PredatorId.Value, 9, 9, 10)
        ]);

        using GameSession session = CreateSession();

        // Act
        session.Load(state);

        // Assert
        GameSnapshot snapshot = session.Snapshot();

        snapshot.Iteration.Should().Be(iteration);
        snapshot.Animals.Should().ContainSingle()
            .Which.Should().Match<AnimalSnapshot>(animal => animal.Species == kept.Species && animal.X == kept.X && animal.Y == kept.Y);
    }

    [Theory]
    [InlineData(-5, 0)]
    [InlineData(12.5, 12.5)]
    [InlineData(999, TestSpecies.DefaultHealth)]
    public void Load_WhenSavedHealthIsOutOfRange_ShouldClampItBetweenZeroAndMaxHealth(double savedHealth, double expectedHealth)
    {
        // Arrange
        var state = new GameState(GameState.CurrentVersion, 5, 5, 0,
            [new SavedAnimal(TestSpecies.PreyId.Value, 0, 0, savedHealth)]);

        using GameSession session = CreateSession();

        // Act
        session.Load(state);

        // Assert
        session.Snapshot().Animals.Should().ContainSingle()
            .Which.Health.Should().Be(expectedHealth);
    }

    // Initialize a session with its own DI scope, the way GameSessionManager creates them
    private static GameSession CreateSession() =>
        new(TestGameServices.Create().CreateScope(), Guid.NewGuid());
}
