using System;
using System.Collections.Generic;
using HexStrategy.App.Audio;
using HexStrategy.App.Input;
using HexStrategy.App.View;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Interfaces;
using HexStrategy.Data;

namespace HexStrategy.App.Bootstrap
{
    /// <summary>
    /// Coordinates the 5 independent save/load slots workflow, corrupted-save reporting,
    /// slot replacement when full, and session restoration from BattleSnapshot.
    /// </summary>
    public sealed class SaveSlotCoordinator
    {
        private readonly ISaveSlotStorage _saveStorage;
        private readonly ILevelRepository _levelRepository;
        private readonly BalanceConfig _balanceConfig;
        private readonly IUnitFactory _unitFactory;
        private readonly CampaignProgressionService _progressionService;
        private readonly Func<BattleController> _battleControllerProvider;
        private readonly Func<HudView> _hudProvider;
        private readonly Func<AudioController> _audioProvider;
        private readonly Func<UnityInputAdapter> _inputAdapterProvider;
        private readonly Func<LevelDefinition> _activeLevelProvider;
        private readonly Action _restoreBoardInputCallback;
        private readonly Action<BattleSession, LevelDefinition, BattleSnapshot> _onSessionRestored;
        private readonly Action<string> _errorLogger;

        private BattleSnapshot _pendingSaveSnapshot;
        private string _pendingDefaultSaveName;

        public SaveSlotCoordinator(
            ISaveSlotStorage saveStorage,
            ILevelRepository levelRepository,
            BalanceConfig balanceConfig,
            IUnitFactory unitFactory,
            CampaignProgressionService progressionService,
            Func<BattleController> battleControllerProvider,
            Func<HudView> hudProvider,
            Func<AudioController> audioProvider,
            Func<UnityInputAdapter> inputAdapterProvider,
            Func<LevelDefinition> activeLevelProvider,
            Action restoreBoardInputCallback,
            Action<BattleSession, LevelDefinition, BattleSnapshot> onSessionRestored,
            Action<string> errorLogger = null)
        {
            _saveStorage = saveStorage ?? throw new ArgumentNullException(nameof(saveStorage));
            _levelRepository = levelRepository ?? throw new ArgumentNullException(nameof(levelRepository));
            _balanceConfig = balanceConfig ?? throw new ArgumentNullException(nameof(balanceConfig));
            _unitFactory = unitFactory ?? throw new ArgumentNullException(nameof(unitFactory));
            _progressionService = progressionService ?? throw new ArgumentNullException(nameof(progressionService));
            _battleControllerProvider = battleControllerProvider;
            _hudProvider = hudProvider;
            _audioProvider = audioProvider;
            _inputAdapterProvider = inputAdapterProvider;
            _activeLevelProvider = activeLevelProvider;
            _restoreBoardInputCallback = restoreBoardInputCallback;
            _onSessionRestored = onSessionRestored;
            _errorLogger = errorLogger;
        }

        public void ClearPendingState()
        {
            _pendingSaveSnapshot = null;
            _pendingDefaultSaveName = null;
        }

        public bool HasSavedBattle() => _saveStorage.HasSavedBattle();

        public IReadOnlyList<SaveSlotInfo> GetSaveSlots() => _saveStorage.GetSaveSlots();

        public void OpenLoadSlotMenu()
        {
            ClearPendingState();
            _inputAdapterProvider?.Invoke()?.SetBoardInputEnabled(false);

            IReadOnlyList<SaveSlotInfo> slots = _saveStorage.GetSaveSlots();
            _hudProvider?.Invoke()?.ShowLoadSlotsModal(slots);
        }

        public void OpenSaveSlotMenu()
        {
            BattleController battleController = _battleControllerProvider?.Invoke();
            if (battleController == null ||
                !battleController.TryCreatePendingSaveSnapshot(out BattleSnapshot snapshot, out string defaultSaveName))
            {
                return;
            }

            _pendingSaveSnapshot = snapshot;
            _pendingDefaultSaveName = defaultSaveName;
            _inputAdapterProvider?.Invoke()?.SetBoardInputEnabled(false);

            IReadOnlyList<SaveSlotInfo> slots = _saveStorage.GetSaveSlots();
            LevelDefinition activeLevel = _activeLevelProvider?.Invoke();
            int levelIndex = activeLevel != null
                ? activeLevel.LevelIndex
                : JsonSaveStorage.ExtractLevelNumber(snapshot.LevelId);

            HudView hud = _hudProvider?.Invoke();
            if (_saveStorage.AreAllSlotsFull())
            {
                hud?.ShowSaveFullDeleteModal(slots, defaultSaveName, levelIndex, snapshot.CurrentRound);
            }
            else
            {
                hud?.ShowSaveNewModal(slots, defaultSaveName, levelIndex, snapshot.CurrentRound);
            }
        }

