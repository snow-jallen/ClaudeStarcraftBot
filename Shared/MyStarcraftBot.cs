using BWAPI.NET;
using Shared.Config;
using Shared.Helpers;
using Shared.Managers;
using Shared.Models;

namespace Shared;

/// <summary>
/// Main StarCraft bot implementation using BWAPI.NET.
/// Coordinates all manager components for economy, build order, defense, army, and upgrades.
/// </summary>
public class MyStarcraftBot : DefaultBWListener
{
    private BWClient? _bwClient = null;
    public Game? Game => _bwClient?.Game;

    public bool IsRunning { get; private set; } = false;
    public bool InGame { get; private set; } = false;
    public int? GameSpeedToSet { get; set; } = null;

    public event Action? StatusChanged;

    // Manager instances (initialized on game start)
    private IEconomyManager? _economyManager;
    private IBuildOrderManager? _buildOrderManager;
    private IDefenseManager? _defenseManager;
    private IArmyManager? _armyManager;
    private IUpgradeManager? _upgradeManager;

    // Game state tracking
    private readonly GameState _gameState = new();

    public void Connect()
    {
        _bwClient = new BWClient(this);
        var _ = Task.Run(() => _bwClient.StartGame());
        IsRunning = true;
        StatusChanged?.Invoke();
    }

    public void Disconnect()
    {
        if (_bwClient != null)
        {
            (_bwClient as IDisposable)?.Dispose();
        }
        _bwClient = null;
        IsRunning = false;
        InGame = false;
        StatusChanged?.Invoke();
    }

    public override void OnStart()
    {
        InGame = true;
        StatusChanged?.Invoke();

        if (Game == null) return;

        // Enable human control for debugging
        Game.EnableFlag(Flag.UserInput);

        // Create and initialize managers
        CreateManagers();
        InitializeManagers();
    }

    /// <summary>
    /// Creates all manager instances.
    /// </summary>
    private void CreateManagers()
    {
        _economyManager = new EconomyManager();
        _buildOrderManager = new BuildOrderManager();
        _defenseManager = new DefenseManager();
        _armyManager = new ArmyManager();
        _upgradeManager = new UpgradeManager();
    }

    /// <summary>
    /// Initializes all manager components with the game instance.
    /// </summary>
    private void InitializeManagers()
    {
        if (Game == null) return;

        _economyManager?.Initialize(Game);
        _buildOrderManager?.Initialize(Game);
        _defenseManager?.Initialize(Game);
        _armyManager?.Initialize(Game);
        _upgradeManager?.Initialize(Game);

        // Wire up cross-manager dependencies
        if (_economyManager != null)
        {
            _buildOrderManager?.SetEconomyManager(_economyManager);
        }

        // Analyze map for defense positions
        _defenseManager?.AnalyzeMap();

        // Set up build order (2 Rax Pressure - more aggressive, better for survival)
        _buildOrderManager?.SetBuildOrder(Strategies.TerranBuildOrders.TwoRaxPressure);
    }

    public override void OnEnd(bool isWinner)
    {
        // Cleanup managers
        _economyManager?.OnGameEnd();
        _buildOrderManager?.OnGameEnd();
        _defenseManager?.OnGameEnd();
        _armyManager?.OnGameEnd();
        _upgradeManager?.OnGameEnd();

        InGame = false;
        StatusChanged?.Invoke();
    }

    public override void OnFrame()
    {
        if (Game == null) return;

        // Handle game speed changes from UI
        if (GameSpeedToSet != null)
        {
            Game.SetLocalSpeed(GameSpeedToSet.Value);
            GameSpeedToSet = null;
        }

        // Update game state snapshot
        _gameState.UpdateFromGame(Game);

        // Update managers in priority order
        // 1. Economy first - workers need to gather resources
        _economyManager?.Update();

        // 2. Build order - construct buildings and train units
        _buildOrderManager?.Update();

        // 3. Defense - position units at choke points
        _defenseManager?.Update();

        // 4. Army - stage units and coordinate attacks
        _armyManager?.Update();

        // 5. Upgrades - research when resources allow
        _upgradeManager?.Update();

        // Draw debug HUD
        DrawDebugHUD();
    }

