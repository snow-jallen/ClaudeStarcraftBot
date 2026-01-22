using BWAPI.NET;
using Shared.Config;
using Shared.Helpers;
using Shared.Models;

namespace Shared.Managers;

/// <summary>
/// Manages worker assignment, resource gathering, and worker production.
/// Implements US1: Efficient Resource Gathering.
/// </summary>
public class EconomyManager : IEconomyManager
{
    private Game? _game;
    private Player? _self;

    // Worker tracking
    private readonly Dictionary<int, WorkerAssignment> _workerAssignments = new();
    private readonly List<BaseInfo> _bases = new();

    // Frame tracking for periodic updates
    private int _lastReassignFrame = 0;

    // Track last train command frame per command center to avoid latency issues
    private readonly Dictionary<int, int> _lastTrainCommandFrame = new();
    private const int TrainCommandCooldown = 24; // ~1 second cooldown between train commands

    public int TotalWorkerCount => _workerAssignments.Count;

    public void Initialize(Game game)
    {
        _game = game;
        _self = game?.Self();

        if (_game == null || _self == null) return;

        // Find initial base and workers
        InitializeBaseInfo();
        InitializeWorkers();
    }

    /// <summary>
    /// Detects initial base location and nearby resources.
    /// </summary>
    private void InitializeBaseInfo()
    {
        if (_game == null || _self == null) return;

        // Find command center
        foreach (var unit in _self.GetUnits())
        {
            if (!unit.IsResourceDepot()) continue;

            var baseInfo = new BaseInfo
            {
                Position = unit.GetTilePosition(),
                IsMain = true,
                CommandCenterId = unit.GetID()
            };

            // Find nearby minerals
            foreach (var mineral in _game.GetMinerals())
            {
                var distance = unit.GetDistance(mineral);
                if (distance < 400) // Close enough to be part of this base
                {
                    baseInfo.MineralPatchIds.Add(mineral.GetID());
                }
            }

            // Find nearby geysers
            foreach (var geyser in _game.GetGeysers())
            {
                var distance = unit.GetDistance(geyser);
                if (distance < 400)
                {
                    baseInfo.GeyserIds.Add(geyser.GetID());
                }
            }

            _bases.Add(baseInfo);
            break; // Only main base for now
        }
    }

    /// <summary>
    /// Registers initial workers and assigns them to gather.
    /// </summary>
    private void InitializeWorkers()
    {
        if (_game == null || _self == null) return;

        foreach (var unit in _self.GetUnits())
        {
            if (!unit.IsWorkerUnit()) continue;

            AssignIdleWorker(unit);
        }
    }

    public void Update()
    {
        if (_game == null || _self == null) return;

        var currentFrame = _game.GetFrameCount();

        // Reassign idle workers periodically
        if (currentFrame - _lastReassignFrame >= BotConstants.WorkerReassignInterval)
        {
            ReassignIdleWorkers();
            _lastReassignFrame = currentFrame;
        }

        // Try to queue new workers if needed
        TryQueueWorker();

        // Balance workers between bases
        BalanceWorkers();

        // Draw debug info
        DrawDebug();
    }

    public void OnGameEnd()
    {
        _workerAssignments.Clear();
        _bases.Clear();
        _lastTrainCommandFrame.Clear();
    }

    public void AssignIdleWorker(Unit worker)
    {
        if (worker == null || _game == null) return;

        var workerId = worker.GetID();

        // Create or update assignment
        if (!_workerAssignments.TryGetValue(workerId, out var assignment))
        {
            assignment = new WorkerAssignment(workerId);
            _workerAssignments[workerId] = assignment;
        }

        // Find closest mineral to assign
        var closestMineral = FindClosestMineral(worker);
        if (closestMineral != null)
        {
            worker.Gather(closestMineral);
            assignment.Task = WorkerTask.Mining;
            assignment.TargetId = closestMineral.GetID();

            // Update base assignment count
            UpdateBaseWorkerCount();
        }
    }

    /// <summary>
    /// Finds the closest mineral patch to a worker.
    /// </summary>
    private Unit? FindClosestMineral(Unit worker)
    {
        if (_game == null) return null;

        Unit? closest = null;
        var closestDistance = int.MaxValue;

        foreach (var mineral in _game.GetMinerals())
        {
            var distance = worker.GetDistance(mineral);
            if (distance < closestDistance)
            {
                closest = mineral;
                closestDistance = distance;
            }
        }

        return closest;
    }

