using System;
using System.Collections.Generic;
using HexStrategy.Data;
using UnityEngine;
using UnityEngine.UI;

namespace HexStrategy.App.View
{
    public enum SaveLoadModalMode
    {
        Hidden = 0,
        Load = 1,
        SaveNew = 2,
        SaveFullReplace = 3
    }

    public sealed partial class HudView
    {
        private static readonly Color ColSlotRowValidBg = new Color(0.29f, 0.23f, 0.17f, 0.96f);
        private static readonly Color ColSlotRowEmptyBg = new Color(0.24f, 0.20f, 0.16f, 0.90f);
        private static readonly Color ColSlotRowTargetEmptyBg = new Color(0.21f, 0.30f, 0.23f, 0.96f);
        private static readonly Color ColSlotRowCorruptedBg = new Color(0.35f, 0.17f, 0.17f, 0.96f);
        private static readonly Color ColSlotRowReplaceBg = new Color(0.34f, 0.20f, 0.17f, 0.96f);

        private static readonly Color ColSlotBadgeValid = new Color(0.56f, 0.41f, 0.19f, 1.0f);
        private static readonly Color ColSlotBadgeEmpty = new Color(0.33f, 0.31f, 0.29f, 1.0f);
        private static readonly Color ColSlotBadgeTarget = new Color(0.23f, 0.50f, 0.31f, 1.0f);
        private static readonly Color ColSlotBadgeDanger = new Color(0.66f, 0.23f, 0.21f, 1.0f);

        private static readonly Color ColSlotStatusValid = new Color(0.96f, 0.82f, 0.44f, 1.0f);
        private static readonly Color ColSlotStatusEmpty = new Color(0.74f, 0.69f, 0.61f, 1.0f);
        private static readonly Color ColSlotStatusTarget = new Color(0.62f, 0.92f, 0.72f, 1.0f);
        private static readonly Color ColSlotStatusCorrupted = new Color(0.96f, 0.44f, 0.40f, 1.0f);

        private static readonly Color ColModalBtnDisabled = new Color(0.58f, 0.54f, 0.50f, 0.86f);

        private SaveLoadModalMode _saveLoadModalMode = SaveLoadModalMode.Hidden;
        private readonly List<SaveSlotInfo> _displayedSaveSlots = new List<SaveSlotInfo>();
        private string _pendingDefaultSaveName = string.Empty;
        private int _suggestedEmptySlotIndex = -1;

        public bool IsSaveLoadModalOpen => _saveLoadModalMode != SaveLoadModalMode.Hidden;
        public SaveLoadModalMode CurrentSaveLoadModalMode => _saveLoadModalMode;
        public IReadOnlyList<SaveSlotInfo> DisplayedSaveSlots => _displayedSaveSlots;

        public string CurrentSaveNameInput
        {
            get => _saveNameInputField != null ? _saveNameInputField.text : _pendingDefaultSaveName;
            set
            {
                if (_saveNameInputField != null)
                {
                    _saveNameInputField.text = value ?? string.Empty;
                }
            }
        }

        public void ShowLoadSlotsModal(IReadOnlyList<SaveSlotInfo> slots)
        {
            EnsureSaveLoadModalReady();
            _saveLoadModalMode = SaveLoadModalMode.Load;
            _pendingDefaultSaveName = string.Empty;
            _suggestedEmptySlotIndex = -1;
            CacheDisplayedSlots(slots);

            int validCount = CountValidSlots(_displayedSaveSlots);
            int corruptedCount = CountCorruptedSlots(_displayedSaveSlots);

            if (_saveLoadTitleText != null)
            {
                _saveLoadTitleText.text = "TIẾP TỤC TRẬN ĐÃ LƯU (5 Ô LƯU)";
                _saveLoadTitleText.color = new Color(0.95f, 0.80f, 0.44f, 1.0f);
            }

            if (_saveLoadSubtitleText != null)
            {
                if (validCount == 0 && corruptedCount == 0)
                {
                    _saveLoadSubtitleText.text =
                        "Chưa có tệp lưu nào trong 5 ô lưu. Hãy bắt đầu chiến dịch và lưu trận đấu để tiếp tục về sau.";
                }
                else if (corruptedCount > 0)
                {
                    _saveLoadSubtitleText.text =
                        $"Hiện có {validCount}/5 tệp hợp lệ và {corruptedCount} tệp bị hỏng. Chọn một ô đã lưu bên dưới để nạp trận đấu:";
                }
                else
                {
                    _saveLoadSubtitleText.text =
                        $"Hiện có {validCount}/5 tệp lưu độc lập. Chọn một ô bên dưới để nạp lại đúng trạng thái trận đấu:";
                }
            }

            SetActiveSafe(_saveNameInputBox, false);
            SetActiveSafe(_saveLoadConfirmButton != null ? _saveLoadConfirmButton.gameObject : null, false);
            if (_saveLoadCancelButtonText != null)
            {
                _saveLoadCancelButtonText.text = "Đóng";
            }

            RefreshSaveSlotRows();
            SetActiveSafe(_saveLoadModalPanel, true);
        }

