using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Savanna.AnimalsBase.Factories;
using Savanna.AnimalsBase.Models;
using Savanna.Console.Services;
using Savanna.Core.Configuration;
using Savanna.Core.Interfaces;
using Savanna.Core.Models;
using Savanna.Core.Plugins;
using Savanna.Core.Services;
using System.Diagnostics;

if (System.Console.IsInputRedirected)
{
    System.Console.Error.WriteLine("Savanna requires an interactive terminal for keyboard input.");
    return 1;
}

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});

builder.Logging.ClearProviders();
builder.Logging.AddDebug();

builder.Services.AddOptions<GameOptions>()
    .BindConfiguration("Game")
    .ValidateOnStart();
builder.Services.AddSingleton<IValidateOptions<GameOptions>, GameOptionsValidator>();
builder.Services.AddSingleton(static provider => provider.GetRequiredService<IOptions<GameOptions>>().Value);

var pluginOptions = builder.Configuration.GetSection(PluginOptions.SectionName).Get<PluginOptions>() ?? new PluginOptions();
pluginOptions.Validate();
var plugins = PluginCatalog.Load(pluginOptions.ResolveDirectory());

foreach (var factoryType in plugins.FactoryTypes)
    builder.Services.AddSingleton(typeof(AnimalFactoryBase), factoryType);

builder.Services.AddSingleton<Random>();
builder.Services.AddSingleton<SpeciesRegistry>();
builder.Services.AddSingleton<IAnimalFactory, AnimalFactory>();
builder.Services.AddSingleton<GameWorld>();
builder.Services.AddSingleton<AnimalMovement>();
builder.Services.AddSingleton<AnimalBirth>();
builder.Services.AddSingleton<GameEngine>();
builder.Services.AddSingleton<ConsoleInputService>();
builder.Services.AddSingleton<ConsoleRenderer>();

using var host = builder.Build();

var logger = host.Services.GetRequiredService<ILogger<Program>>();
foreach (var plugin in plugins.Rejected)
    logger.LogWarning("Plugin {Plugin} skipped: {Reason}", plugin.Name, plugin.Reason);
logger.LogInformation("Found {Count} animal factories in {Directory}", plugins.FactoryTypes.Count, pluginOptions.ResolveDirectory());

if (host.Services.GetRequiredService<SpeciesRegistry>().All.Count == 0)
{
    System.Console.Error.WriteLine($"No animals found in {pluginOptions.ResolveDirectory()}. Skipped plugins are listed in the Debug output.");
    return 1;
}

await host.StartAsync();

var options = host.Services.GetRequiredService<GameOptions>();
var engine = host.Services.GetRequiredService<GameEngine>();
var renderer = host.Services.GetRequiredService<ConsoleRenderer>();
var input = host.Services.GetRequiredService<ConsoleInputService>();
var stopping = host.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping;

var tick = TimeSpan.FromMilliseconds(options.TickMilliseconds);
var clock = Stopwatch.StartNew();
var previous = clock.Elapsed;
var accumulated = TimeSpan.Zero;
var running = true;

try
{
    System.Console.OutputEncoding = System.Text.Encoding.UTF8;
    System.Console.CursorVisible = false;
    System.Console.Clear();
    renderer.Render(engine.World.Snapshot());

    while (running && !stopping.IsCancellationRequested)
    {
        foreach (var command in input.ReadAvailable())
        {
            switch (command.Type)
            {
                case GameCommandType.AddAnimal:
                    engine.TryAddAnimal(command.Species!.Value);
                    renderer.Render(engine.World.Snapshot());
                    break;
                case GameCommandType.Quit:
                    running = false;
                    break;
            }
        }

        if (!running)
            break;

        var now = clock.Elapsed;
        accumulated += now - previous;
        previous = now;

        var updated = false;
        while (accumulated >= tick)
        {
            engine.Tick(tick);
            accumulated -= tick;
            updated = true;
        }

        if (updated)
            renderer.Render(engine.World.Snapshot());
    }
}
finally
{
    System.Console.CursorVisible = true;
    System.Console.WriteLine("Game over.");
}

await host.StopAsync();
return 0;