    public Unit? RequestBuilder(TilePosition buildPosition)
    {
        if (_game == null || _self == null) return null;

        // Find closest mining worker to build position
        Unit? bestWorker = null;
        var bestDistance = int.MaxValue;

        foreach (var unit in _self.GetUnits())
        {
            if (!unit.IsWorkerUnit()) continue;

            // Prefer workers that are mining (not gas or building)
            if (_workerAssignments.TryGetValue(unit.GetID(), out var assignment))
            {
                if (assignment.Task != WorkerTask.Mining && assignment.Task != WorkerTask.Idle)
                    continue;
            }

            var distance = unit.GetDistance(new Position(buildPosition.X * 32, buildPosition.Y * 32));
            if (distance < bestDistance)
            {
                bestWorker = unit;
                bestDistance = distance;
            }
        }

        if (bestWorker != null && _workerAssignments.TryGetValue(bestWorker.GetID(), out var workerAssignment))
        {
            workerAssignment.Task = WorkerTask.Building;
        }

        return bestWorker;
    }

    public void ReturnWorkerToMining(Unit worker)
    {
        if (worker == null) return;

        var workerId = worker.GetID();
        if (_workerAssignments.TryGetValue(workerId, out var assignment))
        {
            assignment.Task = WorkerTask.Mining;
        }

        AssignIdleWorker(worker);
    }

    public void BalanceWorkers()
    {
        // Only balance if we have multiple bases
        if (_bases.Count < 2) return;

        // Find saturated and unsaturated bases
        BaseInfo? saturatedBase = null;
        BaseInfo? unsaturatedBase = null;

        foreach (var baseInfo in _bases)
        {
            if (baseInfo.IsSaturated && saturatedBase == null)
                saturatedBase = baseInfo;
            if (baseInfo.NeedsWorkers && unsaturatedBase == null)
                unsaturatedBase = baseInfo;
        }

        // Transfer worker if needed
        if (saturatedBase != null && unsaturatedBase != null)
        {
            // Find a worker at the saturated base to transfer
            // Implementation would involve moving worker to expansion
        }
    }

