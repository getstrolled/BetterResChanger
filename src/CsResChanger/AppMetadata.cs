namespace BetterResChanger;

/// <summary>User-facing release label; bump on major product changes.</summary>
public static class AppMetadata
{
    /// <summary>Semantic-ish display string (shown in the UI footer).</summary>
    public const string Version = "1.11";

    public static string DisplayVersion => "v" + Version;
}
