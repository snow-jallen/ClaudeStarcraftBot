# Research: Military Swarm Bot

**Date**: 2026-01-15
**Feature**: 001-military-swarm-bot

## Research Topics

1. BWAPI.NET patterns for bot development
2. Worker mining and resource gathering
3. Build order execution patterns
4. Terrain analysis and choke point detection
5. Unit control and attack coordination

---

## 1. BWAPI.NET Bot Development Patterns

### Decision: Use existing BWAPI.NET 0.1.7 with DefaultBWListener pattern

**Rationale**:
- Already integrated in project via NuGet package
- Provides all necessary callbacks for game events
- Well-documented with working examples

**Alternatives Considered**:
- BWAPI-CLI (older, less maintained)
- Direct BWAPI C++ (requires interop, complexity)

### Key API Patterns

```csharp
// Access game state
Game game = _bwClient.Game;

// Get own units
foreach (Unit unit in game.GetUnits())
{
    if (unit.GetPlayer() == game.Self())
    {
        // Process own unit
    }
}

// Get minerals
foreach (Unit mineral in game.GetMinerals())
{
    // Access mineral patches
}

// Get geysers
foreach (Unit geyser in game.GetGeysers())
{
    // Access vespene geysers
}

// Unit commands
unit.Gather(targetMineral);      // Gather resources
unit.Build(unitType, position);   // Build structure (worker)
unit.Train(unitType);             // Train unit (building)
unit.Attack(targetUnit);          // Attack command
unit.Move(position);              // Move command
unit.RightClick(target);          // General action
```

### Unit Type Checks

```csharp
UnitType type = unit.GetUnitType();
type.IsWorker()           // SCV, Drone, Probe
type.IsBuilding()         // Any structure
type.IsResourceDepot()    // CC, Nexus, Hatchery
type.IsRefinery()         // Refinery, Assimilator, Extractor
```