        public void ShowSaveNewModal(
            IReadOnlyList<SaveSlotInfo> slots,
            string defaultSaveName,
            int levelIndex,
            int currentRound)
        {
            EnsureSaveLoadModalReady();
            _saveLoadModalMode = SaveLoadModalMode.SaveNew;
            _pendingDefaultSaveName = string.IsNullOrWhiteSpace(defaultSaveName)
                ? $"Màn {Math.Max(1, levelIndex)} - Lượt {Math.Max(1, currentRound)}"
                : defaultSaveName.Trim();
            CacheDisplayedSlots(slots);
            _suggestedEmptySlotIndex = FindFirstEmptySlotIndex(_displayedSaveSlots);

            int occupiedCount = CountOccupiedSlots(_displayedSaveSlots);

            if (_saveLoadTitleText != null)
            {
                _saveLoadTitleText.text = $"LƯU TRẬN ĐẤU ({occupiedCount}/5 Ô ĐÃ DÙNG)";
                _saveLoadTitleText.color = new Color(0.95f, 0.80f, 0.44f, 1.0f);
            }

            if (_saveLoadSubtitleText != null)
            {
                _saveLoadSubtitleText.text =
                    $"Trận hiện tại: Màn {Math.Max(1, levelIndex)} — Lượt {Math.Max(1, currentRound)}. " +
                    "Nhập tên tệp lưu (để trống sẽ dùng tên mặc định) và lưu vào ô trống (không ghi đè lịch sử cũ):";
            }

            SetActiveSafe(_saveNameInputBox, true);
            if (_saveNameInputField != null)
            {
                _saveNameInputField.characterLimit = JsonSaveStorage.MaxSaveNameLength;
                _saveNameInputField.text = _pendingDefaultSaveName;
            }

            if (_saveLoadConfirmButton != null)
            {
                _saveLoadConfirmButton.gameObject.SetActive(true);
                _saveLoadConfirmButton.interactable = _suggestedEmptySlotIndex > 0;
            }

            if (_saveLoadConfirmButtonText != null)
            {
                _saveLoadConfirmButtonText.text = _suggestedEmptySlotIndex > 0
                    ? $"LƯU VÀO Ô TRỐNG {_suggestedEmptySlotIndex}/5"
                    : "LƯU TRẬN ĐẤU";
            }

            if (_saveLoadCancelButtonText != null)
            {
                _saveLoadCancelButtonText.text = "Hủy";
            }

            RefreshSaveSlotRows();
            SetActiveSafe(_saveLoadModalPanel, true);
        }

        public void ShowSaveFullDeleteModal(
            IReadOnlyList<SaveSlotInfo> slots,
            string defaultSaveName,
            int levelIndex,
            int currentRound)
        {
            EnsureSaveLoadModalReady();
            _saveLoadModalMode = SaveLoadModalMode.SaveFullReplace;
            _pendingDefaultSaveName = string.IsNullOrWhiteSpace(defaultSaveName)
                ? $"Màn {Math.Max(1, levelIndex)} - Lượt {Math.Max(1, currentRound)}"
                : defaultSaveName.Trim();
            CacheDisplayedSlots(slots);
            _suggestedEmptySlotIndex = -1;

            if (_saveLoadTitleText != null)
            {
                _saveLoadTitleText.text = "ĐÃ ĐẦY 5/5 Ô LƯU — CHỌN 1 TỆP CŨ ĐỂ XÓA VĨNH VIỄN";
                _saveLoadTitleText.color = new Color(1.0f, 0.62f, 0.36f, 1.0f);
            }

            if (_saveLoadSubtitleText != null)
            {
                _saveLoadSubtitleText.text =
                    $"Tệp mới: Màn {Math.Max(1, levelIndex)} — Lượt {Math.Max(1, currentRound)}. " +
                    "Nhập tên tệp lưu mới rồi chọn 1 trong 5 tệp cũ bên dưới để XÓA VĨNH VIỄN và lưu tệp mới vào ô vừa trống:";
            }

            SetActiveSafe(_saveNameInputBox, true);
            if (_saveNameInputField != null)
            {
                _saveNameInputField.characterLimit = JsonSaveStorage.MaxSaveNameLength;
                _saveNameInputField.text = _pendingDefaultSaveName;
            }

            SetActiveSafe(_saveLoadConfirmButton != null ? _saveLoadConfirmButton.gameObject : null, false);
            if (_saveLoadCancelButtonText != null)
            {
                _saveLoadCancelButtonText.text = "Hủy (Không xóa tệp nào)";
            }

            RefreshSaveSlotRows();
            SetActiveSafe(_saveLoadModalPanel, true);
        }

