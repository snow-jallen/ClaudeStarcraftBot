using BWAPI.NET;

namespace Shared.Models;

/// <summary>
/// Represents a single item in a build order sequence.
/// </summary>
public record BuildOrderItem(
    int SupplyTrigger,
    UnitType UnitType,
    bool IsBuilding,
    bool AtExpansion = false
)
{
    /// <summary>True once this item has been started</summary>
    public bool IsStarted { get; set; }

    /// <summary>True once this item has been completed</summary>
    public bool IsCompleted { get; set; }
}

/// <summary>
/// Collection of BuildOrderItems representing a complete opening strategy.
/// </summary>
public class BuildOrder
{
    /// <summary>Human-readable name (e.g., "1 Rax FE")</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Race this build order applies to</summary>
    public Race Race { get; set; }

    /// <summary>Ordered list of build items</summary>
    public List<BuildOrderItem> Items { get; set; } = new();

    /// <summary>Index of next item to execute</summary>
    public int CurrentIndex { get; set; }

    /// <summary>Returns the next item to execute, or null if complete</summary>
    public BuildOrderItem? NextItem => CurrentIndex < Items.Count ? Items[CurrentIndex] : null;

    /// <summary>True when all items have been started</summary>
    public bool IsComplete => CurrentIndex >= Items.Count;

    /// <summary>
    /// Advances to the next build order item.
    /// </summary>
    public void AdvanceToNext()
    {
        if (CurrentIndex < Items.Count)
        {
            Items[CurrentIndex].IsStarted = true;
            CurrentIndex++;
        }
    }
}
