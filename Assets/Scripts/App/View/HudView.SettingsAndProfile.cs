using System;
using HexStrategy.Core.Entities;
using UnityEngine;
using UnityEngine.UI;

namespace HexStrategy.App.View
{
    public sealed partial class HudView
    {
        private bool _isSettingsModalOpen;
        private bool _isDifficultyModalOpen;
        private bool _isPlayerNameModalOpen;
        private bool _suppressSliderCallbacks;
        private int _settingsUnlockedLevelIndex = 1;
        private DifficultyLevel _selectedDifficulty = DifficultyLevel.Normal;

        public bool IsSettingsModalOpen => _isSettingsModalOpen;
        public bool IsDifficultyModalOpen => _isDifficultyModalOpen;
        public bool IsPlayerNameModalOpen => _isPlayerNameModalOpen;
        public DifficultyLevel SelectedDifficulty => _selectedDifficulty;
        public bool IsAnyOverlayModalOpen => IsSaveLoadModalOpen || _isSettingsModalOpen || _isDifficultyModalOpen || _isPlayerNameModalOpen;

        public string CurrentUnlockCodeInput
        {
            get => _unlockCodeInputField != null ? _unlockCodeInputField.text : string.Empty;
            set
            {
                if (_unlockCodeInputField != null)
                {
                    _unlockCodeInputField.text = value ?? string.Empty;
                }
            }
        }

        public string CurrentDifficultyModalUnlockCodeInput
        {
            get => _difficultyModalUnlockCodeInputField != null ? _difficultyModalUnlockCodeInputField.text : string.Empty;
            set
            {
                if (_difficultyModalUnlockCodeInputField != null)
                {
                    _difficultyModalUnlockCodeInputField.text = value ?? string.Empty;
                }
            }
        }

        public string CurrentDifficultyModalUnlockCodeFeedback =>
            _difficultyModalUnlockCodeFeedbackText != null ? _difficultyModalUnlockCodeFeedbackText.text : string.Empty;

        public string CurrentPlayerNameInput
        {
            get => _playerNameInputField != null ? _playerNameInputField.text : string.Empty;
            set
            {
                if (_playerNameInputField != null)
                {
                    _playerNameInputField.text = value ?? string.Empty;
                    ValidatePlayerNameInputLive(_playerNameInputField.text);
                }
            }
        }

        public void ShowSettingsModal(float bgmVolume, float sfxVolume, int unlockedLevelIndex)
        {
            ShowSettingsModal(bgmVolume, sfxVolume, unlockedLevelIndex, _selectedDifficulty);
        }

        public void ShowSettingsModal(
            float bgmVolume,
            float sfxVolume,
            int unlockedLevelIndex,
            DifficultyLevel difficulty)
        {
            HideDifficultyModal();
            EnsureSettingsModalReady();
            _settingsUnlockedLevelIndex = Mathf.Clamp(unlockedLevelIndex, CampaignProfile.MinLevelIndex, CampaignProfile.MaxLevelIndex);
            _selectedDifficulty = Enum.IsDefined(typeof(DifficultyLevel), difficulty) ? difficulty : DifficultyLevel.Normal;
            _isSettingsModalOpen = true;

            _suppressSliderCallbacks = true;
            if (_settingsBgmSlider != null)
            {
                _settingsBgmSlider.SetValueWithoutNotify(Mathf.Clamp01(bgmVolume));
            }

            if (_settingsSfxSlider != null)
            {
                _settingsSfxSlider.SetValueWithoutNotify(Mathf.Clamp01(sfxVolume));
            }

            _suppressSliderCallbacks = false;

            UpdateSettingsVolumeLabels(bgmVolume, sfxVolume);
            RefreshDifficultySelectionVisuals();
            UpdateSettingsUnlockStatusText(_settingsUnlockedLevelIndex);

            if (_unlockCodeInputField != null)
            {
                _unlockCodeInputField.text = string.Empty;
            }

            if (_unlockCodeFeedbackText != null)
            {
                _unlockCodeFeedbackText.text = string.Empty;
            }

            SetActiveSafe(_settingsModalPanel, true);
        }

        public void HideSettingsModal()
        {
            _isSettingsModalOpen = false;
            SetActiveSafe(_settingsModalPanel, false);
        }

        public void ShowUnlockCodeResult(bool success, string message, int unlockedLevelIndex)
        {
            int clamped = Mathf.Clamp(unlockedLevelIndex, CampaignProfile.MinLevelIndex, CampaignProfile.MaxLevelIndex);
            _settingsUnlockedLevelIndex = clamped;
            _mainMenuUnlockedLevelIndex = clamped;
            _prepUnlockedLevelIndex = clamped;
            UpdateSettingsUnlockStatusText(clamped);
            RefreshMainMenuContinueLabels();

            if (_levelButtons != null && _levelButtons.Length > 0)
            {
                RefreshSelectedLevelHighlight(_prepLevel != null ? _prepLevel.LevelIndex : CampaignProfile.MinLevelIndex);
            }

            if (_prepLevel != null)
            {
                RefreshSquadPrepSummary();
            }

            if (_unlockCodeFeedbackText != null)
            {
                _unlockCodeFeedbackText.text = message ?? string.Empty;
                _unlockCodeFeedbackText.color = success
                    ? new Color(0.56f, 0.94f, 0.66f, 1.0f)
                    : new Color(1.0f, 0.44f, 0.40f, 1.0f);
            }

            if (success && _unlockCodeInputField != null)
            {
                _unlockCodeInputField.text = string.Empty;
            }

            if (_difficultyModalUnlockCodeFeedbackText != null)
            {
                _difficultyModalUnlockCodeFeedbackText.text = success
                    ? "Đã mở khóa toàn bộ 7 màn chơi!"
                    : "Mã không hợp lệ!";
                _difficultyModalUnlockCodeFeedbackText.color = success
                    ? new Color(0.58f, 0.94f, 0.66f, 1.0f)
                    : new Color(1.0f, 0.50f, 0.46f, 1.0f);
            }

            if (success && _difficultyModalUnlockCodeInputField != null)
            {
                _difficultyModalUnlockCodeInputField.text = string.Empty;
            }
        }

        public void ShowPlayerNameModal(string currentPlayerName)
        {
            EnsurePlayerNameModalReady();
            _isPlayerNameModalOpen = true;

            string initialInput = string.IsNullOrWhiteSpace(currentPlayerName) ||
                                  string.Equals(currentPlayerName.Trim(), CampaignProfile.DefaultPlayerName, StringComparison.Ordinal)
                ? string.Empty
                : currentPlayerName.Trim();

            if (_playerNameInputField != null)
            {
                _playerNameInputField.text = initialInput;
            }

            ValidatePlayerNameInputLive(initialInput);
            SetActiveSafe(_playerNameModalPanel, true);

            if (_playerNameInputField != null)
            {
                _playerNameInputField.ActivateInputField();
            }
        }

        public void HidePlayerNameModal()
        {
            _isPlayerNameModalOpen = false;
            SetActiveSafe(_playerNameModalPanel, false);
        }

        public void ShowPlayerNameError(string errorMessage)
        {
            if (_playerNameValidationText != null)
            {
                _playerNameValidationText.text = string.IsNullOrWhiteSpace(errorMessage)
                    ? "Tên hợp lệ phải có từ 1 đến 20 ký tự."
                    : errorMessage;
                _playerNameValidationText.color = new Color(1.0f, 0.44f, 0.40f, 1.0f);
            }
        }

        public void TriggerOpenSettings() => OnOpenSettingsClicked?.Invoke();
        public void TriggerCloseSettings() => OnCloseSettingsClicked?.Invoke();

        public void TriggerSelectDifficulty(int difficultyIndex)
        {
            if (Enum.IsDefined(typeof(DifficultyLevel), difficultyIndex))
            {
                TriggerSelectDifficulty((DifficultyLevel)difficultyIndex);
            }
        }

        public void TriggerSelectDifficulty(DifficultyLevel difficulty)
        {
            _selectedDifficulty = Enum.IsDefined(typeof(DifficultyLevel), difficulty) ? difficulty : DifficultyLevel.Normal;
            RefreshDifficultySelectionVisuals();
            OnDifficultyChanged?.Invoke(_selectedDifficulty);
        }

