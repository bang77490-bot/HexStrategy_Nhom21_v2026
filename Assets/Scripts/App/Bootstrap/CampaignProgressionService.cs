using System;
using System.Collections.Generic;
using HexStrategy.App.View;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Interfaces;

namespace HexStrategy.App.Bootstrap
{
    /// <summary>
    /// Manages campaign profile persistence, commander name validation, sequential level unlocking,
    /// unlock code redemption, difficulty persistence, tutorial completion flags, and squad defaults.
    /// </summary>
    public sealed class CampaignProgressionService
    {
        private readonly ICampaignProfileStorage _profileStorage;
        private readonly IReadOnlyList<LevelDefinition> _campaignLevels;
        private readonly Action<string> _errorLogger;
        private CampaignProfile _profile = new CampaignProfile();
        private int _campaignTotalScore;

        public CampaignProgressionService(
            ICampaignProfileStorage profileStorage,
            IReadOnlyList<LevelDefinition> campaignLevels,
            Action<string> errorLogger = null)
        {
            _profileStorage = profileStorage ?? throw new ArgumentNullException(nameof(profileStorage));
            _campaignLevels = campaignLevels ?? Array.Empty<LevelDefinition>();
            _errorLogger = errorLogger;
        }

        public CampaignProfile Profile => _profile;
        public int UnlockedLevelIndex => _profile.UnlockedLevelIndex;
        public DifficultyLevel CurrentDifficulty => _profile.Difficulty;
        public string PlayerName => _profile.PlayerName;
        public int CampaignTotalScore => _campaignTotalScore;
        public IReadOnlyList<LevelDefinition> CampaignLevels => _campaignLevels;
        public bool HasCompletedSquadPrepTutorial => _profile.HasCompletedSquadPrepTutorial;
        public bool HasCompletedBattleTutorial => _profile.HasCompletedBattleTutorial;
        public bool AreAllLevelsUnlocked => _profile.AreAllLevelsUnlocked;

        public CampaignProfile LoadProfile()
        {
            try
            {
                _profile = _profileStorage.LoadCampaignProfile() ?? new CampaignProfile();
            }
            catch (SaveCorruptedException ex)
            {
                _errorLogger?.Invoke($"[CampaignProgressionService] Campaign profile corrupted, resetting to default: {ex.Message}");
                _profile = new CampaignProfile();
            }

            return _profile;
        }

        public void PersistProfileSafe()
        {
            if (_profile == null)
            {
                return;
            }

            try
            {
                _profileStorage.SaveCampaignProfile(_profile);
            }
            catch (SaveCorruptedException ex)
            {
                _errorLogger?.Invoke($"[CampaignProgressionService] Failed to persist campaign profile: {ex.Message}");
            }
        }

        public bool IsLevelUnlocked(int levelIndex) => _profile.IsLevelUnlocked(levelIndex);

        public LevelDefinition FindLevelByIndex(int levelIndex)
        {
            for (int i = 0; i < _campaignLevels.Count; i++)
            {
                if (_campaignLevels[i].LevelIndex == levelIndex)
                {
                    return _campaignLevels[i];
                }
            }

            return null;
        }

        public LevelDefinition ResolveContinueTargetLevel()
        {
            return FindLevelByIndex(_profile.UnlockedLevelIndex) ?? FindLevelByIndex(1);
        }

        public bool TrySetPlayerName(string rawPlayerName, out string error)
        {
            if (!CampaignProfile.TryValidatePlayerName(rawPlayerName, out string normalized, out error))
            {
                return false;
            }

            _profile.SetPlayerName(normalized);
            _campaignTotalScore = 0;
            PersistProfileSafe();
            return true;
        }

        public void SetDifficulty(DifficultyLevel difficulty)
        {
            _profile.SetDifficulty(difficulty);
            PersistProfileSafe();
        }

        public bool TryRedeemUnlockCode(string code, out bool wasAlreadyUnlockedAll)
        {
            wasAlreadyUnlockedAll = _profile.AreAllLevelsUnlocked;
            if (!_profile.TryUnlockAllLevelsWithCode(code))
            {
                return false;
            }

            PersistProfileSafe();
            return true;
        }

        public bool RecordVictoryOutcome(int levelIndex, int totalScore)
        {
            _campaignTotalScore += totalScore;
            if (!_profile.UnlockNextLevelAfterVictory(levelIndex))
            {
                return false;
            }

            PersistProfileSafe();
            return true;
        }

        public void MarkTutorialCompleted(TutorialMode completedMode)
        {
            if (completedMode == TutorialMode.SquadPrep && !_profile.HasCompletedSquadPrepTutorial)
            {
                _profile.MarkSquadPrepTutorialCompleted();
                PersistProfileSafe();
            }
            else if (completedMode == TutorialMode.Battle && !_profile.HasCompletedBattleTutorial)
            {
                _profile.MarkBattleTutorialCompleted();
                PersistProfileSafe();
            }
        }

        public void SyncFromLoadedSnapshot(BattleSnapshot snapshot)
        {
            if (snapshot == null)
            {
                return;
            }

            int prevUnlocked = _profile.UnlockedLevelIndex;
            _profile.EnsureUnlockedAtLeast(snapshot.UnlockedLevelIndex);
            bool profileChanged = _profile.UnlockedLevelIndex != prevUnlocked;

            if (CampaignProfile.TryValidatePlayerName(snapshot.PlayerName, out string loadedName, out _) &&
                !string.Equals(_profile.PlayerName, loadedName, StringComparison.Ordinal))
            {
                _profile.SetPlayerName(loadedName);
                profileChanged = true;
            }

            if (profileChanged)
            {
                PersistProfileSafe();
            }

            _campaignTotalScore = snapshot.CampaignTotalScore;
        }

        public static List<SquadSlotSelection> NormalizeSquadSelectionsForLevel(
            LevelDefinition level,
            IReadOnlyList<SquadSlotSelection> sourceSelections)
        {
            if (level == null || sourceSelections == null || sourceSelections.Count == 0)
            {
                return new List<SquadSlotSelection>();
            }

            int maxAllowed = Math.Min(level.MaxSquadSlots, level.PlayerSpawnTiles.Count);
            var normalized = new List<SquadSlotSelection>(maxAllowed);
            for (int i = 0; i < sourceSelections.Count && normalized.Count < maxAllowed; i++)
            {
                UnitClass unitClass = sourceSelections[i].UnitClass;
                if (unitClass == UnitClass.Boss)
                {
                    continue;
                }

                // Always map onto the level's validated player spawn tiles (strictly within the first 2 rows)
                HexCoord spawnCoord = level.PlayerSpawnTiles[normalized.Count];
                normalized.Add(new SquadSlotSelection(unitClass, spawnCoord));
            }

            return normalized;
        }

        public static List<SquadSlotSelection> BuildDefaultSquadSelections(LevelDefinition level)
        {
            if (level == null)
            {
                return new List<SquadSlotSelection>();
            }

            UnitClass[] defaultOrder =
            {
                UnitClass.Sword,
                UnitClass.Axe,
                UnitClass.Lance,
                UnitClass.Archer,
                UnitClass.Shield
            };

            var selections = new List<SquadSlotSelection>(level.PlayerSpawnTiles.Count);
            for (int i = 0; i < level.PlayerSpawnTiles.Count; i++)
            {
                selections.Add(new SquadSlotSelection(defaultOrder[i % defaultOrder.Length], level.PlayerSpawnTiles[i]));
            }

            return selections;
        }
    }
}
