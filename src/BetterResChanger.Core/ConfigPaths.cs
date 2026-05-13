namespace BetterResChanger.Core;

public static class ConfigPaths
{
    public static string AppFolder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BetterResChanger");

    public static string ConfigFile => Path.Combine(AppFolder, "config.json");

    /// <summary>Older product folder; <see cref="ConfigRepository"/> migrates config.json once if the new path is empty.</summary>
    public static string LegacyAppFolder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CsResChanger");

    public static string LegacyConfigFile => Path.Combine(LegacyAppFolder, "config.json");
}
