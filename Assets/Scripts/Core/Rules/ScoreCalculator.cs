using System;
using HexStrategy.Core.Entities;

namespace HexStrategy.Core.Rules
{
    public sealed class ScoreCalculator
    {
        private readonly BalanceConfig _balance;

        public ScoreCalculator(BalanceConfig balance)
        {
            _balance = balance ?? throw new ArgumentNullException(nameof(balance));
        }

        /// <summary>
        /// R11 exact integer scoring formula with difficulty multiplier:
        /// RawScore = BaseClearScore + EnemyKills * killBonus + SurvivingUnits * survivingUnitBonus
        ///            + max(0, ParTurns - TurnsUsed) * parTurnSavedBonus + FlankCount * flankHitBonus
        /// LevelScore = round_away_from_zero(RawScore * DifficultyConfig.ScoreMultiplier)
        /// Returns ScoreBreakdown.Zero when outcome != Victory.
        /// </summary>
        public ScoreBreakdown Calculate(BattleSession session, BattleOutcome outcome)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            if (outcome != BattleOutcome.Victory)
            {
                return ScoreBreakdown.Zero;
            }

            ScoringBalance scoring = _balance.Scoring;
            DifficultyConfig difficultyConfig = _balance.GetDifficultyConfig(session.Difficulty);
            int baseClear = session.BaseClearScore;
            int killScore = session.Metrics.EnemyKills * scoring.KillBonus;
            int survivalScore = session.GetAliveUnits(Faction.Player).Count * scoring.SurvivingUnitBonus;
            int parTurnsSaved = Math.Max(0, session.ParTurns - session.CurrentRound);
            int parTurnScore = parTurnsSaved * scoring.ParTurnSavedBonus;
            int flankScore = session.Metrics.FlankCount * scoring.FlankHitBonus;

            return new ScoreBreakdown(
                baseClear,
                killScore,
                survivalScore,
                parTurnScore,
                flankScore,
                session.Difficulty,
                difficultyConfig.ScoreMultiplier);
        }
    }
}