        public void SetSelectedDifficulty(DifficultyLevel difficulty)
        {
            _selectedDifficulty = Enum.IsDefined(typeof(DifficultyLevel), difficulty) ? difficulty : DifficultyLevel.Normal;
            EnsureMainMenuDifficultyButtonBound();
            RefreshDifficultySelectionVisuals();
        }

        public void ShowDifficultyModal()
        {
            ShowDifficultyModal(_selectedDifficulty);
        }

        public void ShowDifficultyModal(DifficultyLevel difficulty)
        {
            EnsureDifficultyModalReady();
            _selectedDifficulty = Enum.IsDefined(typeof(DifficultyLevel), difficulty) ? difficulty : DifficultyLevel.Normal;
            _isDifficultyModalOpen = true;
            RefreshDifficultySelectionVisuals();

            if (_difficultyModalUnlockCodeInputField != null)
            {
                _difficultyModalUnlockCodeInputField.text = string.Empty;
            }

            RefreshDifficultyModalDefaultUnlockFeedback();
            SetActiveSafe(_difficultyModalPanel, true);
        }

        private void RefreshDifficultyModalDefaultUnlockFeedback()
        {
            if (_difficultyModalUnlockCodeFeedbackText == null)
            {
                return;
            }

            int unlocked = Math.Max(_mainMenuUnlockedLevelIndex, _settingsUnlockedLevelIndex);
            if (unlocked >= CampaignProfile.MaxLevelIndex)
            {
                _difficultyModalUnlockCodeFeedbackText.text = "Đã mở khóa đủ 7/7 màn";
                _difficultyModalUnlockCodeFeedbackText.color = new Color(0.58f, 0.94f, 0.66f, 1.0f);
            }
            else
            {
                _difficultyModalUnlockCodeFeedbackText.text = string.Empty;
            }
        }

        public void HideDifficultyModal()
        {
            _isDifficultyModalOpen = false;
            SetActiveSafe(_difficultyModalPanel, false);
        }

        public void TriggerOpenDifficultyModal()
        {
            OnUiFeedbackClicked?.Invoke();
            ShowDifficultyModal(_selectedDifficulty);
        }

        public void TriggerCloseDifficultyModal()
        {
            OnUiFeedbackClicked?.Invoke();
            HideDifficultyModal();
        }

        public void TriggerSelectDifficultyFromModal(int difficultyIndex)
        {
            if (Enum.IsDefined(typeof(DifficultyLevel), difficultyIndex))
            {
                TriggerSelectDifficultyFromModal((DifficultyLevel)difficultyIndex);
            }
        }

        public void TriggerSelectDifficultyFromModal(DifficultyLevel difficulty)
        {
            TriggerSelectDifficulty(difficulty);
            HideDifficultyModal();
        }

        public void TriggerSubmitUnlockCode()
        {
            string code = _unlockCodeInputField != null ? _unlockCodeInputField.text.Trim() : string.Empty;
            OnUnlockCodeSubmitted?.Invoke(code);
        }

        public void TriggerSubmitDifficultyModalUnlockCode()
        {
            string code = _difficultyModalUnlockCodeInputField != null
                ? _difficultyModalUnlockCodeInputField.text.Trim()
                : string.Empty;
            OnUnlockCodeSubmitted?.Invoke(code);
        }

        private void HandleDifficultyModalUnlockCodeSubmit(string _)
        {
            TriggerSubmitDifficultyModalUnlockCode();
        }

        public void TriggerConfirmPlayerName()
        {
            string raw = _playerNameInputField != null ? _playerNameInputField.text : string.Empty;
            if (!CampaignProfile.TryValidatePlayerName(raw, out string normalized, out string error))
            {
                ShowPlayerNameError(error);
                return;
            }

            OnPlayerNameConfirmed?.Invoke(normalized);
        }

        public void TriggerCancelPlayerName() => OnPlayerNameCancelled?.Invoke();

        public void TriggerSettingsBgmSliderChanged(float value)
        {
            if (_suppressSliderCallbacks)
            {
                return;
            }

            UpdateSettingsVolumeLabels(value, _settingsSfxSlider != null ? _settingsSfxSlider.value : 0.8f);
            OnBgmVolumeChanged?.Invoke(value);
        }

        public void TriggerSettingsSfxSliderChanged(float value)
        {
            if (_suppressSliderCallbacks)
            {
                return;
            }

            UpdateSettingsVolumeLabels(_settingsBgmSlider != null ? _settingsBgmSlider.value : 0.55f, value);
            OnSfxVolumeChanged?.Invoke(value);
        }

        private void ValidatePlayerNameInputLive(string rawValue)
        {
            bool valid = CampaignProfile.TryValidatePlayerName(rawValue, out string trimmed, out string error);
            if (_playerNameConfirmButton != null)
            {
                _playerNameConfirmButton.interactable = valid;
            }

            if (_playerNameValidationText != null)
            {
                if (valid)
                {
                    _playerNameValidationText.text = $"Hợp lệ ({trimmed.Length}/{CampaignProfile.MaxPlayerNameLength} ký tự)";
                    _playerNameValidationText.color = new Color(0.62f, 0.92f, 0.72f, 1.0f);
                }
                else if (string.IsNullOrWhiteSpace(rawValue))
                {
                    _playerNameValidationText.text = $"Nhập từ {CampaignProfile.MinPlayerNameLength} đến {CampaignProfile.MaxPlayerNameLength} ký tự (tự động cắt khoảng trắng đầu/cuối).";
                    _playerNameValidationText.color = new Color(0.84f, 0.78f, 0.68f, 1.0f);
                }
                else
                {
                    _playerNameValidationText.text = error;
                    _playerNameValidationText.color = new Color(1.0f, 0.44f, 0.40f, 1.0f);
                }
            }
        }

        private void UpdateSettingsVolumeLabels(float bgmVolume, float sfxVolume)
        {
            if (_settingsBgmValueText != null)
            {
                _settingsBgmValueText.text = $"{Mathf.RoundToInt(Mathf.Clamp01(bgmVolume) * 100f)}%";
            }

            if (_settingsSfxValueText != null)
            {
                _settingsSfxValueText.text = $"{Mathf.RoundToInt(Mathf.Clamp01(sfxVolume) * 100f)}%";
            }
        }

        private void UpdateSettingsUnlockStatusText(int unlockedLevelIndex)
        {
            if (_settingsUnlockStatusText == null)
            {
                return;
            }

            if (unlockedLevelIndex >= CampaignProfile.MaxLevelIndex)
            {
                _settingsUnlockStatusText.text = "Trạng thái tiến trình: Đã mở khóa toàn bộ 7/7 màn chơi!";
                _settingsUnlockStatusText.color = new Color(0.60f, 0.94f, 0.68f, 1.0f);
            }
            else
            {
                _settingsUnlockStatusText.text =
                    $"Trạng thái tiến trình: Đang mở khóa Màn 1..{unlockedLevelIndex}/{CampaignProfile.MaxLevelIndex} (thắng màn trước để mở màn sau).";
                _settingsUnlockStatusText.color = new Color(0.88f, 0.82f, 0.70f, 1.0f);
            }
        }

        private void EnsureMainMenuSettingsButtonBound()
        {
            if (_mainMenuSettingsButton != null || _mainMenuPanel == null)
            {
                return;
            }

            Transform utilityRow = _mainMenuPanel.transform.Find("MenuCard/MainMenuUtilityRow");
            if (utilityRow == null)
            {
                return;
            }

            Transform existing = utilityRow.Find("BtnMainMenuSettings");
            if (existing != null)
            {
                _mainMenuSettingsButton = existing.GetComponent<Button>();
                return;
            }

            _mainMenuSettingsButton = CreateRuntimeActionButton(
                utilityRow,
                "BtnMainMenuSettings",
                "Cài đặt",
                UiSpriteKind.ButtonBronze,
                fontSize: 20,
                preferredWidth: 0f,
                preferredHeight: 58f,
                siblingIndex: 0);
            _mainMenuSettingsButton.onClick.AddListener(TriggerOpenSettings);
        }

