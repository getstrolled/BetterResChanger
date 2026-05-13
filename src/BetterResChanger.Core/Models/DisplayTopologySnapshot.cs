using System.Text.Json.Serialization;

namespace BetterResChanger.Core.Models;

/// <summary>
/// Opaque snapshot of active paths/modes from QueryDisplayConfig for persistence.
/// </summary>
public sealed class DisplayTopologySnapshot
{
    public int StructVersion { get; set; } = 1;

    public string PathsBlobBase64 { get; set; } = "";

    public string ModesBlobBase64 { get; set; } = "";

    public int PathCount { get; set; }

    public int ModeCount { get; set; }

    /// <summary>True if paths/modes blobs match (same active topology and modes).</summary>
    public bool SameAs(DisplayTopologySnapshot? other) =>
        other is not null
        && PathCount == other.PathCount
        && ModeCount == other.ModeCount
        && PathsBlobBase64 == other.PathsBlobBase64
        && ModesBlobBase64 == other.ModesBlobBase64;
}
