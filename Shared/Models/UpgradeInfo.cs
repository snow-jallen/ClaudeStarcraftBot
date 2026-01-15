using BWAPI.NET;

namespace Shared.Models;

/// <summary>
/// Tracks upgrade research state and priorities.
/// </summary>
public class UpgradeInfo
{
    /// <summary>BWAPI upgrade type</summary>
    public UpgradeType UpgradeType { get; set; }

    /// <summary>Current research level (0-3)</summary>
    public int CurrentLevel { get; set; }

    /// <summary>Maximum possible level</summary>
    public int MaxLevel { get; set; }

    /// <summary>Research priority (lower = higher priority)</summary>
    public int Priority { get; set; }

    /// <summary>True if currently being researched</summary>
    public bool IsResearching { get; set; }

    /// <summary>True if upgrade is fully researched</summary>
    public bool IsMaxed => CurrentLevel >= MaxLevel;
}
