using BWAPI.NET;

namespace Shared.Managers;

/// <summary>
/// Manages worker assignment, resource gathering, and worker production.
/// </summary>
public interface IEconomyManager : IManager
{
    /// <summary>Gets the total number of workers across all bases.</summary>
    int TotalWorkerCount { get; }

    /// <summary>
    /// Assigns an idle worker to gather resources at the optimal location.
    /// </summary>
    void AssignIdleWorker(Unit worker);

    /// <summary>
    /// Requests a worker for building construction.
    /// </summary>
    /// <returns>Available worker unit, or null if none available</returns>
    Unit? RequestBuilder(TilePosition buildPosition);

    /// <summary>
    /// Returns a worker to mining after completing construction.
    /// </summary>
    void ReturnWorkerToMining(Unit worker);

    /// <summary>
    /// Transfers workers from saturated bases to unsaturated ones.
    /// </summary>
    void BalanceWorkers();

    /// <summary>
    /// Checks if we need more workers and queues production if resources allow.
    /// </summary>
    /// <returns>True if a worker was queued</returns>
    bool TryQueueWorker();

    /// <summary>
    /// Called when a refinery completes to assign gas workers.
    /// </summary>
    void OnRefineryComplete(Unit refinery);

    /// <summary>
    /// Called when a worker is destroyed to update tracking.
    /// </summary>
    void OnWorkerDestroyed(Unit worker);
}
