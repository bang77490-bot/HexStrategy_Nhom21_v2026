using HexStrategy.Core.Exceptions;

namespace HexStrategy.Core.Entities
{
    public sealed class HexTile
    {
        private readonly HexCoord _coord;
        private readonly TerrainType _terrainType;
        private readonly int _moveCost;
        private readonly int _defenseBonus;
        private readonly float _attackMultiplier;
        private readonly bool _isPassable;
        private readonly bool _isDefensePoint;
        private Unit _occupant;
        private DefenseStructure _defenseStructure;

        public HexTile(
            HexCoord coord,
            TerrainType terrainType,
            int moveCost,
            int defenseBonus,
            float attackMultiplier,
            bool isPassable,
            bool isDefensePoint)
        {
            if (moveCost < 1)
            {
                throw new InvalidLevelDataException($"HexTile {coord} moveCost must be >= 1, got {moveCost}.");
            }

            if (defenseBonus < 0)
            {
                throw new InvalidLevelDataException(
                    $"HexTile {coord} defenseBonus cannot be negative, got {defenseBonus}.");
            }

            if (attackMultiplier <= 0f)
            {
                throw new InvalidLevelDataException(
                    $"HexTile {coord} attackMultiplier must be > 0, got {attackMultiplier}.");
            }

            if (isDefensePoint && !isPassable)
            {
                throw new InvalidLevelDataException($"HexTile {coord} cannot be both an Obstacle and a DefensePoint.");
            }

            _coord = coord;
            _terrainType = terrainType;
            _moveCost = moveCost;
            _defenseBonus = defenseBonus;
            _attackMultiplier = attackMultiplier;
            _isPassable = isPassable;
            _isDefensePoint = isDefensePoint;
            _occupant = null;
            _defenseStructure = null;
        }

        public HexCoord Coord => _coord;
        public TerrainType TerrainType => _terrainType;
        public int MoveCost => _moveCost;
        public int DefenseBonus => _defenseBonus;
        public float AttackMultiplier => _attackMultiplier;
        public bool IsPassable => _isPassable;
        public bool IsDefensePoint => _isDefensePoint;
        public Unit Occupant => _occupant;
        public bool IsOccupied => _occupant != null;
        public DefenseStructure DefenseStructure => _defenseStructure;
        public bool HasAliveDefenseStructure => _defenseStructure != null && _defenseStructure.IsAlive;

        public bool CanPassThrough(Unit mover)
        {
            if (!_isPassable || HasAliveDefenseStructure)
            {
                return false;
            }

            return _occupant == null || ReferenceEquals(_occupant, mover);
        }

        public bool CanStopOn()
        {
            return _isPassable && _occupant == null && !HasAliveDefenseStructure;
        }

        public void PlaceDefenseStructure(DefenseStructure structure)
        {
            if (structure == null)
            {
                throw new InvalidLevelDataException($"Cannot place null DefenseStructure on tile {_coord}.");
            }

            if (!_isPassable)
            {
                throw new InvalidLevelDataException(
                    $"Cannot place DefenseStructure '{structure.Id}' on impassable {_terrainType} tile {_coord}.");
            }

            if (_occupant != null)
            {
                throw new InvalidMoveException(
                    $"Cannot place DefenseStructure '{structure.Id}' onto occupied tile {_coord}.");
            }

            _defenseStructure = structure;
        }

        public void PlaceUnit(Unit unit)
        {
            if (unit == null)
            {
                throw new InvalidMoveException($"Cannot place a null unit on tile {_coord}.");
            }

            if (!_isPassable)
            {
                throw new InvalidMoveException(
                    $"Cannot place unit '{unit.Id}' onto impassable {_terrainType} tile {_coord}.");
            }

            if (HasAliveDefenseStructure)
            {
                throw new InvalidMoveException(
                    $"Cannot place unit '{unit.Id}' onto defended structure tile {_coord}.");
            }

            if (_occupant != null)
            {
                throw new InvalidMoveException(
                    $"Cannot place unit '{unit.Id}' onto occupied tile {_coord} (occupied by '{_occupant.Id}').");
            }

            _occupant = unit;
        }

        public void RemoveUnit()
        {
            _occupant = null;
        }
    }
}
