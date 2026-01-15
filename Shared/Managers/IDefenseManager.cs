using BWAPI.NET;
using Shared.Models;

namespace Shared.Managers;

/// <summary>
/// Manages choke point identification and defensive unit positioning.
/// </summary>
public interface IDefenseManager : IManager
{
    /// <summary>Gets the identified choke points on the map.</summary>
    IReadOnlyList<ChokePoint> ChokePoints { get; }

    /// <summary>Gets the primary defensive position for the main base.</summary>
    Position? PrimaryDefensePosition { get; }

    /// <summary>Gets the number of defenders currently assigned.</summary>
    int DefenderCount { get; }

    /// <summary>
    /// Analyzes the map to identify choke points.
    /// Should be called once at game start.
    /// </summary>
    void AnalyzeMap();

    /// <summary>
    /// Assigns a unit to defensive duty at the nearest choke point.
    /// </summary>
    void AssignDefender(Unit unit);

    /// <summary>
    /// Releases a defender to join the main army.
    /// </summary>
    void ReleaseDefender(Unit unit);

    /// <summary>
    /// Checks for enemies near defensive positions and engages them.
    /// </summary>
    void EngageThreats();
}
