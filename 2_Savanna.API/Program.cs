using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Savanna.AnimalsBase.Factories;
using Savanna.API.GameHub;
using Savanna.API.GameRunner;
using Savanna.API.Persistence;
using Savanna.Core.Configuration;
using Savanna.Core.Interfaces;
using Savanna.Core.Models;
using Savanna.Core.Plugins;
using Savanna.Core.Services;

var builder = WebApplication.CreateBuilder(args);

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

// Every GameSession owns a DI scope, so each game has its own world, engine and birth tracking
builder.Services.AddScoped<GameWorld>();
builder.Services.AddScoped<AnimalMovement>();
builder.Services.AddScoped<AnimalBirth>();
builder.Services.AddScoped<GameEngine>();

// SQLite file path comes from ConnectionStrings:Savanna; a relative path is resolved from the folder the API runs in
var connectionString = builder.Configuration.GetConnectionString("Savanna")
    ?? throw new InvalidOperationException("Connection string 'Savanna' is missing from appsettings.json.");
builder.Services.AddDbContext<SavannaDbContext>(options => options.UseSqlite(connectionString));

// ASP.NET Core Identity as JSON API endpoints (no Razor pages); users are stored in the AspNet* tables of SavannaDbContext.
// AddIdentityApiEndpoints signs in with a cookie or a bearer token and answers 401 instead of redirecting to a login page
builder.Services.AddAuthorization();
builder.Services.AddIdentityApiEndpoints<IdentityUser>()
    .AddEntityFrameworkStores<SavannaDbContext>();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IGameSaveRepository, GameSaveRepository>();

// Shared by all games. Random.Shared is thread-safe, so games ticking at the same time can use it
builder.Services.AddSingleton(Random.Shared);
builder.Services.AddSingleton<SpeciesRegistry>();
builder.Services.AddSingleton<IAnimalFactory, AnimalFactory>();

builder.Services.AddSingleton<GameSessionManager>();
builder.Services.AddSingleton<GameBroadcaster>();
builder.Services.AddHostedService<GameLoop>();

builder.Services.AddControllers();
builder.Services.AddSignalR();

var app = builder.Build();

foreach (var plugin in plugins.Rejected)
    app.Logger.LogWarning("Plugin {Plugin} skipped: {Reason}", plugin.Name, plugin.Reason);

var speciesCount = app.Services.GetRequiredService<SpeciesRegistry>().All.Count;
if (speciesCount == 0)
    app.Logger.LogError("No animals found in {Directory}; games will start with nothing to add", pluginOptions.ResolveDirectory());
else
    app.Logger.LogInformation("Loaded {Count} species from {Directory}", speciesCount, pluginOptions.ResolveDirectory());

// Creates db file with latest migration
using (var scope = app.Services.CreateScope())
{
    var database = scope.ServiceProvider.GetRequiredService<SavannaDbContext>().Database;
    await database.MigrateAsync();
    app.Logger.LogInformation("SQLite database {DataSource} is up to date", database.GetDbConnection().DataSource);
}

app.UseAuthentication();
app.UseAuthorization();

// default endpoint for authentification
app.MapGroup("/api/auth").MapIdentityApi<IdentityUser>();


app.MapControllers();
app.MapHub<GameHub>("/hubs/game");


app.Run();
