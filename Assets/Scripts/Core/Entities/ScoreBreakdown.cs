using System;
using HexStrategy.Core.Exceptions;

namespace HexStrategy.Core.Entities
{
    public readonly struct ScoreBreakdown
    {
        public static readonly ScoreBreakdown Zero = new ScoreBreakdown(0, 0, 0, 0, 0, DifficultyLevel.Normal, 1.0f);

        private readonly int _baseClearScore;
        private readonly int _killScore;
        private readonly int _survivalScore;
        private readonly int _parTurnScore;
        private readonly int _flankScore;
        private readonly DifficultyLevel _difficulty;
        private readonly float _difficultyMultiplier;

        public ScoreBreakdown(
            int baseClearScore,
            int killScore,
            int survivalScore,
            int parTurnScore,
            int flankScore,
            DifficultyLevel difficulty = DifficultyLevel.Normal,
            float difficultyMultiplier = 1.0f)
        {
            if (baseClearScore < 0 || killScore < 0 || survivalScore < 0 ||
                parTurnScore < 0 || flankScore < 0)
            {
                throw new InvalidMoveException("Score breakdown components cannot be negative.");
            }

            if (!Enum.IsDefined(typeof(DifficultyLevel), difficulty))
            {
                throw new InvalidMoveException($"Unsupported DifficultyLevel in ScoreBreakdown: {difficulty}.");
            }

            if (difficultyMultiplier <= 0f || float.IsNaN(difficultyMultiplier) || float.IsInfinity(difficultyMultiplier))
            {
                throw new InvalidMoveException($"ScoreBreakdown difficultyMultiplier must be positive, got {difficultyMultiplier}.");
            }

            _baseClearScore = baseClearScore;
            _killScore = killScore;
            _survivalScore = survivalScore;
            _parTurnScore = parTurnScore;
            _flankScore = flankScore;
            _difficulty = difficulty;
            _difficultyMultiplier = difficultyMultiplier;
        }

        public int BaseClearScore => _baseClearScore;
        public int KillScore => _killScore;
        public int SurvivalScore => _survivalScore;
        public int ParTurnScore => _parTurnScore;
        public int FlankScore => _flankScore;
        public DifficultyLevel Difficulty => _difficultyMultiplier > 0f ? _difficulty : DifficultyLevel.Normal;
        public float DifficultyMultiplier => _difficultyMultiplier > 0f ? _difficultyMultiplier : 1.0f;

        public int RawScore =>
            _baseClearScore + _killScore + _survivalScore +
            _parTurnScore + _flankScore;

        public int TotalScore => RawScore <= 0
            ? 0
            : (int)Math.Round(RawScore * Math.Round((double)DifficultyMultiplier, 4), MidpointRounding.AwayFromZero);
    }
}
