using System;
using HexStrategy.Core.Entities;

namespace HexStrategy.Core.Rules
{
    public sealed class VictoryEvaluator
    {
        /// <summary>
        /// Evaluates R10 deterministic precedence (no turn-limit defeat):
        /// (1) AlivePlayers == 0 -> Defeat (even if last enemy/Boss also died simultaneously)
        /// (2) Objective == Defense and DefenseStructure HP <= 0 -> Defeat
        /// (3) Objective Victory condition met:
        ///     - Elimination: AliveEnemies == 0 -> Victory
        ///     - Defense: AliveEnemies == 0 and DefenseStructure HP > 0 -> Victory
        ///     - BossKill: Boss defeated -> Victory
        /// (4) Otherwise -> Ongoing
        /// </summary>
        public BattleOutcome Evaluate(BattleSession session, bool isEndOfEnemyPhase)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            int alivePlayers = session.GetAliveUnits(Faction.Player).Count;
            if (alivePlayers == 0)
            {
                return BattleOutcome.Defeat;
            }

            int aliveEnemies = session.GetAliveUnits(Faction.Enemy).Count;
            bool defenseObjectiveDestroyed = IsDefenseObjectiveDestroyed(session);

            switch (session.ObjectiveType)
            {
                case ObjectiveType.Elimination:
                    if (aliveEnemies == 0)
                    {
                        return BattleOutcome.Victory;
                    }

                    break;

                case ObjectiveType.Defense:
                    if (defenseObjectiveDestroyed)
                    {
                        return BattleOutcome.Defeat;
                    }

                    if (aliveEnemies == 0)
                    {
                        return BattleOutcome.Victory;
                    }

                    break;

                case ObjectiveType.BossKill:
                    Unit boss = session.GetBossUnit();
                    if (boss == null || !boss.IsAlive)
                    {
                        return BattleOutcome.Victory;
                    }

                    break;
            }

            return BattleOutcome.Ongoing;
        }

        public static bool IsDefenseObjectiveDestroyed(BattleSession session)
        {
            if (session == null || session.ObjectiveType != ObjectiveType.Defense)
            {
                return false;
            }

            return session.DefenseStructure == null || session.DefenseStructure.CurrentHp <= 0;
        }
    }
}
