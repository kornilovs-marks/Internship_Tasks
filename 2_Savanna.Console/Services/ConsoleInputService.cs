using Savanna.AnimalsBase.Models;
using Savanna.Core.Services;

namespace Savanna.Console.Services;

public class ConsoleInputService(SpeciesRegistry species)
{
    private const char QuitKey = 'Q';

    private readonly IReadOnlyDictionary<char, SpeciesId> _addKeys =
        species.All.ToDictionary(static descriptor => char.ToUpperInvariant(descriptor.Key), static descriptor => descriptor.Id);

    public IEnumerable<GameCommand> ReadAvailable()
    {
        while (System.Console.KeyAvailable)
        {
            var key = char.ToUpperInvariant(System.Console.ReadKey(intercept: true).KeyChar);

            if (key == QuitKey)
                yield return new GameCommand(GameCommandType.Quit);
            else if (_addKeys.TryGetValue(key, out var id))
                yield return new GameCommand(GameCommandType.AddAnimal, id);
        }
    }
}
