using Xunit;
using Shared.Managers;
using Shared.Models;

namespace Shared.Tests.Managers;

/// <summary>
/// Unit tests for UpgradeManager.
/// Note: Full integration testing requires BWAPI.NET mocking or live game testing.
/// </summary>
public class UpgradeManagerTests
{
    [Fact]
    public void Upgrades_InitiallyEmpty()
    {
        // Arrange
        var manager = new UpgradeManager();

        // Act & Assert
        Assert.Empty(manager.Upgrades);
    }

    [Fact]
    public void GetNextPriorityUpgrade_WithNoPriorities_ReturnsNull()
    {
        // Arrange
        var manager = new UpgradeManager();

        // Act
        var result = manager.GetNextPriorityUpgrade();

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public void TryQueueUpgrade_WithoutGame_ReturnsFalse()
    {
        // Arrange
        var manager = new UpgradeManager();

        // Act
        var result = manager.TryQueueUpgrade();

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void Update_WithoutGameInitialization_DoesNotThrow()
    {
        // Arrange
        var manager = new UpgradeManager();

        // Act & Assert - Should not throw, just return early
        var exception = Record.Exception(() => manager.Update());
        Assert.Null(exception);
    }

    [Fact]
    public void SetPriorities_WithEmptyList_DoesNotThrow()
    {
        // Arrange
        var manager = new UpgradeManager();

        // Act & Assert - Should not throw
        var exception = Record.Exception(() => manager.SetPriorities(Array.Empty<BWAPI.NET.UpgradeType>()));
        Assert.Null(exception);
    }
}