    public override void OnUnitComplete(Unit unit)
    {
        if (unit == null || Game == null) return;

        // Only handle our own units
        if (!unit.BelongsTo(Game.Self())) return;

        // Route to appropriate manager
        if (unit.IsWorkerUnit())
        {
            _economyManager?.AssignIdleWorker(unit);
        }
        else if (unit.IsMilitaryUnit())
        {
            // DEFENSE FIRST: Send units to choke point until we have enough defenders
            // Only send excess units to the attack army
            var defenderCount = _defenseManager?.DefenderCount ?? 0;

            if (defenderCount < BotConstants.MinDefenders)
            {
                // Need more defenders at the choke point
                _defenseManager?.AssignDefender(unit);
            }
            else
            {
                // Have enough defenders, add to attack army
                _armyManager?.AddUnit(unit);
            }
        }
        else if (unit.IsRefineryUnit())
        {
            // Gas worker assignment handled by economy manager
            _economyManager?.OnRefineryComplete(unit);
        }

        // Notify build order manager of completion
        _buildOrderManager?.OnUnitCompleted(unit.GetUnitType());
    }

    public override void OnUnitDestroy(Unit unit)
    {
        if (unit == null || Game == null) return;

        // Only handle our own units
        if (!unit.BelongsTo(Game.Self())) return;

        // Remove from army tracking
        _armyManager?.RemoveUnit(unit.GetID());

        // Notify economy manager if worker died
        if (unit.IsWorkerUnit())
        {
            _economyManager?.OnWorkerDestroyed(unit);
        }
    }

    /// <summary>
    /// Draws debug information on screen.
    /// </summary>
    private void DrawDebugHUD()
    {
        if (Game == null) return;

        var y = BotConstants.DebugTextY;
        var lineHeight = BotConstants.DebugTextLineHeight;

        // Basic game state
        Game.DrawTextScreen(BotConstants.DebugTextX, y, $"Frame: {_gameState.FrameCount}");
        y += lineHeight;
        Game.DrawTextScreen(BotConstants.DebugTextX, y, $"Supply: {_gameState.CurrentSupply}/{_gameState.MaxSupply}");
        y += lineHeight;
        Game.DrawTextScreen(BotConstants.DebugTextX, y, $"Minerals: {_gameState.Minerals} Gas: {_gameState.Gas}");
        y += lineHeight;

        if (_gameState.NeedsSupply)
        {
            Game.DrawTextScreen(BotConstants.DebugTextX, y, "WARNING: Need supply!");
            y += lineHeight;
        }

        // Manager-specific debug info will be added in later phases
    }

    // Setter methods for dependency injection of managers
    public void SetEconomyManager(IEconomyManager manager) => _economyManager = manager;
    public void SetBuildOrderManager(IBuildOrderManager manager) => _buildOrderManager = manager;
    public void SetDefenseManager(IDefenseManager manager) => _defenseManager = manager;
    public void SetArmyManager(IArmyManager manager) => _armyManager = manager;
    public void SetUpgradeManager(IUpgradeManager manager) => _upgradeManager = manager;

    // Unused callbacks - kept for potential future use
    public override void OnUnitMorph(Unit unit) { }
    public override void OnSendText(string text) { }
    public override void OnReceiveText(Player player, string text) { }
    public override void OnPlayerLeft(Player player) { }
    public override void OnNukeDetect(Position target) { }
    public override void OnUnitEvade(Unit unit) { }
    public override void OnUnitShow(Unit unit) { }
    public override void OnUnitHide(Unit unit) { }
    public override void OnUnitCreate(Unit unit) { }
    public override void OnUnitRenegade(Unit unit) { }
    public override void OnSaveGame(string gameName) { }
    public override void OnUnitDiscover(Unit unit) { }
}
