using BWAPI.NET;
using Shared.Config;
using Shared.Helpers;
using Shared.Models;
using Shared.Strategies;

namespace Shared.Managers;

/// <summary>
/// Executes build orders by tracking supply triggers and managing construction.
/// Implements US2: Build Order Execution.
/// </summary>
public class BuildOrderManager : IBuildOrderManager
{
    private Game? _game;
    private Player? _self;
    private IEconomyManager? _economyManager;

    private BuildOrder? _buildOrder;

    // Track pending supply depot construction
    private bool _isBuildingSupply = false;
    private int _supplyBuilderId = -1;
    private int _supplyBuildStartFrame = 0;
    private const int BuildCommandTimeout = 200; // ~8 seconds at fastest speed

    // Track all pending builds (builderId -> startFrame)
    private readonly Dictionary<int, int> _pendingBuilds = new();

    // Track last train command frame per production building to avoid latency issues
    private readonly Dictionary<int, int> _lastTrainCommandFrame = new();
    private const int TrainCommandCooldown = 24; // ~1 second cooldown between train commands

    public string CurrentBuildOrderName => _buildOrder?.Name ?? "None";
    public bool IsBuildOrderComplete => _buildOrder?.IsComplete ?? true;

    public GamePhase CurrentPhase
    {
        get
        {
            if (_game == null) return GamePhase.EarlyGame;

            var frameCount = _game.GetFrameCount();
            // Roughly: Early game < 5 min, Mid game 5-12 min, Late game > 12 min
            // At 24 fps: 5 min = 7200 frames, 12 min = 17280 frames
            if (frameCount < 7200) return GamePhase.EarlyGame;
            if (frameCount < 17280) return GamePhase.MidGame;
            return GamePhase.LateGame;
        }
    }

    /// <summary>
    /// Sets the economy manager reference for requesting builders.
    /// </summary>
    public void SetEconomyManager(IEconomyManager economyManager)
    {
        _economyManager = economyManager;
    }

    public void Initialize(Game game)
    {
        _game = game;
        _self = game?.Self();

        // Default to 1 Rax FE if no build order set
        if (_buildOrder == null)
        {
            SetBuildOrder(TerranBuildOrders.OneRaxFE);
        }
    }

    public void Update()
    {
        if (_game == null || _self == null) return;

        // Check for stale/failed pending builds
        CheckPendingBuilds();

        // Priority 1: Build supply if needed
        TryBuildSupply();

        // Priority 2: Build basic military production building if we don't have one
        TryBuildMilitaryProduction();

        // Priority 3: Execute next build order item (only if playing Terran - build order is Terran-specific)
        if (_self.GetRace() == Race.Terran && _buildOrder != null && !_buildOrder.IsComplete)
        {
            TryExecuteNextItem();
        }

        // Priority 4: Continuous production
        ContinuousProduction();

        // Draw debug info
        DrawDebug();
    }

    /// <summary>
    /// Builds basic military production building if we don't have one.
    /// Terran: Barracks, Protoss: Gateway, Zerg: Spawning Pool
    /// </summary>
    private bool TryBuildMilitaryProduction()
    {
        if (_game == null || _self == null || _economyManager == null) return false;

        var race = _self.GetRace();
        UnitType buildingType;

        if (race == Race.Terran)
            buildingType = UnitType.Terran_Barracks;
        else if (race == Race.Protoss)
            buildingType = UnitType.Protoss_Gateway;
        else
            buildingType = UnitType.Zerg_Spawning_Pool;

        // Check if we already have one (or one is being built)
        var count = 0;
        foreach (var unit in _self.GetUnits())
        {
            if (unit.GetUnitType() == buildingType)
                count++;
        }

        // Build up to 2 military production buildings
        if (count >= 2) return false;

        // Need some workers first (at least 8)
        var workerCount = 0;
        foreach (var unit in _self.GetUnits())
        {
            if (unit.GetUnitType().IsWorker())
                workerCount++;
        }
        if (workerCount < 8) return false;

        // Check resources
        var cost = buildingType.MineralPrice();
        if (_self.Minerals() < cost + 50) return false; // Keep some reserve

        // Find build location
        var buildLocation = FindBuildLocation(buildingType, false);
        if (buildLocation == null) return false;

        // Request builder
        var builder = _economyManager.RequestBuilder(buildLocation.Value);
        if (builder == null) return false;

        // Build it
        if (builder.Build(buildingType, buildLocation.Value))
        {
            _pendingBuilds[builder.GetID()] = _game.GetFrameCount();
            return true;
        }

        _economyManager.ReturnWorkerToMining(builder);
        return false;
    }

