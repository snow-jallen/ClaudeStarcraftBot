using BWAPI.NET;
using Shared.Models;

namespace Shared.Managers;

/// <summary>
/// Manages research prioritization and upgrade queuing.
/// </summary>
public interface IUpgradeManager : IManager
{
    /// <summary>Gets all tracked upgrades and their status.</summary>
    IReadOnlyList<UpgradeInfo> Upgrades { get; }

    /// <summary>
    /// Sets the upgrade priorities.
    /// </summary>
    void SetPriorities(IEnumerable<UpgradeType> priorities);

    /// <summary>
    /// Attempts to queue the next priority upgrade if resources allow.
    /// </summary>
    /// <returns>True if an upgrade was started</returns>
    bool TryQueueUpgrade();

    /// <summary>
    /// Marks an upgrade as completed.
    /// </summary>
    void OnUpgradeCompleted(UpgradeType upgradeType);

    /// <summary>
    /// Gets the next upgrade that should be researched.
    /// </summary>
    /// <returns>Next priority upgrade, or null if all complete</returns>
    UpgradeType? GetNextPriorityUpgrade();
}
