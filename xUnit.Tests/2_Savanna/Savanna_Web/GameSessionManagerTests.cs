using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Savanna.API.GameRunner;
using Savanna.API.Persistence;
using xUnit.Tests.Savanna.TestDoubles;
using xUnit.Tests.Savanna.Web.TestDoubles;

namespace xUnit.Tests.Savanna.Web;

// Loading a save runs it under the save's ID, so loading it again must replace the running copy instead of adding a second one
[Trait("Category", "GameRunner")]
public class GameSessionManagerTests
{
    [Fact]
    public void Restore_WhenGameWithSameIdIsRunning_ShouldReplaceItWithTheSavedState()
    {
        // Arrange
        long savedIteration = 30;
        var gameId = Guid.NewGuid();

        var manager = new GameSessionManager(TestGameServices.Create().GetRequiredService<IServiceScopeFactory>());
        var snapshot = new GameSnapshot(gameId, 5, 5, savedIteration, false,
            [new AnimalSnapshot(Guid.NewGuid(), TestSpecies.PreyId.Value, 2, 3, 10, 20, 4, 0)]);
        string stateJson = GameStateSerializer.Serialize(snapshot);

        GameSession first = manager.Restore(gameId, stateJson);
        first.Start();

        // Act
        GameSession second = manager.Restore(gameId, stateJson);

        // Assert
        second.Should().NotBeSameAs(first);
        manager.Get(gameId).Should().BeSameAs(second);
        manager.All.Should().ContainSingle();

        GameSnapshot restored = second.Snapshot();
        restored.GameId.Should().Be(gameId);
        restored.Iteration.Should().Be(savedIteration);
        restored.IsRunning.Should().BeFalse();
        restored.Animals.Should().ContainSingle();
    }
}
