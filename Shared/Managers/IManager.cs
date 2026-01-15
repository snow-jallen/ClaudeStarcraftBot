using BWAPI.NET;

namespace Shared.Managers;

/// <summary>
/// Base interface for all bot manager components.
/// Provides consistent lifecycle management across all managers.
/// </summary>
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
