using Savanna.AnimalsBase.Factories;
using System.Reflection;

namespace Savanna.Core.Plugins;

public sealed record RejectedPlugin(string Name, string Reason);

public sealed record PluginCatalogResult(IReadOnlyList<Type> FactoryTypes, IReadOnlyList<RejectedPlugin> Rejected);

public static class PluginCatalog
{
    public static PluginCatalogResult Load(string pluginsDirectory)
    {
        var factoryTypes = new List<Type>();
        var rejected = new List<RejectedPlugin>();

        pluginsDirectory = Path.GetFullPath(pluginsDirectory);

        if (!Directory.Exists(pluginsDirectory))
            return new PluginCatalogResult(factoryTypes, rejected);

        var pluginFolders = Directory.GetDirectories(pluginsDirectory).Order(StringComparer.OrdinalIgnoreCase);

        foreach (var folder in pluginFolders)
        {
            var name = Path.GetFileName(folder);

            if (TryLoadFactoryTypes(folder, name, out var found, out var reason))
                factoryTypes.AddRange(found);
            else
                rejected.Add(new RejectedPlugin(name, reason));
        }

        return new PluginCatalogResult(factoryTypes, rejected);
    }

    private static bool TryLoadFactoryTypes(string folder, string name, out Type[] factoryTypes, out string reason)
    {
        factoryTypes = [];
        var dllPath = Path.Combine(folder, name + ".dll");

        if (!File.Exists(dllPath))
        {
            reason = $"Expected {name}.dll in {folder}";
            return false;
        }

        Assembly assembly;
        try
        {
            assembly = new PluginLoadContext(dllPath).LoadFromAssemblyPath(dllPath);
        }
        catch (Exception exception) when (exception is BadImageFormatException or FileLoadException)
        {
            reason = $"{name}.dll could not be loaded: {exception.Message}";
            return false;
        }

        Type[] types;
        try
        {
            types = assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException exception)
        {
            var firstError = exception.LoaderExceptions.FirstOrDefault(static error => error is not null);
            reason = $"Types in {name}.dll could not be loaded: {firstError?.Message ?? exception.Message}";
            return false;
        }

        factoryTypes = types.Where(IsAnimalFactory).ToArray();

        if (factoryTypes.Length == 0)
        {
            var publicTypes = types.Where(static type => type.IsVisible).Select(static type => type.FullName).ToArray();
            var contents = publicTypes.Length == 0 ? "no public types" : string.Join(", ", publicTypes);
            reason = $"No public non-abstract {nameof(AnimalFactoryBase)} found; it contains {contents}";
            return false;
        }

        reason = string.Empty;
        return true;
    }

    private static bool IsAnimalFactory(Type type) =>
        type is { IsClass: true, IsAbstract: false, IsVisible: true } && type.IsAssignableTo(typeof(AnimalFactoryBase));
}
