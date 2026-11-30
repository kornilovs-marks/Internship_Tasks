using Savanna.AnimalsBase.Factories;

namespace Savanna.Core.Plugins;

public record RejectedPlugin(string Name, string Reason);

public record PluginCatalogResult(IReadOnlyList<Type> FactoryTypes, IReadOnlyList<RejectedPlugin> Rejected);

public static class PluginCatalog
{
    public static PluginCatalogResult Load(string pluginsDirectory)
    {
        var factoryTypes = new List<Type>();
        var rejected = new List<RejectedPlugin>();

        if (!Directory.Exists(pluginsDirectory))
            return new PluginCatalogResult(factoryTypes, rejected);

        var pluginFolders = Directory.GetDirectories(pluginsDirectory).Order(StringComparer.OrdinalIgnoreCase);

        foreach (var folder in pluginFolders)
        {
            var name = Path.GetFileName(folder);
            var dllPath = Path.Combine(folder, name + ".dll");

            if (!File.Exists(dllPath))
            {
                rejected.Add(new RejectedPlugin(name, $"Expected {name}.dll in {folder}"));
                continue;
            }

            var assembly = new PluginLoadContext(dllPath).LoadFromAssemblyPath(dllPath);

            factoryTypes.AddRange(assembly.GetTypes().Where(IsAnimalFactory));
        }

        return new PluginCatalogResult(factoryTypes, rejected);
    }

    private static bool IsAnimalFactory(Type type) =>
        type is { IsClass: true, IsAbstract: false, IsVisible: true } && type.IsAssignableTo(typeof(AnimalFactoryBase));
}
