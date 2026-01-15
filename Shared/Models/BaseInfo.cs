using BWAPI.NET;

namespace Shared.Models;

/// <summary>
/// Information about a base location (main or expansion).
/// </summary>
public class BaseInfo
{
    /// <summary>Center tile position of the base</summary>
    public TilePosition Position { get; set; }

    /// <summary>True if this is the starting base</summary>
    public bool IsMain { get; set; }

    /// <summary>Reference to Command Center/Nexus/Hatchery unit ID</summary>
    public int? CommandCenterId { get; set; }

    /// <summary>Nearby mineral field unit IDs</summary>
    public List<int> MineralPatchIds { get; set; } = new();

    /// <summary>Nearby vespene geyser unit IDs</summary>
    public List<int> GeyserIds { get; set; } = new();

    /// <summary>Refinery unit IDs at this base</summary>
    public List<int> RefineryIds { get; set; } = new();

    /// <summary>Count of workers assigned to this base</summary>
    public int AssignedWorkers { get; set; }

    /// <summary>Calculated optimal worker count for full saturation</summary>
    public int OptimalWorkers => (MineralPatchIds.Count * 2) + (RefineryIds.Count * 3);

    /// <summary>True if worker count meets or exceeds optimal</summary>
    public bool IsSaturated => AssignedWorkers >= OptimalWorkers;

    /// <summary>True if base needs more workers</summary>
    public bool NeedsWorkers => AssignedWorkers < OptimalWorkers;

    /// <summary>Number of additional workers needed to reach saturation</summary>
    public int WorkersNeeded => Math.Max(0, OptimalWorkers - AssignedWorkers);
}