    public bool TryQueueWorker()
    {
        if (_game == null || _self == null) return false;

        var currentFrame = _game.GetFrameCount();

        // Check if we need more workers - ALWAYS train up to at least 16 workers
        var targetWorkers = CalculateTargetWorkerCount();
        var minWorkers = 16; // Always want at least 16 workers for one base
        var actualTarget = Math.Max(targetWorkers, minWorkers);

        if (TotalWorkerCount >= actualTarget) return false;

        // Check resources (keep small reserve for buildings)
        if (_self.Minerals() < 50) return false;

        // Check supply - need at least 1 supply (2 BWAPI units) for an SCV
        var supplyRemaining = _self.SupplyTotal() - _self.SupplyUsed();
        if (supplyRemaining < 2) return false;

        // Determine worker type based on race
        var race = _self.GetRace();
        UnitType workerType;
        if (race == Race.Terran)
            workerType = UnitType.Terran_SCV;
        else if (race == Race.Protoss)
            workerType = UnitType.Protoss_Probe;
        else
            workerType = UnitType.Zerg_Drone;

        // Find resource depot to produce from - works for any race
        foreach (var unit in _self.GetUnits())
        {
            // Use IsResourceDepot to work with any race (CC, Nexus, Hatchery)
            if (!unit.GetUnitType().IsResourceDepot()) continue;
            if (!unit.IsCompleted()) continue;
            if (unit.IsTraining()) continue; // Already training something

            var unitId = unit.GetID();

            // Debug: Check if we can train
            var canTrain = unit.CanTrain(workerType);

            // Debug output
            _game.DrawTextScreen(200, 10, $"Depot: {unit.GetUnitType()}, canTrain({workerType})={canTrain}");

            // Train worker for this race
            var trainResult = unit.Train(workerType);

            _game.DrawTextScreen(200, 22, $"Train result: {trainResult}");

            if (trainResult)
            {
                _lastTrainCommandFrame[unitId] = currentFrame;
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Calculates the target worker count based on bases and saturation.
    /// </summary>
    private int CalculateTargetWorkerCount()
    {
        var target = 0;
        foreach (var baseInfo in _bases)
        {
            target += baseInfo.OptimalWorkers;
        }
        // Always return at least 16 even if base detection failed
        return Math.Max(Math.Min(target, BotConstants.TargetWorkerCount), 16);
    }

    public void OnRefineryComplete(Unit refinery)
    {
        if (refinery == null || _game == null || _self == null) return;

        // Find the base this refinery belongs to
        foreach (var baseInfo in _bases)
        {
            foreach (var geyserId in baseInfo.GeyserIds)
            {
                var geyser = _game.GetUnit(geyserId);
                if (geyser != null && refinery.GetDistance(geyser) < 50)
                {
                    baseInfo.RefineryIds.Add(refinery.GetID());
                    break;
                }
            }
        }

        // Assign 3 workers to gas
        AssignGasWorkers(refinery, BotConstants.WorkersPerRefinery);
    }

    /// <summary>
    /// Assigns workers to gather gas from a refinery.
    /// </summary>
    private void AssignGasWorkers(Unit refinery, int count)
    {
        if (_game == null || _self == null) return;

        var assigned = 0;
        foreach (var unit in _self.GetUnits())
        {
            if (assigned >= count) break;
            if (!unit.IsWorkerUnit()) continue;

            // Only take workers that are mining minerals
            if (_workerAssignments.TryGetValue(unit.GetID(), out var assignment))
            {
                if (assignment.Task != WorkerTask.Mining) continue;

                unit.Gather(refinery);
                assignment.Task = WorkerTask.Gas;
                assignment.TargetId = refinery.GetID();
                assigned++;
            }
        }
    }

    public void OnWorkerDestroyed(Unit worker)
    {
        if (worker == null) return;
        _workerAssignments.Remove(worker.GetID());
        UpdateBaseWorkerCount();
    }

    /// <summary>
    /// Reassigns any idle workers to gather resources.
    /// </summary>
    private void ReassignIdleWorkers()
    {
        if (_game == null || _self == null) return;

        foreach (var unit in _self.GetUnits())
        {
            if (!unit.IsWorkerUnit()) continue;
            if (!unit.IsIdle()) continue;

            // Check if worker is supposed to be doing something
            if (_workerAssignments.TryGetValue(unit.GetID(), out var assignment))
            {
                if (assignment.Task == WorkerTask.Building)
                {
                    // Building complete, return to mining
                    ReturnWorkerToMining(unit);
                }
                else if (assignment.Task == WorkerTask.Mining || assignment.Task == WorkerTask.Gas)
                {
                    // Reassign to continue gathering
                    AssignIdleWorker(unit);
                }
            }
            else
            {
                // Unknown worker, assign to gather
                AssignIdleWorker(unit);
            }
        }
    }

    /// <summary>
    /// Updates worker counts for each base.
    /// </summary>
    private void UpdateBaseWorkerCount()
    {
        foreach (var baseInfo in _bases)
        {
            baseInfo.AssignedWorkers = 0;
        }

        // Count workers per base (simplified - uses first base for now)
        if (_bases.Count > 0)
        {
            _bases[0].AssignedWorkers = _workerAssignments.Count;
        }
    }

    /// <summary>
    /// Draws debug information about economy state.
    /// </summary>
    private void DrawDebug()
    {
        if (_game == null || _self == null) return;

        var y = BotConstants.DebugTextY + (BotConstants.DebugTextLineHeight * 4);

        // Count resource depots and their status for debugging
        var depotCount = 0;
        var depotTraining = 0;
        var depotCompleted = 0;
        var depotType = "none";
        foreach (var unit in _self.GetUnits())
        {
            if (unit.GetUnitType().IsResourceDepot())
            {
                depotCount++;
                depotType = unit.GetUnitType().ToString();
                if (unit.IsCompleted()) depotCompleted++;
                if (unit.IsTraining()) depotTraining++;
            }
        }

        _game.DrawTextScreen(BotConstants.DebugTextX, y, $"Workers: {TotalWorkerCount}/{CalculateTargetWorkerCount()}, Depot({depotType}): {depotCompleted}/{depotCount} (training:{depotTraining})");
        y += BotConstants.DebugTextLineHeight;

        foreach (var baseInfo in _bases)
        {
            var status = baseInfo.IsSaturated ? "SATURATED" : $"need {baseInfo.WorkersNeeded}";
            _game.DrawTextScreen(BotConstants.DebugTextX, y, $"Base: {baseInfo.AssignedWorkers}/{baseInfo.OptimalWorkers} ({status})");
            y += BotConstants.DebugTextLineHeight;
        }
    }
}