        public void HideSaveLoadModal()
        {
            _saveLoadModalMode = SaveLoadModalMode.Hidden;
            _suggestedEmptySlotIndex = -1;
            SetActiveSafe(_saveLoadModalPanel, false);
        }

        public void TriggerConfirmSaveToFirstEmptySlot()
        {
            if (_saveLoadModalMode != SaveLoadModalMode.SaveNew)
            {
                return;
            }

            int targetSlot = _suggestedEmptySlotIndex > 0
                ? _suggestedEmptySlotIndex
                : FindFirstEmptySlotIndex(_displayedSaveSlots);
            if (targetSlot < 1)
            {
                return;
            }

            string enteredName = CurrentSaveNameInput;
            OnSaveToEmptySlotConfirmed?.Invoke(targetSlot, enteredName);
        }

        public void TriggerSlotPrimaryAction(int slotIndex)
        {
            if (slotIndex < 1 || slotIndex > JsonSaveStorage.DefaultMaxSaveSlots)
            {
                return;
            }

            switch (_saveLoadModalMode)
            {
                case SaveLoadModalMode.Load:
                    OnLoadSlotSelected?.Invoke(slotIndex);
                    break;

                case SaveLoadModalMode.SaveNew:
                    OnSaveToEmptySlotConfirmed?.Invoke(slotIndex, CurrentSaveNameInput);
                    break;

                case SaveLoadModalMode.SaveFullReplace:
                    OnSaveReplaceSlotConfirmed?.Invoke(slotIndex, CurrentSaveNameInput);
                    break;
            }
        }

        public void TriggerSlotDeleteAction(int slotIndex)
        {
            if (_saveLoadModalMode != SaveLoadModalMode.Load ||
                slotIndex < 1 ||
                slotIndex > JsonSaveStorage.DefaultMaxSaveSlots)
            {
                return;
            }

            OnDeleteSaveSlotRequested?.Invoke(slotIndex);
        }

        public void TriggerCancelSaveLoadModal()
        {
            if (_saveLoadModalMode == SaveLoadModalMode.Hidden)
            {
                return;
            }

            OnSaveLoadModalCancelled?.Invoke();
        }

        private void CacheDisplayedSlots(IReadOnlyList<SaveSlotInfo> slots)
        {
            _displayedSaveSlots.Clear();
            for (int slot = 1; slot <= JsonSaveStorage.DefaultMaxSaveSlots; slot++)
            {
                SaveSlotInfo found = null;
                if (slots != null)
                {
                    for (int i = 0; i < slots.Count; i++)
                    {
                        if (slots[i] != null && slots[i].SlotIndex == slot)
                        {
                            found = slots[i];
                            break;
                        }
                    }
                }

                _displayedSaveSlots.Add(found ?? SaveSlotInfo.CreateEmpty(slot));
            }
        }

        private void RefreshSaveSlotRows()
        {
            if (_saveSlotListContainer == null)
            {
                return;
            }

            for (int i = 0; i < _displayedSaveSlots.Count; i++)
            {
                SaveSlotInfo slot = _displayedSaveSlots[i];
                Transform row = _saveSlotListContainer.Find($"SaveSlotRow_{slot.SlotIndex}");
                if (row == null)
                {
                    continue;
                }

                UpdateSingleSaveSlotRow(row, slot);
            }
        }

