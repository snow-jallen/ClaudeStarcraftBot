# Internal API Contracts: Manager Interfaces

**Date**: 2026-01-15
**Feature**: 001-military-swarm-bot

## Overview

This document defines the internal interfaces for the bot's manager components. These are not external APIs but internal contracts that define how components interact within the bot.

---

## IManager (Base Interface)

All managers implement this base interface for consistent lifecycle management.

```csharp
public interface IManager
{
    /// <summary>
    /// Called once when the game starts to initialize the manager.
    /// </summary>
    /// <param name="game">BWAPI Game instance</param>
    void Initialize(Game game);

    /// <summary>
    /// Called every game frame to update manager state and execute actions.
    /// </summary>
    void Update();

    /// <summary>
    /// Called when the game ends for cleanup.
    /// </summary>
    void OnGameEnd();
}
```

---

## IEconomyManager

Manages worker assignment, resource gathering, and worker production.

```csharp
public interface IEconomyManager : IManager
{
    /// <summary>
    /// Gets the total number of workers across all bases.
    /// </summary>
    int TotalWorkerCount { get; }

    /// <summary>
    /// Assigns an idle worker to gather resources at the optimal location.
    /// </summary>
    /// <param name="worker">The idle worker unit</param>
    void AssignIdleWorker(Unit worker);

    /// <summary>
    /// Requests a worker for building construction.
    /// Returns the closest available worker to the build location.
    /// </summary>
    /// <param name="buildPosition">Where the building will be constructed</param>
    /// <returns>Available worker unit, or null if none available</returns>
    Unit? RequestBuilder(TilePosition buildPosition);

    /// <summary>
    /// Returns a worker to mining after completing construction.
    /// </summary>
    /// <param name="worker">Worker that finished building</param>
    void ReturnWorkerToMining(Unit worker);

    /// <summary>
    /// Transfers workers from saturated bases to unsaturated ones.
    /// </summary>
    void BalanceWorkers();

    /// <summary>
    /// Checks if we need more workers and queues production if resources allow.
    /// </summary>
    /// <returns>True if a worker was queued</returns>
    bool TryQueueWorker();
}
```

### Usage Pattern

```csharp
// In OnFrame()
economyManager.Update();

// When a unit completes
if (unit.GetUnitType().IsWorker())
{
    economyManager.AssignIdleWorker(unit);
}
```

---

## IBuildOrderManager

Executes build orders by tracking supply triggers and managing construction.

```csharp
public interface IBuildOrderManager : IManager
{
    /// <summary>
    /// Gets the name of the current build order.
    /// </summary>
    string CurrentBuildOrderName { get; }

    /// <summary>
    /// Gets whether the build order is complete.
    /// </summary>
    bool IsBuildOrderComplete { get; }

    /// <summary>
    /// Gets the current game phase based on build order progress.
    /// </summary>
    GamePhase CurrentPhase { get; }

    /// <summary>
    /// Sets the build order to execute.
    /// </summary>
    /// <param name="buildOrder">Build order configuration</param>
    void SetBuildOrder(BuildOrder buildOrder);

    /// <summary>
    /// Attempts to execute the next build order item if conditions are met.
    /// </summary>
    /// <returns>True if an item was started</returns>
    bool TryExecuteNextItem();

    /// <summary>
    /// Checks if we need to build supply and starts construction if so.
    /// </summary>
    /// <returns>True if supply construction was started</returns>
    bool TryBuildSupply();

    /// <summary>
    /// Marks a build order item as completed.
    /// Called when construction/training finishes.
    /// </summary>
    /// <param name="unitType">The type that was completed</param>
    void OnUnitCompleted(UnitType unitType);
}

public enum GamePhase
{
    EarlyGame,    // Build order execution
    MidGame,      // Expansion and army buildup
    LateGame      // Max army, upgrades complete
}
```

### Usage Pattern

```csharp
// In OnStart()
buildOrderManager.SetBuildOrder(TerranBuildOrders.OneRaxFE);

// In OnFrame()
buildOrderManager.TryBuildSupply();
buildOrderManager.TryExecuteNextItem();
```

---

## IDefenseManager

Manages choke point identification and defensive unit positioning.

```csharp
public interface IDefenseManager : IManager
{
    /// <summary>
    /// Gets the identified choke points on the map.
    /// </summary>
    IReadOnlyList<ChokePoint> ChokePoints { get; }

    /// <summary>
    /// Analyzes the map to identify choke points.
    /// Should be called once at game start.
    /// </summary>
    void AnalyzeMap();

    /// <summary>
    /// Gets the primary defensive position for the main base.
    /// </summary>
    Position? PrimaryDefensePosition { get; }

    /// <summary>
    /// Assigns a unit to defensive duty at the nearest choke point.
    /// </summary>
    /// <param name="unit">Military unit to assign</param>
    void AssignDefender(Unit unit);

    /// <summary>
    /// Releases a defender to join the main army.
    /// </summary>
    /// <param name="unit">Unit to release</param>
    void ReleaseDefender(Unit unit);

    /// <summary>
    /// Gets the number of defenders currently assigned.
    /// </summary>
    int DefenderCount { get; }

    /// <summary>
    /// Checks for enemies near defensive positions and engages them.
    /// </summary>
    void EngageThreats();
}
```

