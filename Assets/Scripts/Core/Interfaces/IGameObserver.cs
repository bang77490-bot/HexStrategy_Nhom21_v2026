using System.Collections.Generic;
using HexStrategy.Core.Entities;

namespace HexStrategy.Core.Interfaces
{
    public interface IGameObserver
    {
        void OnUnitMoved(string unitId, IReadOnlyList<HexCoord> path);
        void OnUnitDamaged(string attackerId, string targetId, int damage, bool isCounter, bool isFlanking);
        void OnSkillUsed(string casterId, SkillType skillType, HexCoord targetCoord, int collisionDamage);
        void OnUnitDefeated(string unitId);
        void OnBossPhaseChanged(string bossId);
        void OnTurnChanged(int round, TurnPhase phase);
        void OnBattleEnded(BattleOutcome outcome, ScoreBreakdown breakdown);
    }
}
