using System;
using System.Collections.Generic;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Interfaces;

namespace HexStrategy.Data
{
    public enum SaveSlotStatus
    {
        Empty = 0,
        Valid = 1,
        Corrupted = 2
    }

    /// <summary>
    /// Immutable summary metadata for one of the 5 independent battle save slots.
    /// </summary>
    public sealed class SaveSlotInfo
    {
        private readonly int _slotIndex;
        private readonly SaveSlotStatus _status;
        private readonly string _saveName;
        private readonly string _levelId;
        private readonly int _levelNumber;
        private readonly int _currentRound;
        private readonly DateTime? _savedAtUtc;
        private readonly int _alivePlayerUnits;
        private readonly int _aliveEnemyUnits;
        private readonly string _errorReason;
        private readonly string _playerName;

        private SaveSlotInfo(
            int slotIndex,
            SaveSlotStatus status,
            string saveName,
            string levelId,
            int levelNumber,
            int currentRound,
            DateTime? savedAtUtc,
            int alivePlayerUnits,
            int aliveEnemyUnits,
            string errorReason,
            string playerName)
        {
            if (slotIndex < 1)
            {
                throw new SaveCorruptedException($"SaveSlotInfo slotIndex must be >= 1, got {slotIndex}.");
            }

            _slotIndex = slotIndex;
            _status = status;
            _saveName = saveName ?? string.Empty;
            _levelId = levelId ?? string.Empty;
            _levelNumber = levelNumber < 0 ? 0 : levelNumber;
            _currentRound = currentRound < 0 ? 0 : currentRound;
            _savedAtUtc = savedAtUtc;
            _alivePlayerUnits = alivePlayerUnits < 0 ? 0 : alivePlayerUnits;
            _aliveEnemyUnits = aliveEnemyUnits < 0 ? 0 : aliveEnemyUnits;
            _errorReason = errorReason ?? string.Empty;
            _playerName = playerName ?? string.Empty;
        }

        public int SlotIndex => _slotIndex;
        public SaveSlotStatus Status => _status;
        public string SaveName => _saveName;
        public string LevelId => _levelId;
        public int LevelNumber => _levelNumber;
        public int CurrentRound => _currentRound;
        public DateTime? SavedAtUtc => _savedAtUtc;
        public int AlivePlayerUnits => _alivePlayerUnits;
        public int AliveEnemyUnits => _aliveEnemyUnits;
        public string ErrorReason => _errorReason;
        public string PlayerName => _playerName;

        public bool IsOccupied => _status != SaveSlotStatus.Empty;
        public bool IsLoadable => _status == SaveSlotStatus.Valid;

        public static SaveSlotInfo CreateEmpty(int slotIndex)
        {
            return new SaveSlotInfo(
                slotIndex,
                SaveSlotStatus.Empty,
                saveName: string.Empty,
                levelId: string.Empty,
                levelNumber: 0,
                currentRound: 0,
                savedAtUtc: null,
                alivePlayerUnits: 0,
                aliveEnemyUnits: 0,
                errorReason: string.Empty,
                playerName: string.Empty);
        }

        public static SaveSlotInfo CreateValid(
            int slotIndex,
            string saveName,
            string levelId,
            int levelNumber,
            int currentRound,
            DateTime savedAtUtc,
            int alivePlayerUnits,
            int aliveEnemyUnits,
            string playerName = CampaignProfile.DefaultPlayerName)
        {
            return new SaveSlotInfo(
                slotIndex,
                SaveSlotStatus.Valid,
                saveName,
                levelId,
                levelNumber,
                currentRound,
                savedAtUtc.Kind == DateTimeKind.Utc ? savedAtUtc : savedAtUtc.ToUniversalTime(),
                alivePlayerUnits,
                aliveEnemyUnits,
                errorReason: string.Empty,
                playerName: string.IsNullOrWhiteSpace(playerName) ? CampaignProfile.DefaultPlayerName : playerName.Trim());
        }

        public static SaveSlotInfo CreateCorrupted(int slotIndex, string errorReason)
        {
            return new SaveSlotInfo(
                slotIndex,
                SaveSlotStatus.Corrupted,
                saveName: "Tệp lưu bị hỏng",
                levelId: string.Empty,
                levelNumber: 0,
                currentRound: 0,
                savedAtUtc: null,
                alivePlayerUnits: 0,
                aliveEnemyUnits: 0,
                errorReason: errorReason ?? "Save file is corrupted or unreadable.",
                playerName: string.Empty);
        }
    }

    /// <summary>
    /// Multi-slot persistence contract extending ISaveStorage with 5 independent named battle save slots,
    /// safe per-slot inspection, and permanent deletion when replacing a slot at capacity.
    /// </summary>
    public interface ISaveSlotStorage : ISaveStorage
    {
        int MaxSaveSlots { get; }
        IReadOnlyList<SaveSlotInfo> GetSaveSlots();
        SaveSlotInfo GetSaveSlotInfo(int slotIndex);
        int FindFirstEmptySlot();
        bool AreAllSlotsFull();
        SaveSlotInfo SaveBattleToSlot(int slotIndex, BattleSnapshot snapshot, string saveName = null);
        BattleSnapshot LoadBattleFromSlot(int slotIndex);
        void DeleteSaveSlot(int slotIndex);
        SaveSlotInfo DeleteAndSaveBattleToSlot(int slotIndexToDelete, BattleSnapshot snapshot, string saveName = null);
    }
}
