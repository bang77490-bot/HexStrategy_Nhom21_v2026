using System.Collections.Generic;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Exceptions;

namespace HexStrategy.Core.Rules
{
    public sealed class SquadSetupValidator
    {
        public void ValidateSquad(LevelDefinition level, IReadOnlyList<SquadSlotSelection> selections)
        {
            if (level == null)
            {
                throw new InvalidMoveException("Cannot validate squad against a null LevelDefinition.");
            }

            if (selections == null || selections.Count == 0)
            {
                throw new InvalidMoveException("Player must select at least 1 unit before starting battle.");
            }

            if (selections.Count > level.MaxSquadSlots)
            {
                throw new InvalidMoveException(
                    $"Selected squad size ({selections.Count}) exceeds level maxSquadSlots ({level.MaxSquadSlots}).");
            }

            var obstacleCoords = new HashSet<HexCoord>();
            for (int i = 0; i < level.SpecialTiles.Count; i++)
            {
                if (level.SpecialTiles[i].Terrain == TerrainType.Obstacle)
                {
                    obstacleCoords.Add(level.SpecialTiles[i].Coord);
                }
            }

            var enemyCoords = new HashSet<HexCoord>();
            for (int i = 0; i < level.Enemies.Count; i++)
            {
                enemyCoords.Add(level.Enemies[i].SpawnCoord);
            }

            var usedSpawns = new HashSet<HexCoord>();
            for (int i = 0; i < selections.Count; i++)
            {
                SquadSlotSelection selection = selections[i];
                if (selection.UnitClass == UnitClass.Boss)
                {
                    throw new InvalidMoveException("Boss class cannot be selected in player squad.");
                }

                if (!level.IsInPlayerDeploymentZone(selection.SpawnCoord))
                {
                    throw new InvalidMoveException(
                        $"Spawn coordinate {selection.SpawnCoord} is outside the allowed first {HexGrid.MaxPlayerDeploymentDepth} deployment rows/lines of level '{level.LevelId}'.");
                }

                if (obstacleCoords.Contains(selection.SpawnCoord))
                {
                    throw new InvalidMoveException(
                        $"Spawn coordinate {selection.SpawnCoord} is an Obstacle tile.");
                }

                if (enemyCoords.Contains(selection.SpawnCoord))
                {
                    throw new InvalidMoveException(
                        $"Spawn coordinate {selection.SpawnCoord} is occupied by an enemy.");
                }

                if (!usedSpawns.Add(selection.SpawnCoord))
                {
                    throw new InvalidMoveException(
                        $"Duplicate spawn coordinate {selection.SpawnCoord} in squad selection.");
                }
            }
        }
    }
}
