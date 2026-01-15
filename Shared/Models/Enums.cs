namespace Shared.Models;

/// <summary>
/// Represents the current task a worker is performing.
/// </summary>
public enum WorkerTask
{
    /// <summary>No current assignment</summary>
    Idle,

    /// <summary>Gathering minerals</summary>
    Mining,

    /// <summary>Gathering vespene gas</summary>
    Gas,

    /// <summary>Constructing a structure</summary>
    Building,

    /// <summary>Exploring the map</summary>
    Scouting
}

/// <summary>
/// Represents the current state of the army group.
/// </summary>
public enum ArmyState
{
    /// <summary>Accumulating units at rally point</summary>
    Staging,

    /// <summary>Moving toward and engaging enemies</summary>
    Attacking,

    /// <summary>Reforming after losses</summary>
    Regrouping
}

/// <summary>
/// Represents the current phase of the game based on build order progress.
/// </summary>
public enum GamePhase
{
    /// <summary>Build order execution phase</summary>
    EarlyGame,

    /// <summary>Expansion and army buildup phase</summary>
    MidGame,

    /// <summary>Max army, upgrades complete phase</summary>
    LateGame
}
