using System.Text.Json;
using FluentAssertions;
using Savanna.API.GameRunner;
using Savanna.API.Persistence;

namespace xUnit.Tests.Savanna.Web;

// StateJson is what the database keeps, so a save must come back exactly as it was written
[Trait("Category", "Persistence")]
public class GameStateSerializerTests
{
    [Fact]
    public void Deserialize_WhenStateWasSerialized_ShouldRestoreFieldIterationAndAnimals()
    {
        // Arrange
        var snapshot = new GameSnapshot(Guid.NewGuid(), 8, 6, 42, true,
        [
            new AnimalSnapshot(Guid.NewGuid(), "Lion", 1, 2, 12.5, 20, 7, 1),
            new AnimalSnapshot(Guid.NewGuid(), "Antelope", 3, 4, 9, 15, 3, 0)
        ]);

        // Act
        GameState state = GameStateSerializer.Deserialize(GameStateSerializer.Serialize(snapshot));

        // Assert
        state.Version.Should().Be(GameState.CurrentVersion);
        state.Width.Should().Be(snapshot.Width);
        state.Height.Should().Be(snapshot.Height);
        state.Iteration.Should().Be(snapshot.Iteration);
        state.Animals.Should().Equal(
            new SavedAnimal("Lion", 1, 2, 12.5, 7, 1),
            new SavedAnimal("Antelope", 3, 4, 9, 3, 0));
    }

    [Theory]
    [InlineData("""{"version":2,"width":5,"height":5,"iteration":0,"animals":[]}""", typeof(NotSupportedException))]
    [InlineData("null", typeof(JsonException))]
    [InlineData("not json", typeof(JsonException))]
    public void Deserialize_WhenStateIsUnreadable_ShouldThrow(string stateJson, Type expectedException)
    {
        // Arrange
        Action act = () => GameStateSerializer.Deserialize(stateJson);

        // Act
        Exception? thrown = Record.Exception(act);

        // Assert
        thrown.Should().BeAssignableTo(expectedException);
    }
}
