using System;
using HexStrategy.Core.Exceptions;

namespace HexStrategy.Core.Entities
{
    /// <summary>
    /// Persistent campaign profile entity encapsulating player identity (1..20 chars),
    /// sequential level progression (unlock level N+1 after beating level N), and unlock-all code validation.
    /// Pure C# domain model with strict invariants.
    /// </summary>
    public sealed class CampaignProfile
    {
        public const int MinLevelIndex = 1;
        public const int MaxLevelIndex = 7;
        public const int MinPlayerNameLength = 1;
        public const int MaxPlayerNameLength = 20;
        public const string DefaultPlayerName = "Commander";
        public const string UnlockAllLevelsCode = "202418848";

        private string _playerName;
        private int _unlockedLevelIndex;
        private DifficultyLevel _difficulty;
        private bool _hasCompletedSquadPrepTutorial;
        private bool _hasCompletedBattleTutorial;

        public CampaignProfile(
            string playerName = DefaultPlayerName,
            int unlockedLevelIndex = MinLevelIndex,
            DifficultyLevel difficulty = DifficultyLevel.Normal,
            bool hasCompletedSquadPrepTutorial = false,
            bool hasCompletedBattleTutorial = false)
        {
            if (!TryValidatePlayerName(playerName, out string normalizedName, out string error))
            {
                throw new SaveCorruptedException($"Invalid CampaignProfile playerName: {error}");
            }

            if (unlockedLevelIndex < MinLevelIndex || unlockedLevelIndex > MaxLevelIndex)
            {
                throw new SaveCorruptedException(
                    $"CampaignProfile unlockedLevelIndex must be in [{MinLevelIndex}, {MaxLevelIndex}], got {unlockedLevelIndex}.");
            }

            if (!Enum.IsDefined(typeof(DifficultyLevel), difficulty))
            {
                throw new SaveCorruptedException($"Invalid CampaignProfile difficulty: {difficulty}.");
            }

            _playerName = normalizedName;
            _unlockedLevelIndex = unlockedLevelIndex;
            _difficulty = difficulty;
            _hasCompletedSquadPrepTutorial = hasCompletedSquadPrepTutorial;
            _hasCompletedBattleTutorial = hasCompletedBattleTutorial;
        }

        public string PlayerName => _playerName;
        public int UnlockedLevelIndex => _unlockedLevelIndex;
        public bool AreAllLevelsUnlocked => _unlockedLevelIndex >= MaxLevelIndex;
        public DifficultyLevel Difficulty => _difficulty;
        public bool HasCompletedSquadPrepTutorial => _hasCompletedSquadPrepTutorial;
        public bool HasCompletedBattleTutorial => _hasCompletedBattleTutorial;
        public bool HasCompletedLevel1Tutorial => _hasCompletedSquadPrepTutorial && _hasCompletedBattleTutorial;

        public static bool TryValidatePlayerName(string rawName, out string normalizedName, out string errorReason)
        {
            normalizedName = string.Empty;
            if (string.IsNullOrWhiteSpace(rawName))
            {
                errorReason = "Tên không được để trống (từ 1 đến 20 ký tự).";
                return false;
            }

            string trimmed = rawName.Trim();
            if (trimmed.Length < MinPlayerNameLength)
            {
                errorReason = "Tên không được để trống (từ 1 đến 20 ký tự).";
                return false;
            }

            if (trimmed.Length > MaxPlayerNameLength)
            {
                errorReason = $"Tên quá dài ({trimmed.Length}/{MaxPlayerNameLength} ký tự) — chỉ cho phép tối đa {MaxPlayerNameLength} ký tự.";
                return false;
            }

            normalizedName = trimmed;
            errorReason = string.Empty;
            return true;
        }

        public bool IsLevelUnlocked(int levelIndex)
        {
            return levelIndex >= MinLevelIndex && levelIndex <= _unlockedLevelIndex;
        }

        public void SetPlayerName(string rawName)
        {
            if (!TryValidatePlayerName(rawName, out string normalized, out string error))
            {
                throw new InvalidMoveException(error);
            }

            _playerName = normalized;
        }

        public bool UnlockNextLevelAfterVictory(int clearedLevelIndex)
        {
            if (clearedLevelIndex < MinLevelIndex || clearedLevelIndex >= MaxLevelIndex)
            {
                return false;
            }

            int nextLevel = Math.Min(MaxLevelIndex, clearedLevelIndex + 1);
            if (nextLevel <= _unlockedLevelIndex)
            {
                return false;
            }

            _unlockedLevelIndex = nextLevel;
            return true;
        }

        public bool TryUnlockAllLevelsWithCode(string enteredCode)
        {
            if (string.IsNullOrWhiteSpace(enteredCode))
            {
                return false;
            }

            if (!string.Equals(enteredCode.Trim(), UnlockAllLevelsCode, StringComparison.Ordinal))
            {
                return false;
            }

            _unlockedLevelIndex = MaxLevelIndex;
            return true;
        }

        public void EnsureUnlockedAtLeast(int levelIndex)
        {
            int clamped = Math.Max(MinLevelIndex, Math.Min(MaxLevelIndex, levelIndex));
            if (clamped > _unlockedLevelIndex)
            {
                _unlockedLevelIndex = clamped;
            }
        }

        public void SetDifficulty(DifficultyLevel difficulty)
        {
            if (!Enum.IsDefined(typeof(DifficultyLevel), difficulty))
            {
                throw new InvalidMoveException($"Unsupported DifficultyLevel: {difficulty}.");
            }

            _difficulty = difficulty;
        }

        public void MarkSquadPrepTutorialCompleted()
        {
            _hasCompletedSquadPrepTutorial = true;
        }

        public void MarkBattleTutorialCompleted()
        {
            _hasCompletedBattleTutorial = true;
        }
    }
}