        private void EnsureSettingsModalReady()
        {
            if (_settingsModalPanel != null)
            {
                EnsureSettingsModalChildRefsBound();
                BindSettingsDynamicListeners();
                return;
            }

            Transform canvasParent = ResolveCanvasParent();
            if (canvasParent == null)
            {
                return;
            }

            Transform existing = canvasParent.Find("SettingsPanel");
            if (existing != null)
            {
                _settingsModalPanel = existing.gameObject;
                EnsureSettingsModalChildRefsBound();
                BindSettingsDynamicListeners();
                return;
            }

            BuildRuntimeSettingsModal(canvasParent);
            BindSettingsDynamicListeners();
        }

        private void EnsureSettingsModalChildRefsBound()
        {
            if (_settingsModalPanel == null)
            {
                return;
            }

            Transform card = _settingsModalPanel.transform.Find("SettingsCard");
            if (card == null)
            {
                return;
            }

            if (_settingsBgmSlider == null) _settingsBgmSlider = card.Find("BgmVolumeBox/BgmSlider")?.GetComponent<Slider>();
            if (_settingsBgmValueText == null) _settingsBgmValueText = card.Find("BgmVolumeBox/BgmHeaderRow/BgmValueText")?.GetComponent<Text>();
            if (_settingsSfxSlider == null) _settingsSfxSlider = card.Find("SfxVolumeBox/SfxSlider")?.GetComponent<Slider>();
            if (_settingsSfxValueText == null) _settingsSfxValueText = card.Find("SfxVolumeBox/SfxHeaderRow/SfxValueText")?.GetComponent<Text>();
            if (_settingsUnlockStatusText == null) _settingsUnlockStatusText = card.Find("UnlockCodeBox/UnlockStatusText")?.GetComponent<Text>();
            if (_unlockCodeInputField == null) _unlockCodeInputField = card.Find("UnlockCodeBox/UnlockCodeInputRow/UnlockCodeInputField")?.GetComponent<InputField>();
            if (_unlockCodeConfirmButton == null) _unlockCodeConfirmButton = card.Find("UnlockCodeBox/UnlockCodeInputRow/BtnConfirmUnlockCode")?.GetComponent<Button>();
            if (_unlockCodeFeedbackText == null) _unlockCodeFeedbackText = card.Find("UnlockCodeBox/UnlockCodeFeedbackText")?.GetComponent<Text>();

            EnsureSettingsDifficultyBoxBound(card);
        }

        private void EnsureSettingsDifficultyBoxBound(Transform card)
        {
            if (card == null)
            {
                return;
            }

            Transform diffBox = card.Find("DifficultyBox");
            if (diffBox != null)
            {
                if (_difficultyButtons == null || _difficultyButtons.Length != 3)
                {
                    _difficultyButtons = new[]
                    {
                        diffBox.Find("DifficultyButtonsRow/BtnDifficultyEasy")?.GetComponent<Button>(),
                        diffBox.Find("DifficultyButtonsRow/BtnDifficultyNormal")?.GetComponent<Button>(),
                        diffBox.Find("DifficultyButtonsRow/BtnDifficultyHard")?.GetComponent<Button>()
                    };
                }

                if (_difficultyDescriptionText == null)
                {
                    _difficultyDescriptionText = diffBox.Find("DifficultyDescText")?.GetComponent<Text>();
                }

                return;
            }

            // Runtime upgrade for scenes not yet rebuilt: insert DifficultyBox above UnlockCodeBox
            RectTransform cardRt = card.GetComponent<RectTransform>();
            if (cardRt != null && cardRt.sizeDelta.y < 820f)
            {
                cardRt.sizeDelta = new Vector2(cardRt.sizeDelta.x, 820f);
            }

            Transform codeBox = card.Find("UnlockCodeBox");
            int insertIdx = codeBox != null ? codeBox.GetSiblingIndex() : Mathf.Max(0, card.childCount - 1);
            BuildRuntimeDifficultyBox(card, insertIdx);
        }