        private void UpdateSingleSaveSlotRow(Transform row, SaveSlotInfo slot)
        {
            Image rowBg = row.GetComponent<Image>();
            Image badgeBg = row.Find("SlotBadgeBox")?.GetComponent<Image>();
            Text badgeText = row.Find("SlotBadgeBox/SlotBadgeText")?.GetComponent<Text>();
            Text nameText = row.Find("SlotInfoColumn/SlotNameText")?.GetComponent<Text>();
            Text metaText = row.Find("SlotInfoColumn/SlotMetaText")?.GetComponent<Text>();
            Text statusText = row.Find("SlotStatusText")?.GetComponent<Text>();
            Button primaryBtn = row.Find("BtnSlotPrimary")?.GetComponent<Button>();
            Text primaryLabel = primaryBtn != null ? primaryBtn.GetComponentInChildren<Text>() : null;
            Image primaryImg = primaryBtn != null ? primaryBtn.GetComponent<Image>() : null;
            Button deleteBtn = row.Find("BtnSlotSecondary")?.GetComponent<Button>();

            if (badgeText != null)
            {
                badgeText.text = $"Ô {slot.SlotIndex}";
            }

            bool isTargetEmpty = _saveLoadModalMode == SaveLoadModalMode.SaveNew &&
                                 slot.Status == SaveSlotStatus.Empty &&
                                 slot.SlotIndex == _suggestedEmptySlotIndex;

            // Row background, badge, title, metadata & status
            if (slot.Status == SaveSlotStatus.Valid)
            {
                if (rowBg != null)
                {
                    rowBg.color = _saveLoadModalMode == SaveLoadModalMode.SaveFullReplace
                        ? ColSlotRowReplaceBg
                        : ColSlotRowValidBg;
                }

                if (badgeBg != null)
                {
                    badgeBg.color = _saveLoadModalMode == SaveLoadModalMode.SaveFullReplace
                        ? ColSlotBadgeDanger
                        : ColSlotBadgeValid;
                }

                if (nameText != null)
                {
                    nameText.text = slot.SaveName;
                    nameText.color = new Color(0.98f, 0.94f, 0.84f, 1.0f);
                }

                if (metaText != null)
                {
                    string levelLabel = slot.LevelNumber > 0 ? $"Màn {slot.LevelNumber}" : slot.LevelId;
                    string commanderLabel = string.IsNullOrWhiteSpace(slot.PlayerName) ? "Commander" : slot.PlayerName;
                    string timeLabel = slot.SavedAtUtc.HasValue
                        ? slot.SavedAtUtc.Value.ToLocalTime().ToString("HH:mm dd/MM")
                        : "--:--";
                    metaText.text =
                        $"Chỉ huy: {commanderLabel}  •  {levelLabel}  •  Lượt {slot.CurrentRound}  •  Ta: {slot.AlivePlayerUnits} | Địch: {slot.AliveEnemyUnits}  •  {timeLabel}";
                    metaText.color = new Color(0.84f, 0.78f, 0.68f, 1.0f);
                }

                if (statusText != null)
                {
                    statusText.text = "ĐÃ LƯU";
                    statusText.color = ColSlotStatusValid;
                }
            }
            else if (slot.Status == SaveSlotStatus.Corrupted)
            {
                if (rowBg != null) rowBg.color = ColSlotRowCorruptedBg;
                if (badgeBg != null) badgeBg.color = ColSlotBadgeDanger;

                if (nameText != null)
                {
                    nameText.text = "Tệp lưu bị hỏng / thiếu dữ liệu";
                    nameText.color = ColSlotStatusCorrupted;
                }

                if (metaText != null)
                {
                    metaText.text = "Trạng thái: Tệp lỗi — Không thể nạp (hãy xóa để giải phóng ô lưu này)";
                    metaText.color = new Color(0.92f, 0.66f, 0.62f, 1.0f);
                }

                if (statusText != null)
                {
                    statusText.text = "BỊ HỎNG";
                    statusText.color = ColSlotStatusCorrupted;
                }
            }
            else
            {
                if (rowBg != null) rowBg.color = isTargetEmpty ? ColSlotRowTargetEmptyBg : ColSlotRowEmptyBg;
                if (badgeBg != null) badgeBg.color = isTargetEmpty ? ColSlotBadgeTarget : ColSlotBadgeEmpty;

                if (nameText != null)
                {
                    nameText.text = "Ô trống";
                    nameText.color = isTargetEmpty
                        ? ColSlotStatusTarget
                        : new Color(0.76f, 0.71f, 0.63f, 1.0f);
                }

                if (metaText != null)
                {
                    metaText.text = isTargetEmpty
                        ? "Trạng thái: Ô trống — Ô mặc định sẽ lưu tệp mới"
                        : "Trạng thái: Ô trống — Chưa có dữ liệu trận đấu";
                    metaText.color = isTargetEmpty
                        ? new Color(0.76f, 0.92f, 0.80f, 1.0f)
                        : new Color(0.68f, 0.63f, 0.56f, 1.0f);
                }

                if (statusText != null)
                {
                    statusText.text = isTargetEmpty ? "MỤC TIÊU" : "TRỐNG";
                    statusText.color = isTargetEmpty ? ColSlotStatusTarget : ColSlotStatusEmpty;
                }
            }

            // Action buttons per mode
            if (primaryBtn != null)
            {
                switch (_saveLoadModalMode)
                {
                    case SaveLoadModalMode.Load:
                        primaryBtn.interactable = slot.IsLoadable;
                        if (primaryLabel != null)
                        {
                            primaryLabel.text = slot.Status == SaveSlotStatus.Valid
                                ? "Nạp trận"
                                : (slot.Status == SaveSlotStatus.Corrupted ? "Tệp hỏng" : "Ô trống");
                        }

                        if (primaryImg != null)
                        {
                            ApplySlicedUiSprite(primaryImg, ResolveUiSprite(slot.IsLoadable ? UiSpriteKind.ButtonPrimary : UiSpriteKind.ButtonIron));
                            primaryImg.color = slot.IsLoadable ? Color.white : ColModalBtnDisabled;
                        }
                        break;

                    case SaveLoadModalMode.SaveNew:
                        bool canSaveHere = slot.Status == SaveSlotStatus.Empty;
                        primaryBtn.interactable = canSaveHere;
                        if (primaryLabel != null)
                        {
                            primaryLabel.text = canSaveHere ? "Lưu vào ô này" : "Đã có tệp";
                        }

                        if (primaryImg != null)
                        {
                            ApplySlicedUiSprite(primaryImg, ResolveUiSprite(canSaveHere ? UiSpriteKind.ButtonPrimary : UiSpriteKind.ButtonIron));
                            primaryImg.color = canSaveHere ? Color.white : ColModalBtnDisabled;
                        }
                        break;

                    case SaveLoadModalMode.SaveFullReplace:
                        primaryBtn.interactable = true;
                        if (primaryLabel != null)
                        {
                            primaryLabel.text = "Xóa & Lưu mới";
                        }

                        if (primaryImg != null)
                        {
                            ApplySlicedUiSprite(primaryImg, ResolveUiSprite(UiSpriteKind.ButtonCrimson));
                            primaryImg.color = Color.white;
                        }
                        break;
                }
            }

            if (deleteBtn != null)
            {
                bool showDelete = _saveLoadModalMode == SaveLoadModalMode.Load && slot.IsOccupied;
                deleteBtn.gameObject.SetActive(showDelete);
                deleteBtn.interactable = showDelete;
            }
        }

