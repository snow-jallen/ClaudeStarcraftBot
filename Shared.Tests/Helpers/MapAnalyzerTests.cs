using Xunit;
using Shared.Helpers;

namespace Shared.Tests.Helpers;

/// <summary>
/// Unit tests for MapAnalyzer.
/// Note: Full map analysis testing requires BWAPI.NET mocking or live game testing.
/// </summary>
public class MapAnalyzerTests
{
    [Fact]
    public void FindChokePoints_WithoutGame_ReturnsEmptyList()
    {
        // Arrange & Act
        var chokePoints = MapAnalyzer.FindChokePoints(null, null);

        // Assert
        Assert.Empty(chokePoints);
    }

    [Fact]
    public void CalculateStagingPosition_WithoutGame_ReturnsNull()
    {
        // Arrange & Act
        var position = MapAnalyzer.CalculateStagingPosition(null, null);

        // Assert
        Assert.Null(position);
    }

    [Fact]
    public void FindNaturalExpansion_WithoutGame_ReturnsNull()
    {
        // Arrange & Act
        var expansion = MapAnalyzer.FindNaturalExpansion(null, null);

        // Assert
        Assert.Null(expansion);
    }

    [Fact]
    public void GetEnemyStartLocations_WithoutGame_ReturnsEmptyList()
    {
        // Arrange & Act
        var locations = MapAnalyzer.GetEnemyStartLocations(null);

        // Assert
        Assert.Empty(locations);
    }
}
