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
    private bool _isBuildingSupply = false;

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
        if (_game == null || _self == null || _buildOrder == null) return;

        // Priority 1: Build supply if needed
        TryBuildSupply();

        // Priority 2: Execute next build order item
        TryExecuteNextItem();

        // Draw debug info
        DrawDebug();
    }

    public void OnGameEnd()
    {
        _buildOrder = null;
        _isBuildingSupply = false;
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
        var currentSupply = _self.SupplyUsed();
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
        builder.Build(item.UnitType, buildLocation.Value);
        item.IsStarted = true;

        return true;
    }

    /// <summary>
    /// Attempts to train a unit from the build order.
    /// </summary>
    private bool TryTrainUnit(BuildOrderItem item)
    {
        if (_game == null || _self == null) return false;

        // Find appropriate production building
        var producer = FindProducer(item.UnitType);
        if (producer == null) return false;

        // Train the unit
        producer.Train(item.UnitType);
        item.IsStarted = true;

        return true;
    }

    /// <summary>
    /// Finds a production building that can train the specified unit.
    /// </summary>
    private Unit? FindProducer(UnitType unitType)
    {
        if (_self == null) return null;

        var producerType = unitType.WhatBuilds().First;

        foreach (var unit in _self.GetUnits())
        {
            if (unit.GetUnitType() != producerType) continue;
            if (!unit.IsCompleted()) continue;
            if (unit.IsTraining()) continue;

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

        // Check if we need supply
        var supplyRemaining = _self.SupplyTotal() - _self.SupplyUsed();
        if (supplyRemaining > BotConstants.SupplyBuffer) return false;

        // Don't build multiple supply depots at once
        if (_isBuildingSupply) return false;

        // Check resources
        var depotCost = UnitType.Terran_Supply_Depot.MineralPrice();
        if (_self.Minerals() < depotCost) return false;

        // Find build location
        var buildLocation = FindBuildLocation(UnitType.Terran_Supply_Depot, false);
        if (buildLocation == null) return false;

        // Request builder
        var builder = _economyManager.RequestBuilder(buildLocation.Value);
        if (builder == null) return false;

        // Build supply depot
        builder.Build(UnitType.Terran_Supply_Depot, buildLocation.Value);
        _isBuildingSupply = true;

        return true;
    }

    public void OnUnitCompleted(UnitType unitType)
    {
        // Reset supply building flag
        if (unitType == UnitType.Terran_Supply_Depot)
        {
            _isBuildingSupply = false;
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
        if (_game == null || _buildOrder == null) return;

        var y = BotConstants.DebugTextY + (BotConstants.DebugTextLineHeight * 8);

        _game.DrawTextScreen(BotConstants.DebugTextX, y, $"Build Order: {_buildOrder.Name}");
        y += BotConstants.DebugTextLineHeight;

        _game.DrawTextScreen(BotConstants.DebugTextX, y, $"Phase: {CurrentPhase}");
        y += BotConstants.DebugTextLineHeight;

        var nextItem = _buildOrder.NextItem;
        if (nextItem != null)
        {
            var status = nextItem.IsStarted ? "BUILDING" : $"@{nextItem.SupplyTrigger} supply";
            _game.DrawTextScreen(BotConstants.DebugTextX, y, $"Next: {nextItem.UnitType} ({status})");
        }
        else
        {
            _game.DrawTextScreen(BotConstants.DebugTextX, y, "Build order complete");
        }
    }
}