        public bool SavePendingBattleToEmptySlot(int slotIndex, string customSaveName)
        {
            if (!TryResolvePendingSnapshot(out BattleSnapshot snapshot))
            {
                return false;
            }

            HudView hud = _hudProvider?.Invoke();
            AudioController audio = _audioProvider?.Invoke();

            try
            {
                SaveSlotInfo targetInfo = _saveStorage.GetSaveSlotInfo(slotIndex);
                if (targetInfo.IsOccupied)
                {
                    if (_saveStorage.AreAllSlotsFull())
                    {
                        LevelDefinition activeLevel = _activeLevelProvider?.Invoke();
                        int lvlIdx = activeLevel != null
                            ? activeLevel.LevelIndex
                            : JsonSaveStorage.ExtractLevelNumber(snapshot.LevelId);
                        string fallbackName = string.IsNullOrWhiteSpace(customSaveName)
                            ? (_pendingDefaultSaveName ?? JsonSaveStorage.FormatDefaultSaveName(snapshot.LevelId, snapshot.CurrentRound))
                            : customSaveName;
                        hud?.ShowSaveFullDeleteModal(_saveStorage.GetSaveSlots(), fallbackName, lvlIdx, snapshot.CurrentRound);
                    }
                    else
                    {
                        audio?.PlayErrorCue();
                        hud?.ShowNotification($"Ô lưu {slotIndex} đã có dữ liệu. Hãy chọn một ô trống.", isError: true);
                    }

                    return false;
                }

                SaveSlotInfo saved = _saveStorage.SaveBattleToSlot(slotIndex, snapshot, customSaveName);
                ClearPendingState();
                hud?.HideSaveLoadModal();
                _restoreBoardInputCallback?.Invoke();

                audio?.PlayUiClick();
                hud?.ShowNotification($"Đã lưu \"{saved.SaveName}\" vào Ô {saved.SlotIndex}/{_saveStorage.MaxSaveSlots}!");
                return true;
            }
            catch (SaveCorruptedException ex)
            {
                _errorLogger?.Invoke($"[SaveSlotCoordinator] Save to slot {slotIndex} failed: {ex.Message}");
                audio?.PlayErrorCue();
                hud?.ShowNotification(UserFacingErrorFormatter.FormatSaveError(ex), isError: true);
                return false;
            }
        }

        public bool ReplaceSaveSlotWithPendingBattle(int slotIndexToDelete, string customSaveName)
        {
            if (!TryResolvePendingSnapshot(out BattleSnapshot snapshot))
            {
                return false;
            }

            HudView hud = _hudProvider?.Invoke();
            AudioController audio = _audioProvider?.Invoke();

            try
            {
                SaveSlotInfo oldSlot = _saveStorage.GetSaveSlotInfo(slotIndexToDelete);
                string oldLabel = oldSlot.Status == SaveSlotStatus.Valid
                    ? oldSlot.SaveName
                    : $"Ô {slotIndexToDelete}";

                SaveSlotInfo saved = _saveStorage.DeleteAndSaveBattleToSlot(slotIndexToDelete, snapshot, customSaveName);
                ClearPendingState();
                hud?.HideSaveLoadModal();
                _restoreBoardInputCallback?.Invoke();

                audio?.PlayUiClick();
                hud?.ShowNotification(
                    $"Đã xóa vĩnh viễn \"{oldLabel}\" và lưu \"{saved.SaveName}\" vào Ô {saved.SlotIndex}/{_saveStorage.MaxSaveSlots}!");
                return true;
            }
            catch (SaveCorruptedException ex)
            {
                _errorLogger?.Invoke($"[SaveSlotCoordinator] Replace save slot {slotIndexToDelete} failed: {ex.Message}");
                audio?.PlayErrorCue();
                hud?.ShowNotification(UserFacingErrorFormatter.FormatSaveError(ex), isError: true);
                return false;
            }
        }