        private void BuildRuntimeDifficultyBox(Transform card, int siblingIndex)
        {
            var box = new GameObject("DifficultyBox", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            box.transform.SetParent(card, worldPositionStays: false);
            box.transform.SetSiblingIndex(Mathf.Clamp(siblingIndex, 0, card.childCount - 1));
            ApplySlicedUiSprite(box.GetComponent<Image>(), ResolveUiSprite(UiSpriteKind.SubPanel));
            box.GetComponent<Image>().color = new Color(0.28f, 0.22f, 0.17f, 0.96f);

            LayoutElement boxLe = box.GetComponent<LayoutElement>();
            boxLe.preferredHeight = 136f;
            boxLe.minHeight = 136f;

            VerticalLayoutGroup vlg = box.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.padding = new RectOffset(20, 20, 12, 12);
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            CreateRuntimeText(
                "DifficultyTitle",
                box.transform,
                "MỨC ĐỘ KHÓ CHIẾN DỊCH",
                19,
                FontStyle.Bold,
                new Color(0.95f, 0.80f, 0.44f, 1.0f),
                TextAnchor.MiddleLeft,
                preferredHeight: 26f);

            var rowGo = new GameObject("DifficultyButtonsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            rowGo.transform.SetParent(box.transform, worldPositionStays: false);
            rowGo.GetComponent<LayoutElement>().preferredHeight = 46f;
            HorizontalLayoutGroup rowHlg = rowGo.GetComponent<HorizontalLayoutGroup>();
            rowHlg.spacing = 12f;
            rowHlg.childAlignment = TextAnchor.MiddleCenter;
            rowHlg.childControlWidth = true;
            rowHlg.childControlHeight = true;
            rowHlg.childForceExpandWidth = true;
            rowHlg.childForceExpandHeight = true;

            (string objName, string label, DifficultyLevel level)[] specs =
            {
                ("BtnDifficultyEasy", "Dễ", DifficultyLevel.Easy),
                ("BtnDifficultyNormal", "Trung bình", DifficultyLevel.Normal),
                ("BtnDifficultyHard", "Khó", DifficultyLevel.Hard)
            };

            _difficultyButtons = new Button[specs.Length];
            for (int i = 0; i < specs.Length; i++)
            {
                DifficultyLevel captured = specs[i].level;
                Button btn = CreateRuntimeActionButton(
                    rowGo.transform,
                    specs[i].objName,
                    specs[i].label,
                    UiSpriteKind.ButtonStandard,
                    fontSize: 18,
                    preferredWidth: 0f,
                    preferredHeight: 44f,
                    siblingIndex: i);
                btn.onClick.AddListener(() => TriggerSelectDifficulty(captured));
                _difficultyButtons[i] = btn;
            }

            _difficultyDescriptionText = CreateRuntimeText(
                "DifficultyDescText",
                box.transform,
                string.Empty,
                15,
                FontStyle.Normal,
                new Color(0.88f, 0.82f, 0.70f, 1.0f),
                TextAnchor.MiddleLeft,
                preferredHeight: 24f);
        }

        private void EnsureMainMenuDifficultyButtonBound()
        {
            if (_mainMenuPanel == null)
            {
                return;
            }

            Transform menuCard = _mainMenuPanel.transform.Find("MenuCard");
            if (menuCard == null)
            {
                return;
            }

            // Hide legacy inline 3-button box if opening from an older scene snapshot
            Transform legacyBox = menuCard.Find("MainMenuDifficultyBox");
            if (legacyBox != null)
            {
                legacyBox.gameObject.SetActive(false);
            }

            if (_mainMenuDifficultyButton == null)
            {
                Transform existing = menuCard.Find("BtnMainMenuDifficulty");
                if (existing != null)
                {
                    _mainMenuDifficultyButton = existing.GetComponent<Button>();
                }
                else
                {
                    RectTransform cardRt = menuCard.GetComponent<RectTransform>();
                    if (cardRt != null && cardRt.sizeDelta.y < 780f)
                    {
                        cardRt.sizeDelta = new Vector2(cardRt.sizeDelta.x, 780f);
                    }

                    Transform continueTf = menuCard.Find("BtnContinue");
                    int insertIdx = continueTf != null ? continueTf.GetSiblingIndex() + 1 : Mathf.Max(0, menuCard.childCount - 2);
                    _mainMenuDifficultyButton = CreateRuntimeActionButton(
                        menuCard,
                        "BtnMainMenuDifficulty",
                        $"Độ khó: {FormatDifficultyDisplayName(_selectedDifficulty)}",
                        UiSpriteKind.ButtonBronze,
                        fontSize: 21,
                        preferredWidth: 0f,
                        preferredHeight: 56f,
                        siblingIndex: insertIdx);
                    _mainMenuDifficultyButton.onClick.AddListener(TriggerOpenDifficultyModal);
                }
            }

            UpdateMainMenuDifficultyButtonLabel();
        }

        private void EnsureDifficultyModalReady()
        {
            if (_difficultyModalPanel != null)
            {
                EnsureDifficultyModalChildRefsBound();
                return;
            }

            Transform canvasParent = ResolveCanvasParent();
            if (canvasParent == null)
            {
                return;
            }

            Transform existing = canvasParent.Find("DifficultyModalPanel");
            if (existing != null)
            {
                _difficultyModalPanel = existing.gameObject;
                EnsureDifficultyModalChildRefsBound();
                return;
            }

            BuildRuntimeDifficultyModal(canvasParent);
        }

        private void EnsureDifficultyModalChildRefsBound()
        {
            if (_difficultyModalPanel == null)
            {
                return;
            }

            Transform card = _difficultyModalPanel.transform.Find("DifficultyModalCard");
            if (card == null)
            {
                return;
            }

            if (_difficultyModalButtons == null || _difficultyModalButtons.Length != 3 ||
                _difficultyModalButtons[0] == null || _difficultyModalButtons[1] == null || _difficultyModalButtons[2] == null)
            {
                _difficultyModalButtons = new[]
                {
                    card.Find("BtnDifficultyModalEasy")?.GetComponent<Button>(),
                    card.Find("BtnDifficultyModalNormal")?.GetComponent<Button>(),
                    card.Find("BtnDifficultyModalHard")?.GetComponent<Button>()
                };
            }

            for (int i = 0; i < _difficultyModalButtons.Length; i++)
            {
                EnsureDifficultySelectedFrame(_difficultyModalButtons[i]);
            }

            Transform unlockSection = card.Find("DifficultyModalUnlockSection");
            if (unlockSection == null)
            {
                RectTransform cardRt = card.GetComponent<RectTransform>();
                if (cardRt != null)
                {
                    cardRt.sizeDelta = new Vector2(
                        Mathf.Max(cardRt.sizeDelta.x, 640f),
                        Mathf.Max(cardRt.sizeDelta.y, 586f));
                }

                VerticalLayoutGroup vlg = card.GetComponent<VerticalLayoutGroup>();
                if (vlg != null)
                {
                    vlg.spacing = 10f;
                    vlg.padding = new RectOffset(36, 36, 22, 22);
                }

                for (int i = 0; i < _difficultyModalButtons.Length; i++)
                {
                    Button btn = _difficultyModalButtons[i];
                    if (btn != null && btn.TryGetComponent(out LayoutElement btnLe))
                    {
                        btnLe.preferredHeight = 58f;
                        btnLe.minHeight = 58f;
                    }
                }

                Transform footer = card.Find("DifficultyModalFooterRow");
                int insertIndex = footer != null ? footer.GetSiblingIndex() : card.childCount;
                BuildRuntimeDifficultyModalUnlockSection(card, insertIndex);
            }
            else
            {
                if (_difficultyModalUnlockCodeInputField == null)
                {
                    _difficultyModalUnlockCodeInputField = unlockSection
                        .Find("DifficultyUnlockCodeRow/DifficultyUnlockCodeInputField")
                        ?.GetComponent<InputField>();
                }

                if (_difficultyModalUnlockCodeButton == null)
                {
                    _difficultyModalUnlockCodeButton = unlockSection
                        .Find("DifficultyUnlockCodeRow/BtnDifficultyModalUnlockCode")
                        ?.GetComponent<Button>();
                }

                if (_difficultyModalUnlockCodeFeedbackText == null)
                {
                    _difficultyModalUnlockCodeFeedbackText = unlockSection
                        .Find("DifficultyUnlockCodeFeedbackText")
                        ?.GetComponent<Text>();
                }
            }

            BindDifficultyModalUnlockListeners();
        }

        private void BindDifficultyModalUnlockListeners()
        {
            if (_difficultyModalUnlockCodeInputField != null)
            {
                _difficultyModalUnlockCodeInputField.onSubmit.RemoveListener(HandleDifficultyModalUnlockCodeSubmit);
                _difficultyModalUnlockCodeInputField.onSubmit.AddListener(HandleDifficultyModalUnlockCodeSubmit);
            }

            if (_difficultyModalUnlockCodeButton != null &&
                _difficultyModalUnlockCodeButton.onClick.GetPersistentEventCount() == 0)
            {
                _difficultyModalUnlockCodeButton.onClick.RemoveListener(TriggerSubmitDifficultyModalUnlockCode);
                _difficultyModalUnlockCodeButton.onClick.AddListener(TriggerSubmitDifficultyModalUnlockCode);
            }
        }

        private void BuildRuntimeDifficultyModalUnlockSection(Transform card, int insertSiblingIndex)
        {
            var unlockDivGo = new GameObject("DifficultyModalUnlockDivider", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            unlockDivGo.transform.SetParent(card, worldPositionStays: false);
            unlockDivGo.transform.SetSiblingIndex(Mathf.Clamp(insertSiblingIndex, 0, card.childCount - 1));
            Image unlockDivImg = unlockDivGo.GetComponent<Image>();
            ApplySlicedUiSprite(unlockDivImg, ResolveUiSprite(UiSpriteKind.DividerLine));
            unlockDivImg.color = new Color(0.88f, 0.70f, 0.36f, 0.80f);
            unlockDivImg.raycastTarget = false;
            LayoutElement unlockDivLe = unlockDivGo.GetComponent<LayoutElement>();
            unlockDivLe.preferredHeight = 8f;
            unlockDivLe.minHeight = 8f;

            var sectionGo = new GameObject(
                "DifficultyModalUnlockSection",
                typeof(RectTransform),
                typeof(Image),
                typeof(VerticalLayoutGroup),
                typeof(LayoutElement));
            sectionGo.transform.SetParent(card, worldPositionStays: false);
            sectionGo.transform.SetSiblingIndex(Mathf.Clamp(insertSiblingIndex + 1, 0, card.childCount - 1));

            Image sectionBg = sectionGo.GetComponent<Image>();
            ApplySlicedUiSprite(sectionBg, ResolveUiSprite(UiSpriteKind.SubPanel));
            sectionBg.color = new Color(0.18f, 0.14f, 0.11f, 0.62f);

            LayoutElement sectionLe = sectionGo.GetComponent<LayoutElement>();
            sectionLe.preferredHeight = 132f;
            sectionLe.minHeight = 128f;

            VerticalLayoutGroup sectionVlg = sectionGo.GetComponent<VerticalLayoutGroup>();
            sectionVlg.spacing = 8f;
            sectionVlg.padding = new RectOffset(14, 14, 10, 10);
            sectionVlg.childAlignment = TextAnchor.UpperLeft;
            sectionVlg.childControlWidth = true;
            sectionVlg.childControlHeight = true;
            sectionVlg.childForceExpandWidth = true;
            sectionVlg.childForceExpandHeight = false;

            CreateRuntimeText(
                "DifficultyUnlockCodeHeader",
                sectionGo.transform,
                "MÃ MỞ KHÓA TOÀN BỘ MÀN CHƠI",
                15,
                FontStyle.Bold,
                new Color(0.95f, 0.80f, 0.44f, 1.0f),
                TextAnchor.MiddleLeft,
                22f);

            var rowGo = new GameObject("DifficultyUnlockCodeRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            rowGo.transform.SetParent(sectionGo.transform, worldPositionStays: false);
            LayoutElement rowLe = rowGo.GetComponent<LayoutElement>();
            rowLe.preferredHeight = 46f;
            rowLe.minHeight = 46f;

            HorizontalLayoutGroup rowHlg = rowGo.GetComponent<HorizontalLayoutGroup>();
            rowHlg.spacing = 10f;
            rowHlg.childAlignment = TextAnchor.MiddleCenter;
            rowHlg.childControlWidth = true;
            rowHlg.childControlHeight = true;
            rowHlg.childForceExpandWidth = false;
            rowHlg.childForceExpandHeight = true;

            _difficultyModalUnlockCodeInputField = BuildRuntimeInputField(
                "DifficultyUnlockCodeInputField",
                rowGo.transform,
                "Nhập mã mở khóa...",
                24);
            LayoutElement inputLe = _difficultyModalUnlockCodeInputField.GetComponent<LayoutElement>();
            inputLe.preferredHeight = 46f;
            inputLe.minHeight = 46f;
            inputLe.flexibleWidth = 1f;
            Image inputBg = _difficultyModalUnlockCodeInputField.GetComponent<Image>();
            if (inputBg != null)
            {
                inputBg.color = new Color(0.14f, 0.11f, 0.08f, 0.98f);
            }

            Outline bronzeBorder = _difficultyModalUnlockCodeInputField.gameObject.GetComponent<Outline>();
            if (bronzeBorder == null)
            {
                bronzeBorder = _difficultyModalUnlockCodeInputField.gameObject.AddComponent<Outline>();
            }

            bronzeBorder.effectColor = new Color(0.76f, 0.57f, 0.27f, 0.90f);
            bronzeBorder.effectDistance = new Vector2(1.5f, -1.5f);

            _difficultyModalUnlockCodeButton = CreateRuntimeActionButton(
                rowGo.transform,
                "BtnDifficultyModalUnlockCode",
                "Mở khóa",
                UiSpriteKind.ButtonBronze,
                fontSize: 18,
                preferredWidth: 136f,
                preferredHeight: 46f,
                siblingIndex: 1);
            if (_difficultyModalUnlockCodeButton.TryGetComponent(out LayoutElement unlockBtnLe))
            {
                unlockBtnLe.minWidth = 128f;
            }

            _difficultyModalUnlockCodeFeedbackText = CreateRuntimeText(
                "DifficultyUnlockCodeFeedbackText",
                sectionGo.transform,
                string.Empty,
                15,
                FontStyle.Bold,
                new Color(0.58f, 0.94f, 0.66f, 1.0f),
                TextAnchor.MiddleLeft,
                22f);
            _difficultyModalUnlockCodeFeedbackText.resizeTextForBestFit = true;
            _difficultyModalUnlockCodeFeedbackText.resizeTextMinSize = 12;
            _difficultyModalUnlockCodeFeedbackText.resizeTextMaxSize = 15;
        }

        private void BuildRuntimeDifficultyModal(Transform canvasParent)
        {
            var overlay = new GameObject("DifficultyModalPanel", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(canvasParent, worldPositionStays: false);
            PlaceOverlayBelowHelpAndNotif(overlay.transform, canvasParent);

            RectTransform overlayRt = overlay.GetComponent<RectTransform>();
            overlayRt.anchorMin = Vector2.zero;
            overlayRt.anchorMax = Vector2.one;
            overlayRt.offsetMin = Vector2.zero;
            overlayRt.offsetMax = Vector2.zero;

            Image backdrop = overlay.GetComponent<Image>();
            backdrop.sprite = ResolveUiSprite(UiSpriteKind.BackdropVignette);
            backdrop.type = Image.Type.Simple;
            backdrop.color = new Color(0.62f, 0.54f, 0.46f, 0.90f);
            backdrop.raycastTarget = true;
            ApplyBackdropTheme(overlay, isOverlay: true);

            var card = new GameObject("DifficultyModalCard", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            card.transform.SetParent(overlay.transform, worldPositionStays: false);
            RectTransform cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(640f, 586f);
            Image cardBg = card.GetComponent<Image>();
            ApplySlicedUiSprite(cardBg, ResolveUiSprite(UiSpriteKind.PanelCard));
            cardBg.color = new Color(1.0f, 1.0f, 1.0f, 0.99f);

            var backingGo = new GameObject("CardOpaqueBacking", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            backingGo.transform.SetParent(card.transform, worldPositionStays: false);
            backingGo.GetComponent<LayoutElement>().ignoreLayout = true;
            RectTransform backRt = backingGo.GetComponent<RectTransform>();
            backRt.anchorMin = Vector2.zero;
            backRt.anchorMax = Vector2.one;
            backRt.offsetMin = new Vector2(4f, 4f);
            backRt.offsetMax = new Vector2(-4f, -4f);
            Image backImg = backingGo.GetComponent<Image>();
            backImg.color = new Color(0.11f, 0.08f, 0.06f, 1.0f);
            backImg.raycastTarget = false;

            VerticalLayoutGroup vlg = card.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.padding = new RectOffset(36, 36, 22, 22);
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            CreateRuntimeText("DifficultyModalTitle", card.transform, "CHỌN ĐỘ KHÓ CHIẾN DỊCH", 28, FontStyle.Bold, new Color(0.95f, 0.80f, 0.44f, 1.0f), TextAnchor.MiddleCenter, 36f);

            var divGo = new GameObject("DifficultyModalDivider", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            divGo.transform.SetParent(card.transform, worldPositionStays: false);
            Image divImg = divGo.GetComponent<Image>();
            ApplySlicedUiSprite(divImg, ResolveUiSprite(UiSpriteKind.DividerLine));
            divImg.color = new Color(0.88f, 0.70f, 0.36f, 0.80f);
            divImg.raycastTarget = false;
            LayoutElement divLe = divGo.GetComponent<LayoutElement>();
            divLe.preferredHeight = 8f;
            divLe.minHeight = 8f;

            DifficultyConfig easyCfg = _balanceConfig != null ? _balanceConfig.GetDifficultyConfig(DifficultyLevel.Easy) : null;
            DifficultyConfig normalCfg = _balanceConfig != null ? _balanceConfig.GetDifficultyConfig(DifficultyLevel.Normal) : null;
            DifficultyConfig hardCfg = _balanceConfig != null ? _balanceConfig.GetDifficultyConfig(DifficultyLevel.Hard) : null;

            (string objName, string label, DifficultyLevel level)[] specs =
            {
                ("BtnDifficultyModalEasy", $"Dễ  —  Nhẹ nhàng (x{FormatScoreMultiplierText(easyCfg != null ? easyCfg.ScoreMultiplier : 0.80f)} điểm)", DifficultyLevel.Easy),
                ("BtnDifficultyModalNormal", $"Trung bình  —  Cân bằng chuẩn mực (x{FormatScoreMultiplierText(normalCfg != null ? normalCfg.ScoreMultiplier : 1.00f)} điểm)", DifficultyLevel.Normal),
                ("BtnDifficultyModalHard", $"Khó  —  Địch mạnh, AI sắc bén (x{FormatScoreMultiplierText(hardCfg != null ? hardCfg.ScoreMultiplier : 1.50f)} điểm)", DifficultyLevel.Hard)
            };

            _difficultyModalButtons = new Button[specs.Length];
            for (int i = 0; i < specs.Length; i++)
            {
                DifficultyLevel captured = specs[i].level;
                Button btn = CreateRuntimeActionButton(
                    card.transform,
                    specs[i].objName,
                    specs[i].label,
                    UiSpriteKind.ButtonStandard,
                    fontSize: 18,
                    preferredWidth: 0f,
                    preferredHeight: 58f,
                    siblingIndex: card.transform.childCount);
                btn.onClick.AddListener(() => TriggerSelectDifficultyFromModal(captured));
                EnsureDifficultySelectedFrame(btn);
                _difficultyModalButtons[i] = btn;
            }

            BuildRuntimeDifficultyModalUnlockSection(card.transform, card.transform.childCount);
            BindDifficultyModalUnlockListeners();

            var footerGo = new GameObject("DifficultyModalFooterRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            footerGo.transform.SetParent(card.transform, worldPositionStays: false);
            footerGo.GetComponent<LayoutElement>().preferredHeight = 50f;
            HorizontalLayoutGroup footerHlg = footerGo.GetComponent<HorizontalLayoutGroup>();
            footerHlg.childAlignment = TextAnchor.MiddleCenter;
            footerHlg.childControlWidth = true;
            footerHlg.childControlHeight = true;
            footerHlg.childForceExpandWidth = false;
            footerHlg.childForceExpandHeight = true;

            Button btnClose = CreateRuntimeActionButton(
                footerGo.transform,
                "BtnCloseDifficultyModal",
                "Đóng",
                UiSpriteKind.ButtonStandard,
                fontSize: 19,
                preferredWidth: 220f,
                preferredHeight: 50f,
                siblingIndex: 0);
            btnClose.onClick.AddListener(TriggerCloseDifficultyModal);

            _difficultyModalPanel = overlay;
            overlay.SetActive(false);
        }

        private string FormatDifficultyDisplayName(DifficultyLevel difficulty)
        {
            DifficultyConfig cfg = _balanceConfig != null ? _balanceConfig.GetDifficultyConfig(difficulty) : null;
            if (cfg != null && !string.IsNullOrWhiteSpace(cfg.DisplayName))
            {
                return cfg.DisplayName;
            }

            switch (difficulty)
            {
                case DifficultyLevel.Easy: return "Dễ";
                case DifficultyLevel.Hard: return "Khó";
                default: return "Trung bình";
            }
        }

        private void UpdateMainMenuDifficultyButtonLabel()
        {
            if (_mainMenuDifficultyButton == null)
            {
                return;
            }

            Text txt = _mainMenuDifficultyButton.GetComponentInChildren<Text>(includeInactive: true);
            if (txt != null)
            {
                txt.text = $"Độ khó: {FormatDifficultyDisplayName(_selectedDifficulty)}";
            }
        }

        private Image EnsureDifficultySelectedFrame(Button button)
        {
            if (button == null)
            {
                return null;
            }

            Transform existing = button.transform.Find("DifficultySelectedFrame");
            Image frameImg;
            if (existing != null)
            {
                frameImg = existing.GetComponent<Image>();
                if (frameImg == null)
                {
                    frameImg = existing.gameObject.AddComponent<Image>();
                }
            }
            else
            {
                var frameGo = new GameObject("DifficultySelectedFrame", typeof(RectTransform), typeof(Image));
                frameGo.transform.SetParent(button.transform, worldPositionStays: false);
                frameGo.transform.SetAsLastSibling();
                RectTransform frt = frameGo.GetComponent<RectTransform>();
                frt.anchorMin = Vector2.zero;
                frt.anchorMax = Vector2.one;
                frt.offsetMin = new Vector2(-3f, -3f);
                frt.offsetMax = new Vector2(3f, 3f);
                frameImg = frameGo.GetComponent<Image>();
            }

            ApplySlicedUiSprite(frameImg, ResolveBorderFrameSprite());
            frameImg.color = new Color(1.0f, 0.84f, 0.28f, 1.0f);
            frameImg.raycastTarget = false;
            return frameImg;
        }

        private void ApplyDifficultyButtonGroupVisuals(Button[] buttons)
        {
            if (buttons == null)
            {
                return;
            }

            for (int i = 0; i < buttons.Length; i++)
            {
                Button btn = buttons[i];
                if (btn == null)
                {
                    continue;
                }

                bool isSelected = i == (int)_selectedDifficulty;
                Image bg = btn.GetComponent<Image>();
                if (bg != null)
                {
                    ApplySlicedUiSprite(bg, ResolveUiSprite(isSelected ? UiSpriteKind.ButtonBronze : UiSpriteKind.ButtonStandard));
                    bg.color = isSelected ? Color.white : new Color(0.80f, 0.76f, 0.72f, 0.94f);
                }

                Image selectedFrame = EnsureDifficultySelectedFrame(btn);
                if (selectedFrame != null)
                {
                    selectedFrame.enabled = isSelected;
                }

                Text txt = btn.GetComponentInChildren<Text>(includeInactive: true);
                if (txt != null)
                {
                    txt.color = isSelected ? new Color(1.0f, 0.94f, 0.56f, 1.0f) : ColMedievalCreamText;
                    txt.fontStyle = isSelected ? FontStyle.Bold : FontStyle.Normal;
                }
            }
        }

        private void RefreshDifficultySelectionVisuals()
        {
            ApplyDifficultyButtonGroupVisuals(_difficultyButtons);
            ApplyDifficultyButtonGroupVisuals(_difficultyModalButtons);
            UpdateMainMenuDifficultyButtonLabel();

            if (_difficultyDescriptionText != null)
            {
                DifficultyConfig cfg = _balanceConfig != null ? _balanceConfig.GetDifficultyConfig(_selectedDifficulty) : null;
                int statPct = cfg != null ? Mathf.RoundToInt(cfg.EnemyStatMultiplier * 100f) : (_selectedDifficulty == DifficultyLevel.Easy ? 85 : (_selectedDifficulty == DifficultyLevel.Hard ? 115 : 100));
                float scoreMult = cfg != null ? cfg.ScoreMultiplier : (_selectedDifficulty == DifficultyLevel.Easy ? 0.80f : (_selectedDifficulty == DifficultyLevel.Hard ? 1.50f : 1.00f));
                string scoreMultText = FormatScoreMultiplierText(scoreMult);
                switch (_selectedDifficulty)
                {
                    case DifficultyLevel.Easy:
                        _difficultyDescriptionText.text = $"Dễ: Chỉ số quân địch {statPct}%, điểm BXH x{scoreMultText} — AI dàn trải mục tiêu, phù hợp làm quen chiến thuật.";
                        break;
                    case DifficultyLevel.Hard:
                        _difficultyDescriptionText.text = $"Khó: Chỉ số quân địch {statPct}%, điểm BXH x{scoreMultText} — AI sắc bén ưu tiên khắc chế, đánh sườn & công thành mạnh mẽ.";
                        break;
                    default:
                        _difficultyDescriptionText.text = $"Trung bình: Chỉ số quân địch {statPct}%, điểm BXH x{scoreMultText} — Trải nghiệm cân bằng chuẩn mực theo thiết kế.";
                        break;
                }
            }
        }

        private bool _settingsListenersBound;

        private void BindSettingsDynamicListeners()
        {
            if (_settingsListenersBound)
            {
                return;
            }

            if (_settingsBgmSlider != null)
            {
                _settingsBgmSlider.onValueChanged.RemoveListener(TriggerSettingsBgmSliderChanged);
                _settingsBgmSlider.onValueChanged.AddListener(TriggerSettingsBgmSliderChanged);
            }

            if (_settingsSfxSlider != null)
            {
                _settingsSfxSlider.onValueChanged.RemoveListener(TriggerSettingsSfxSliderChanged);
                _settingsSfxSlider.onValueChanged.AddListener(TriggerSettingsSfxSliderChanged);
            }

            if (_unlockCodeInputField != null)
            {
                _unlockCodeInputField.onSubmit.RemoveListener(HandleSettingsUnlockCodeSubmit);
                _unlockCodeInputField.onSubmit.AddListener(HandleSettingsUnlockCodeSubmit);
            }

            _settingsListenersBound = true;
        }

        private void HandleSettingsUnlockCodeSubmit(string _)
        {
            TriggerSubmitUnlockCode();
        }

        private void EnsurePlayerNameModalReady()
        {
            if (_playerNameModalPanel != null)
            {
                EnsurePlayerNameModalChildRefsBound();
                BindPlayerNameDynamicListeners();
                return;
            }

            Transform canvasParent = ResolveCanvasParent();
            if (canvasParent == null)
            {
                return;
            }

            Transform existing = canvasParent.Find("PlayerNameModalPanel");
            if (existing != null)
            {
                _playerNameModalPanel = existing.gameObject;
                EnsurePlayerNameModalChildRefsBound();
                BindPlayerNameDynamicListeners();
                return;
            }

            BuildRuntimePlayerNameModal(canvasParent);
            BindPlayerNameDynamicListeners();
        }

        private void EnsurePlayerNameModalChildRefsBound()
        {
            if (_playerNameModalPanel == null)
            {
                return;
            }

            Transform card = _playerNameModalPanel.transform.Find("PlayerNameCard");
            if (card == null)
            {
                return;
            }

            if (_playerNameInputField == null) _playerNameInputField = card.Find("PlayerNameInputField")?.GetComponent<InputField>();
            if (_playerNameValidationText == null) _playerNameValidationText = card.Find("PlayerNameValidationText")?.GetComponent<Text>();
            if (_playerNameConfirmButton == null) _playerNameConfirmButton = card.Find("PlayerNameFooterRow/BtnConfirmPlayerName")?.GetComponent<Button>();
        }

        private bool _playerNameListenersBound;

        private void BindPlayerNameDynamicListeners()
        {
            if (_playerNameListenersBound || _playerNameInputField == null)
            {
                return;
            }

            _playerNameInputField.onValueChanged.RemoveListener(ValidatePlayerNameInputLive);
            _playerNameInputField.onValueChanged.AddListener(ValidatePlayerNameInputLive);
            _playerNameListenersBound = true;
        }

        private Transform ResolveCanvasParent()
        {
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

            return canvasParent;
        }

        private void PlaceOverlayBelowHelpAndNotif(Transform overlay, Transform canvasParent)
        {
            int targetSibling = canvasParent.childCount - 1;
            if (_notificationPanel != null && _notificationPanel.transform.parent == canvasParent)
            {
                targetSibling = Math.Min(targetSibling, _notificationPanel.transform.GetSiblingIndex());
            }

            if (_helpReferencePanel != null && _helpReferencePanel.transform.parent == canvasParent)
            {
                targetSibling = Math.Min(targetSibling, _helpReferencePanel.transform.GetSiblingIndex());
            }

            overlay.SetSiblingIndex(Mathf.Clamp(targetSibling, 0, canvasParent.childCount - 1));
        }

        private void BuildRuntimeSettingsModal(Transform canvasParent)
        {
            var overlay = new GameObject("SettingsPanel", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(canvasParent, worldPositionStays: false);
            PlaceOverlayBelowHelpAndNotif(overlay.transform, canvasParent);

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

            var card = new GameObject("SettingsCard", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            card.transform.SetParent(overlay.transform, worldPositionStays: false);
            RectTransform cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(760f, 640f);
            Image cardBg = card.GetComponent<Image>();
            ApplySlicedUiSprite(cardBg, ResolveUiSprite(UiSpriteKind.PanelCard));
            cardBg.color = new Color(1.0f, 1.0f, 1.0f, 0.98f);

            VerticalLayoutGroup cardVlg = card.GetComponent<VerticalLayoutGroup>();
            cardVlg.spacing = 14f;
            cardVlg.padding = new RectOffset(40, 40, 28, 28);
            cardVlg.childAlignment = TextAnchor.UpperCenter;
            cardVlg.childControlWidth = true;
            cardVlg.childControlHeight = true;
            cardVlg.childForceExpandWidth = true;
            cardVlg.childForceExpandHeight = false;

            CreateRuntimeText("SettingsTitle", card.transform, "CÀI ĐẶT HỆ THỐNG", 32, FontStyle.Bold, new Color(0.95f, 0.80f, 0.44f, 1.0f), TextAnchor.MiddleCenter, 44f);

            // BGM Slider Box
            BuildRuntimeVolumeSliderBox(card.transform, "BgmVolumeBox", "BgmHeaderRow", "BgmSlider", "BgmValueText", "Âm lượng Nhạc nền (BGM)", out _settingsBgmSlider, out _settingsBgmValueText);

            // SFX Slider Box
            BuildRuntimeVolumeSliderBox(card.transform, "SfxVolumeBox", "SfxHeaderRow", "SfxSlider", "SfxValueText", "Âm lượng Hiệu ứng âm thanh (SFX)", out _settingsSfxSlider, out _settingsSfxValueText);

            // Difficulty Selector Box
            cardRt.sizeDelta = new Vector2(820f, 820f);
            BuildRuntimeDifficultyBox(card.transform, card.transform.childCount);

            // Unlock Code Box
            var codeBox = new GameObject("UnlockCodeBox", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            codeBox.transform.SetParent(card.transform, worldPositionStays: false);
            ApplySlicedUiSprite(codeBox.GetComponent<Image>(), ResolveUiSprite(UiSpriteKind.SubPanel));
            codeBox.GetComponent<Image>().color = new Color(0.28f, 0.22f, 0.17f, 0.96f);
            LayoutElement codeBoxLe = codeBox.GetComponent<LayoutElement>();
            codeBoxLe.preferredHeight = 196f;
            codeBoxLe.minHeight = 196f;
            VerticalLayoutGroup codeVlg = codeBox.GetComponent<VerticalLayoutGroup>();
            codeVlg.spacing = 8f;
            codeVlg.padding = new RectOffset(20, 20, 14, 14);
            codeVlg.childAlignment = TextAnchor.UpperLeft;
            codeVlg.childControlWidth = true;
            codeVlg.childControlHeight = true;
            codeVlg.childForceExpandWidth = true;
            codeVlg.childForceExpandHeight = false;

            CreateRuntimeText("UnlockCodeTitle", codeBox.transform, "MÃ MỞ KHÓA TOÀN BỘ MÀN CHƠI", 19, FontStyle.Bold, new Color(0.95f, 0.80f, 0.44f, 1.0f), TextAnchor.MiddleLeft, 26f);
            _settingsUnlockStatusText = CreateRuntimeText("UnlockStatusText", codeBox.transform, "Trạng thái tiến trình: Đang mở khóa Màn 1..1/7", 16, FontStyle.Normal, new Color(0.88f, 0.82f, 0.70f, 1.0f), TextAnchor.MiddleLeft, 24f);

            var inputRow = new GameObject("UnlockCodeInputRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            inputRow.transform.SetParent(codeBox.transform, worldPositionStays: false);
            inputRow.GetComponent<LayoutElement>().preferredHeight = 50f;
            HorizontalLayoutGroup rowHlg = inputRow.GetComponent<HorizontalLayoutGroup>();
            rowHlg.spacing = 12f;
            rowHlg.childControlWidth = true;
            rowHlg.childControlHeight = true;
            rowHlg.childForceExpandWidth = false;
            rowHlg.childForceExpandHeight = true;

            _unlockCodeInputField = BuildRuntimeInputField("UnlockCodeInputField", inputRow.transform, "Nhập mã mở khóa chiến dịch...", 20);
            _unlockCodeInputField.GetComponent<LayoutElement>().flexibleWidth = 1f;

            _unlockCodeConfirmButton = CreateRuntimeActionButton(
                inputRow.transform,
                "BtnConfirmUnlockCode",
                "Xác nhận mã",
                UiSpriteKind.ButtonBronze,
                fontSize: 18,
                preferredWidth: 168f,
                preferredHeight: 48f,
                siblingIndex: 1);
            _unlockCodeConfirmButton.onClick.AddListener(TriggerSubmitUnlockCode);

            _unlockCodeFeedbackText = CreateRuntimeText("UnlockCodeFeedbackText", codeBox.transform, string.Empty, 16, FontStyle.Bold, new Color(0.60f, 0.94f, 0.68f, 1.0f), TextAnchor.MiddleLeft, 26f);

            Button btnClose = CreateRuntimeActionButton(
                card.transform,
                "BtnCloseSettings",
                "Đóng Cài đặt",
                UiSpriteKind.ButtonStandard,
                fontSize: 21,
                preferredWidth: 0f,
                preferredHeight: 56f,
                siblingIndex: card.transform.childCount);
            btnClose.onClick.AddListener(TriggerCloseSettings);

            _settingsModalPanel = overlay;
            overlay.SetActive(false);
        }

        private void BuildRuntimeVolumeSliderBox(
            Transform parent,
            string boxName,
            string headerRowName,
            string sliderName,
            string valueTextName,
            string labelText,
            out Slider slider,
            out Text valueText)
        {
            var box = new GameObject(boxName, typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            box.transform.SetParent(parent, worldPositionStays: false);
            ApplySlicedUiSprite(box.GetComponent<Image>(), ResolveUiSprite(UiSpriteKind.SubPanel));
            box.GetComponent<Image>().color = new Color(0.28f, 0.22f, 0.17f, 0.96f);
            LayoutElement boxLe = box.GetComponent<LayoutElement>();
            boxLe.preferredHeight = 98f;
            boxLe.minHeight = 98f;

            VerticalLayoutGroup vlg = box.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.padding = new RectOffset(20, 20, 12, 14);
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var headerRow = new GameObject(headerRowName, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            headerRow.transform.SetParent(box.transform, worldPositionStays: false);
            headerRow.GetComponent<LayoutElement>().preferredHeight = 28f;
            HorizontalLayoutGroup hlg = headerRow.GetComponent<HorizontalLayoutGroup>();
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            Text lbl = CreateRuntimeText("Label", headerRow.transform, labelText, 19, FontStyle.Bold, new Color(0.96f, 0.93f, 0.86f, 1.0f), TextAnchor.MiddleLeft, 28f);
            lbl.GetComponent<LayoutElement>().flexibleWidth = 1f;

            valueText = CreateRuntimeText(valueTextName, headerRow.transform, "100%", 19, FontStyle.Bold, new Color(0.95f, 0.80f, 0.44f, 1.0f), TextAnchor.MiddleRight, 28f);
            LayoutElement valLe = valueText.GetComponent<LayoutElement>();
            valLe.preferredWidth = 80f;
            valLe.minWidth = 80f;

            slider = BuildRuntimeSlider(sliderName, box.transform);
        }

        private Slider BuildRuntimeSlider(string name, Transform parent)
        {
            var sliderGo = new GameObject(name, typeof(RectTransform), typeof(Slider), typeof(LayoutElement));
            sliderGo.transform.SetParent(parent, worldPositionStays: false);
            LayoutElement le = sliderGo.GetComponent<LayoutElement>();
            le.preferredHeight = 32f;
            le.minHeight = 32f;

            var bgGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(sliderGo.transform, worldPositionStays: false);
            RectTransform bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.25f);
            bgRt.anchorMax = new Vector2(1f, 0.75f);
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            bgGo.GetComponent<Image>().color = new Color(0.14f, 0.11f, 0.09f, 0.96f);

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGo.transform, worldPositionStays: false);
            RectTransform faRt = fillArea.GetComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.25f);
            faRt.anchorMax = new Vector2(1f, 0.75f);
            faRt.offsetMin = new Vector2(6f, 0f);
            faRt.offsetMax = new Vector2(-6f, 0f);

            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(fillArea.transform, worldPositionStays: false);
            RectTransform fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            fillGo.GetComponent<Image>().color = new Color(0.90f, 0.72f, 0.30f, 1.0f);

            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(sliderGo.transform, worldPositionStays: false);
            RectTransform haRt = handleArea.GetComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(12f, 0f);
            haRt.offsetMax = new Vector2(-12f, 0f);

            var handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handleGo.transform.SetParent(handleArea.transform, worldPositionStays: false);
            RectTransform hRt = handleGo.GetComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(24f, 28f);
            Image hImg = handleGo.GetComponent<Image>();
            ApplySlicedUiSprite(hImg, ResolveUiSprite(UiSpriteKind.ButtonBronze));
            hImg.color = Color.white;

            Slider s = sliderGo.GetComponent<Slider>();
            s.fillRect = fillRt;
            s.handleRect = hRt;
            s.targetGraphic = hImg;
            s.minValue = 0f;
            s.maxValue = 1f;
            s.wholeNumbers = false;
            return s;
        }

        private InputField BuildRuntimeInputField(string name, Transform parent, string placeholderText, int charLimit)
        {
            var inputGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(InputField), typeof(LayoutElement));
            inputGo.transform.SetParent(parent, worldPositionStays: false);
            Image bg = inputGo.GetComponent<Image>();
            ApplySlicedUiSprite(bg, ResolveUiSprite(UiSpriteKind.SubPanel));
            bg.color = new Color(0.18f, 0.14f, 0.11f, 0.98f);
            LayoutElement le = inputGo.GetComponent<LayoutElement>();
            le.preferredHeight = 50f;
            le.minHeight = 50f;

            Text ph = CreateRuntimeStretchedText(
                "Placeholder",
                inputGo.transform,
                placeholderText,
                18,
                FontStyle.Italic,
                new Color(0.65f, 0.59f, 0.51f, 0.85f),
                TextAnchor.MiddleLeft,
                16f,
                6f);

            Text txt = CreateRuntimeStretchedText(
                "Text",
                inputGo.transform,
                string.Empty,
                20,
                FontStyle.Bold,
                new Color(0.97f, 0.94f, 0.87f, 1.0f),
                TextAnchor.MiddleLeft,
                16f,
                6f);
            txt.supportRichText = false;

            InputField field = inputGo.GetComponent<InputField>();
            field.targetGraphic = bg;
            field.textComponent = txt;
            field.placeholder = ph;
            field.characterLimit = charLimit;
            field.lineType = InputField.LineType.SingleLine;
            return field;
        }

        private void BuildRuntimePlayerNameModal(Transform canvasParent)
        {
            var overlay = new GameObject("PlayerNameModalPanel", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(canvasParent, worldPositionStays: false);
            PlaceOverlayBelowHelpAndNotif(overlay.transform, canvasParent);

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

            var card = new GameObject("PlayerNameCard", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            card.transform.SetParent(overlay.transform, worldPositionStays: false);
            RectTransform cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(650f, 360f);
            Image cardBg = card.GetComponent<Image>();
            ApplySlicedUiSprite(cardBg, ResolveUiSprite(UiSpriteKind.PanelCard));
            cardBg.color = new Color(1.0f, 1.0f, 1.0f, 0.98f);

            VerticalLayoutGroup vlg = card.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 14f;
            vlg.padding = new RectOffset(40, 40, 28, 28);
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            CreateRuntimeText("PlayerNameTitle", card.transform, "CHIẾN DỊCH MỚI", 30, FontStyle.Bold, new Color(0.95f, 0.80f, 0.44f, 1.0f), TextAnchor.MiddleCenter, 40f);
            CreateRuntimeText("PlayerNamePromptText", card.transform, "Tên của ngài là:", 22, FontStyle.Bold, new Color(0.97f, 0.94f, 0.87f, 1.0f), TextAnchor.MiddleLeft, 32f);

            _playerNameInputField = BuildRuntimeInputField("PlayerNameInputField", card.transform, "Nhập tên chỉ huy (1–20 ký tự)...", 28);
            _playerNameValidationText = CreateRuntimeText("PlayerNameValidationText", card.transform, "Nhập từ 1 đến 20 ký tự (tự động cắt khoảng trắng đầu/cuối).", 16, FontStyle.Normal, new Color(0.84f, 0.78f, 0.68f, 1.0f), TextAnchor.MiddleLeft, 28f);

            var footerRow = new GameObject("PlayerNameFooterRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            footerRow.transform.SetParent(card.transform, worldPositionStays: false);
            footerRow.GetComponent<LayoutElement>().preferredHeight = 58f;
            HorizontalLayoutGroup footerHlg = footerRow.GetComponent<HorizontalLayoutGroup>();
            footerHlg.spacing = 16f;
            footerHlg.childAlignment = TextAnchor.MiddleCenter;
            footerHlg.childControlWidth = true;
            footerHlg.childControlHeight = true;
            footerHlg.childForceExpandWidth = true;
            footerHlg.childForceExpandHeight = true;

            _playerNameConfirmButton = CreateRuntimeActionButton(
                footerRow.transform,
                "BtnConfirmPlayerName",
                "Bắt đầu Chiến dịch",
                UiSpriteKind.ButtonPrimary,
                fontSize: 21,
                preferredWidth: 0f,
                preferredHeight: 56f,
                siblingIndex: 0);
            _playerNameConfirmButton.onClick.AddListener(TriggerConfirmPlayerName);

            Button btnCancel = CreateRuntimeActionButton(
                footerRow.transform,
                "BtnCancelPlayerName",
                "Hủy",
                UiSpriteKind.ButtonStandard,
                fontSize: 21,
                preferredWidth: 0f,
                preferredHeight: 56f,
                siblingIndex: 1);
            btnCancel.onClick.AddListener(TriggerCancelPlayerName);

            _playerNameModalPanel = overlay;
            overlay.SetActive(false);
        }
    }
}
