using System;
using System.Collections.Generic;
using HexStrategy.Core.Exceptions;

namespace HexStrategy.Core.Entities
{
    /// <summary>
    /// Immutable tactical movement & terrain cost preview evaluated purely in Core.
    /// Reports exact path MP cost, remaining MP after moving, or the precise MoveBlockReason
    /// (e.g. InsufficientMovePoints with exact required MP) so UI adapters never recompute rules.
    /// </summary>
    public readonly struct MovePreview
    {
        private readonly HexCoord _destination;
        private readonly TerrainType _terrainType;
        private readonly int _tileMoveCost;
        private readonly int _terrainDefenseBonus;
        private readonly float _terrainAttackMultiplier;
        private readonly int _pathMoveCost;
        private readonly int _remainingMovePointsBefore;
        private readonly int _maxMovePoints;
        private readonly int _remainingMovePointsAfter;
        private readonly int _stepCount;
        private readonly MoveBlockReason _blockReason;
        private readonly IReadOnlyList<HexCoord> _path;

        public MovePreview(
            HexCoord destination,
            TerrainType terrainType,
            int tileMoveCost,
            int terrainDefenseBonus,
            float terrainAttackMultiplier,
            int pathMoveCost,
            int remainingMovePointsBefore,
            int maxMovePoints,
            int remainingMovePointsAfter,
            int stepCount,
            MoveBlockReason blockReason,
            IReadOnlyList<HexCoord> path)
        {
            if (tileMoveCost < 1)
            {
                throw new InvalidMoveException($"MovePreview tileMoveCost must be >= 1, got {tileMoveCost}.");
            }

            if (pathMoveCost < 0)
            {
                throw new InvalidMoveException($"MovePreview pathMoveCost cannot be negative, got {pathMoveCost}.");
            }

            if (remainingMovePointsBefore < 0 || maxMovePoints < 0 || remainingMovePointsAfter < 0)
            {
                throw new InvalidMoveException("MovePreview MovePoints values cannot be negative.");
            }

            if (stepCount < 0)
            {
                throw new InvalidMoveException($"MovePreview stepCount cannot be negative, got {stepCount}.");
            }

            _destination = destination;
            _terrainType = terrainType;
            _tileMoveCost = tileMoveCost;
            _terrainDefenseBonus = terrainDefenseBonus < 0 ? 0 : terrainDefenseBonus;
            _terrainAttackMultiplier = terrainAttackMultiplier <= 0f ? 1.0f : terrainAttackMultiplier;
            _pathMoveCost = pathMoveCost;
            _remainingMovePointsBefore = remainingMovePointsBefore;
            _maxMovePoints = maxMovePoints;
            _remainingMovePointsAfter = remainingMovePointsAfter;
            _stepCount = stepCount;
            _blockReason = blockReason;
            _path = path ?? Array.Empty<HexCoord>();
        }

        public HexCoord Destination => _destination;
        public TerrainType TerrainType => _terrainType;
        public int TileMoveCost => _tileMoveCost;
        public int TerrainDefenseBonus => _terrainDefenseBonus;
        public float TerrainAttackMultiplier => _terrainAttackMultiplier;
        public int PathMoveCost => _pathMoveCost;
        public int RemainingMovePointsBefore => _remainingMovePointsBefore;
        public int MaxMovePoints => _maxMovePoints;
        public int RemainingMovePointsAfter => _remainingMovePointsAfter;
        public int StepCount => _stepCount;
        public MoveBlockReason BlockReason => _blockReason;
        public IReadOnlyList<HexCoord> Path => _path;
        public bool CanMove => _blockReason == MoveBlockReason.None;
        public int MissingMovePoints => _blockReason == MoveBlockReason.InsufficientMovePoints && _pathMoveCost > _remainingMovePointsBefore
            ? _pathMoveCost - _remainingMovePointsBefore
            : 0;
    }
}