    /// <summary>
    /// Continuously produces military units - PRIORITY IS MARINES FOR DEFENSE.
    /// </summary>
    private void ContinuousProduction()
    {
        if (_game == null || _self == null) return;

        // Basic military units are TOP PRIORITY - works for any race
        ProduceBasicMilitary();

        // Only produce other units if we have excess resources
        if (_self.Minerals() > 400)
        {
            // Produce Tanks from Factory (if has machine shop)
            ProduceFromBuilding(UnitType.Terran_Factory, UnitType.Terran_Siege_Tank_Tank_Mode);
        }
    }

    /// <summary>
    /// Produces basic military units from production buildings - works for any race.
    /// Terran: Marines from Barracks
    /// Protoss: Zealots from Gateway
    /// Zerg: Zerglings from Hatchery (requires spawning pool)
    /// </summary>
    private void ProduceBasicMilitary()
    {
        if (_self == null || _game == null) return;

        var race = _self.GetRace();

        // Determine building type and unit type based on race
        UnitType buildingType;
        UnitType unitType;

        if (race == Race.Terran)
        {
            buildingType = UnitType.Terran_Barracks;
            unitType = UnitType.Terran_Marine;
        }
        else if (race == Race.Protoss)
        {
            buildingType = UnitType.Protoss_Gateway;
            unitType = UnitType.Protoss_Zealot;
        }
        else // Zerg
        {
            buildingType = UnitType.Zerg_Hatchery;
            unitType = UnitType.Zerg_Zergling;
        }

        var mineralCost = unitType.MineralPrice();

        // Check supply
        var supplyRemaining = _self.SupplyTotal() - _self.SupplyUsed();
        if (supplyRemaining < 2) return;

        // Count military buildings for debug
        var buildingCount = 0;
        var buildingCompleted = 0;
        var buildingTraining = 0;
        var lastTrainResult = "none";

        // Count buildings
        foreach (var unit in _self.GetUnits())
        {
            var ut = unit.GetUnitType();
            // For Zerg, also count Lair and Hive
            if (ut == buildingType ||
                (race == Race.Zerg && (ut == UnitType.Zerg_Lair || ut == UnitType.Zerg_Hive)))
            {
                buildingCount++;
                if (unit.IsCompleted()) buildingCompleted++;
                if (unit.IsTraining()) buildingTraining++;
            }
        }

        // Debug output
        _game.DrawTextScreen(200, 34, $"{buildingType}: {buildingCompleted}/{buildingCount} (training:{buildingTraining})");

        // Try to train from idle buildings
        foreach (var unit in _self.GetUnits())
        {
            var ut = unit.GetUnitType();
            if (ut != buildingType &&
                !(race == Race.Zerg && (ut == UnitType.Zerg_Lair || ut == UnitType.Zerg_Hive)))
                continue;
            if (!unit.IsCompleted()) continue;
            if (unit.IsTraining()) continue;

            // Check if we can afford the unit
            if (_self.Minerals() < mineralCost) break;

            // Try to train
            var canTrain = unit.CanTrain(unitType);
            var result = unit.Train(unitType);
            lastTrainResult = $"canTrain={canTrain}, result={result}";
        }

        _game.DrawTextScreen(200, 46, $"{unitType}: {lastTrainResult}");
    }

