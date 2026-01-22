using BWAPI.NET;
using Shared.Config;
using Shared.Helpers;
using Shared.Models;

namespace Shared.Managers;

/// <summary>
/// Manages military unit staging, attack coordination, and combat micro.
/// </summary>
public class ArmyManager : IArmyManager
{
    private Game? _game;
    private readonly ArmyGroup _armyGroup = new();
    private Position? _stagingPosition;
    private int _attackThreshold = BotConstants.DefaultAttackThreshold;
    private Position? _targetPosition;

    public ArmyState CurrentState => _armyGroup.State;
    public int ArmySupply => _armyGroup.TotalSupply;
    public int UnitCount => _armyGroup.UnitCount;

    public void Initialize(Game game)
    {
        _game = game;
        _armyGroup.Clear();
        _armyGroup.State = ArmyState.Staging;
        _armyGroup.AttackThreshold = _attackThreshold;

        // Calculate initial staging position
        var self = game.Self();
        if (self != null)
        {
            var startLocation = self.GetStartLocation();
            _stagingPosition = MapAnalyzer.CalculateStagingPosition(game, startLocation);
            _armyGroup.StagingPosition = _stagingPosition;

            // Scan for any existing military units
            ScanForExistingUnits(self);
        }

        // Find initial target (enemy start location)
        var enemyLocations = MapAnalyzer.GetEnemyStartLocations(game);
        if (enemyLocations.Count > 0)
        {
            _targetPosition = enemyLocations[0];
            _armyGroup.TargetPosition = _targetPosition;
        }
    }

    /// <summary>
    /// Scans for existing military units and adds them to the army.
    /// </summary>
    private void ScanForExistingUnits(Player self)
    {
        foreach (var unit in self.GetUnits())
        {
            if (unit.IsMilitaryUnit() && unit.IsCompleted())
            {
                var unitId = unit.GetID();
                if (!_armyGroup.ContainsUnit(unitId))
                {
                    _armyGroup.AddUnit(unitId, unit.GetSupplyCost());
                }
            }
        }
    }

    public void AddUnit(Unit unit)
    {
        if (unit == null || _game == null) return;

        var unitId = unit.GetID();
        var supplyCost = unit.GetSupplyCost();

        _armyGroup.AddUnit(unitId, supplyCost);

        // Rally new unit to staging area
        if (_stagingPosition != null && _armyGroup.State == ArmyState.Staging)
        {
            unit.Move(_stagingPosition.Value);
        }
    }

    public void RemoveUnit(int unitId)
    {
        _armyGroup.RemoveUnit(unitId);

        // Check if we need to retreat after losses
        if (_armyGroup.State == ArmyState.Attacking)
        {
            // Retreat if army supply drops below half threshold
            if (_armyGroup.TotalSupply < _attackThreshold / 2)
            {
                _armyGroup.State = ArmyState.Regrouping;
            }
        }
    }

    public void SetStagingPosition(Position position)
    {
        _stagingPosition = position;
        _armyGroup.StagingPosition = position;
    }

    public void SetAttackThreshold(int threshold)
    {
        _attackThreshold = Math.Max(BotConstants.MinAttackThreshold, threshold);
        _armyGroup.AttackThreshold = _attackThreshold;
    }

    public bool TryLaunchAttack()
    {
        if (_game == null) return false;

        // Check if we have enough supply to attack
        if (_armyGroup.TotalSupply < _attackThreshold) return false;

        // Need a target to attack
        if (_targetPosition == null)
        {
            var enemyLocations = MapAnalyzer.GetEnemyStartLocations(_game);
            if (enemyLocations.Count > 0)
            {
                _targetPosition = enemyLocations[0];
                _armyGroup.TargetPosition = _targetPosition;
            }
            else
            {
                return false;
            }
        }

        _armyGroup.State = ArmyState.Attacking;

        // Issue attack move command to all units
        foreach (var unitId in _armyGroup.Units)
        {
            var unit = _game.GetUnit(unitId);
            if (unit != null && unit.Exists())
            {
                unit.Attack(_targetPosition.Value);
            }
        }

        return true;
    }