### Usage Pattern

```csharp
// In OnStart()
defenseManager.AnalyzeMap();

// In OnFrame()
defenseManager.EngageThreats();
defenseManager.Update();
```

---

## IArmyManager

Manages military unit staging, attack coordination, and combat micro.

```csharp
public interface IArmyManager : IManager
{
    /// <summary>
    /// Gets the current army state.
    /// </summary>
    ArmyState CurrentState { get; }

    /// <summary>
    /// Gets the total supply of the army.
    /// </summary>
    int ArmySupply { get; }

    /// <summary>
    /// Gets the number of units in the army.
    /// </summary>
    int UnitCount { get; }

    /// <summary>
    /// Adds a unit to the army staging area.
    /// </summary>
    /// <param name="unit">Military unit to add</param>
    void AddUnit(Unit unit);

    /// <summary>
    /// Removes a unit from the army (e.g., if destroyed).
    /// </summary>
    /// <param name="unitId">ID of the unit to remove</param>
    void RemoveUnit(int unitId);

    /// <summary>
    /// Sets the staging position for army accumulation.
    /// </summary>
    /// <param name="position">Rally point position</param>
    void SetStagingPosition(Position position);

    /// <summary>
    /// Sets the attack threshold (supply) required to launch an attack.
    /// </summary>
    /// <param name="threshold">Supply threshold</param>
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
    /// <param name="enemies">Visible enemy units</param>
    void FocusFire(IEnumerable<Unit> enemies);
}
```

### Usage Pattern

```csharp
// When a military unit completes
if (IsMilitaryUnit(unit))
{
    armyManager.AddUnit(unit);
}

// In OnFrame()
armyManager.TryLaunchAttack();
armyManager.CoordinateAttack();

// When a unit is destroyed
armyManager.RemoveUnit(unit.GetID());
```

---

## IUpgradeManager

Manages research prioritization and upgrade queuing.

```csharp
public interface IUpgradeManager : IManager
{
    /// <summary>
    /// Gets all tracked upgrades and their status.
    /// </summary>
    IReadOnlyList<UpgradeInfo> Upgrades { get; }

    /// <summary>
    /// Sets the upgrade priorities.
    /// </summary>
    /// <param name="priorities">Ordered list of upgrade types by priority</param>
    void SetPriorities(IEnumerable<UpgradeType> priorities);

    /// <summary>
    /// Attempts to queue the next priority upgrade if resources allow.
    /// </summary>
    /// <returns>True if an upgrade was started</returns>
    bool TryQueueUpgrade();

    /// <summary>
    /// Marks an upgrade as completed.
    /// </summary>
    /// <param name="upgradeType">Completed upgrade type</param>
    void OnUpgradeCompleted(UpgradeType upgradeType);

    /// <summary>
    /// Gets the next upgrade that should be researched.
    /// </summary>
    /// <returns>Next priority upgrade, or null if all complete</returns>
    UpgradeType? GetNextPriorityUpgrade();
}
```

### Usage Pattern

```csharp
// In OnStart()
upgradeManager.SetPriorities(new[]
{
    UpgradeTypes.Terran_Infantry_Weapons,
    UpgradeTypes.Terran_Infantry_Armor,
    // ...
});

// In OnFrame()
upgradeManager.TryQueueUpgrade();
```

---

## Manager Orchestration

The main bot coordinates managers in a specific order:

```csharp
public class MyStarcraftBot : DefaultBWListener
{
    private IEconomyManager _economy;
    private IBuildOrderManager _buildOrder;
    private IDefenseManager _defense;
    private IArmyManager _army;
    private IUpgradeManager _upgrades;

    public override void OnStart()
    {
        // Initialize all managers
        _economy.Initialize(Game);
        _buildOrder.Initialize(Game);
        _defense.Initialize(Game);
        _army.Initialize(Game);
        _upgrades.Initialize(Game);

        // Setup
        _defense.AnalyzeMap();
        _buildOrder.SetBuildOrder(TerranBuildOrders.OneRaxFE);
        _army.SetStagingPosition(CalculateStagingPosition());
    }

    public override void OnFrame()
    {
        // Update order matters: economy → build → defense → army → upgrades
        _economy.Update();
        _buildOrder.Update();
        _defense.Update();
        _army.Update();
        _upgrades.Update();
    }

    public override void OnUnitComplete(Unit unit)
    {
        if (unit.GetUnitType().IsWorker())
            _economy.AssignIdleWorker(unit);
        else if (IsMilitaryUnit(unit))
            _army.AddUnit(unit);

        _buildOrder.OnUnitCompleted(unit.GetUnitType());
    }

    public override void OnUnitDestroy(Unit unit)
    {
        _army.RemoveUnit(unit.GetID());
    }
}
```

---

## Error Handling Contract

All manager methods follow these error handling rules:

1. **Never throw exceptions** during `Update()` - log and continue
2. **Return null/false** when operations cannot be completed
3. **Validate inputs** at public method boundaries
4. **Handle missing units gracefully** - units can be destroyed at any time
