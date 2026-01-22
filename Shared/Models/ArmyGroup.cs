using BWAPI.NET;

namespace Shared.Models;

/// <summary>
/// Collection of military units managed as a single tactical unit.
/// </summary>
public class ArmyGroup
{
    /// <summary>Current state (Staging, Attacking, Regrouping)</summary>
    public ArmyState State { get; set; } = ArmyState.Staging;

    /// <summary>Set of unit IDs in this group</summary>
    public HashSet<int> Units { get; } = new();

    /// <summary>Rally point for unit accumulation</summary>
    public Position? StagingPosition { get; set; }

    /// <summary>Current attack target location</summary>
    public Position? TargetPosition { get; set; }

    /// <summary>Supply threshold to trigger attack</summary>
    public int AttackThreshold { get; set; }

    /// <summary>Tracked supply for each unit (unitId -> supply)</summary>
    private readonly Dictionary<int, int> _unitSupply = new();

    /// <summary>Total supply of all units in group</summary>
    public int TotalSupply => _unitSupply.Values.Sum();

    /// <summary>Number of units in group</summary>
    public int UnitCount => Units.Count;

    /// <summary>True if supply exceeds attack threshold</summary>
    public bool IsReadyToAttack => TotalSupply >= AttackThreshold;

    /// <summary>
    /// Adds a unit to the group with its supply cost.
    /// </summary>
    public void AddUnit(int unitId, int supply)
    {
        if (Units.Add(unitId))
        {
            _unitSupply[unitId] = supply;
        }
    }

    /// <summary>
    /// Removes a unit from the group.
    /// </summary>
    public void RemoveUnit(int unitId)
    {
        if (Units.Remove(unitId))
        {
            _unitSupply.Remove(unitId);
        }
    }

    /// <summary>
    /// Checks if a unit is in this group.
    /// </summary>
    public bool ContainsUnit(int unitId) => Units.Contains(unitId);

    /// <summary>
    /// Clears all units from the group.
    /// </summary>
    public void Clear()
    {
        Units.Clear();
        _unitSupply.Clear();
    }
}
