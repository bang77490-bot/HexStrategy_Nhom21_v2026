using System;
using System.Collections.Generic;
using HexStrategy.Core.Exceptions;

namespace HexStrategy.Core.Entities
{
    public readonly struct AIAction
    {
        private readonly AIActionType _actionType;
        private readonly HexCoord _moveDestination;
        private readonly IReadOnlyList<HexCoord> _movePath;
        private readonly string _skillId;
        private readonly HexCoord? _targetCoord;
        private readonly float _evaluationScore;

        private AIAction(
            AIActionType actionType,
            HexCoord moveDestination,
            IReadOnlyList<HexCoord> movePath,
            string skillId,
            HexCoord? targetCoord,
            float evaluationScore)
        {
            if (movePath == null || movePath.Count == 0)
            {
                throw new InvalidMoveException("AIAction move path must contain at least one coordinate.");
            }

            if ((actionType == AIActionType.Attack || actionType == AIActionType.UseSkill) && !targetCoord.HasValue)
            {
                throw new InvalidMoveException($"AIAction of type {actionType} requires a target coordinate.");
            }

            if (actionType == AIActionType.UseSkill && string.IsNullOrWhiteSpace(skillId))
            {
                throw new InvalidMoveException("AIAction of type UseSkill requires a non-empty skillId.");
            }

            _actionType = actionType;
            _moveDestination = moveDestination;
            _movePath = movePath;
            _skillId = skillId;
            _targetCoord = targetCoord;
            _evaluationScore = evaluationScore;
        }

        public AIActionType ActionType => _actionType;
        public HexCoord MoveDestination => _moveDestination;
        public IReadOnlyList<HexCoord> MovePath => _movePath;
        public string SkillId => _skillId;
        public HexCoord? TargetCoord => _targetCoord;
        public float EvaluationScore => _evaluationScore;

        public static AIAction CreateWait(HexCoord moveDestination, IReadOnlyList<HexCoord> movePath, float score)
        {
            IReadOnlyList<HexCoord> normalizedPath = movePath != null && movePath.Count > 0
                ? movePath
                : new[] { moveDestination };
            return new AIAction(AIActionType.Wait, moveDestination, normalizedPath, null, null, score);
        }

        public static AIAction CreateAttack(
            HexCoord moveDestination,
            IReadOnlyList<HexCoord> movePath,
            HexCoord targetCoord,
            float score)
        {
            IReadOnlyList<HexCoord> normalizedPath = movePath != null && movePath.Count > 0
                ? movePath
                : new[] { moveDestination };
            return new AIAction(AIActionType.Attack, moveDestination, normalizedPath, null, targetCoord, score);
        }

        public static AIAction CreateSkill(
            HexCoord moveDestination,
            IReadOnlyList<HexCoord> movePath,
            string skillId,
            HexCoord targetCoord,
            float score)
        {
            IReadOnlyList<HexCoord> normalizedPath = movePath != null && movePath.Count > 0
                ? movePath
                : new[] { moveDestination };
            return new AIAction(AIActionType.UseSkill, moveDestination, normalizedPath, skillId, targetCoord, score);
        }
    }
}
