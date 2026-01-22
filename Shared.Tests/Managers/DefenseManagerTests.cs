using Xunit;
using Shared.Managers;
using Shared.Models;

namespace Shared.Tests.Managers;

/// <summary>
/// Unit tests for DefenseManager.
/// Note: Full integration testing requires BWAPI.NET mocking or live game testing.
/// </summary>
public class DefenseManagerTests
{
    [Fact]
    public void DefenderCount_InitiallyZero()
    {
        // Arrange
        var manager = new DefenseManager();

        // Act & Assert
        Assert.Equal(0, manager.DefenderCount);
    }

    [Fact]
    public void ChokePoints_InitiallyEmpty()
    {
        // Arrange
        var manager = new DefenseManager();

        // Act & Assert
        Assert.Empty(manager.ChokePoints);
    }

    [Fact]
    public void PrimaryDefensePosition_InitiallyNull()
    {
        // Arrange
        var manager = new DefenseManager();

        // Act & Assert
        Assert.Null(manager.PrimaryDefensePosition);
    }

    [Fact]
    public void AnalyzeMap_WithoutGameInitialization_DoesNotThrow()
    {
        // Arrange
        var manager = new DefenseManager();

        // Act & Assert - Should not throw, just return early
        var exception = Record.Exception(() => manager.AnalyzeMap());
        Assert.Null(exception);
    }

    [Fact]
    public void Update_WithoutGameInitialization_DoesNotThrow()
    {
        // Arrange
        var manager = new DefenseManager();

        // Act & Assert - Should not throw, just return early
        var exception = Record.Exception(() => manager.Update());
        Assert.Null(exception);
    }

    [Fact]
    public void EngageThreats_WithoutGameInitialization_DoesNotThrow()
    {
        // Arrange
        var manager = new DefenseManager();

        // Act & Assert - Should not throw, just return early
        var exception = Record.Exception(() => manager.EngageThreats());
        Assert.Null(exception);
    }
}
