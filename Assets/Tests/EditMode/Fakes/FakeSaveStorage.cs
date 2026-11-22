using System.Collections.Generic;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Interfaces;
using HexStrategy.Data;

namespace HexStrategy.Tests.EditMode.Fakes
{
    public sealed class FakeSaveStorage : ISaveSlotStorage, ICampaignProfileStorage
    {
        public const int DefaultMaxSlots = 5;

        private readonly BattleSnapshot[] _slotSnapshots = new BattleSnapshot[DefaultMaxSlots];
        private readonly string[] _slotNames = new string[DefaultMaxSlots];
        private readonly bool[] _slotCorrupted = new bool[DefaultMaxSlots];
        private readonly List<HighScoreEntry> _storedHighScores = new List<HighScoreEntry>();
        private CampaignProfile _storedCampaignProfile = new CampaignProfile();

        public bool ThrowCorruptedOnLoadBattle { get; set; }
        public bool ThrowCorruptedOnLoadHighScores { get; set; }
        public bool ThrowCorruptedOnLoadProfile { get; set; }
        public int SaveBattleCallCount { get; private set; }
        public int DeleteSlotCallCount { get; private set; }
        public int SaveHighScoresCallCount { get; private set; }
        public int SaveCampaignProfileCallCount { get; private set; }

        public int MaxSaveSlots => DefaultMaxSlots;

        public void MarkSlotCorrupted(int slotIndex)
        {
            ValidateSlot(slotIndex);
            _slotSnapshots[slotIndex - 1] = null;
            _slotNames[slotIndex - 1] = null;
            _slotCorrupted[slotIndex - 1] = true;
        }

        public bool HasSavedBattle()
        {
            for (int i = 0; i < DefaultMaxSlots; i++)
            {
                if (_slotSnapshots[i] != null || _slotCorrupted[i])
                {
                    return true;
                }
            }

            return false;
        }

        public int FindFirstEmptySlot()
        {
            for (int i = 0; i < DefaultMaxSlots; i++)
            {
                if (_slotSnapshots[i] == null && !_slotCorrupted[i])
                {
                    return i + 1;
                }
            }

            return -1;
        }

        public bool AreAllSlotsFull()
        {
            return FindFirstEmptySlot() < 0;
        }

        public IReadOnlyList<SaveSlotInfo> GetSaveSlots()
        {
            var result = new List<SaveSlotInfo>(DefaultMaxSlots);
            for (int slot = 1; slot <= DefaultMaxSlots; slot++)
            {
                result.Add(GetSaveSlotInfo(slot));
            }

            return result;
        }

        public SaveSlotInfo GetSaveSlotInfo(int slotIndex)
        {
            ValidateSlot(slotIndex);
            int idx = slotIndex - 1;
            if (_slotCorrupted[idx])
            {
                return SaveSlotInfo.CreateCorrupted(slotIndex, "Simulated corrupted slot.");
            }

            BattleSnapshot snap = _slotSnapshots[idx];
            if (snap == null)
            {
                return SaveSlotInfo.CreateEmpty(slotIndex);
            }

            int players = 0;
            int enemies = 0;
            for (int i = 0; i < snap.Units.Count; i++)
            {
                if (snap.Units[i].CurrentHp <= 0) continue;
                if (snap.Units[i].Faction == Faction.Player) players++;
                else enemies++;
            }

            return SaveSlotInfo.CreateValid(
                slotIndex,
                _slotNames[idx],
                snap.LevelId,
                JsonSaveStorage.ExtractLevelNumber(snap.LevelId),
                snap.CurrentRound,
                snap.SavedAtUtc,
                players,
                enemies,
                snap.PlayerName);
        }

        public void SaveBattle(BattleSnapshot snapshot)
        {
            SaveBattleToSlot(1, snapshot, saveName: null);
        }

        public SaveSlotInfo SaveBattleToSlot(int slotIndex, BattleSnapshot snapshot, string saveName = null)
        {
            ValidateSlot(slotIndex);
            if (snapshot == null)
            {
                throw new SaveCorruptedException("FakeSaveStorage rejected null BattleSnapshot.");
            }

            int idx = slotIndex - 1;
            _slotSnapshots[idx] = snapshot;
            _slotNames[idx] = JsonSaveStorage.NormalizeSaveName(saveName, snapshot.LevelId, snapshot.CurrentRound);
            _slotCorrupted[idx] = false;
            SaveBattleCallCount++;
            return GetSaveSlotInfo(slotIndex);
        }

        public BattleSnapshot LoadBattle()
        {
            return LoadBattleFromSlot(1);
        }

        public BattleSnapshot LoadBattleFromSlot(int slotIndex)
        {
            ValidateSlot(slotIndex);
            int idx = slotIndex - 1;
            if (ThrowCorruptedOnLoadBattle || _slotCorrupted[idx] || _slotSnapshots[idx] == null)
            {
                throw new SaveCorruptedException($"Simulated corrupted or missing save snapshot in slot {slotIndex}.");
            }

            return _slotSnapshots[idx];
        }

        public void DeleteSaveSlot(int slotIndex)
        {
            ValidateSlot(slotIndex);
            int idx = slotIndex - 1;
            _slotSnapshots[idx] = null;
            _slotNames[idx] = null;
            _slotCorrupted[idx] = false;
            DeleteSlotCallCount++;
        }

        public SaveSlotInfo DeleteAndSaveBattleToSlot(int slotIndexToDelete, BattleSnapshot snapshot, string saveName = null)
        {
            ValidateSlot(slotIndexToDelete);
            if (snapshot == null)
            {
                throw new SaveCorruptedException("FakeSaveStorage rejected null BattleSnapshot.");
            }

            DeleteSaveSlot(slotIndexToDelete);
            return SaveBattleToSlot(slotIndexToDelete, snapshot, saveName);
        }

        public void SaveHighScores(IReadOnlyList<HighScoreEntry> entries)
        {
            if (entries == null)
            {
                throw new SaveCorruptedException("FakeSaveStorage rejected null HighScore entries.");
            }

            _storedHighScores.Clear();
            for (int i = 0; i < entries.Count; i++)
            {
                _storedHighScores.Add(entries[i]);
            }

            SaveHighScoresCallCount++;
        }

        public IReadOnlyList<HighScoreEntry> LoadHighScores()
        {
            if (ThrowCorruptedOnLoadHighScores)
            {
                throw new SaveCorruptedException("Simulated corrupted highscores file.");
            }

            return new List<HighScoreEntry>(_storedHighScores);
        }

        public void SaveCampaignProfile(CampaignProfile profile)
        {
            if (profile == null)
            {
                throw new SaveCorruptedException("FakeSaveStorage rejected null CampaignProfile.");
            }

            _storedCampaignProfile = new CampaignProfile(profile.PlayerName, profile.UnlockedLevelIndex);
            SaveCampaignProfileCallCount++;
        }

        public CampaignProfile LoadCampaignProfile()
        {
            if (ThrowCorruptedOnLoadProfile)
            {
                throw new SaveCorruptedException("Simulated corrupted campaign profile.");
            }

            return new CampaignProfile(_storedCampaignProfile.PlayerName, _storedCampaignProfile.UnlockedLevelIndex);
        }

        private static void ValidateSlot(int slotIndex)
        {
            if (slotIndex < 1 || slotIndex > DefaultMaxSlots)
            {
                throw new SaveCorruptedException($"Invalid slot index {slotIndex}.");
            }
        }
    }
}
