using BWAPI.NET;
using Shared.Models;

namespace Shared.Strategies;

/// <summary>
/// Predefined Terran build orders.
/// Based on Liquipedia strategy guides.
/// </summary>
public static class TerranBuildOrders
{
    /// <summary>
    /// 1 Rax Fast Expand (FE) build order.
    /// Economic opening that establishes early expansion.
    /// Source: https://liquipedia.net/starcraft/1_Rax_FE_(vs._Protoss)
    /// </summary>
    public static BuildOrder OneRaxFE => new BuildOrder
    {
        Name = "1 Rax FE",
        Race = Race.Terran,
        Items = new List<BuildOrderItem>
        {
            // Standard opening
            new(9, UnitType.Terran_Supply_Depot, true),
            new(11, UnitType.Terran_Barracks, true),

            // Fast expand timing
            new(15, UnitType.Terran_Command_Center, true, AtExpansion: true),
            new(16, UnitType.Terran_Supply_Depot, true),
            new(16, UnitType.Terran_Refinery, true),

            // First marines for defense
            new(16, UnitType.Terran_Marine, false),
            new(17, UnitType.Terran_Marine, false),

            // Tech path
            new(21, UnitType.Terran_Factory, true),
            new(21, UnitType.Terran_Bunker, true), // At natural

            // Continue army
            new(25, UnitType.Terran_Supply_Depot, true),
            new(25, UnitType.Terran_Machine_Shop, true), // Factory addon

            // Siege tech
            new(28, UnitType.Terran_Siege_Tank_Tank_Mode, false),

            // Additional production
            new(31, UnitType.Terran_Supply_Depot, true),
            new(35, UnitType.Terran_Barracks, true),
            new(37, UnitType.Terran_Supply_Depot, true),

            // Engineering bay for upgrades
            new(40, UnitType.Terran_Engineering_Bay, true),
        }
    };

    /// <summary>
    /// 2 Rax pressure build order.
    /// Aggressive opening with early marine pressure.
    /// </summary>
    public static BuildOrder TwoRaxPressure => new BuildOrder
    {
        Name = "2 Rax Pressure",
        Race = Race.Terran,
        Items = new List<BuildOrderItem>
        {
            new(9, UnitType.Terran_Supply_Depot, true),
            new(11, UnitType.Terran_Barracks, true),
            new(13, UnitType.Terran_Barracks, true),
            new(15, UnitType.Terran_Supply_Depot, true),

            // Marines for pressure
            new(15, UnitType.Terran_Marine, false),
            new(16, UnitType.Terran_Marine, false),
            new(17, UnitType.Terran_Marine, false),
            new(18, UnitType.Terran_Marine, false),

            new(19, UnitType.Terran_Supply_Depot, true),
            new(19, UnitType.Terran_Refinery, true),

            // Continue marines
            new(20, UnitType.Terran_Marine, false),
            new(21, UnitType.Terran_Marine, false),

            // Add factory
            new(23, UnitType.Terran_Factory, true),
            new(25, UnitType.Terran_Supply_Depot, true),

            // Expand after pressure
            new(28, UnitType.Terran_Command_Center, true, AtExpansion: true),
        }
    };

    /// <summary>
    /// Gets all available build orders.
    /// </summary>
    public static IReadOnlyList<BuildOrder> All => new List<BuildOrder>
    {
        OneRaxFE,
        TwoRaxPressure
    };
}
