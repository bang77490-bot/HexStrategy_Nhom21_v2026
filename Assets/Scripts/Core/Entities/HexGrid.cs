using System.Collections.Generic;
using HexStrategy.Core.Exceptions;

namespace HexStrategy.Core.Entities
{
    public sealed class HexGrid
    {
        public const int MaxPlayerDeploymentDepth = 2;

        private readonly int _width;
        private readonly int _height;
        private readonly Dictionary<HexCoord, HexTile> _tiles;
        private readonly HexCoord? _defensePoint;

        public HexGrid(
            int width,
            int height,
            IReadOnlyDictionary<HexCoord, TerrainType> specialTerrains,
            BalanceConfig balance,
            HexCoord? defensePoint = null)
        {
            if (width <= 0 || height <= 0)
            {
                throw new InvalidLevelDataException($"HexGrid dimensions must be positive, got {width}x{height}.");
            }

            if (balance == null)
            {
                throw new InvalidLevelDataException("HexGrid requires a non-null BalanceConfig.");
            }

            if (specialTerrains != null)
            {
                foreach (KeyValuePair<HexCoord, TerrainType> entry in specialTerrains)
                {
                    if (!entry.Key.IsInOddRBounds(width, height))
                    {
                        throw new InvalidLevelDataException(
                            $"Special terrain coordinate {entry.Key} is outside grid bounds ({width}x{height}).");
                    }
                }
            }

            if (defensePoint.HasValue && !defensePoint.Value.IsInOddRBounds(width, height))
            {
                throw new InvalidLevelDataException(
                    $"Defense point {defensePoint.Value} is outside grid bounds ({width}x{height}).");
            }

            _width = width;
            _height = height;
            _defensePoint = defensePoint;
            _tiles = new Dictionary<HexCoord, HexTile>(width * height);

            for (int row = 0; row < height; row++)
            {
                for (int col = 0; col < width; col++)
                {
                    HexCoord coord = HexCoord.FromOddR(col, row);
                    TerrainType terrain = TerrainType.Plain;
                    if (specialTerrains != null && specialTerrains.TryGetValue(coord, out TerrainType overrideTerrain))
                    {
                        terrain = overrideTerrain;
                    }

                    TerrainConfig cfg = balance.GetTerrainConfig(terrain);
                    bool isDefPoint = defensePoint.HasValue && defensePoint.Value == coord;
                    var tile = new HexTile(
                        coord,
                        terrain,
                        cfg.MoveCost,
                        cfg.DefenseBonus,
                        cfg.AttackMultiplier,
                        cfg.IsPassable,
                        cfg.TriggersCollision,
                        isDefPoint);
                    _tiles.Add(coord, tile);
                }
            }
        }

        public int Width => _width;
        public int Height => _height;
        public HexCoord? DefensePoint => _defensePoint;
        public IReadOnlyDictionary<HexCoord, HexTile> Tiles => _tiles;

        public bool IsInBounds(HexCoord coord)
        {
            return coord.IsInOddRBounds(_width, _height) && _tiles.ContainsKey(coord);
        }

        /// <summary>
        /// Pre-battle player deployment is strictly restricted to the first 2 deployment rows/lines
        /// on the player side of the map (Odd-R columns 0 and 1).
        /// </summary>
        public bool IsInPlayerDeploymentZone(HexCoord coord)
        {
            if (!IsInBounds(coord))
            {
                return false;
            }

            coord.ToOddR(out int col, out _);
            return col >= 0 && col < MaxPlayerDeploymentDepth;
        }

        public HexTile GetTile(HexCoord coord)
        {
            if (!_tiles.TryGetValue(coord, out HexTile tile))
            {
                throw new InvalidMoveException($"Hex coordinate {coord} is outside the {_width}x{_height} grid.");
            }

            return tile;
        }

        public IReadOnlyList<HexTile> GetNeighborTiles(HexCoord coord)
        {
            var neighbors = new List<HexTile>(HexCoord.Directions.Count);
            for (int i = 0; i < HexCoord.Directions.Count; i++)
            {
                HexCoord next = coord.Add(HexCoord.Directions[i]);
                if (_tiles.TryGetValue(next, out HexTile tile))
                {
                    neighbors.Add(tile);
                }
            }

            return neighbors;
        }

        public void PlaceUnit(Unit unit, HexCoord coord)
        {
            if (unit == null)
            {
                throw new InvalidMoveException("Cannot place a null unit on HexGrid.");
            }

            HexTile tile = GetTile(coord);
            tile.PlaceUnit(unit);
        }

        public void MoveUnit(Unit unit, HexCoord to)
        {
            if (unit == null)
            {
                throw new InvalidMoveException("Cannot move a null unit on HexGrid.");
            }

            if (unit.Position == to)
            {
                return;
            }

            HexTile targetTile = GetTile(to);
            if (!targetTile.CanStopOn())
            {
                throw new InvalidMoveException($"Unit '{unit.Id}' cannot stop on tile {to}.");
            }

            HexTile fromTile = GetTile(unit.Position);
            if (!ReferenceEquals(fromTile.Occupant, unit))
            {
                throw new InvalidMoveException(
                    $"Grid consistency error: unit '{unit.Id}' is not occupying expected tile {unit.Position}.");
            }

            fromTile.RemoveUnit();
            targetTile.PlaceUnit(unit);
        }

        public void RemoveUnit(Unit unit)
        {
            if (unit == null)
            {
                return;
            }

            if (_tiles.TryGetValue(unit.Position, out HexTile tile) && ReferenceEquals(tile.Occupant, unit))
            {
                tile.RemoveUnit();
            }
        }

        /// <summary>
        /// R05 Flanking check: melee primary attack (dist == 1) with at least one other alive ally
        /// at Dist(ally, target) == 1 and Dist(ally, attackerPos) == 2 (120 deg or 180 deg flanking).
        /// </summary>
        public bool IsFlanking(Unit attacker, HexCoord attackerPos, Unit target)
        {
            if (attacker == null || target == null || !attacker.IsAlive || !target.IsAlive)
            {
                return false;
            }

            if (attackerPos.DistanceTo(target.Position) != 1)
            {
                return false;
            }

            IReadOnlyList<HexTile> targetNeighbors = GetNeighborTiles(target.Position);
            for (int i = 0; i < targetNeighbors.Count; i++)
            {
                Unit occupant = targetNeighbors[i].Occupant;
                if (occupant == null || !occupant.IsAlive)
                {
                    continue;
                }

                if (occupant.Faction == attacker.Faction &&
                    !ReferenceEquals(occupant, attacker) &&
                    targetNeighbors[i].Coord.DistanceTo(attackerPos) == 2)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
