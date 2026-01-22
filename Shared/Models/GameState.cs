using BWAPI.NET;

namespace Shared.Models;

/// <summary>
/// Aggregated snapshot of current game state for decision making.
/// Updated each frame from BWAPI Game instance.
/// </summary>
public class GameState
{
    /// <summary>Current game frame number</summary>
    public int FrameCount { get; set; }

    /// <summary>Available minerals</summary>
    public int Minerals { get; set; }

    /// <summary>Available vespene gas</summary>
    public int Gas { get; set; }

    /// <summary>Current supply used</summary>
    public int CurrentSupply { get; set; }

    /// <summary>Current supply cap</summary>
    public int MaxSupply { get; set; }

    /// <summary>All owned bases</summary>
    public List<BaseInfo> Bases { get; set; } = new();

    /// <summary>Known enemy base locations</summary>
    public List<Position> EnemyLocations { get; set; } = new();

    /// <summary>Supply remaining before cap</summary>
    public int SupplyRemaining => MaxSupply - CurrentSupply;

    /// <summary>True if at supply cap</summary>
    public bool IsSupplyBlocked => SupplyRemaining <= 0;

    /// <summary>True if supply depot should be built soon</summary>
    public bool NeedsSupply => SupplyRemaining <= 4;

    /// <summary>
    /// Updates the game state from the current BWAPI Game instance.
    /// </summary>
    /// <param name="game">BWAPI Game instance</param>
    public void UpdateFromGame(Game game)
    {
        if (game == null) return;

        var self = game.Self();
        if (self == null) return;

        FrameCount = game.GetFrameCount();
        Minerals = self.Minerals();
        Gas = self.Gas();
        // BWAPI returns supply in doubled units - divide by 2 for display
        CurrentSupply = self.SupplyUsed() / 2;
        MaxSupply = self.SupplyTotal() / 2;
    }
}