        private static int FindFirstEmptySlotIndex(IReadOnlyList<SaveSlotInfo> slots)
        {
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].Status == SaveSlotStatus.Empty)
                {
                    return slots[i].SlotIndex;
                }
            }

            return -1;
        }

        private static int CountOccupiedSlots(IReadOnlyList<SaveSlotInfo> slots)
        {
            int count = 0;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].IsOccupied)
                {
                    count++;
                }
            }

            return count;
        }

        private static int CountValidSlots(IReadOnlyList<SaveSlotInfo> slots)
        {
            int count = 0;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].Status == SaveSlotStatus.Valid)
                {
                    count++;
                }
            }

            return count;
        }

        private static int CountCorruptedSlots(IReadOnlyList<SaveSlotInfo> slots)
        {
            int count = 0;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].Status == SaveSlotStatus.Corrupted)
                {
                    count++;
                }
            }

            return count;
        }

        private void EnsureSaveLoadModalReady()
        {
            if (_saveLoadModalPanel != null)
            {
                EnsureSaveLoadModalChildRefsBound();
                return;
            }

            Transform canvasParent = BattleHudCanvasRoot;
            if (canvasParent == null && _mainMenuPanel != null)
            {
                canvasParent = _mainMenuPanel.transform.parent;
            }

            if (canvasParent == null)
            {
                Canvas anyCanvas = FindAnyObjectByType<Canvas>();
                if (anyCanvas != null)
                {
                    canvasParent = anyCanvas.transform;
                }
            }

            if (canvasParent == null)
            {
                return;
            }

            Transform existingPanel = canvasParent.Find("SaveLoadModalPanel");
            if (existingPanel != null)
            {
                _saveLoadModalPanel = existingPanel.gameObject;
                EnsureSaveLoadModalChildRefsBound();
                return;
            }

            BuildRuntimeSaveLoadModal(canvasParent);
        }

        private void EnsureSaveLoadModalChildRefsBound()
        {
            if (_saveLoadModalPanel == null)
            {
                return;
            }

            Transform card = _saveLoadModalPanel.transform.Find("SaveLoadCard");
            if (card == null)
            {
                return;
            }

            if (_saveLoadTitleText == null)
                _saveLoadTitleText = card.Find("SaveLoadTitle")?.GetComponent<Text>();
            if (_saveLoadSubtitleText == null)
                _saveLoadSubtitleText = card.Find("SaveLoadSubtitle")?.GetComponent<Text>();
            if (_saveNameInputBox == null)
                _saveNameInputBox = card.Find("SaveNameInputBox")?.gameObject;
            if (_saveNameInputField == null)
                _saveNameInputField = card.Find("SaveNameInputBox/SaveNameInputField")?.GetComponent<InputField>();
            if (_saveSlotListContainer == null)
                _saveSlotListContainer = card.Find("SaveSlotListContainer");
            if (_saveLoadConfirmButton == null)
                _saveLoadConfirmButton = card.Find("SaveLoadFooterRow/BtnConfirmSave")?.GetComponent<Button>();
            if (_saveLoadConfirmButtonText == null && _saveLoadConfirmButton != null)
                _saveLoadConfirmButtonText = _saveLoadConfirmButton.GetComponentInChildren<Text>();
            if (_saveLoadCancelButton == null)
                _saveLoadCancelButton = card.Find("SaveLoadFooterRow/BtnCancelSaveLoad")?.GetComponent<Button>();
            if (_saveLoadCancelButtonText == null && _saveLoadCancelButton != null)
                _saveLoadCancelButtonText = _saveLoadCancelButton.GetComponentInChildren<Text>();
        }

        private void BuildRuntimeSaveLoadModal(Transform canvasParent)
        {
            var overlay = new GameObject("SaveLoadModalPanel", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(canvasParent, worldPositionStays: false);

            // Place cleanly below HelpReferencePanel & NotificationPanel so toasts stay visible on top
            int targetSibling = canvasParent.childCount - 1;
            if (_notificationPanel != null && _notificationPanel.transform.parent == canvasParent)
            {
                targetSibling = Math.Min(targetSibling, _notificationPanel.transform.GetSiblingIndex());
            }

            if (_helpReferencePanel != null && _helpReferencePanel.transform.parent == canvasParent)
            {
                targetSibling = Math.Min(targetSibling, _helpReferencePanel.transform.GetSiblingIndex());
            }

            overlay.transform.SetSiblingIndex(Mathf.Clamp(targetSibling, 0, canvasParent.childCount - 1));

            RectTransform overlayRt = overlay.GetComponent<RectTransform>();
            overlayRt.anchorMin = Vector2.zero;
            overlayRt.anchorMax = Vector2.one;
            overlayRt.offsetMin = Vector2.zero;
            overlayRt.offsetMax = Vector2.zero;

            Image backdrop = overlay.GetComponent<Image>();
            backdrop.sprite = ResolveUiSprite(UiSpriteKind.BackdropVignette);
            backdrop.type = Image.Type.Simple;
            backdrop.color = new Color(0.62f, 0.54f, 0.46f, 0.88f);
            backdrop.raycastTarget = true;
            ApplyBackdropTheme(overlay, isOverlay: true);

            var card = new GameObject("SaveLoadCard", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            card.transform.SetParent(overlay.transform, worldPositionStays: false);
            RectTransform cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(1060f, 820f);

            Image cardBg = card.GetComponent<Image>();
            ApplySlicedUiSprite(cardBg, ResolveUiSprite(UiSpriteKind.PanelCard));
            cardBg.color = new Color(1.0f, 1.0f, 1.0f, 0.98f);

            VerticalLayoutGroup cardVlg = card.GetComponent<VerticalLayoutGroup>();
            cardVlg.spacing = 12f;
            cardVlg.padding = new RectOffset(36, 36, 26, 26);
            cardVlg.childAlignment = TextAnchor.UpperCenter;
            cardVlg.childControlWidth = true;
            cardVlg.childControlHeight = true;
            cardVlg.childForceExpandWidth = true;
            cardVlg.childForceExpandHeight = false;

            _saveLoadTitleText = CreateRuntimeText(
                "SaveLoadTitle",
                card.transform,
                "QUẢN LÝ 5 Ô LƯU TRẬN ĐẤU",
                30,
                FontStyle.Bold,
                new Color(0.95f, 0.80f, 0.44f, 1.0f),
                TextAnchor.MiddleCenter,
                preferredHeight: 42f);

            var dividerGo = new GameObject("SaveLoadDivider", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            dividerGo.transform.SetParent(card.transform, worldPositionStays: false);
            Image divImg = dividerGo.GetComponent<Image>();
            ApplySlicedUiSprite(divImg, ResolveUiSprite(UiSpriteKind.DividerLine));
            divImg.color = new Color(0.88f, 0.70f, 0.36f, 0.78f);
            divImg.raycastTarget = false;
            LayoutElement divLe = dividerGo.GetComponent<LayoutElement>();
            divLe.preferredHeight = 10f;
            divLe.minHeight = 10f;

            _saveLoadSubtitleText = CreateRuntimeText(
                "SaveLoadSubtitle",
                card.transform,
                string.Empty,
                18,
                FontStyle.Normal,
                new Color(0.84f, 0.78f, 0.68f, 1.0f),
                TextAnchor.MiddleCenter,
                preferredHeight: 46f);

            // Save name input row
            var inputBoxGo = new GameObject("SaveNameInputBox", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            inputBoxGo.transform.SetParent(card.transform, worldPositionStays: false);
            LayoutElement inputBoxLe = inputBoxGo.GetComponent<LayoutElement>();
            inputBoxLe.preferredHeight = 58f;
            inputBoxLe.minHeight = 58f;
            HorizontalLayoutGroup inputHlg = inputBoxGo.GetComponent<HorizontalLayoutGroup>();
            inputHlg.spacing = 14f;
            inputHlg.childAlignment = TextAnchor.MiddleLeft;
            inputHlg.childControlWidth = true;
            inputHlg.childControlHeight = true;
            inputHlg.childForceExpandWidth = false;
            inputHlg.childForceExpandHeight = true;

            Text inputLabel = CreateRuntimeText(
                "SaveNameLabel",
                inputBoxGo.transform,
                "Tên tệp lưu:",
                20,
                FontStyle.Bold,
                new Color(0.95f, 0.80f, 0.44f, 1.0f),
                TextAnchor.MiddleLeft,
                preferredHeight: 50f);
            LayoutElement labelLe = inputLabel.GetComponent<LayoutElement>();
            labelLe.preferredWidth = 152f;
            labelLe.minWidth = 152f;

            var inputFieldGo = new GameObject("SaveNameInputField", typeof(RectTransform), typeof(Image), typeof(InputField), typeof(LayoutElement));
            inputFieldGo.transform.SetParent(inputBoxGo.transform, worldPositionStays: false);
            Image inputBg = inputFieldGo.GetComponent<Image>();
            ApplySlicedUiSprite(inputBg, ResolveUiSprite(UiSpriteKind.SubPanel));
            inputBg.color = new Color(0.20f, 0.16f, 0.12f, 0.98f);
            LayoutElement inputFieldLe = inputFieldGo.GetComponent<LayoutElement>();
            inputFieldLe.flexibleWidth = 1f;
            inputFieldLe.preferredHeight = 52f;
            inputFieldLe.minHeight = 52f;

            Text placeholderTxt = CreateRuntimeStretchedText(
                "Placeholder",
                inputFieldGo.transform,
                "Nhập tên tệp lưu (để trống sẽ tự đặt theo màn/lượt)...",
                19,
                FontStyle.Italic,
                new Color(0.65f, 0.59f, 0.51f, 0.85f),
                TextAnchor.MiddleLeft,
                paddingX: 16f,
                paddingY: 6f);

            Text textComponent = CreateRuntimeStretchedText(
                "Text",
                inputFieldGo.transform,
                string.Empty,
                20,
                FontStyle.Bold,
                new Color(0.97f, 0.94f, 0.87f, 1.0f),
                TextAnchor.MiddleLeft,
                paddingX: 16f,
                paddingY: 6f);
            textComponent.supportRichText = false;

            InputField inputField = inputFieldGo.GetComponent<InputField>();
            inputField.targetGraphic = inputBg;
            inputField.textComponent = textComponent;
            inputField.placeholder = placeholderTxt;
            inputField.characterLimit = JsonSaveStorage.MaxSaveNameLength;
            inputField.lineType = InputField.LineType.SingleLine;

            _saveNameInputBox = inputBoxGo;
            _saveNameInputField = inputField;

            // 5 Save slot rows container
            var listGo = new GameObject("SaveSlotListContainer", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            listGo.transform.SetParent(card.transform, worldPositionStays: false);
            LayoutElement listLe = listGo.GetComponent<LayoutElement>();
            listLe.flexibleHeight = 1f;
            listLe.preferredHeight = 500f;
            VerticalLayoutGroup listVlg = listGo.GetComponent<VerticalLayoutGroup>();
            listVlg.spacing = 10f;
            listVlg.childAlignment = TextAnchor.UpperCenter;
            listVlg.childControlWidth = true;
            listVlg.childControlHeight = true;
            listVlg.childForceExpandWidth = true;
            listVlg.childForceExpandHeight = false;
            _saveSlotListContainer = listGo.transform;

            for (int slot = 1; slot <= JsonSaveStorage.DefaultMaxSaveSlots; slot++)
            {
                BuildRuntimeSaveSlotRow(listGo.transform, slot);
            }

            // Footer row
            var footerGo = new GameObject("SaveLoadFooterRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            footerGo.transform.SetParent(card.transform, worldPositionStays: false);
            LayoutElement footerLe = footerGo.GetComponent<LayoutElement>();
            footerLe.preferredHeight = 60f;
            footerLe.minHeight = 60f;
            HorizontalLayoutGroup footerHlg = footerGo.GetComponent<HorizontalLayoutGroup>();
            footerHlg.spacing = 16f;
            footerHlg.childAlignment = TextAnchor.MiddleCenter;
            footerHlg.childControlWidth = true;
            footerHlg.childControlHeight = true;
            footerHlg.childForceExpandWidth = true;
            footerHlg.childForceExpandHeight = true;

            _saveLoadConfirmButton = CreateRuntimeActionButton(
                footerGo.transform,
                "BtnConfirmSave",
                "LƯU TRẬN ĐẤU",
                UiSpriteKind.ButtonPrimary,
                fontSize: 21,
                preferredWidth: 0f,
                preferredHeight: 58f,
                siblingIndex: 0);
            _saveLoadConfirmButton.onClick.AddListener(TriggerConfirmSaveToFirstEmptySlot);
            _saveLoadConfirmButtonText = _saveLoadConfirmButton.GetComponentInChildren<Text>();

            _saveLoadCancelButton = CreateRuntimeActionButton(
                footerGo.transform,
                "BtnCancelSaveLoad",
                "Hủy",
                UiSpriteKind.ButtonStandard,
                fontSize: 21,
                preferredWidth: 0f,
                preferredHeight: 58f,
                siblingIndex: 1);
            _saveLoadCancelButton.onClick.AddListener(TriggerCancelSaveLoadModal);
            _saveLoadCancelButtonText = _saveLoadCancelButton.GetComponentInChildren<Text>();

            _saveLoadModalPanel = overlay;
            _saveLoadModalPanel.SetActive(false);
        }

        private void BuildRuntimeSaveSlotRow(Transform parent, int slotIndex)
        {
            var rowGo = new GameObject($"SaveSlotRow_{slotIndex}", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            rowGo.transform.SetParent(parent, worldPositionStays: false);

            Image rowBg = rowGo.GetComponent<Image>();
            ApplySlicedUiSprite(rowBg, ResolveUiSprite(UiSpriteKind.SubPanel));
            rowBg.color = ColSlotRowEmptyBg;

            LayoutElement rowLe = rowGo.GetComponent<LayoutElement>();
            rowLe.preferredHeight = 90f;
            rowLe.minHeight = 90f;

            HorizontalLayoutGroup hlg = rowGo.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 14f;
            hlg.padding = new RectOffset(16, 16, 10, 10);
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            // Badge
            var badgeGo = new GameObject("SlotBadgeBox", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            badgeGo.transform.SetParent(rowGo.transform, worldPositionStays: false);
            Image badgeImg = badgeGo.GetComponent<Image>();
            ApplySlicedUiSprite(badgeImg, ResolveUiSprite(UiSpriteKind.SubPanel));
            badgeImg.color = ColSlotBadgeEmpty;
            LayoutElement badgeLe = badgeGo.GetComponent<LayoutElement>();
            badgeLe.preferredWidth = 78f;
            badgeLe.minWidth = 78f;
            CreateRuntimeStretchedText(
                "SlotBadgeText",
                badgeGo.transform,
                $"Ô {slotIndex}",
                20,
                FontStyle.Bold,
                new Color(0.98f, 0.94f, 0.85f, 1.0f),
                TextAnchor.MiddleCenter,
                paddingX: 4f,
                paddingY: 4f);

            // Info column
            var infoGo = new GameObject("SlotInfoColumn", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            infoGo.transform.SetParent(rowGo.transform, worldPositionStays: false);
            infoGo.GetComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup infoVlg = infoGo.GetComponent<VerticalLayoutGroup>();
            infoVlg.spacing = 4f;
            infoVlg.childAlignment = TextAnchor.MiddleLeft;
            infoVlg.childControlWidth = true;
            infoVlg.childControlHeight = true;
            infoVlg.childForceExpandWidth = true;
            infoVlg.childForceExpandHeight = false;

            CreateRuntimeText(
                "SlotNameText",
                infoGo.transform,
                "Ô trống",
                20,
                FontStyle.Bold,
                new Color(0.96f, 0.93f, 0.86f, 1.0f),
                TextAnchor.MiddleLeft,
                preferredHeight: 30f);

            CreateRuntimeText(
                "SlotMetaText",
                infoGo.transform,
                "Trạng thái: Ô trống",
                15,
                FontStyle.Normal,
                new Color(0.81f, 0.75f, 0.65f, 1.0f),
                TextAnchor.MiddleLeft,
                preferredHeight: 24f);

            // Status label
            Text statusTxt = CreateRuntimeText(
                "SlotStatusText",
                rowGo.transform,
                "TRỐNG",
                15,
                FontStyle.Bold,
                ColSlotStatusEmpty,
                TextAnchor.MiddleCenter,
                preferredHeight: 40f);
            LayoutElement statusLe = statusTxt.GetComponent<LayoutElement>();
            statusLe.preferredWidth = 96f;
            statusLe.minWidth = 96f;

            // Primary action button
            int capturedSlot = slotIndex;
            Button btnPrimary = CreateRuntimeActionButton(
                rowGo.transform,
                "BtnSlotPrimary",
                "Nạp trận",
                UiSpriteKind.ButtonPrimary,
                fontSize: 17,
                preferredWidth: 168f,
                preferredHeight: 54f,
                siblingIndex: 3);
            btnPrimary.onClick.AddListener(() => TriggerSlotPrimaryAction(capturedSlot));

            // Secondary delete button (Load mode)
            Button btnDelete = CreateRuntimeActionButton(
                rowGo.transform,
                "BtnSlotSecondary",
                "Xóa",
                UiSpriteKind.ButtonCrimson,
                fontSize: 17,
                preferredWidth: 82f,
                preferredHeight: 54f,
                siblingIndex: 4);
            btnDelete.onClick.AddListener(() => TriggerSlotDeleteAction(capturedSlot));
            btnDelete.gameObject.SetActive(false);
        }

        private Text CreateRuntimeStretchedText(
            string name,
            Transform parent,
            string content,
            int fontSize,
            FontStyle style,
            Color color,
            TextAnchor alignment,
            float paddingX,
            float paddingY)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, worldPositionStays: false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(paddingX, paddingY);
            rt.offsetMax = new Vector2(-paddingX, -paddingY);

            Text txt = go.GetComponent<Text>();
            txt.font = ResolveUiFont();
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            return txt;
        }
    }
}
