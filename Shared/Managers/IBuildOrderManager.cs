using BWAPI.NET;
using Shared.Models;

namespace Shared.Managers;

/// <summary>
/// Executes build orders by tracking supply triggers and managing construction.
/// </summary>
public interface IBuildOrderManager : IManager
{
    /// <summary>Gets the name of the current build order.</summary>
    string CurrentBuildOrderName { get; }

    /// <summary>Gets whether the build order is complete.</summary>
    bool IsBuildOrderComplete { get; }

    /// <summary>Gets the current game phase based on build order progress.</summary>
    GamePhase CurrentPhase { get; }

    /// <summary>
    /// Sets the economy manager reference for requesting builders.
    /// </summary>
    void SetEconomyManager(IEconomyManager economyManager);

    /// <summary>
    /// Sets the build order to execute.
    /// </summary>
    void SetBuildOrder(BuildOrder buildOrder);

    /// <summary>
    /// Attempts to execute the next build order item if conditions are met.
    /// </summary>
    /// <returns>True if an item was started</returns>
    bool TryExecuteNextItem();

    /// <summary>
    /// Checks if we need to build supply and starts construction if so.
    /// </summary>
    /// <returns>True if supply construction was started</returns>
    bool TryBuildSupply();

    /// <summary>
    /// Marks a build order item as completed.
    /// </summary>
    void OnUnitCompleted(UnitType unitType);
}
