using BWAPI.NET;

namespace Shared.Models;

/// <summary>
/// Represents a narrow passage on the map for defensive positioning.
/// </summary>
public class ChokePoint
{
    /// <summary>Center position of the choke point</summary>
    public Position Position { get; set; }

    /// <summary>Approximate width in pixels</summary>
    public int Width { get; set; }

    /// <summary>Optimal position for defensive units</summary>
    public Position DefensePosition { get; set; }

    /// <summary>The base this choke protects (by index)</summary>
    public int NearestBaseIndex { get; set; }
}
