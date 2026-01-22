using BWAPI.NET;
using Shared.Config;
using Shared.Helpers;
using Shared.Models;

namespace Shared.Managers;

/// <summary>
/// Manages choke point identification and defensive unit positioning.
/// </summary>
public class DefenseManager : IDefenseManager
{
    private Game? _game;
    private Player? _self;
    private readonly List<ChokePoint> _chokePoints = new();
    private readonly Dictionary<int, int> _defenders = new(); // unitId -> chokePointIndex
    private Position? _primaryDefensePosition;
    private Position? _basePosition;

    public IReadOnlyList<ChokePoint> ChokePoints => _chokePoints.AsReadOnly();
    public Position? PrimaryDefensePosition => _primaryDefensePosition;
    public int DefenderCount => _defenders.Count;

    public void Initialize(Game game)
    {
        _game = game;
        _self = game?.Self();
        _chokePoints.Clear();
        _defenders.Clear();
        _primaryDefensePosition = null;

        // Calculate base position
        if (_self != null)
        {
            var start = _self.GetStartLocation();
            _basePosition = new Position(start.X * 32 + 64, start.Y * 32 + 48);
        }
    }

    public void AnalyzeMap()
    {
        if (_game == null || _self == null) return;

        var startLocation = _self.GetStartLocation();
        var foundChokePoints = MapAnalyzer.FindChokePoints(_game, startLocation);

        _chokePoints.Clear();
        _chokePoints.AddRange(foundChokePoints);

        // Set primary defense position from first (main) choke point
        if (_chokePoints.Count > 0)
        {
            _primaryDefensePosition = _chokePoints[0].DefensePosition;
        }
        else if (_basePosition != null)
        {
            // No choke found - defend slightly in front of base
            // Find direction toward map center and put defense there
            var mapCenterX = _game.MapWidth() * 32 / 2;
            var mapCenterY = _game.MapHeight() * 32 / 2;

            var dirX = mapCenterX - _basePosition.Value.X;
            var dirY = mapCenterY - _basePosition.Value.Y;
            var length = Math.Sqrt(dirX * dirX + dirY * dirY);
            if (length > 0)
            {
                var defX = (int)(_basePosition.Value.X + (dirX / length) * 200);
                var defY = (int)(_basePosition.Value.Y + (dirY / length) * 200);
                _primaryDefensePosition = new Position(defX, defY);

                // Create a synthetic choke point
                _chokePoints.Add(new ChokePoint
                {
                    Position = _primaryDefensePosition.Value,
                    DefensePosition = _primaryDefensePosition.Value,
                    Width = 200,
                    NearestBaseIndex = 0
                });
            }
        }
    }

    public void AssignDefender(Unit unit)
    {
        if (_game == null || unit == null) return;
        if (_chokePoints.Count == 0) return;

        // Don't reassign if already defending
        if (_defenders.ContainsKey(unit.GetID())) return;

        // Find closest choke point
        var closestChokeIndex = 0;
        var closestDistance = int.MaxValue;

        for (var i = 0; i < _chokePoints.Count; i++)
        {
            var distance = unit.GetDistance(_chokePoints[i].DefensePosition);
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestChokeIndex = i;
            }
        }

        _defenders[unit.GetID()] = closestChokeIndex;

