using BWAPI.NET;
using Shared.Config;
using Shared.Models;

namespace Shared.Helpers;

/// <summary>
/// Helper class for map analysis including choke point detection
/// and expansion finding.
/// </summary>
public static class MapAnalyzer
{
    /// <summary>
    /// Finds choke points on the map between the main base and natural expansion.
    /// Uses a simplified heuristic approach since BWTA/BWEM are not available in .NET.
    /// </summary>
    /// <param name="game">BWAPI Game instance</param>
    /// <param name="mainBasePosition">Position of the main base</param>
    /// <returns>List of identified choke points</returns>
    public static List<ChokePoint> FindChokePoints(Game? game, TilePosition? mainBasePosition)
    {
        var chokePoints = new List<ChokePoint>();

        if (game == null || mainBasePosition == null) return chokePoints;

        // Find natural expansion
        var naturalExpansion = FindNaturalExpansion(game, mainBasePosition);
        if (naturalExpansion == null) return chokePoints;

        // Calculate approximate choke point between main and natural
        // The choke is typically halfway between main and natural, slightly toward main
        var mainPos = new Position(mainBasePosition.Value.X * 32 + 64, mainBasePosition.Value.Y * 32 + 48);
        var naturalPos = new Position(naturalExpansion.Value.X * 32 + 64, naturalExpansion.Value.Y * 32 + 48);

        // Choke point is positioned 1/3 of the way from main to natural
        var chokeX = mainPos.X + (naturalPos.X - mainPos.X) / 3;
        var chokeY = mainPos.Y + (naturalPos.Y - mainPos.Y) / 3;
        var chokePosition = new Position(chokeX, chokeY);

        // Defense position is slightly behind the choke (toward main base)
        var defenseX = mainPos.X + (chokeX - mainPos.X) * 2 / 3;
        var defenseY = mainPos.Y + (chokeY - mainPos.Y) * 2 / 3;
        var defensePosition = new Position(defenseX, defenseY);

        chokePoints.Add(new ChokePoint
        {
            Position = chokePosition,
            Width = BotConstants.MaxChokeWidth / 2, // Estimate
            DefensePosition = defensePosition,
            NearestBaseIndex = 0 // Main base
        });

        return chokePoints;
    }

    /// <summary>
    /// Calculates a staging position for the army based on main base location.
    /// </summary>
    /// <param name="game">BWAPI Game instance</param>
    /// <param name="mainBasePosition">Position of the main base</param>
    /// <returns>Staging position, or null if unable to calculate</returns>
    public static Position? CalculateStagingPosition(Game? game, TilePosition? mainBasePosition)
    {
        if (game == null || mainBasePosition == null) return null;

        // Get map center to determine direction for staging
        var mapWidth = game.MapWidth() * 32;
        var mapHeight = game.MapHeight() * 32;
        var mapCenterX = mapWidth / 2;
        var mapCenterY = mapHeight / 2;

        var mainX = mainBasePosition.Value.X * 32 + 64;
        var mainY = mainBasePosition.Value.Y * 32 + 48;

        // Stage toward the center of the map from main base
        var dirX = mapCenterX - mainX;
        var dirY = mapCenterY - mainY;

        // Normalize and apply staging distance
        var length = Math.Sqrt(dirX * dirX + dirY * dirY);
        if (length == 0) length = 1;

        var stagingX = (int)(mainX + (dirX / length) * BotConstants.StagingDistance);
        var stagingY = (int)(mainY + (dirY / length) * BotConstants.StagingDistance);

        // Clamp to map bounds
        stagingX = Math.Clamp(stagingX, 32, mapWidth - 32);
        stagingY = Math.Clamp(stagingY, 32, mapHeight - 32);

        return new Position(stagingX, stagingY);
    }

    /// <summary>
    /// Finds the natural expansion location (closest expansion to main).
    /// </summary>
    /// <param name="game">BWAPI Game instance</param>
    /// <param name="mainBasePosition">Position of the main base</param>
    /// <returns>Tile position of natural expansion, or null if not found</returns>
    public static TilePosition? FindNaturalExpansion(Game? game, TilePosition? mainBasePosition)
    {
        if (game == null || mainBasePosition == null) return null;

        TilePosition? closestExpansion = null;
        var closestDistance = int.MaxValue;

        // Look for base locations (resource clusters)
        // Since we don't have BWTA, we scan for mineral patches and find clusters
        var mineralClusters = FindMineralClusters(game);

        foreach (var cluster in mineralClusters)
        {
            // Skip the main base cluster
            var distToMain = GetTileDistance(cluster, mainBasePosition.Value);
            if (distToMain < 15) continue; // Too close to main, same base

            // Skip clusters too far away (likely not natural)
            if (distToMain > 80) continue;

            if (distToMain < closestDistance)
            {
                closestDistance = distToMain;
                closestExpansion = cluster;
            }
        }

        return closestExpansion;
    }

    /// <summary>
    /// Gets enemy start locations based on game start locations.
    /// </summary>
    /// <param name="game">BWAPI Game instance</param>
    /// <returns>List of potential enemy start positions</returns>
    public static List<Position> GetEnemyStartLocations(Game? game)
    {
        var locations = new List<Position>();
        if (game == null) return locations;

        var self = game.Self();
        if (self == null) return locations;

        var myStart = self.GetStartLocation();

        foreach (var startLocation in game.GetStartLocations())
        {
            // Skip our own start location
            if (startLocation.X == myStart.X && startLocation.Y == myStart.Y) continue;

            locations.Add(new Position(startLocation.X * 32 + 64, startLocation.Y * 32 + 48));
        }

        return locations;
    }

    /// <summary>
    /// Finds mineral clusters on the map which indicate base locations.
    /// </summary>
    private static List<TilePosition> FindMineralClusters(Game game)
    {
        var clusters = new List<TilePosition>();
        var processedMinerals = new HashSet<int>();

        foreach (var mineral in game.GetMinerals())
        {
            if (processedMinerals.Contains(mineral.GetID())) continue;

            // Find all minerals near this one (cluster)
            var clusterMinerals = new List<Unit> { mineral };
            processedMinerals.Add(mineral.GetID());

            foreach (var otherMineral in game.GetMinerals())
            {
                if (processedMinerals.Contains(otherMineral.GetID())) continue;

                if (mineral.GetDistance(otherMineral) < 320) // Within cluster range
                {
                    clusterMinerals.Add(otherMineral);
                    processedMinerals.Add(otherMineral.GetID());
                }
            }

            // Calculate cluster center
            if (clusterMinerals.Count >= 5) // Minimum minerals for a base
            {
                var avgX = (int)clusterMinerals.Average(m => m.GetTilePosition().X);
                var avgY = (int)clusterMinerals.Average(m => m.GetTilePosition().Y);
                clusters.Add(new TilePosition(avgX, avgY));
            }
        }

        return clusters;
    }

    /// <summary>
    /// Calculates tile distance between two positions.
    /// </summary>
    private static int GetTileDistance(TilePosition a, TilePosition b)
    {
        var dx = a.X - b.X;
        var dy = a.Y - b.Y;
        return (int)Math.Sqrt(dx * dx + dy * dy);
    }
}
