using BWAPI.NET;
using Shared.Models;

namespace Shared.Managers;

/// <summary>
/// Manages military unit staging, attack coordination, and combat micro.
/// </summary>
public interface IArmyManager : IManager
{
    /// <summary>Gets the current army state.</summary>
    ArmyState CurrentState { get; }

    /// <summary>Gets the total supply of the army.</summary>
    int ArmySupply { get; }

    /// <summary>Gets the number of units in the army.</summary>
    int UnitCount { get; }

    /// <summary>
    /// Adds a unit to the army staging area.
    /// </summary>
    void AddUnit(Unit unit);

    /// <summary>
    /// Removes a unit from the army (e.g., if destroyed).
    /// </summary>
    void RemoveUnit(int unitId);

    /// <summary>
    /// Sets the staging position for army accumulation.
    /// </summary>
    void SetStagingPosition(Position position);

    /// <summary>
    /// Sets the attack threshold (supply) required to launch an attack.
    /// </summary>
    void SetAttackThreshold(int threshold);

    /// <summary>
    /// Checks if attack conditions are met and launches attack if so.
    /// </summary>
    /// <returns>True if attack was launched</returns>
    bool TryLaunchAttack();

    /// <summary>
    /// Coordinates attack movement and combat micro for the army.
    /// </summary>
    void CoordinateAttack();

    /// <summary>
    /// Implements focus fire on the optimal target.
    /// </summary>
    void FocusFire(IEnumerable<Unit> enemies);
}
