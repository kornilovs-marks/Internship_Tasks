namespace Savanna.Core.Plugins;

public class PluginOptions
{
    public const string SectionName = "Plugins";

    public string Directory { get; init; } = "plugins";

    public string ResolveDirectory() => Path.GetFullPath(Directory, AppContext.BaseDirectory);

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Directory))
            throw new ArgumentException("Plugin directory must not be empty", nameof(Directory));
    }
}
