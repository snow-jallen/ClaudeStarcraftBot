namespace Shared.Config;

/// <summary>
/// Configuration constants for the bot.
/// All magic numbers should be defined here for easy tuning.
/// </summary>
public static class BotConstants
{
    // Economy constants
    /// <summary>Optimal workers per mineral patch</summary>
    public const int WorkersPerMineral = 2;

    /// <summary>Workers assigned to each refinery</summary>
    public const int WorkersPerRefinery = 3;

    /// <summary>Maximum workers per base (16 minerals + 6 gas)</summary>
    public const int MaxWorkersPerBase = 22;

    /// <summary>Target total workers across all bases</summary>
    public const int TargetWorkerCount = 60;

    // Build order constants
    /// <summary>Supply buffer - build depot when this close to cap</summary>
    public const int SupplyBuffer = 4;

    /// <summary>Minimum minerals to keep in reserve</summary>
    public const int MineralReserve = 50;

    // Army constants
    /// <summary>Default supply threshold to launch attack</summary>
    public const int DefaultAttackThreshold = 20;

    /// <summary>Minimum supply for any attack wave</summary>
    public const int MinAttackThreshold = 12;

    /// <summary>Minimum defenders to keep at choke point before building attack army</summary>
    public const int MinDefenders = 8;

    /// <summary>Distance in pixels from base center for staging area</summary>
    public const int StagingDistance = 300;

    /// <summary>Maximum distance units can spread during attack</summary>
    public const int ArmyCohesionDistance = 400;

    // Defense constants
    /// <summary>Minimum width in pixels to consider a choke point</summary>
    public const int MinChokeWidth = 64;

    /// <summary>Maximum width in pixels to consider a choke point</summary>
    public const int MaxChokeWidth = 256;

    /// <summary>Distance from choke to position defenders</summary>
    public const int DefensePositionOffset = 100;

    // Timing constants
    /// <summary>Frames between worker reassignment checks</summary>
    public const int WorkerReassignInterval = 24;

    /// <summary>Frames between upgrade checks</summary>
    public const int UpgradeCheckInterval = 48;

    // Debug drawing positions
    /// <summary>X position for debug text</summary>
    public const int DebugTextX = 10;

    /// <summary>Starting Y position for debug text</summary>
    public const int DebugTextY = 10;

    /// <summary>Line height for debug text</summary>
    public const int DebugTextLineHeight = 12;
}
