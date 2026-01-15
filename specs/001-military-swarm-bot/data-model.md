# Data Model: Military Swarm Bot

**Date**: 2026-01-15
**Feature**: 001-military-swarm-bot

## Overview

This document defines the domain entities and their relationships for the Military Swarm Bot. These models represent the bot's internal state and decision-making data structures—not BWAPI types, which are accessed via the BWAPI.NET library.

---

## Entities

### 1. BuildOrderItem

Represents a single item in a build order sequence.

| Field | Type | Description |
|-------|------|-------------|
| SupplyTrigger | int | Supply count at which to execute this item |
| UnitType | UnitType | BWAPI unit type to build/train |
| IsBuilding | bool | True if this is a structure, false if unit |
| AtExpansion | bool | True if building should be placed at expansion |
| IsCompleted | bool | True once this item has been started |

**Validation Rules**:
- SupplyTrigger must be >= 0 and <= 200
- UnitType must be valid for the current race
- If IsBuilding is true, UnitType must be a building type

**State Transitions**:
- Pending → InProgress (when construction/training starts)
- InProgress → Completed (when construction/training finishes)

---

### 2. BuildOrder

Collection of BuildOrderItems representing a complete opening strategy.

| Field | Type | Description |
|-------|------|-------------|
| Name | string | Human-readable name (e.g., "1 Rax FE") |
| Race | Race | Race this build order applies to |
| Items | List\<BuildOrderItem\> | Ordered list of build items |
| CurrentIndex | int | Index of next item to execute |

**Relationships**:
- Contains 0..* BuildOrderItem (ordered)

**Computed Properties**:
- `NextItem`: Returns Items[CurrentIndex] or null if complete
- `IsComplete`: True when CurrentIndex >= Items.Count

---

### 3. WorkerAssignment

Tracks what task a worker is performing.

| Field | Type | Description |
|-------|------|-------------|
| WorkerId | int | BWAPI unit ID of the worker |
| Task | WorkerTask | Current task (Idle, Mining, Gas, Building, Scouting) |
| TargetId | int? | ID of target resource or building location |

**WorkerTask Enum**:
```
Idle        - No current assignment
Mining      - Gathering minerals
Gas         - Gathering vespene gas
Building    - Constructing a structure
Scouting    - Exploring the map
```

**Validation Rules**:
- TargetId must be set if Task is Mining, Gas, or Building
- TargetId should be null if Task is Idle or Scouting

---

### 4. BaseInfo

Information about a base location (main or expansion).

| Field | Type | Description |
|-------|------|-------------|
| Position | TilePosition | Center tile of the base |
| IsMain | bool | True if this is the starting base |
| CommandCenter | Unit? | Reference to CC/Nexus/Hatchery |
| MineralPatches | List\<Unit\> | Nearby mineral fields |
| Geysers | List\<Unit\> | Nearby vespene geysers |
| AssignedWorkers | int | Count of workers assigned here |
| OptimalWorkers | int | Calculated optimal worker count |

**Computed Properties**:
- `OptimalWorkers`: (MineralPatches.Count * 2) + (Geysers with refinery * 3)
- `IsSaturated`: AssignedWorkers >= OptimalWorkers
- `NeedsWorkers`: AssignedWorkers < OptimalWorkers

---

### 5. ChokePoint

Represents a narrow passage on the map for defensive positioning.

| Field | Type | Description |
|-------|------|-------------|
| Position | Position | Center of the choke point |
| Width | int | Approximate width in pixels |
| DefensePosition | Position | Optimal position for defensive units |
| NearestBase | BaseInfo | The base this choke protects |

**Validation Rules**:
- Width should be > 0 and < 500 (typical choke widths)
- DefensePosition should be within 300 pixels of Position

---

### 6. ArmyGroup

Collection of military units managed as a single tactical unit.

| Field | Type | Description |
|-------|------|-------------|
| State | ArmyState | Current state (Staging, Attacking, Regrouping) |
| Units | HashSet\<int\> | Set of unit IDs in this group |
| StagingPosition | Position | Rally point for unit accumulation |
| TargetPosition | Position? | Current attack target location |
| AttackThreshold | int | Supply threshold to trigger attack |

**ArmyState Enum**:
```
Staging     - Accumulating units at rally point
Attacking   - Moving toward and engaging enemies
Regrouping  - Reforming after losses
```

**Computed Properties**:
- `TotalSupply`: Sum of supply for all units in group
- `IsReadyToAttack`: TotalSupply >= AttackThreshold
- `UnitCount`: Units.Count

**Validation Rules**:
- AttackThreshold should be between 10 and 100 supply
- StagingPosition must be set before units can be staged

---

### 7. UpgradeInfo

Tracks upgrade research state and priorities.

| Field | Type | Description |
|-------|------|-------------|
| UpgradeType | UpgradeType | BWAPI upgrade type |
| CurrentLevel | int | Current research level (0-3) |
| MaxLevel | int | Maximum possible level |
| Priority | int | Research priority (lower = higher priority) |
| IsResearching | bool | True if currently being researched |

**Validation Rules**:
- CurrentLevel must be >= 0 and <= MaxLevel
- Priority should be unique per upgrade category

---

### 8. GameState

Aggregated snapshot of current game state for decision making.

| Field | Type | Description |
|-------|------|-------------|
| FrameCount | int | Current game frame |
| Minerals | int | Available minerals |
| Gas | int | Available vespene gas |
| CurrentSupply | int | Current supply used |
| MaxSupply | int | Current supply cap |
| Bases | List\<BaseInfo\> | All owned bases |
| Army | ArmyGroup | Current army state |
| BuildOrder | BuildOrder | Active build order |
| EnemyLocations | List\<Position\> | Known enemy base locations |

**Computed Properties**:
- `SupplyRemaining`: MaxSupply - CurrentSupply
- `IsSupplyBlocked`: SupplyRemaining <= 0
- `NeedsSupply`: SupplyRemaining <= 4

---

## Entity Relationships

```
GameState
    ├── BuildOrder
    │       └── BuildOrderItem (0..*)
    ├── BaseInfo (1..*)
    │       └── WorkerAssignment (0..*)
    ├── ArmyGroup
    │       └── Unit references (0..*)
    ├── ChokePoint (0..*)
    └── UpgradeInfo (0..*)
```

---

## Configuration Constants

| Constant | Value | Description |
|----------|-------|-------------|
| WORKERS_PER_MINERAL | 2 | Optimal workers per mineral patch |
| WORKERS_PER_REFINERY | 3 | Workers assigned to each refinery |
| SUPPLY_BUFFER | 4 | Build depot when this close to cap |
| DEFAULT_ATTACK_THRESHOLD | 40 | Supply to accumulate before attacking |
| MIN_ATTACK_THRESHOLD | 20 | Minimum units for any attack |
| STAGING_DISTANCE | 300 | Pixels from base center for staging |

---

## Notes

- All `Unit` and `Position` types reference BWAPI.NET types
- Unit IDs are used instead of Unit references to avoid stale pointers
- Game state is recalculated each frame; entities track bot decisions only
- BWAPI types (UnitType, UpgradeType, Race) are pass-through from library
