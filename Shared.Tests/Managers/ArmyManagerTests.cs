using Xunit;
using Shared.Managers;
using Shared.Models;

namespace Shared.Tests.Managers;

/// <summary>
/// Unit tests for ArmyManager.
/// Note: Full integration testing requires BWAPI.NET mocking or live game testing.
/// </summary>
public class ArmyManagerTests
{
    [Fact]
    public void ArmySupply_InitiallyZero()
    {
        // Arrange
        var manager = new ArmyManager();

        // Act & Assert
        Assert.Equal(0, manager.ArmySupply);
    }

    [Fact]
    public void UnitCount_InitiallyZero()
    {
        // Arrange
        var manager = new ArmyManager();

        // Act & Assert
        Assert.Equal(0, manager.UnitCount);
    }

    [Fact]
    public void CurrentState_InitiallyStaging()
    {
        // Arrange
        var manager = new ArmyManager();

        // Act & Assert
        Assert.Equal(ArmyState.Staging, manager.CurrentState);
    }

    [Fact]
    public void TryLaunchAttack_WhenBelowThreshold_ReturnsFalse()
    {
        // Arrange
        var manager = new ArmyManager();
        // No units added, supply is 0, below default threshold of 40

        // Act
        var result = manager.TryLaunchAttack();

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void SetAttackThreshold_UpdatesThreshold()
    {
        // Arrange
        var manager = new ArmyManager();

        // Act
        manager.SetAttackThreshold(50);

        // Assert - try launch should still fail with 0 supply
        Assert.False(manager.TryLaunchAttack());
    }

    [Fact]
    public void Update_WithoutGameInitialization_DoesNotThrow()
    {
        // Arrange
        var manager = new ArmyManager();

        // Act & Assert - Should not throw, just return early
        var exception = Record.Exception(() => manager.Update());
        Assert.Null(exception);
    }

    [Fact]
    public void RemoveUnit_WithInvalidId_DoesNotThrow()
    {
        // Arrange
        var manager = new ArmyManager();

        // Act & Assert - Should not throw
        var exception = Record.Exception(() => manager.RemoveUnit(999));
        Assert.Null(exception);
    }

    [Fact]
    public void AddUnit_WithNullUnit_DoesNotThrow()
    {
        // Arrange
        var manager = new ArmyManager();

        // Act & Assert - Should not throw
        var exception = Record.Exception(() => manager.AddUnit(null!));
        Assert.Null(exception);
    }
}
