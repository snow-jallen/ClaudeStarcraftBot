using BWAPI.NET;

namespace Shared.Helpers;

/// <summary>
/// Extension methods for BWAPI Unit type to simplify common checks.
/// </summary>
public static class UnitExtensions
{
    /// <summary>
    /// Determines if the unit is a military (combat) unit.
    /// </summary>
    /// <param name="unit">The unit to check</param>
    /// <returns>True if the unit is a combat unit, false otherwise</returns>
    public static bool IsMilitaryUnit(this Unit unit)
    {
        if (unit == null) return false;

        var unitType = unit.GetUnitType();

        // Exclude workers, buildings, and resource units
        if (unitType.IsWorker()) return false;
        if (unitType.IsBuilding()) return false;
        if (unitType.IsResourceContainer()) return false;
        if (unitType.IsSpell()) return false;

        // Must be able to attack or be a transport/support unit
        return unitType.CanAttack() || unitType.IsFlyer();
    }

    /// <summary>
    /// Determines if the unit is a worker (SCV, Drone, or Probe).
    /// </summary>
    /// <param name="unit">The unit to check</param>
    /// <returns>True if the unit is a worker, false otherwise</returns>
    public static bool IsWorkerUnit(this Unit unit)
    {
        if (unit == null) return false;
        return unit.GetUnitType().IsWorker();
    }

    /// <summary>
    /// Determines if the unit is a resource depot (Command Center, Nexus, Hatchery).
    /// </summary>
    /// <param name="unit">The unit to check</param>
    /// <returns>True if the unit is a resource depot, false otherwise</returns>
    public static bool IsResourceDepot(this Unit unit)
    {
        if (unit == null) return false;
        return unit.GetUnitType().IsResourceDepot();
    }

    /// <summary>
    /// Determines if the unit is a refinery (Refinery, Assimilator, Extractor).
    /// </summary>
    /// <param name="unit">The unit to check</param>
    /// <returns>True if the unit is a refinery, false otherwise</returns>
    public static bool IsRefineryUnit(this Unit unit)
    {
        if (unit == null) return false;
        return unit.GetUnitType().IsRefinery();
    }

    /// <summary>
    /// Gets the supply cost of the unit.
    /// </summary>
    /// <param name="unit">The unit to check</param>
    /// <returns>Supply cost of the unit</returns>
    public static int GetSupplyCost(this Unit unit)
    {
        if (unit == null) return 0;
        return unit.GetUnitType().SupplyRequired();
    }

    /// <summary>
    /// Determines if the unit belongs to the specified player.
    /// </summary>
    /// <param name="unit">The unit to check</param>
    /// <param name="player">The player to check against</param>
    /// <returns>True if the unit belongs to the player, false otherwise</returns>
    public static bool BelongsTo(this Unit unit, Player player)
    {
        if (unit == null || player == null) return false;
        return unit.GetPlayer() == player;
    }
}
