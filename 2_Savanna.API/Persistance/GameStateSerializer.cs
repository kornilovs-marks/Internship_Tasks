using Savanna.API.GameRunner;
using System.Text.Json;

namespace Savanna.API.Persistence;

// Turns a running game into StateJson and back. The SQLite repository (next step) stores this string
public static class GameStateSerializer
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static string Serialize(GameSnapshot snapshot)
    {
        var animals = snapshot.Animals
            .Select(static animal => new SavedAnimal(animal.Species, animal.X, animal.Y, animal.Health, animal.Age, animal.OffspringCount))
            .ToArray();

        var state = new GameState(GameState.CurrentVersion, snapshot.Width, snapshot.Height, snapshot.Iteration, animals);
        return JsonSerializer.Serialize(state, JsonOptions);
    }

    public static GameState Deserialize(string stateJson)
    {
        var state = JsonSerializer.Deserialize<GameState>(stateJson, JsonOptions)
            ?? throw new JsonException("The saved game is empty.");

        if (state.Version != GameState.CurrentVersion)
            throw new NotSupportedException($"Saved game version {state.Version} is not supported.");

        return state;
    }
}