    /// <summary>
    /// Produces a unit from available production buildings of the specified type.
    /// </summary>
    private void ProduceFromBuilding(UnitType producerType, UnitType unitType)
    {
        if (_self == null || _game == null) return;

        var currentFrame = _game.GetFrameCount();
        var mineralCost = unitType.MineralPrice();
        var gasCost = unitType.GasPrice();

        // Check if we can afford it
        if (_self.Minerals() < mineralCost) return;
        if (_self.Gas() < gasCost) return;

        // Check supply (both values are in BWAPI doubled units, so comparison is correct)
        var supplyRemaining = _self.SupplyTotal() - _self.SupplyUsed();
        var supplyCost = unitType.SupplyRequired(); // Also in doubled units
        if (supplyRemaining < supplyCost) return;

        // Find idle production building
        foreach (var unit in _self.GetUnits())
        {
            if (unit.GetUnitType() != producerType) continue;
            if (!unit.IsCompleted()) continue;
            if (unit.IsTraining()) continue;

            var unitId = unit.GetID();

            // Check cooldown to avoid command spam due to latency frame gaps
            if (_lastTrainCommandFrame.TryGetValue(unitId, out var lastFrame))
            {
                if (currentFrame - lastFrame < TrainCommandCooldown)
                {
                    continue; // Still in cooldown
                }
            }

            // For tanks, need machine shop addon
            if (unitType == UnitType.Terran_Siege_Tank_Tank_Mode)
            {
                if (unit.GetAddon() == null) continue;
            }

            // Train the unit
            if (unit.Train(unitType))
            {
                _lastTrainCommandFrame[unitId] = currentFrame;
            }
            return; // Only produce one per frame per type
        }
    }