    public void CoordinateAttack()
    {
        if (_game == null || _armyGroup.State != ArmyState.Attacking) return;
        if (_targetPosition == null) return;

        var self = _game.Self();
        if (self == null) return;

        // Get all army units and their positions
        var armyUnits = new List<Unit>();
        var centerX = 0;
        var centerY = 0;

        foreach (var unitId in _armyGroup.Units.ToList())
        {
            var unit = _game.GetUnit(unitId);
            if (unit == null || !unit.Exists())
            {
                _armyGroup.RemoveUnit(unitId);
                continue;
            }
            armyUnits.Add(unit);
            centerX += unit.GetPosition().X;
            centerY += unit.GetPosition().Y;
        }

        if (armyUnits.Count == 0)
        {
            _armyGroup.State = ArmyState.Staging;
            return;
        }

        // Calculate army center
        centerX /= armyUnits.Count;
        centerY /= armyUnits.Count;
        var armyCenter = new Position(centerX, centerY);

        // Find nearby enemies
        var nearbyEnemies = new List<Unit>();
        foreach (var enemy in _game.GetAllUnits())
        {
            if (enemy.GetPlayer() == self) continue;
            if (!enemy.Exists() || enemy.GetHitPoints() <= 0) continue;

            // Check if enemy is near army or near target
            var distToArmy = GetDistance(enemy.GetPosition(), armyCenter);
            if (distToArmy < BotConstants.ArmyCohesionDistance * 2)
            {
                nearbyEnemies.Add(enemy);
            }
        }

        // If enemies nearby, focus fire
        if (nearbyEnemies.Count > 0)
        {
            FocusFire(nearbyEnemies);
        }
        else
        {
            // No enemies nearby - keep moving toward target
            // Check cohesion - wait for stragglers
            var unitsNearCenter = armyUnits.Count(u =>
                GetDistance(u.GetPosition(), armyCenter) < BotConstants.ArmyCohesionDistance);

            if (unitsNearCenter < armyUnits.Count * 0.7) // More than 30% straggling
            {
                // Regroup
                foreach (var unit in armyUnits)
                {
                    if (!unit.IsMoving())
                    {
                        unit.Move(armyCenter);
                    }
                }
            }
            else
            {
                // Continue to target
                foreach (var unit in armyUnits)
                {
                    if (!unit.IsAttacking() && !unit.IsMoving())
                    {
                        unit.Attack(_targetPosition.Value);
                    }
                }
            }
        }
    }

    public void FocusFire(IEnumerable<Unit> enemies)
    {
        if (_game == null) return;

        // Select target: lowest health enemy that can fight back, or lowest health overall
        var target = enemies
            .Where(e => e.Exists() && e.GetHitPoints() > 0)
            .OrderBy(e => e.GetUnitType().CanAttack() ? 0 : 1) // Prioritize threats
            .ThenBy(e => e.GetHitPoints())
            .FirstOrDefault();

        if (target == null) return;

        foreach (var unitId in _armyGroup.Units)
        {
            var unit = _game.GetUnit(unitId);
            if (unit == null || !unit.Exists()) continue;

            // Only retarget if not already attacking this target
            if (unit.GetTarget() != target)
            {
                unit.Attack(target);
            }
        }
    }

    public void Update()
    {
        if (_game == null) return;

        var self = _game.Self();
        if (self == null) return;

        // Clean up destroyed units
        foreach (var unitId in _armyGroup.Units.ToList())
        {
            var unit = _game.GetUnit(unitId);
            if (unit == null || !unit.Exists())
            {
                _armyGroup.RemoveUnit(unitId);
            }
        }

        // Periodically scan for military units that might have been missed
        if (_game.GetFrameCount() % 48 == 0) // Every ~2 seconds
        {
            ScanForExistingUnits(self);
        }

        // Check if base is under attack - defend immediately
        var baseUnderAttack = IsBaseUnderAttack(self);

        switch (_armyGroup.State)
        {
            case ArmyState.Staging:
                if (baseUnderAttack)
                {
                    // Defend the base!
                    DefendBase(self);
                }
                else
                {
                    // Rally units to staging position
                    RallyUnitsToStaging();
                    // Check if ready to attack
                    TryLaunchAttack();
                }
                break;

            case ArmyState.Attacking:
                // Coordinate the attack
                CoordinateAttack();
                break;

            case ArmyState.Regrouping:
                // Return to staging and rebuild
                _armyGroup.State = ArmyState.Staging;
                RallyUnitsToStaging();
                break;
        }

        // Draw debug info
        DrawDebug();
    }

