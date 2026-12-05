using System;
using HexStrategy.Core.Exceptions;

namespace HexStrategy.Core.Entities
{
    public sealed class HighScoreEntry : IComparable<HighScoreEntry>
    {
        private readonly string _playerName;
        private readonly string _levelId;
        private readonly int _score;
        private readonly int _turnsUsed;
        private readonly int _survivingUnits;
        private readonly DateTime _achievedAtUtc;
        private readonly DifficultyLevel _difficulty;

        public HighScoreEntry(
            string playerName,
            string levelId,
            int score,
            int turnsUsed,
            int survivingUnits,
            DateTime achievedAtUtc,
            DifficultyLevel difficulty = DifficultyLevel.Normal)
        {
            if (string.IsNullOrWhiteSpace(playerName))
            {
                throw new SaveCorruptedException("HighScoreEntry playerName cannot be null or empty.");
            }

            if (string.IsNullOrWhiteSpace(levelId))
            {
                throw new SaveCorruptedException("HighScoreEntry levelId cannot be null or empty.");
            }

            if (score < 0)
            {
                throw new SaveCorruptedException($"HighScoreEntry score cannot be negative: {score}.");
            }

            if (turnsUsed < 1)
            {
                throw new SaveCorruptedException($"HighScoreEntry turnsUsed must be >= 1, got {turnsUsed}.");
            }

            if (survivingUnits < 0)
            {
                throw new SaveCorruptedException($"HighScoreEntry survivingUnits cannot be negative: {survivingUnits}.");
            }

            if (!Enum.IsDefined(typeof(DifficultyLevel), difficulty))
            {
                throw new SaveCorruptedException($"Unsupported HighScoreEntry difficulty: {difficulty}.");
            }

            _playerName = playerName.Trim();
            _levelId = levelId.Trim();
            _score = score;
            _turnsUsed = turnsUsed;
            _survivingUnits = survivingUnits;
            _achievedAtUtc = achievedAtUtc.Kind == DateTimeKind.Utc
                ? achievedAtUtc
                : achievedAtUtc.ToUniversalTime();
            _difficulty = difficulty;
        }

        public string PlayerName => _playerName;
        public string LevelId => _levelId;
        public int Score => _score;
        public int TurnsUsed => _turnsUsed;
        public int SurvivingUnits => _survivingUnits;
        public DateTime AchievedAtUtc => _achievedAtUtc;
        public DifficultyLevel Difficulty => _difficulty;

        /// <summary>
        /// Deterministic R11 ordering: higher Score first -> fewer TurnsUsed -> newer AchievedAtUtc.
        /// </summary>
        public int CompareTo(HighScoreEntry other)
        {
            if (other == null)
            {
                return -1;
            }

            int scoreCompare = other._score.CompareTo(_score);
            if (scoreCompare != 0)
            {
                return scoreCompare;
            }

            int turnsCompare = _turnsUsed.CompareTo(other._turnsUsed);
            if (turnsCompare != 0)
            {
                return turnsCompare;
            }

            return other._achievedAtUtc.CompareTo(_achievedAtUtc);
        }
    }
}