        // Move unit to defense position
        var defensePos = _chokePoints[closestChokeIndex].DefensePosition;
        if (!unit.IsMoving() || unit.GetDistance(defensePos) > BotConstants.DefensePositionOffset)
        {
            unit.Move(defensePos);
        }
    }

    public void ReleaseDefender(Unit unit)
    {
        if (unit == null) return;
        _defenders.Remove(unit.GetID());
    }

    public void EngageThreats()
    {
        if (_game == null || _self == null) return;

        // Get all our defending units
        var defenderUnits = new List<Unit>();
        foreach (var unitId in _defenders.Keys.ToList())
        {
            var unit = _game.GetUnit(unitId);
            if (unit == null || !unit.Exists())
            {
                _defenders.Remove(unitId);
                continue;
            }
            defenderUnits.Add(unit);
        }

        if (defenderUnits.Count == 0) return;

        // Find ALL enemies approaching our base or choke (wider scan radius)
        var threats = new List<Unit>();
        foreach (var enemy in _game.GetAllUnits())
        {
            if (enemy.GetPlayer() == _self) continue;
            if (!enemy.Exists()) continue;
            if (enemy.GetUnitType().IsBuilding()) continue; // Ignore buildings

            // Check distance to base
            if (_basePosition != null)
            {
                var distToBase = GetDistance(enemy.GetPosition(), _basePosition.Value);
                if (distToBase < 1000) // Wide scan - ~31 tiles
                {
                    threats.Add(enemy);
                    continue;
                }
            }

            // Check distance to choke points
            foreach (var choke in _chokePoints)
            {
                var distToChoke = GetDistance(enemy.GetPosition(), choke.DefensePosition);
                if (distToChoke < 600) // ~18 tiles
                {
                    threats.Add(enemy);
                    break;
                }
            }
        }

        // If enemies detected, engage them with focus fire
        if (threats.Count > 0)
        {
            // Priority: attack units that can fight back, then lowest HP
            var target = threats
                .Where(e => e.Exists() && e.GetHitPoints() > 0)
                .OrderBy(e => e.GetUnitType().CanAttack() ? 0 : 1) // Prioritize threats
                .ThenBy(e => e.GetHitPoints())
                .FirstOrDefault();

            if (target != null)
            {
                foreach (var defender in defenderUnits)
                {
                    // Attack the target
                    defender.Attack(target);
                }
            }
        }
        else
        {
            // No enemies - make sure defenders stay at positions
            foreach (var defender in defenderUnits)
            {
                if (!_defenders.TryGetValue(defender.GetID(), out var chokeIndex)) continue;
                if (chokeIndex >= _chokePoints.Count) continue;

                var defensePos = _chokePoints[chokeIndex].DefensePosition;
                var distToPos = GetDistance(defender.GetPosition(), defensePos);

                // If too far from defense position and not doing anything important, move back
                if (distToPos > 100 && !defender.IsAttacking() && !defender.IsMoving())
                {
                    defender.Attack(defensePos); // Attack-move to be ready
                }
                else if (distToPos > 300)
                {
                    // Way too far, definitely move back
                    defender.Attack(defensePos);
                }
            }
        }
    }

    private static int GetDistance(Position a, Position b)
    {
        var dx = a.X - b.X;
        var dy = a.Y - b.Y;
        return (int)Math.Sqrt(dx * dx + dy * dy);
    }

    public void Update()
    {
        if (_game == null) return;

        // Check for enemy threats and engage
        EngageThreats();

        // Clean up destroyed units
        foreach (var unitId in _defenders.Keys.ToList())
        {
            var unit = _game.GetUnit(unitId);
            if (unit == null || !unit.Exists())
            {
                _defenders.Remove(unitId);
            }
        }

        // Draw debug info
        DrawDebug();
    }

    public void OnGameEnd()
    {
        _chokePoints.Clear();
        _defenders.Clear();
        _primaryDefensePosition = null;
        _game = null;
    }

    private void DrawDebug()
    {
        if (_game == null) return;

        // NOTE: Map circle drawing removed - was cluttering the view
        // Uncomment below to debug choke point detection:
        // foreach (var choke in _chokePoints)
        // {
        //     _game.DrawCircleMap(choke.Position, choke.Width / 2, Color.Red);
        //     _game.DrawTextMap(choke.Position, "Choke");
        //     _game.DrawCircleMap(choke.DefensePosition, 20, Color.Green);
        //     _game.DrawTextMap(choke.DefensePosition, "Defend");
        // }

        // Draw debug text - line 6 (after Economy on lines 4-5)
        var y = BotConstants.DebugTextY + BotConstants.DebugTextLineHeight * 6;
        _game.DrawTextScreen(BotConstants.DebugTextX, y, $"Defense: {DefenderCount} defenders, {_chokePoints.Count} chokes");
    }
}