    /// <summary>
    /// Checks if our base is under attack.
    /// </summary>
    private bool IsBaseUnderAttack(Player self)
    {
        if (_game == null) return false;

        var startPos = new Position(
            self.GetStartLocation().X * 32 + 64,
            self.GetStartLocation().Y * 32 + 48);

        foreach (var enemy in _game.GetAllUnits())
        {
            if (enemy.GetPlayer() == self) continue;
            if (!enemy.Exists()) continue;
            if (!enemy.GetUnitType().CanAttack()) continue;

            var distToBase = GetDistance(enemy.GetPosition(), startPos);
            if (distToBase < 800) // Enemy within ~25 tiles of base
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Commands all army units to defend the base.
    /// </summary>
    private void DefendBase(Player self)
    {
        if (_game == null) return;

        var startPos = new Position(
            self.GetStartLocation().X * 32 + 64,
            self.GetStartLocation().Y * 32 + 48);

        // Find enemies near base
        var nearbyEnemies = new List<Unit>();
        foreach (var enemy in _game.GetAllUnits())
        {
            if (enemy.GetPlayer() == self) continue;
            if (!enemy.Exists()) continue;

            var distToBase = GetDistance(enemy.GetPosition(), startPos);
            if (distToBase < 1000)
            {
                nearbyEnemies.Add(enemy);
            }
        }

        if (nearbyEnemies.Count > 0)
        {
            // Focus fire on closest threat
            FocusFire(nearbyEnemies);
        }
        else
        {
            // Move to base to defend
            foreach (var unitId in _armyGroup.Units)
            {
                var unit = _game.GetUnit(unitId);
                if (unit == null || !unit.Exists()) continue;
                if (!unit.IsMoving() && !unit.IsAttacking())
                {
                    unit.Attack(startPos);
                }
            }
        }
    }

    public void OnGameEnd()
    {
        _armyGroup.Clear();
        _stagingPosition = null;
        _targetPosition = null;
        _game = null;
    }

    private void RallyUnitsToStaging()
    {
        if (_game == null || _stagingPosition == null) return;

        foreach (var unitId in _armyGroup.Units)
        {
            var unit = _game.GetUnit(unitId);
            if (unit == null || !unit.Exists()) continue;

            // Only move if not at staging position and not already moving
            var distToStaging = GetDistance(unit.GetPosition(), _stagingPosition.Value);
            if (distToStaging > BotConstants.StagingDistance / 2 && !unit.IsMoving())
            {
                unit.Move(_stagingPosition.Value);
            }
        }
    }

    private static int GetDistance(Position a, Position b)
    {
        var dx = a.X - b.X;
        var dy = a.Y - b.Y;
        return (int)Math.Sqrt(dx * dx + dy * dy);
    }

    private void DrawDebug()
    {
        if (_game == null) return;

        // NOTE: Map circle drawing removed - was cluttering the view
        // Uncomment below to debug staging/target positions:
        // if (_stagingPosition != null)
        // {
        //     _game.DrawCircleMap(_stagingPosition.Value, BotConstants.StagingDistance / 2, Color.Cyan);
        //     _game.DrawTextMap(_stagingPosition.Value, "Stage");
        // }
        // if (_targetPosition != null && _armyGroup.State == ArmyState.Attacking)
        // {
        //     _game.DrawCircleMap(_targetPosition.Value, 50, Color.Orange);
        //     _game.DrawTextMap(_targetPosition.Value, "Target");
        // }

        // Draw debug text - line 7 (after Defense on line 6)
        var y = BotConstants.DebugTextY + BotConstants.DebugTextLineHeight * 7;
        _game.DrawTextScreen(BotConstants.DebugTextX, y,
            $"Army: {ArmySupply}/{_attackThreshold} supply, {UnitCount} units, State: {CurrentState}");
    }
}
