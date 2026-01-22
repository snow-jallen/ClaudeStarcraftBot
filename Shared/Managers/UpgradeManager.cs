using BWAPI.NET;
using Shared.Config;
using Shared.Models;

namespace Shared.Managers;

/// <summary>
/// Manages research prioritization and upgrade queuing.
/// </summary>
public class UpgradeManager : IUpgradeManager
{
    private Game? _game;
    private readonly List<UpgradeInfo> _upgrades = new();
    private readonly List<UpgradeType> _priorities = new();
    private int _framesSinceLastCheck = 0;

    public IReadOnlyList<UpgradeInfo> Upgrades => _upgrades.AsReadOnly();

    public void Initialize(Game game)
    {
        _game = game;
        _upgrades.Clear();
        _priorities.Clear();
        _framesSinceLastCheck = 0;

        // Set default Terran upgrade priorities (weapons > armor)
        SetDefaultTerranPriorities();
    }

    private void SetDefaultTerranPriorities()
    {
        // Note: These are Terran infantry upgrades
        // In BWAPI.NET, upgrade types are accessed via UpgradeTypes class
        _priorities.Clear();

        // Priority order: weapons first, then armor, then special
        // The actual UpgradeType values will be resolved at runtime
        // when we have access to the game
    }

    public void SetPriorities(IEnumerable<UpgradeType> priorities)
    {
        _priorities.Clear();
        _priorities.AddRange(priorities);

        // Update or create UpgradeInfo for each priority
        var priorityIndex = 0;
        foreach (var upgradeType in _priorities)
        {
            var existing = _upgrades.FirstOrDefault(u => u.UpgradeType == upgradeType);
            if (existing != null)
            {
                existing.Priority = priorityIndex;
            }
            else
            {
                _upgrades.Add(new UpgradeInfo
                {
                    UpgradeType = upgradeType,
                    CurrentLevel = 0,
                    MaxLevel = upgradeType.MaxRepeats(),
                    Priority = priorityIndex,
                    IsResearching = false
                });
            }
            priorityIndex++;
        }
    }

    public bool TryQueueUpgrade()
    {
        if (_game == null) return false;

        var self = _game.Self();
        if (self == null) return false;

        // Get next priority upgrade
        var nextUpgrade = GetNextPriorityUpgrade();
        if (nextUpgrade == null) return false;

        // Find a building that can research this upgrade
        var researchBuilding = FindResearchBuilding(nextUpgrade.Value);
        if (researchBuilding == null) return false;

        // Check if building is idle and we have resources
        if (researchBuilding.IsUpgrading() || researchBuilding.IsResearching())
        {
            return false;
        }

        // Check resource requirements
        var mineralCost = nextUpgrade.Value.MineralPrice();
        var gasCost = nextUpgrade.Value.GasPrice();

        if (self.Minerals() < mineralCost || self.Gas() < gasCost)
        {
            return false;
        }

        // Start the upgrade
        if (researchBuilding.Upgrade(nextUpgrade.Value))
        {
            // Mark as researching
            var upgradeInfo = _upgrades.FirstOrDefault(u => u.UpgradeType == nextUpgrade);
            if (upgradeInfo != null)
            {
                upgradeInfo.IsResearching = true;
            }
            return true;
        }

        return false;
    }

    public void OnUpgradeCompleted(UpgradeType upgradeType)
    {
        var upgradeInfo = _upgrades.FirstOrDefault(u => u.UpgradeType == upgradeType);
        if (upgradeInfo != null)
        {
            upgradeInfo.CurrentLevel++;
            upgradeInfo.IsResearching = false;
        }
    }

    public UpgradeType? GetNextPriorityUpgrade()
    {
        if (_game == null) return null;

        var self = _game.Self();
        if (self == null) return null;

        // Find highest priority upgrade that is not maxed or researching
        foreach (var upgradeType in _priorities)
        {
            var currentLevel = self.GetUpgradeLevel(upgradeType);
            var maxLevel = upgradeType.MaxRepeats();

            // Skip if already maxed
            if (currentLevel >= maxLevel) continue;

            // Skip if currently researching
            if (self.IsUpgrading(upgradeType)) continue;

            // Check if we have the required building
            var building = FindResearchBuilding(upgradeType);
            if (building == null) continue;

            return upgradeType;
        }

        return null;
    }

    private Unit? FindResearchBuilding(UpgradeType upgradeType)
    {
        if (_game == null) return null;

        var self = _game.Self();
        if (self == null) return null;

        var requiredBuildingType = upgradeType.WhatsRequired();

        foreach (var unit in self.GetUnits())
        {
            if (!unit.Exists() || !unit.IsCompleted()) continue;

            // Check if this building can research the upgrade
            var unitType = unit.GetUnitType();

            // BWAPI upgrade types know what building researches them
            if (unitType == upgradeType.WhatUpgrades())
            {
                return unit;
            }
        }

        return null;
    }

    public void Update()
    {
        if (_game == null) return;

        // Throttle upgrade checks
        _framesSinceLastCheck++;
        if (_framesSinceLastCheck < BotConstants.UpgradeCheckInterval)
        {
            return;
        }
        _framesSinceLastCheck = 0;

        var self = _game.Self();
        if (self == null) return;

        // Update upgrade info from game state
        foreach (var upgradeInfo in _upgrades)
        {
            upgradeInfo.CurrentLevel = self.GetUpgradeLevel(upgradeInfo.UpgradeType);
            upgradeInfo.IsResearching = self.IsUpgrading(upgradeInfo.UpgradeType);
        }

        // Try to queue an upgrade if resources allow
        // Only queue if we have a mineral buffer (don't starve production)
        if (self.Minerals() > 400 && self.Gas() > 100)
        {
            TryQueueUpgrade();
        }

        // Draw debug info
        DrawDebug();
    }

    public void OnGameEnd()
    {
        _upgrades.Clear();
        _priorities.Clear();
        _game = null;
    }

    private void DrawDebug()
    {
        if (_game == null) return;

        var y = BotConstants.DebugTextY + BotConstants.DebugTextLineHeight * 6;

        var nextUpgrade = GetNextPriorityUpgrade();
        var upgradeText = nextUpgrade != null ? nextUpgrade.Value.ToString() : "None";

        _game.DrawTextScreen(BotConstants.DebugTextX, y, $"Upgrades: Next={upgradeText}");

        // Show current upgrade levels
        y += BotConstants.DebugTextLineHeight;
        var researchingCount = _upgrades.Count(u => u.IsResearching);
        _game.DrawTextScreen(BotConstants.DebugTextX, y, $"  Researching: {researchingCount}");
    }
}