**Source**: [BWAPI.NET NuGet](https://www.nuget.org/packages/BWAPI.NET), [BWAPI Documentation](https://bwapi.github.io/)

---

## 2. Worker Mining and Resource Gathering

### Decision: Implement distance-based mineral assignment with saturation tracking

**Rationale**:
- Simple, efficient algorithm
- Matches common bot patterns
- Easy to extend for gas/expansion transfers

### Implementation Pattern

```csharp
public override void OnUnitComplete(Unit unit)
{
    if (unit.GetUnitType().IsWorker())
    {
        AssignWorkerToClosestMineral(unit);
    }
}

private void AssignWorkerToClosestMineral(Unit worker)
{
    Unit closestMineral = null;
    int closestDistance = int.MaxValue;

    foreach (Unit mineral in _game.GetMinerals())
    {
        int distance = worker.GetDistance(mineral);
        if (distance < closestDistance)
        {
            closestMineral = mineral;
            closestDistance = distance;
        }
    }

    if (closestMineral != null)
    {
        worker.Gather(closestMineral);
    }
}
```

### Saturation Constants

| Resource Type | Optimal Workers |
|---------------|-----------------|
| Mineral patch | 2 per patch |
| Mineral line (8 patches) | 16 total |
| Refinery | 3 per refinery |

**Alternatives Considered**:
- Per-patch assignment tracking (more complex, marginal benefit for bot)
- Random assignment (less efficient)

**Source**: [BWAPI Tutorial](https://sscaitournament.com/index.php?action=tutorial), [StarCraft AI](https://www.starcraftai.com/)

---

## 3. Build Order Execution

### Decision: Supply-based trigger system with item queue

**Rationale**:
- Matches how human players read build orders
- Easy to configure and modify
- Handles resource timing naturally

### Terran Build Order: 1 Rax Fast Expand

Standard opening optimized for economy:

| Supply | Action |
|--------|--------|
| 9 | Supply Depot |
| 11 | Barracks |
| 15 | Command Center (natural expansion) |
| 16 | Supply Depot |
| 16 | Refinery |
| 16 | Marine x2 |
| 21 | Factory |
| 21 | Bunker at natural |
| 25+ | Continue with army production |

### Build Order Data Structure

```csharp
public record BuildOrderItem(
    int SupplyTrigger,
    UnitType UnitType,
    bool IsBuilding,
    bool AtExpansion = false
);

public static readonly List<BuildOrderItem> OneRaxFE = new()
{
    new(9, UnitTypes.Terran_Supply_Depot, true),
    new(11, UnitTypes.Terran_Barracks, true),
    new(15, UnitTypes.Terran_Command_Center, true, AtExpansion: true),
    new(16, UnitTypes.Terran_Supply_Depot, true),
    new(16, UnitTypes.Terran_Refinery, true),
    new(21, UnitTypes.Terran_Factory, true),
    // ... continue
};
```

### Supply Block Prevention

Build supply depot when: `CurrentSupply >= MaxSupply - 4`

**Source**: [Liquipedia 1 Rax FE](https://liquipedia.net/starcraft/1_Rax_FE_(vs._Protoss)), [Terran Strategy](https://liquipedia.net/starcraft/Terran_Strategy)

---

## 4. Terrain Analysis and Choke Points

### Decision: Simple distance-based analysis without external library

**Rationale**:
- BWTA2/BWEM are C++ libraries, not easily usable in BWAPI.NET
- Simple approach: use start locations and pathfinding heuristics
- Can identify choke points by map geometry manually

**Alternatives Considered**:
- BWEM.NET (doesn't exist)
- BWTA2 via interop (complex, fragile)
- Custom pathfinding grid analysis (expensive)

### Simplified Choke Point Strategy

For initial implementation:
1. Identify natural expansion location (closest second base)
2. Position defenders between main base and natural
3. Use BWAPI's `Game.GetStartLocations()` to find enemy bases

```csharp
// Get start locations for enemy base targeting
var startLocations = game.GetStartLocations();
var myStart = game.Self().GetStartLocation();

// Natural expansion is typically the closest expansion
var naturalExpansion = FindClosestExpansion(myStart);

// Choke point approximation: midpoint between main and natural
var chokeApprox = new Position(
    (myStart.X + naturalExpansion.X) / 2,
    (myStart.Y + naturalExpansion.Y) / 2
);
```

### Wall-In Consideration

Terran uses building placement for defense:
- Supply depots and barracks form wall at ramp
- Leaves one tile gap for units to pass through

**Source**: [BWEM Library](https://bwem.sourceforge.net/), [Terrain Analysis Research](https://www.researchgate.net/publication/220978477_Terrain_Analysis_in_Real-Time_Strategy_Games)

---

## 5. Unit Control and Attack Coordination

### Decision: State machine with staging area and attack threshold

**Rationale**:
- Prevents unit trickling
- Enables coordinated attacks
- Clear state transitions

### Army States

```
STAGING → ATTACKING → REGROUPING → STAGING
             ↓
         RETREATING
```

### Attack Coordination Pattern

```csharp
public enum ArmyState { Staging, Attacking, Regrouping }

private const int AttackThreshold = 40; // Supply worth of units

public void Update()
{
    var armySupply = CalculateArmySupply();

    switch (_state)
    {
        case ArmyState.Staging:
            RallyUnitsToStagingArea();
            if (armySupply >= AttackThreshold)
            {
                _state = ArmyState.Attacking;
                LaunchAttack();
            }
            break;

        case ArmyState.Attacking:
            CoordinateAttack();
            if (armySupply < AttackThreshold / 2)
            {
                _state = ArmyState.Staging;
            }
            break;
    }
}
```

### Focus Fire Implementation

```csharp
private void FocusFire(IEnumerable<Unit> army, IEnumerable<Unit> enemies)
{
    // Select target: lowest health enemy
    var target = enemies
        .OrderBy(e => e.GetHitPoints())
        .FirstOrDefault();

    if (target != null)
    {
        foreach (var unit in army)
        {
            if (unit.GetTarget() != target)
            {
                unit.Attack(target);
            }
        }
    }
}
```

**Source**: [BWAPI Unit Commands](https://bwapi.github.io/class_b_w_a_p_i_1_1_unit_interface.html), [StarCraft AI Community](https://www.starcraftai.com/)

---

## Summary of Decisions

| Topic | Decision | Key Reason |
|-------|----------|------------|
| Bot Framework | BWAPI.NET 0.1.7 | Already integrated, proven |
| Worker Assignment | Distance-based to closest mineral | Simple, effective |
| Build Order Format | Supply-triggered queue | Matches human notation |
| Terrain Analysis | Simplified heuristics | No .NET terrain library available |
| Attack Coordination | State machine with threshold | Prevents trickling, enables swarm |
| Focus Fire | Target lowest HP enemy | Maximizes damage efficiency |

---

## References

- [BWAPI.NET NuGet Package](https://www.nuget.org/packages/BWAPI.NET)
- [BWAPI Documentation](https://bwapi.github.io/)
- [Liquipedia Build Orders](https://liquipedia.net/starcraft/Category:Terran_Build_Orders)
- [Liquipedia Terran Strategy](https://liquipedia.net/starcraft/Terran_Strategy)
- [BWEM Library](https://bwem.sourceforge.net/)
- [SSCAI Tournament Tutorial](https://sscaitournament.com/index.php?action=tutorial)
- [StarCraft AI Community](https://www.starcraftai.com/)
