using Shared.Strategies;
using Xunit;

namespace Shared.Tests.Strategies;

/// <summary>
/// Unit tests for TerranBuildOrders configuration.
/// </summary>
public class TerranBuildOrdersTests
{
    [Fact]
    public void OneRaxFE_HasCorrectSupplyTriggers()
    {
        // Arrange
        var buildOrder = TerranBuildOrders.OneRaxFE;

        // Assert
        Assert.NotEmpty(buildOrder.Items);
        Assert.Equal("1 Rax FE", buildOrder.Name);

        // First item should be supply depot at 9 supply
        Assert.Equal(9, buildOrder.Items[0].SupplyTrigger);
    }

    [Fact]
    public void OneRaxFE_HasBarracksAt11()
    {
        // Arrange
        var buildOrder = TerranBuildOrders.OneRaxFE;

        // Find barracks item
        var barracksItem = buildOrder.Items.FirstOrDefault(x =>
            x.UnitType == BWAPI.NET.UnitType.Terran_Barracks);

        // Assert
        Assert.NotNull(barracksItem);
        Assert.Equal(11, barracksItem.SupplyTrigger);
    }
}