        public bool DeleteSaveSlot(int slotIndex)
        {
            HudView hud = _hudProvider?.Invoke();
            AudioController audio = _audioProvider?.Invoke();

            try
            {
                SaveSlotInfo oldSlot = _saveStorage.GetSaveSlotInfo(slotIndex);
                string oldLabel = oldSlot.Status == SaveSlotStatus.Valid
                    ? oldSlot.SaveName
                    : $"Ô {slotIndex}";

                _saveStorage.DeleteSaveSlot(slotIndex);
                audio?.PlayUiClick();

                if (hud != null && hud.CurrentSaveLoadModalMode == SaveLoadModalMode.Load)
                {
                    hud.ShowLoadSlotsModal(_saveStorage.GetSaveSlots());
                }

                hud?.ShowNotification($"Đã xóa vĩnh viễn tệp lưu \"{oldLabel}\" ở Ô {slotIndex}.");
                return true;
            }
            catch (SaveCorruptedException ex)
            {
                _errorLogger?.Invoke($"[SaveSlotCoordinator] Delete save slot {slotIndex} failed: {ex.Message}");
                audio?.PlayErrorCue();
                hud?.ShowNotification(UserFacingErrorFormatter.FormatDeleteSaveError(ex), isError: true);
                return false;
            }
        }

        public void CancelSaveLoadModal()
        {
            ClearPendingState();
            _hudProvider?.Invoke()?.HideSaveLoadModal();
            _restoreBoardInputCallback?.Invoke();
        }

        public bool LoadSavedBattle()
        {
            IReadOnlyList<SaveSlotInfo> slots = _saveStorage.GetSaveSlots();
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].IsLoadable)
                {
                    return LoadSavedBattleFromSlot(slots[i].SlotIndex);
                }
            }

            return LoadSavedBattleFromSlot(1);
        }

        public bool LoadSavedBattleFromSlot(int slotIndex)
        {
            HudView hud = _hudProvider?.Invoke();
            AudioController audio = _audioProvider?.Invoke();

            try
            {
                SaveSlotInfo slotInfo = _saveStorage.GetSaveSlotInfo(slotIndex);
                BattleSnapshot snapshot = _saveStorage.LoadBattleFromSlot(slotIndex);
                LevelDefinition level = _levelRepository.LoadLevel(snapshot.LevelId);
                BattleSession restoredSession = BattleSession.FromSnapshot(level, _balanceConfig, snapshot, _unitFactory);

                _progressionService.SyncFromLoadedSnapshot(snapshot);
                ClearPendingState();
                hud?.HideSaveLoadModal();
                hud?.SetPlayerName(_progressionService.PlayerName);

                _onSessionRestored?.Invoke(restoredSession, level, snapshot);

                string displayName = !string.IsNullOrWhiteSpace(slotInfo.SaveName)
                    ? slotInfo.SaveName
                    : JsonSaveStorage.FormatDefaultSaveName(level.LevelId, restoredSession.CurrentRound);
                hud?.ShowNotification(
                    $"Đã nạp \"{displayName}\" (Màn {level.LevelIndex} — Lượt {restoredSession.CurrentRound}).");
                return true;
            }
            catch (SaveCorruptedException ex)
            {
                _errorLogger?.Invoke($"[SaveSlotCoordinator] Save slot {slotIndex} corrupted: {ex.Message}");
                audio?.PlayErrorCue();
                if (hud != null && hud.CurrentSaveLoadModalMode == SaveLoadModalMode.Load)
                {
                    hud.ShowLoadSlotsModal(_saveStorage.GetSaveSlots());
                }

                hud?.ShowNotification(UserFacingErrorFormatter.FormatLoadError(ex), isError: true);
                return false;
            }
            catch (InvalidLevelDataException ex)
            {
                _errorLogger?.Invoke($"[SaveSlotCoordinator] Level referenced by save slot {slotIndex} is invalid: {ex.Message}");
                audio?.PlayErrorCue();
                hud?.ShowNotification(UserFacingErrorFormatter.FormatLoadError(ex), isError: true);
                return false;
            }
        }

        private bool TryResolvePendingSnapshot(out BattleSnapshot snapshot)
        {
            snapshot = _pendingSaveSnapshot;
            if (snapshot != null)
            {
                return true;
            }

            BattleController battleController = _battleControllerProvider?.Invoke();
            return battleController != null &&
                   battleController.TryCreatePendingSaveSnapshot(out snapshot, out _);
        }
    }
}
