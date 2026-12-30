using Microsoft.Extensions.DependencyInjection;
using Savanna.AnimalsBase.Factories;
using Savanna.Core.Configuration;
using Savanna.Core.Interfaces;
using Savanna.Core.Models;
using Savanna.Core.Services;
using xUnit.Tests.Savanna.TestDoubles;

namespace xUnit.Tests.Savanna.Web.TestDoubles;

// The same registrations as Program.cs, with the test species instead of the plugin folder
public static class TestGameServices
{
    public static ServiceProvider Create(int width = 5, int height = 5)
    {
        var services = new ServiceCollection();

        services.AddSingleton(new GameOptions { FieldWidth = width, FieldHeight = height });
        services.AddSingleton<AnimalFactoryBase>(new StubFactory(TestSpecies.Prey()));
        services.AddSingleton<AnimalFactoryBase>(new StubFactory(TestSpecies.Predator()));
        services.AddSingleton(new Random());
        services.AddSingleton<SpeciesRegistry>();
        services.AddSingleton<IAnimalFactory, AnimalFactory>();

        services.AddScoped<GameWorld>();
        services.AddScoped<AnimalMovement>();
        services.AddScoped<AnimalBirth>();
        services.AddScoped<GameEngine>();

        return services.BuildServiceProvider();
    }
}