    /// <summary>
    /// Checks if we have a completed building of the specified type.
    /// </summary>
    private bool HasBuilding(UnitType buildingType)
    {
        if (_self == null) return false;

        foreach (var unit in _self.GetUnits())
        {
            if (unit.GetUnitType() == buildingType && unit.IsCompleted())
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Checks pending builds and resets flags if they timed out or failed.
    /// </summary>
    private void CheckPendingBuilds()
    {
        if (_game == null || _self == null) return;

        var currentFrame = _game.GetFrameCount();

        // Check supply depot build status
        if (_isBuildingSupply && _supplyBuilderId >= 0)
        {
            var builder = _game.GetUnit(_supplyBuilderId);

            // Check if build timed out
            if (currentFrame - _supplyBuildStartFrame > BuildCommandTimeout)
            {
                // Timed out - reset and try again
                _isBuildingSupply = false;
                _supplyBuilderId = -1;

                // Return worker to mining if still exists
                if (builder != null && builder.Exists() && _economyManager != null)
                {
                    _economyManager.ReturnWorkerToMining(builder);
                }
                return;
            }

            // Check if builder is actually constructing something
            if (builder != null && builder.Exists())
            {
                // If worker is constructing, great - keep waiting
                if (builder.IsConstructing())
                {
                    return; // Build in progress
                }

                var framesSinceCommand = currentFrame - _supplyBuildStartFrame;

                // Give worker time to reach build site (72 frames = ~3 seconds)
                if (framesSinceCommand < 72)
                {
                    return; // Still waiting for worker to reach build site
                }

                // After grace period, if worker is NOT constructing, the build failed
                // This catches: idle workers, workers that returned to mining, etc.
                // Key insight: we only care if they're constructing - anything else means failure
                _isBuildingSupply = false;
                _supplyBuilderId = -1;
                if (_economyManager != null)
                {
                    _economyManager.ReturnWorkerToMining(builder);
                }
            }
            else
            {
                // Builder died or doesn't exist
                _isBuildingSupply = false;
                _supplyBuilderId = -1;
            }
        }

        // Clean up general pending builds
        var keysToRemove = new List<int>();
        foreach (var (builderId, startFrame) in _pendingBuilds)
        {
            if (currentFrame - startFrame > BuildCommandTimeout)
            {
                keysToRemove.Add(builderId);
                var builder = _game.GetUnit(builderId);
                if (builder != null && builder.Exists() && _economyManager != null)
                {
                    _economyManager.ReturnWorkerToMining(builder);
                }
            }
            else
            {
                var builder = _game.GetUnit(builderId);
                if (builder == null || !builder.Exists())
                {
                    keysToRemove.Add(builderId);
                }
                else if (builder.IsConstructing())
                {
                    // Build started successfully, remove from pending
                    keysToRemove.Add(builderId);
                }
            }
        }

        foreach (var key in keysToRemove)
        {
            _pendingBuilds.Remove(key);
        }
    }

    public void OnGameEnd()
    {
        _buildOrder = null;
        _isBuildingSupply = false;
        _supplyBuilderId = -1;
        _supplyBuildStartFrame = 0;
        _pendingBuilds.Clear();
        _lastTrainCommandFrame.Clear();
    }

    public void SetBuildOrder(BuildOrder buildOrder)
    {
        _buildOrder = buildOrder;
        _buildOrder.CurrentIndex = 0;

        // Reset all items
        foreach (var item in _buildOrder.Items)
        {
            item.IsStarted = false;
            item.IsCompleted = false;
        }
    }

    public bool TryExecuteNextItem()
    {
        if (_game == null || _self == null || _buildOrder == null) return false;
        if (_buildOrder.IsComplete) return false;

        var nextItem = _buildOrder.NextItem;
        if (nextItem == null || nextItem.IsStarted) return false;

        // Check supply trigger
        // IMPORTANT: BWAPI returns supply in "half-supply" units (doubled)
        // Build orders use human-readable supply (e.g., 9 = 9 supply)
        // So we divide BWAPI value by 2 to get real supply
        var currentSupply = _self.SupplyUsed() / 2;
        if (currentSupply < nextItem.SupplyTrigger) return false;

        // Check resources
        var mineralCost = nextItem.UnitType.MineralPrice();
        var gasCost = nextItem.UnitType.GasPrice();

        if (_self.Minerals() < mineralCost || _self.Gas() < gasCost) return false;

        // Execute the build order item
        if (nextItem.IsBuilding)
        {
            return TryBuildStructure(nextItem);
        }
        else
        {
            return TryTrainUnit(nextItem);
        }
    }

    /// <summary>
    /// Attempts to build a structure from the build order.
    /// </summary>
    private bool TryBuildStructure(BuildOrderItem item)
    {
        if (_game == null || _self == null || _economyManager == null) return false;

        // Find a suitable build location
        var buildLocation = FindBuildLocation(item.UnitType, item.AtExpansion);
        if (buildLocation == null) return false;

        // Request a builder
        var builder = _economyManager.RequestBuilder(buildLocation.Value);
        if (builder == null) return false;

        // Issue build command
        if (builder.Build(item.UnitType, buildLocation.Value))
        {
            item.IsStarted = true;
            _pendingBuilds[builder.GetID()] = _game.GetFrameCount();
            return true;
        }

        // Build command failed immediately, return worker
        _economyManager.ReturnWorkerToMining(builder);
        return false;
    }

    /// <summary>
    /// Attempts to train a unit from the build order.
    /// </summary>
    private bool TryTrainUnit(BuildOrderItem item)
    {
        if (_game == null || _self == null) return false;

        var currentFrame = _game.GetFrameCount();

        // Find appropriate production building
        var producer = FindProducer(item.UnitType);
        if (producer == null) return false;

        var producerId = producer.GetID();

        // Check cooldown to avoid command spam due to latency frame gaps
        if (_lastTrainCommandFrame.TryGetValue(producerId, out var lastFrame))
        {
            if (currentFrame - lastFrame < TrainCommandCooldown)
            {
                return false; // Still in cooldown
            }
        }

        // Train the unit
        if (producer.Train(item.UnitType))
        {
            item.IsStarted = true;
            _lastTrainCommandFrame[producerId] = currentFrame;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Finds a production building that can train the specified unit.
    /// </summary>
    private Unit? FindProducer(UnitType unitType)
    {
        if (_self == null || _game == null) return null;

        var currentFrame = _game.GetFrameCount();
        var producerType = unitType.WhatBuilds().First;

        foreach (var unit in _self.GetUnits())
        {
            if (unit.GetUnitType() != producerType) continue;
            if (!unit.IsCompleted()) continue;
            if (unit.IsTraining()) continue;

            // Also check cooldown - latency can cause IsTraining to return false briefly
            var unitId = unit.GetID();
            if (_lastTrainCommandFrame.TryGetValue(unitId, out var lastFrame))
            {
                if (currentFrame - lastFrame < TrainCommandCooldown)
                {
                    continue; // Recently issued a command, skip due to latency
                }
            }

            return unit;
        }

        return null;
    }

    /// <summary>
    /// Finds a suitable build location for the structure.
    /// </summary>
    private TilePosition? FindBuildLocation(UnitType buildingType, bool atExpansion)
    {
        if (_game == null || _self == null) return null;

        // Get reference position (main base or expansion)
        TilePosition reference;
        if (atExpansion)
        {
            // Find expansion location (simplified - use closest base location)
            var expansionLocation = FindExpansionLocation();
            if (expansionLocation == null) return null;
            reference = expansionLocation.Value;
        }
        else
        {
            reference = _self.GetStartLocation();
        }

        // Search for valid build location near reference
        for (var radius = 0; radius < 20; radius++)
        {
            for (var x = -radius; x <= radius; x++)
            {
                for (var y = -radius; y <= radius; y++)
                {
                    var testPos = new TilePosition(reference.X + x, reference.Y + y);

                    if (_game.CanBuildHere(testPos, buildingType))
                    {
                        return testPos;
                    }
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Finds the nearest expansion location.
    /// </summary>
    private TilePosition? FindExpansionLocation()
    {
        if (_game == null || _self == null) return null;

        var startLocation = _self.GetStartLocation();
        TilePosition? closestExpansion = null;
        var closestDistance = int.MaxValue;

        // Check all base locations
        foreach (var baseLocation in _game.GetStartLocations())
        {
            if (baseLocation.Equals(startLocation)) continue;

            var distance = Math.Abs(baseLocation.X - startLocation.X) +
                          Math.Abs(baseLocation.Y - startLocation.Y);

            if (distance < closestDistance)
            {
                closestExpansion = baseLocation;
                closestDistance = distance;
            }
        }

        return closestExpansion;
    }

    public bool TryBuildSupply()
    {
        if (_game == null || _self == null || _economyManager == null) return false;

        // Determine supply building type based on race
        var race = _self.GetRace();
        UnitType supplyType;

        if (race == Race.Terran)
            supplyType = UnitType.Terran_Supply_Depot;
        else if (race == Race.Protoss)
            supplyType = UnitType.Protoss_Pylon;
        else
        {
            // Zerg uses Overlords (trained, not built) - handle separately
            return TryTrainOverlord();
        }

        // Check if we need supply
        // BWAPI returns supply in doubled units, divide by 2 for real supply
        var supplyRemaining = (_self.SupplyTotal() - _self.SupplyUsed()) / 2;
        if (supplyRemaining > BotConstants.SupplyBuffer) return false;

        // Don't build multiple supply structures at once
        if (_isBuildingSupply) return false;

        // Check resources
        var supplyCost = supplyType.MineralPrice();
        if (_self.Minerals() < supplyCost) return false;

        // Find build location
        var buildLocation = FindBuildLocation(supplyType, false);
        if (buildLocation == null) return false;

        // Request builder
        var builder = _economyManager.RequestBuilder(buildLocation.Value);
        if (builder == null) return false;

        // Build supply structure
        if (builder.Build(supplyType, buildLocation.Value))
        {
            _isBuildingSupply = true;
            _supplyBuilderId = builder.GetID();
            _supplyBuildStartFrame = _game.GetFrameCount();
            return true;
        }

        // Build command failed, return worker to mining
        _economyManager.ReturnWorkerToMining(builder);
        return false;
    }

    /// <summary>
    /// Zerg-specific: Train an Overlord for supply.
    /// </summary>
    private bool TryTrainOverlord()
    {
        if (_game == null || _self == null) return false;

        var supplyRemaining = (_self.SupplyTotal() - _self.SupplyUsed()) / 2;
        if (supplyRemaining > BotConstants.SupplyBuffer) return false;

        if (_isBuildingSupply) return false;

        var overlordCost = UnitType.Zerg_Overlord.MineralPrice();
        if (_self.Minerals() < overlordCost) return false;

        // Find a Hatchery/Lair/Hive to train from
        foreach (var unit in _self.GetUnits())
        {
            var ut = unit.GetUnitType();
            if (ut != UnitType.Zerg_Hatchery && ut != UnitType.Zerg_Lair && ut != UnitType.Zerg_Hive)
                continue;
            if (!unit.IsCompleted()) continue;
            if (unit.IsTraining()) continue;

            if (unit.Train(UnitType.Zerg_Overlord))
            {
                _isBuildingSupply = true;
                _supplyBuildStartFrame = _game.GetFrameCount();
                return true;
            }
        }

        return false;
    }

    public void OnUnitCompleted(UnitType unitType)
    {
        // Reset supply building flag for any race's supply provider
        if (unitType == UnitType.Terran_Supply_Depot ||
            unitType == UnitType.Protoss_Pylon ||
            unitType == UnitType.Zerg_Overlord)
        {
            _isBuildingSupply = false;
            _supplyBuilderId = -1;
        }

        // Mark build order item as completed
        if (_buildOrder == null) return;

        foreach (var item in _buildOrder.Items)
        {
            if (item.IsStarted && !item.IsCompleted && item.UnitType == unitType)
            {
                item.IsCompleted = true;

                // Advance to next item if this was the current one
                if (_buildOrder.Items.IndexOf(item) == _buildOrder.CurrentIndex - 1 ||
                    (_buildOrder.CurrentIndex < _buildOrder.Items.Count &&
                     _buildOrder.Items[_buildOrder.CurrentIndex].IsStarted))
                {
                    // Already advanced, just mark complete
                }
                else if (_buildOrder.CurrentIndex < _buildOrder.Items.Count)
                {
                    _buildOrder.CurrentIndex++;
                }

                break;
            }
        }
    }

    /// <summary>
    /// Draws debug information about build order state.
    /// </summary>
    private void DrawDebug()
    {
        if (_game == null || _self == null) return;

        var y = BotConstants.DebugTextY + (BotConstants.DebugTextLineHeight * 8);

        // Show supply depot build state - critical for debugging
        var supplyRemaining = (_self.SupplyTotal() - _self.SupplyUsed()) / 2;
        var supplyStatus = _isBuildingSupply ? "BUILDING" : (supplyRemaining <= BotConstants.SupplyBuffer ? "NEED" : "OK");
        _game.DrawTextScreen(BotConstants.DebugTextX, y, $"Supply: {supplyRemaining} remaining, depot: {supplyStatus}");
        y += BotConstants.DebugTextLineHeight;

        if (_buildOrder == null) return;

        _game.DrawTextScreen(BotConstants.DebugTextX, y, $"Build Order: {_buildOrder.Name}, Phase: {CurrentPhase}");
        y += BotConstants.DebugTextLineHeight;

        var nextItem = _buildOrder.NextItem;
        if (nextItem != null)
        {
            var currentSupply = _self.SupplyUsed() / 2;
            var status = nextItem.IsStarted ? "BUILDING" : $"@{nextItem.SupplyTrigger} (now:{currentSupply})";
            _game.DrawTextScreen(BotConstants.DebugTextX, y, $"Next: {nextItem.UnitType} ({status})");
        }
        else
        {
            _game.DrawTextScreen(BotConstants.DebugTextX, y, "Build order complete");
        }
    }
}
