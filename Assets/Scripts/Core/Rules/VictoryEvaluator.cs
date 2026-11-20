using System;
using HexStrategy.Core.Entities;

namespace HexStrategy.Core.Rules
{
    public sealed class VictoryEvaluator
    {
        /// <summary>
        /// Evaluates R10 deterministic precedence:
        /// (1) AlivePlayers == 0 -> Defeat (even if last enemy/Boss also died simultaneously)
        /// (2) Objective Victory condition met -> Victory
        /// (3) Objective Defeat condition met (DefensePoint captured or MaxTurnLimit reached after EnemyPhase) -> Defeat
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
            bool defensePointCaptured = IsDefensePointCaptured(session);

            switch (session.ObjectiveType)
            {
                case ObjectiveType.Elimination:
                    if (aliveEnemies == 0)
                    {
                        return BattleOutcome.Victory;
                    }

                    break;

                case ObjectiveType.Defense:
                    if (aliveEnemies == 0)
                    {
                        return BattleOutcome.Victory;
                    }

                    if (isEndOfEnemyPhase &&
                        session.CurrentRound >= session.TargetTurns &&
                        !defensePointCaptured)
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

            if (session.ObjectiveType == ObjectiveType.Defense && defensePointCaptured)
            {
                return BattleOutcome.Defeat;
            }

            if (isEndOfEnemyPhase && session.CurrentRound >= session.MaxTurnLimit)
            {
                return BattleOutcome.Defeat;
            }

            return BattleOutcome.Ongoing;
        }

        public static bool IsDefensePointCaptured(BattleSession session)
        {
            if (session == null || !session.Grid.DefensePoint.HasValue)
            {
                return false;
            }

            HexTile defenseTile = session.Grid.GetTile(session.Grid.DefensePoint.Value);
            return defenseTile.Occupant != null &&
                   defenseTile.Occupant.IsAlive &&
                   defenseTile.Occupant.Faction == Faction.Enemy;
        }
    }
}
