namespace Shared.Models;

/// <summary>
/// Tracks what task a worker is performing and their assignment target.
/// </summary>
public class WorkerAssignment
{
    /// <summary>BWAPI unit ID of the worker</summary>
    public int WorkerId { get; set; }

    /// <summary>Current task the worker is performing</summary>
    public WorkerTask Task { get; set; } = WorkerTask.Idle;

    /// <summary>ID of target resource or building location (if applicable)</summary>
    public int? TargetId { get; set; }

    /// <summary>Index of the base this worker is assigned to</summary>
    public int BaseIndex { get; set; }

    public WorkerAssignment(int workerId)
    {
        WorkerId = workerId;
    }
}
