using System;
using HexStrategy.Core.Entities;
using UnityEngine;
using UnityEngine.UI;

namespace HexStrategy.App.View.Presenters
{
    /// <summary>
    /// Presents campaign settings (audio sliders, difficulty selector, campaign unlock code),
    /// Main Menu difficulty selector/modal, and New Campaign player name modal.
    /// </summary>
    public sealed class SettingsAndProfilePresenter
    {
        private readonly HudView _view;

        private bool _isSettingsModalOpen;
        private bool _isDifficultyModalOpen;
        private bool _isPlayerNameModalOpen;
        private bool _suppressSliderCallbacks;
        private int _settingsUnlockedLevelIndex = 1;
        private DifficultyLevel _selectedDifficulty = DifficultyLevel.Normal;
        private bool _settingsListenersBound;
        private bool _playerNameListenersBound;

        public SettingsAndProfilePresenter(HudView view)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
        }

        public bool IsSettingsModalOpen => _isSettingsModalOpen;
        public bool IsDifficultyModalOpen => _isDifficultyModalOpen;
        public bool IsPlayerNameModalOpen => _isPlayerNameModalOpen;
        public DifficultyLevel SelectedDifficulty => _selectedDifficulty;

        public string CurrentUnlockCodeInput
        {
            get => _view.UnlockCodeInputField != null ? _view.UnlockCodeInputField.text : string.Empty;
            set
            {
                if (_view.UnlockCodeInputField != null)
                {
                    _view.UnlockCodeInputField.text = value ?? string.Empty;
                }
            }
        }

        public string CurrentDifficultyModalUnlockCodeInput
        {
            get => _view.DifficultyModalUnlockCodeInputField != null ? _view.DifficultyModalUnlockCodeInputField.text : string.Empty;
            set
            {
                if (_view.DifficultyModalUnlockCodeInputField != null)
                {
                    _view.DifficultyModalUnlockCodeInputField.text = value ?? string.Empty;
                }
            }
        }

        public string CurrentDifficultyModalUnlockCodeFeedback =>
            _view.DifficultyModalUnlockCodeFeedbackText != null ? _view.DifficultyModalUnlockCodeFeedbackText.text : string.Empty;

        public string CurrentPlayerNameInput
        {
            get => _view.PlayerNameInputField != null ? _view.PlayerNameInputField.text : string.Empty;
            set
            {
                if (_view.PlayerNameInputField != null)
                {
                    _view.PlayerNameInputField.text = value ?? string.Empty;
                    ValidatePlayerNameInputLive(_view.PlayerNameInputField.text);
                }
            }
        }

        public void SyncUnlockedLevelIndex(int unlockedLevelIndex)
        {
            _settingsUnlockedLevelIndex = Mathf.Clamp(unlockedLevelIndex, CampaignProfile.MinLevelIndex, CampaignProfile.MaxLevelIndex);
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
            if (_view.SettingsBgmSlider != null)
            {
                _view.SettingsBgmSlider.SetValueWithoutNotify(Mathf.Clamp01(bgmVolume));
            }

            if (_view.SettingsSfxSlider != null)
            {
                _view.SettingsSfxSlider.SetValueWithoutNotify(Mathf.Clamp01(sfxVolume));
            }

            _suppressSliderCallbacks = false;

            UpdateSettingsVolumeLabels(bgmVolume, sfxVolume);
            RefreshDifficultySelectionVisuals();
            UpdateSettingsUnlockStatusText(_settingsUnlockedLevelIndex);

            if (_view.UnlockCodeInputField != null)
            {
                _view.UnlockCodeInputField.text = string.Empty;
            }

            if (_view.UnlockCodeFeedbackText != null)
            {
                _view.UnlockCodeFeedbackText.text = string.Empty;
            }

            HudView.SetActiveSafe(_view.SettingsModalPanel, true);
        }

        public void HideSettingsModal()
        {
            _isSettingsModalOpen = false;
            HudView.SetActiveSafe(_view.SettingsModalPanel, false);
        }

        public void ShowUnlockCodeResult(bool success, string message, int unlockedLevelIndex)
        {
            int clamped = Mathf.Clamp(unlockedLevelIndex, CampaignProfile.MinLevelIndex, CampaignProfile.MaxLevelIndex);
            _settingsUnlockedLevelIndex = clamped;
            _view.MainMenuPresenter.SetMainMenuContinueLevel(clamped);
            _view.SquadPrepPresenter.SyncUnlockedLevelIndex(clamped);
            UpdateSettingsUnlockStatusText(clamped);

            if (_view.LevelButtonsArray != null && _view.LevelButtonsArray.Length > 0)
            {
                LevelDefinition prepLevel = _view.SquadPrepPresenter.PrepLevel;
                _view.SquadPrepPresenter.RefreshSelectedLevelHighlight(prepLevel != null ? prepLevel.LevelIndex : CampaignProfile.MinLevelIndex);
            }

            if (_view.SquadPrepPresenter.PrepLevel != null)
            {
                _view.SquadPrepPresenter.RefreshSquadPrepSummary();
            }

            if (_view.UnlockCodeFeedbackText != null)
            {
                _view.UnlockCodeFeedbackText.text = message ?? string.Empty;
                _view.UnlockCodeFeedbackText.color = success
                    ? new Color(0.56f, 0.94f, 0.66f, 1.0f)
                    : new Color(1.0f, 0.44f, 0.40f, 1.0f);
            }

            if (success && _view.UnlockCodeInputField != null)
            {
                _view.UnlockCodeInputField.text = string.Empty;
            }

            if (_view.DifficultyModalUnlockCodeFeedbackText != null)
            {
                _view.DifficultyModalUnlockCodeFeedbackText.text = success
                    ? "Đã mở khóa toàn bộ 7 màn chơi!"
                    : "Mã không hợp lệ!";
                _view.DifficultyModalUnlockCodeFeedbackText.color = success
                    ? new Color(0.58f, 0.94f, 0.66f, 1.0f)
                    : new Color(1.0f, 0.50f, 0.46f, 1.0f);
            }

            if (success && _view.DifficultyModalUnlockCodeInputField != null)
            {
                _view.DifficultyModalUnlockCodeInputField.text = string.Empty;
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

            if (_view.PlayerNameInputField != null)
            {
                _view.PlayerNameInputField.text = initialInput;
            }

            ValidatePlayerNameInputLive(initialInput);
            HudView.SetActiveSafe(_view.PlayerNameModalPanel, true);

            if (_view.PlayerNameInputField != null)
            {
                _view.PlayerNameInputField.ActivateInputField();
            }
        }

        public void HidePlayerNameModal()
        {
            _isPlayerNameModalOpen = false;
            HudView.SetActiveSafe(_view.PlayerNameModalPanel, false);
        }

        public void ShowPlayerNameError(string errorMessage)
        {
            if (_view.PlayerNameValidationText != null)
            {
                _view.PlayerNameValidationText.text = string.IsNullOrWhiteSpace(errorMessage)
                    ? "Tên hợp lệ phải có từ 1 đến 20 ký tự."
                    : errorMessage;
                _view.PlayerNameValidationText.color = new Color(1.0f, 0.44f, 0.40f, 1.0f);
            }
        }

        public void TriggerOpenSettings() => _view.RaiseOpenSettingsClicked();
        public void TriggerCloseSettings() => _view.RaiseCloseSettingsClicked();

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
            _view.RaiseDifficultyChanged(_selectedDifficulty);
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

            if (_view.DifficultyModalUnlockCodeInputField != null)
            {
                _view.DifficultyModalUnlockCodeInputField.text = string.Empty;
            }

            RefreshDifficultyModalDefaultUnlockFeedback();
            HudView.SetActiveSafe(_view.DifficultyModalPanel, true);
        }

        public void HideDifficultyModal()
        {
            _isDifficultyModalOpen = false;
            HudView.SetActiveSafe(_view.DifficultyModalPanel, false);
        }

        public void TriggerOpenDifficultyModal()
        {
            _view.RaiseUiFeedbackClicked();
            ShowDifficultyModal(_selectedDifficulty);
        }

        public void TriggerCloseDifficultyModal()
        {
            _view.RaiseUiFeedbackClicked();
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
            string code = _view.UnlockCodeInputField != null ? _view.UnlockCodeInputField.text.Trim() : string.Empty;
            _view.RaiseUnlockCodeSubmitted(code);
        }

        public void TriggerSubmitDifficultyModalUnlockCode()
        {
            string code = _view.DifficultyModalUnlockCodeInputField != null
                ? _view.DifficultyModalUnlockCodeInputField.text.Trim()
                : string.Empty;
            _view.RaiseUnlockCodeSubmitted(code);
        }

        public void TriggerConfirmPlayerName()
        {
            string raw = _view.PlayerNameInputField != null ? _view.PlayerNameInputField.text : string.Empty;
            if (!CampaignProfile.TryValidatePlayerName(raw, out string normalized, out string error))
            {
                ShowPlayerNameError(error);
                return;
            }

            _view.RaisePlayerNameConfirmed(normalized);
        }

        public void TriggerCancelPlayerName() => _view.RaisePlayerNameCancelled();

        public void TriggerSettingsBgmSliderChanged(float value)
        {
            if (_suppressSliderCallbacks)
            {
                return;
            }

            UpdateSettingsVolumeLabels(value, _view.SettingsSfxSlider != null ? _view.SettingsSfxSlider.value : 0.8f);
            _view.RaiseBgmVolumeChanged(value);
        }

        public void TriggerSettingsSfxSliderChanged(float value)
        {
            if (_suppressSliderCallbacks)
            {
                return;
            }

            UpdateSettingsVolumeLabels(_view.SettingsBgmSlider != null ? _view.SettingsBgmSlider.value : 0.55f, value);
            _view.RaiseSfxVolumeChanged(value);
        }

        public void EnsureMainMenuDifficultyButtonBound()
        {
            if (_view.MainMenuPanel == null)
            {
                return;
            }

            Transform menuCard = _view.MainMenuPanel.transform.Find("MenuCard");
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

            if (_view.MainMenuDifficultyButton == null)
            {
                Transform existing = menuCard.Find("BtnMainMenuDifficulty");
                if (existing != null)
                {
                    _view.MainMenuDifficultyButton = existing.GetComponent<Button>();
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
                    Button difficultyBtn = _view.CreateRuntimeActionButton(
                        menuCard,
                        "BtnMainMenuDifficulty",
                        $"Độ khó: {FormatDifficultyDisplayName(_selectedDifficulty)}",
                        UiSpriteKind.ButtonBronze,
                        fontSize: 21,
                        preferredWidth: 0f,
                        preferredHeight: 56f,
                        siblingIndex: insertIdx);
                    difficultyBtn.onClick.AddListener(TriggerOpenDifficultyModal);
                    _view.MainMenuDifficultyButton = difficultyBtn;
                }
            }

            UpdateMainMenuDifficultyButtonLabel();
        }

        public void RefreshDifficultySelectionVisuals()
        {
            ApplyDifficultyButtonGroupVisuals(_view.DifficultyButtonsArray);
            ApplyDifficultyButtonGroupVisuals(_view.DifficultyModalButtonsArray);
            UpdateMainMenuDifficultyButtonLabel();

            if (_view.DifficultyDescriptionText != null)
            {
                DifficultyConfig cfg = _view.BoundBalanceConfig != null
                    ? _view.BoundBalanceConfig.GetDifficultyConfig(_selectedDifficulty)
                    : null;
                int statPct = cfg != null
                    ? Mathf.RoundToInt(cfg.EnemyStatMultiplier * 100f)
                    : (_selectedDifficulty == DifficultyLevel.Easy ? 85 : (_selectedDifficulty == DifficultyLevel.Hard ? 115 : 100));
                float scoreMult = cfg != null
                    ? cfg.ScoreMultiplier
                    : (_selectedDifficulty == DifficultyLevel.Easy ? 0.80f : (_selectedDifficulty == DifficultyLevel.Hard ? 1.50f : 1.00f));
                string scoreMultText = BattleHudPresenter.FormatScoreMultiplierText(scoreMult);
                switch (_selectedDifficulty)
                {
                    case DifficultyLevel.Easy:
                        _view.DifficultyDescriptionText.text =
                            $"Dễ: Chỉ số quân địch {statPct}%, điểm BXH x{scoreMultText} — AI dàn trải mục tiêu, phù hợp làm quen chiến thuật.";
                        break;
                    case DifficultyLevel.Hard:
                        _view.DifficultyDescriptionText.text =
                            $"Khó: Chỉ số quân địch {statPct}%, điểm BXH x{scoreMultText} — AI sắc bén ưu tiên khắc chế, đánh sườn & công thành mạnh mẽ.";
                        break;
                    default:
                        _view.DifficultyDescriptionText.text =
                            $"Trung bình: Chỉ số quân địch {statPct}%, điểm BXH x{scoreMultText} — Trải nghiệm cân bằng chuẩn mực theo thiết kế.";
                        break;
                }
            }
        }

        public string FormatDifficultyDisplayName(DifficultyLevel difficulty)
        {
            DifficultyConfig cfg = _view.BoundBalanceConfig != null
                ? _view.BoundBalanceConfig.GetDifficultyConfig(difficulty)
                : null;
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

        private void RefreshDifficultyModalDefaultUnlockFeedback()
        {
            if (_view.DifficultyModalUnlockCodeFeedbackText == null)
            {
                return;
            }

            int unlocked = Math.Max(_view.MainMenuPresenter.UnlockedLevelIndex, _settingsUnlockedLevelIndex);
            if (unlocked >= CampaignProfile.MaxLevelIndex)
            {
                _view.DifficultyModalUnlockCodeFeedbackText.text = "Đã mở khóa đủ 7/7 màn";
                _view.DifficultyModalUnlockCodeFeedbackText.color = new Color(0.58f, 0.94f, 0.66f, 1.0f);
            }
            else
            {
                _view.DifficultyModalUnlockCodeFeedbackText.text = string.Empty;
            }
        }

        private void HandleDifficultyModalUnlockCodeSubmit(string _)
        {
            TriggerSubmitDifficultyModalUnlockCode();
        }

        private void ValidatePlayerNameInputLive(string rawValue)
        {
            bool valid = CampaignProfile.TryValidatePlayerName(rawValue, out string trimmed, out string error);
            if (_view.PlayerNameConfirmButton != null)
            {
                _view.PlayerNameConfirmButton.interactable = valid;
            }

            if (_view.PlayerNameValidationText != null)
            {
                if (valid)
                {
                    _view.PlayerNameValidationText.text = $"Hợp lệ ({trimmed.Length}/{CampaignProfile.MaxPlayerNameLength} ký tự)";
                    _view.PlayerNameValidationText.color = new Color(0.62f, 0.92f, 0.72f, 1.0f);
                }
                else if (string.IsNullOrWhiteSpace(rawValue))
                {
                    _view.PlayerNameValidationText.text = $"Nhập từ {CampaignProfile.MinPlayerNameLength} đến {CampaignProfile.MaxPlayerNameLength} ký tự (tự động cắt khoảng trắng đầu/cuối).";
                    _view.PlayerNameValidationText.color = new Color(0.84f, 0.78f, 0.68f, 1.0f);
                }
                else
                {
                    _view.PlayerNameValidationText.text = error;
                    _view.PlayerNameValidationText.color = new Color(1.0f, 0.44f, 0.40f, 1.0f);
                }
            }
        }

        private void UpdateSettingsVolumeLabels(float bgmVolume, float sfxVolume)
        {
            if (_view.SettingsBgmValueText != null)
            {
                _view.SettingsBgmValueText.text = $"{Mathf.RoundToInt(Mathf.Clamp01(bgmVolume) * 100f)}%";
            }

            if (_view.SettingsSfxValueText != null)
            {
                _view.SettingsSfxValueText.text = $"{Mathf.RoundToInt(Mathf.Clamp01(sfxVolume) * 100f)}%";
            }
        }

        private void UpdateSettingsUnlockStatusText(int unlockedLevelIndex)
        {
            if (_view.SettingsUnlockStatusText == null)
            {
                return;
            }

            if (unlockedLevelIndex >= CampaignProfile.MaxLevelIndex)
            {
                _view.SettingsUnlockStatusText.text = "Trạng thái tiến trình: Đã mở khóa toàn bộ 7/7 màn chơi!";
                _view.SettingsUnlockStatusText.color = new Color(0.60f, 0.94f, 0.68f, 1.0f);
            }
            else
            {
                _view.SettingsUnlockStatusText.text =
                    $"Trạng thái tiến trình: Đang mở khóa Màn 1..{unlockedLevelIndex}/{CampaignProfile.MaxLevelIndex} (thắng màn trước để mở màn sau).";
                _view.SettingsUnlockStatusText.color = new Color(0.88f, 0.82f, 0.70f, 1.0f);
            }
        }

        private void EnsureSettingsModalReady()
        {
            if (_view.SettingsModalPanel != null)
            {
                EnsureSettingsModalChildRefsBound();
                BindSettingsDynamicListeners();
                return;
            }

            Transform canvasParent = _view.ResolveCanvasParent();
            if (canvasParent == null)
            {
                return;
            }

            Transform existing = canvasParent.Find("SettingsPanel");
            if (existing != null)
            {
                _view.SettingsModalPanel = existing.gameObject;
                EnsureSettingsModalChildRefsBound();
                BindSettingsDynamicListeners();
                return;
            }

            BuildRuntimeSettingsModal(canvasParent);
            BindSettingsDynamicListeners();
        }

        private void EnsureSettingsModalChildRefsBound()
        {
            if (_view.SettingsModalPanel == null)
            {
                return;
            }

            Transform card = _view.SettingsModalPanel.transform.Find("SettingsCard");
            if (card == null)
            {
                return;
            }

            if (_view.SettingsBgmSlider == null) _view.SettingsBgmSlider = card.Find("BgmVolumeBox/BgmSlider")?.GetComponent<Slider>();
            if (_view.SettingsBgmValueText == null) _view.SettingsBgmValueText = card.Find("BgmVolumeBox/BgmHeaderRow/BgmValueText")?.GetComponent<Text>();
            if (_view.SettingsSfxSlider == null) _view.SettingsSfxSlider = card.Find("SfxVolumeBox/SfxSlider")?.GetComponent<Slider>();
            if (_view.SettingsSfxValueText == null) _view.SettingsSfxValueText = card.Find("SfxVolumeBox/SfxHeaderRow/SfxValueText")?.GetComponent<Text>();
            if (_view.SettingsUnlockStatusText == null) _view.SettingsUnlockStatusText = card.Find("UnlockCodeBox/UnlockStatusText")?.GetComponent<Text>();
            if (_view.UnlockCodeInputField == null) _view.UnlockCodeInputField = card.Find("UnlockCodeBox/UnlockCodeInputRow/UnlockCodeInputField")?.GetComponent<InputField>();
            if (_view.UnlockCodeConfirmButton == null) _view.UnlockCodeConfirmButton = card.Find("UnlockCodeBox/UnlockCodeInputRow/BtnConfirmUnlockCode")?.GetComponent<Button>();
            if (_view.UnlockCodeFeedbackText == null) _view.UnlockCodeFeedbackText = card.Find("UnlockCodeBox/UnlockCodeFeedbackText")?.GetComponent<Text>();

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
                if (_view.DifficultyButtonsArray == null || _view.DifficultyButtonsArray.Length != 3)
                {
                    _view.DifficultyButtonsArray = new[]
                    {
                        diffBox.Find("DifficultyButtonsRow/BtnDifficultyEasy")?.GetComponent<Button>(),
                        diffBox.Find("DifficultyButtonsRow/BtnDifficultyNormal")?.GetComponent<Button>(),
                        diffBox.Find("DifficultyButtonsRow/BtnDifficultyHard")?.GetComponent<Button>()
                    };
                }

                if (_view.DifficultyDescriptionText == null)
                {
                    _view.DifficultyDescriptionText = diffBox.Find("DifficultyDescText")?.GetComponent<Text>();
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
            HudView.ApplySlicedUiSprite(box.GetComponent<Image>(), _view.ResolveUiSprite(UiSpriteKind.SubPanel));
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

            _view.CreateRuntimeText(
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

            var buttons = new Button[specs.Length];
            for (int i = 0; i < specs.Length; i++)
            {
                DifficultyLevel captured = specs[i].level;
                Button btn = _view.CreateRuntimeActionButton(
                    rowGo.transform,
                    specs[i].objName,
                    specs[i].label,
                    UiSpriteKind.ButtonStandard,
                    fontSize: 18,
                    preferredWidth: 0f,
                    preferredHeight: 44f,
                    siblingIndex: i);
                btn.onClick.AddListener(() => TriggerSelectDifficulty(captured));
                buttons[i] = btn;
            }

            _view.DifficultyButtonsArray = buttons;

            _view.DifficultyDescriptionText = _view.CreateRuntimeText(
                "DifficultyDescText",
                box.transform,
                string.Empty,
                15,
                FontStyle.Normal,
                new Color(0.88f, 0.82f, 0.70f, 1.0f),
                TextAnchor.MiddleLeft,
                preferredHeight: 24f);
        }

        private void EnsureDifficultyModalReady()
        {
            if (_view.DifficultyModalPanel != null)
            {
                EnsureDifficultyModalChildRefsBound();
                return;
            }

            Transform canvasParent = _view.ResolveCanvasParent();
            if (canvasParent == null)
            {
                return;
            }

            Transform existing = canvasParent.Find("DifficultyModalPanel");
            if (existing != null)
            {
                _view.DifficultyModalPanel = existing.gameObject;
                EnsureDifficultyModalChildRefsBound();
                return;
            }

            BuildRuntimeDifficultyModal(canvasParent);
        }

        private void EnsureDifficultyModalChildRefsBound()
        {
            if (_view.DifficultyModalPanel == null)
            {
                return;
            }

            Transform card = _view.DifficultyModalPanel.transform.Find("DifficultyModalCard");
            if (card == null)
            {
                return;
            }

            Button[] modalButtons = _view.DifficultyModalButtonsArray;
            if (modalButtons == null || modalButtons.Length != 3 ||
                modalButtons[0] == null || modalButtons[1] == null || modalButtons[2] == null)
            {
                modalButtons = new[]
                {
                    card.Find("BtnDifficultyModalEasy")?.GetComponent<Button>(),
                    card.Find("BtnDifficultyModalNormal")?.GetComponent<Button>(),
                    card.Find("BtnDifficultyModalHard")?.GetComponent<Button>()
                };
                _view.DifficultyModalButtonsArray = modalButtons;
            }

            for (int i = 0; i < modalButtons.Length; i++)
            {
                EnsureDifficultySelectedFrame(modalButtons[i]);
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

                for (int i = 0; i < modalButtons.Length; i++)
                {
                    Button btn = modalButtons[i];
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
                if (_view.DifficultyModalUnlockCodeInputField == null)
                {
                    _view.DifficultyModalUnlockCodeInputField = unlockSection
                        .Find("DifficultyUnlockCodeRow/DifficultyUnlockCodeInputField")
                        ?.GetComponent<InputField>();
                }

                if (_view.DifficultyModalUnlockCodeButton == null)
                {
                    _view.DifficultyModalUnlockCodeButton = unlockSection
                        .Find("DifficultyUnlockCodeRow/BtnDifficultyModalUnlockCode")
                        ?.GetComponent<Button>();
                }

                if (_view.DifficultyModalUnlockCodeFeedbackText == null)
                {
                    _view.DifficultyModalUnlockCodeFeedbackText = unlockSection
                        .Find("DifficultyUnlockCodeFeedbackText")
                        ?.GetComponent<Text>();
                }
            }

            BindDifficultyModalUnlockListeners();
        }

        private void BindDifficultyModalUnlockListeners()
        {
            if (_view.DifficultyModalUnlockCodeInputField != null)
            {
                _view.DifficultyModalUnlockCodeInputField.onSubmit.RemoveListener(HandleDifficultyModalUnlockCodeSubmit);
                _view.DifficultyModalUnlockCodeInputField.onSubmit.AddListener(HandleDifficultyModalUnlockCodeSubmit);
            }

            if (_view.DifficultyModalUnlockCodeButton != null &&
                _view.DifficultyModalUnlockCodeButton.onClick.GetPersistentEventCount() == 0)
            {
                _view.DifficultyModalUnlockCodeButton.onClick.RemoveListener(TriggerSubmitDifficultyModalUnlockCode);
                _view.DifficultyModalUnlockCodeButton.onClick.AddListener(TriggerSubmitDifficultyModalUnlockCode);
            }
        }

        private void BuildRuntimeDifficultyModalUnlockSection(Transform card, int insertSiblingIndex)
        {
            var unlockDivGo = new GameObject("DifficultyModalUnlockDivider", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            unlockDivGo.transform.SetParent(card, worldPositionStays: false);
            unlockDivGo.transform.SetSiblingIndex(Mathf.Clamp(insertSiblingIndex, 0, card.childCount - 1));
            Image unlockDivImg = unlockDivGo.GetComponent<Image>();
            HudView.ApplySlicedUiSprite(unlockDivImg, _view.ResolveUiSprite(UiSpriteKind.DividerLine));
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
            HudView.ApplySlicedUiSprite(sectionBg, _view.ResolveUiSprite(UiSpriteKind.SubPanel));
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

            _view.CreateRuntimeText(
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

            InputField unlockInput = BuildRuntimeInputField(
                "DifficultyUnlockCodeInputField",
                rowGo.transform,
                "Nhập mã mở khóa...",
                24);
            LayoutElement inputLe = unlockInput.GetComponent<LayoutElement>();
            inputLe.preferredHeight = 46f;
            inputLe.minHeight = 46f;
            inputLe.flexibleWidth = 1f;
            Image inputBg = unlockInput.GetComponent<Image>();
            if (inputBg != null)
            {
                inputBg.color = new Color(0.14f, 0.11f, 0.08f, 0.98f);
            }

            Outline bronzeBorder = unlockInput.gameObject.GetComponent<Outline>();
            if (bronzeBorder == null)
            {
                bronzeBorder = unlockInput.gameObject.AddComponent<Outline>();
            }

            bronzeBorder.effectColor = new Color(0.76f, 0.57f, 0.27f, 0.90f);
            bronzeBorder.effectDistance = new Vector2(1.5f, -1.5f);
            _view.DifficultyModalUnlockCodeInputField = unlockInput;

            Button unlockBtn = _view.CreateRuntimeActionButton(
                rowGo.transform,
                "BtnDifficultyModalUnlockCode",
                "Mở khóa",
                UiSpriteKind.ButtonBronze,
                fontSize: 18,
                preferredWidth: 136f,
                preferredHeight: 46f,
                siblingIndex: 1);
            if (unlockBtn.TryGetComponent(out LayoutElement unlockBtnLe))
            {
                unlockBtnLe.minWidth = 128f;
            }

            _view.DifficultyModalUnlockCodeButton = unlockBtn;

            Text feedbackText = _view.CreateRuntimeText(
                "DifficultyUnlockCodeFeedbackText",
                sectionGo.transform,
                string.Empty,
                15,
                FontStyle.Bold,
                new Color(0.58f, 0.94f, 0.66f, 1.0f),
                TextAnchor.MiddleLeft,
                22f);
            feedbackText.resizeTextForBestFit = true;
            feedbackText.resizeTextMinSize = 12;
            feedbackText.resizeTextMaxSize = 15;
            _view.DifficultyModalUnlockCodeFeedbackText = feedbackText;
        }

        private void BuildRuntimeDifficultyModal(Transform canvasParent)
        {
            var overlay = new GameObject("DifficultyModalPanel", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(canvasParent, worldPositionStays: false);
            _view.PlaceOverlayBelowHelpAndNotif(overlay.transform, canvasParent);

            RectTransform overlayRt = overlay.GetComponent<RectTransform>();
            overlayRt.anchorMin = Vector2.zero;
            overlayRt.anchorMax = Vector2.one;
            overlayRt.offsetMin = Vector2.zero;
            overlayRt.offsetMax = Vector2.zero;

            Image backdrop = overlay.GetComponent<Image>();
            backdrop.sprite = _view.ResolveUiSprite(UiSpriteKind.BackdropVignette);
            backdrop.type = Image.Type.Simple;
            backdrop.color = new Color(0.62f, 0.54f, 0.46f, 0.90f);
            backdrop.raycastTarget = true;
            _view.ApplyBackdropTheme(overlay, isOverlay: true);

            var card = new GameObject("DifficultyModalCard", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            card.transform.SetParent(overlay.transform, worldPositionStays: false);
            RectTransform cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(640f, 586f);
            Image cardBg = card.GetComponent<Image>();
            HudView.ApplySlicedUiSprite(cardBg, _view.ResolveUiSprite(UiSpriteKind.PanelCard));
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

            _view.CreateRuntimeText("DifficultyModalTitle", card.transform, "CHỌN ĐỘ KHÓ CHIẾN DỊCH", 28, FontStyle.Bold, new Color(0.95f, 0.80f, 0.44f, 1.0f), TextAnchor.MiddleCenter, 36f);

            var divGo = new GameObject("DifficultyModalDivider", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            divGo.transform.SetParent(card.transform, worldPositionStays: false);
            Image divImg = divGo.GetComponent<Image>();
            HudView.ApplySlicedUiSprite(divImg, _view.ResolveUiSprite(UiSpriteKind.DividerLine));
            divImg.color = new Color(0.88f, 0.70f, 0.36f, 0.80f);
            divImg.raycastTarget = false;
            LayoutElement divLe = divGo.GetComponent<LayoutElement>();
            divLe.preferredHeight = 8f;
            divLe.minHeight = 8f;

            DifficultyConfig easyCfg = _view.BoundBalanceConfig != null ? _view.BoundBalanceConfig.GetDifficultyConfig(DifficultyLevel.Easy) : null;
            DifficultyConfig normalCfg = _view.BoundBalanceConfig != null ? _view.BoundBalanceConfig.GetDifficultyConfig(DifficultyLevel.Normal) : null;
            DifficultyConfig hardCfg = _view.BoundBalanceConfig != null ? _view.BoundBalanceConfig.GetDifficultyConfig(DifficultyLevel.Hard) : null;

            (string objName, string label, DifficultyLevel level)[] specs =
            {
                ("BtnDifficultyModalEasy", $"Dễ  —  Nhẹ nhàng (x{BattleHudPresenter.FormatScoreMultiplierText(easyCfg != null ? easyCfg.ScoreMultiplier : 0.80f)} điểm)", DifficultyLevel.Easy),
                ("BtnDifficultyModalNormal", $"Trung bình  —  Cân bằng chuẩn mực (x{BattleHudPresenter.FormatScoreMultiplierText(normalCfg != null ? normalCfg.ScoreMultiplier : 1.00f)} điểm)", DifficultyLevel.Normal),
                ("BtnDifficultyModalHard", $"Khó  —  Địch mạnh, AI sắc bén (x{BattleHudPresenter.FormatScoreMultiplierText(hardCfg != null ? hardCfg.ScoreMultiplier : 1.50f)} điểm)", DifficultyLevel.Hard)
            };

            var modalButtons = new Button[specs.Length];
            for (int i = 0; i < specs.Length; i++)
            {
                DifficultyLevel captured = specs[i].level;
                Button btn = _view.CreateRuntimeActionButton(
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
                modalButtons[i] = btn;
            }

            _view.DifficultyModalButtonsArray = modalButtons;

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

            Button btnClose = _view.CreateRuntimeActionButton(
                footerGo.transform,
                "BtnCloseDifficultyModal",
                "Đóng",
                UiSpriteKind.ButtonStandard,
                fontSize: 19,
                preferredWidth: 220f,
                preferredHeight: 50f,
                siblingIndex: 0);
            btnClose.onClick.AddListener(TriggerCloseDifficultyModal);

            _view.DifficultyModalPanel = overlay;
            overlay.SetActive(false);
        }

        private void UpdateMainMenuDifficultyButtonLabel()
        {
            if (_view.MainMenuDifficultyButton == null)
            {
                return;
            }

            Text txt = _view.MainMenuDifficultyButton.GetComponentInChildren<Text>(includeInactive: true);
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

            HudView.ApplySlicedUiSprite(frameImg, _view.ResolveBorderFrameSprite());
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
                    HudView.ApplySlicedUiSprite(bg, _view.ResolveUiSprite(isSelected ? UiSpriteKind.ButtonBronze : UiSpriteKind.ButtonStandard));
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
                    txt.color = isSelected ? new Color(1.0f, 0.94f, 0.56f, 1.0f) : HudView.ColMedievalCreamText;
                    txt.fontStyle = isSelected ? FontStyle.Bold : FontStyle.Normal;
                }
            }
        }

        private void BindSettingsDynamicListeners()
        {
            if (_settingsListenersBound)
            {
                return;
            }

            if (_view.SettingsBgmSlider != null)
            {
                _view.SettingsBgmSlider.onValueChanged.RemoveListener(TriggerSettingsBgmSliderChanged);
                _view.SettingsBgmSlider.onValueChanged.AddListener(TriggerSettingsBgmSliderChanged);
            }

            if (_view.SettingsSfxSlider != null)
            {
                _view.SettingsSfxSlider.onValueChanged.RemoveListener(TriggerSettingsSfxSliderChanged);
                _view.SettingsSfxSlider.onValueChanged.AddListener(TriggerSettingsSfxSliderChanged);
            }

            if (_view.UnlockCodeInputField != null)
            {
                _view.UnlockCodeInputField.onSubmit.RemoveListener(HandleSettingsUnlockCodeSubmit);
                _view.UnlockCodeInputField.onSubmit.AddListener(HandleSettingsUnlockCodeSubmit);
            }

            _settingsListenersBound = true;
        }

        private void HandleSettingsUnlockCodeSubmit(string _)
        {
            TriggerSubmitUnlockCode();
        }

        private void EnsurePlayerNameModalReady()
        {
            if (_view.PlayerNameModalPanel != null)
            {
                EnsurePlayerNameModalChildRefsBound();
                BindPlayerNameDynamicListeners();
                return;
            }

            Transform canvasParent = _view.ResolveCanvasParent();
            if (canvasParent == null)
            {
                return;
            }

            Transform existing = canvasParent.Find("PlayerNameModalPanel");
            if (existing != null)
            {
                _view.PlayerNameModalPanel = existing.gameObject;
                EnsurePlayerNameModalChildRefsBound();
                BindPlayerNameDynamicListeners();
                return;
            }

            BuildRuntimePlayerNameModal(canvasParent);
            BindPlayerNameDynamicListeners();
        }

        private void EnsurePlayerNameModalChildRefsBound()
        {
            if (_view.PlayerNameModalPanel == null)
            {
                return;
            }

            Transform card = _view.PlayerNameModalPanel.transform.Find("PlayerNameCard");
            if (card == null)
            {
                return;
            }

            if (_view.PlayerNameInputField == null) _view.PlayerNameInputField = card.Find("PlayerNameInputField")?.GetComponent<InputField>();
            if (_view.PlayerNameValidationText == null) _view.PlayerNameValidationText = card.Find("PlayerNameValidationText")?.GetComponent<Text>();
            if (_view.PlayerNameConfirmButton == null) _view.PlayerNameConfirmButton = card.Find("PlayerNameFooterRow/BtnConfirmPlayerName")?.GetComponent<Button>();
        }

        private void BindPlayerNameDynamicListeners()
        {
            if (_playerNameListenersBound || _view.PlayerNameInputField == null)
            {
                return;
            }

            _view.PlayerNameInputField.onValueChanged.RemoveListener(ValidatePlayerNameInputLive);
            _view.PlayerNameInputField.onValueChanged.AddListener(ValidatePlayerNameInputLive);
            _playerNameListenersBound = true;
        }

        private void BuildRuntimeSettingsModal(Transform canvasParent)
        {
            var overlay = new GameObject("SettingsPanel", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(canvasParent, worldPositionStays: false);
            _view.PlaceOverlayBelowHelpAndNotif(overlay.transform, canvasParent);

            RectTransform overlayRt = overlay.GetComponent<RectTransform>();
            overlayRt.anchorMin = Vector2.zero;
            overlayRt.anchorMax = Vector2.one;
            overlayRt.offsetMin = Vector2.zero;
            overlayRt.offsetMax = Vector2.zero;

            Image backdrop = overlay.GetComponent<Image>();
            backdrop.sprite = _view.ResolveUiSprite(UiSpriteKind.BackdropVignette);
            backdrop.type = Image.Type.Simple;
            backdrop.color = new Color(0.62f, 0.54f, 0.46f, 0.88f);
            backdrop.raycastTarget = true;
            _view.ApplyBackdropTheme(overlay, isOverlay: true);

            var card = new GameObject("SettingsCard", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            card.transform.SetParent(overlay.transform, worldPositionStays: false);
            RectTransform cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(760f, 640f);
            Image cardBg = card.GetComponent<Image>();
            HudView.ApplySlicedUiSprite(cardBg, _view.ResolveUiSprite(UiSpriteKind.PanelCard));
            cardBg.color = new Color(1.0f, 1.0f, 1.0f, 0.98f);

            VerticalLayoutGroup cardVlg = card.GetComponent<VerticalLayoutGroup>();
            cardVlg.spacing = 14f;
            cardVlg.padding = new RectOffset(40, 40, 28, 28);
            cardVlg.childAlignment = TextAnchor.UpperCenter;
            cardVlg.childControlWidth = true;
            cardVlg.childControlHeight = true;
            cardVlg.childForceExpandWidth = true;
            cardVlg.childForceExpandHeight = false;

            _view.CreateRuntimeText("SettingsTitle", card.transform, "CÀI ĐẶT HỆ THỐNG", 32, FontStyle.Bold, new Color(0.95f, 0.80f, 0.44f, 1.0f), TextAnchor.MiddleCenter, 44f);

            BuildRuntimeVolumeSliderBox(card.transform, "BgmVolumeBox", "BgmHeaderRow", "BgmSlider", "BgmValueText", "Âm lượng Nhạc nền (BGM)", out Slider bgmSlider, out Text bgmValueText);
            _view.SettingsBgmSlider = bgmSlider;
            _view.SettingsBgmValueText = bgmValueText;

            BuildRuntimeVolumeSliderBox(card.transform, "SfxVolumeBox", "SfxHeaderRow", "SfxSlider", "SfxValueText", "Âm lượng Hiệu ứng âm thanh (SFX)", out Slider sfxSlider, out Text sfxValueText);
            _view.SettingsSfxSlider = sfxSlider;
            _view.SettingsSfxValueText = sfxValueText;

            cardRt.sizeDelta = new Vector2(820f, 820f);
            BuildRuntimeDifficultyBox(card.transform, card.transform.childCount);

            var codeBox = new GameObject("UnlockCodeBox", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            codeBox.transform.SetParent(card.transform, worldPositionStays: false);
            HudView.ApplySlicedUiSprite(codeBox.GetComponent<Image>(), _view.ResolveUiSprite(UiSpriteKind.SubPanel));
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

            _view.CreateRuntimeText("UnlockCodeTitle", codeBox.transform, "MÃ MỞ KHÓA TOÀN BỘ MÀN CHƠI", 19, FontStyle.Bold, new Color(0.95f, 0.80f, 0.44f, 1.0f), TextAnchor.MiddleLeft, 26f);
            _view.SettingsUnlockStatusText = _view.CreateRuntimeText("UnlockStatusText", codeBox.transform, "Trạng thái tiến trình: Đang mở khóa Màn 1..1/7", 16, FontStyle.Normal, new Color(0.88f, 0.82f, 0.70f, 1.0f), TextAnchor.MiddleLeft, 24f);

            var inputRow = new GameObject("UnlockCodeInputRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            inputRow.transform.SetParent(codeBox.transform, worldPositionStays: false);
            inputRow.GetComponent<LayoutElement>().preferredHeight = 50f;
            HorizontalLayoutGroup rowHlg = inputRow.GetComponent<HorizontalLayoutGroup>();
            rowHlg.spacing = 12f;
            rowHlg.childControlWidth = true;
            rowHlg.childControlHeight = true;
            rowHlg.childForceExpandWidth = false;
            rowHlg.childForceExpandHeight = true;

            InputField unlockInput = BuildRuntimeInputField("UnlockCodeInputField", inputRow.transform, "Nhập mã mở khóa chiến dịch...", 20);
            unlockInput.GetComponent<LayoutElement>().flexibleWidth = 1f;
            _view.UnlockCodeInputField = unlockInput;

            Button unlockConfirmBtn = _view.CreateRuntimeActionButton(
                inputRow.transform,
                "BtnConfirmUnlockCode",
                "Xác nhận mã",
                UiSpriteKind.ButtonBronze,
                fontSize: 18,
                preferredWidth: 168f,
                preferredHeight: 48f,
                siblingIndex: 1);
            unlockConfirmBtn.onClick.AddListener(TriggerSubmitUnlockCode);
            _view.UnlockCodeConfirmButton = unlockConfirmBtn;

            _view.UnlockCodeFeedbackText = _view.CreateRuntimeText("UnlockCodeFeedbackText", codeBox.transform, string.Empty, 16, FontStyle.Bold, new Color(0.60f, 0.94f, 0.68f, 1.0f), TextAnchor.MiddleLeft, 26f);

            Button btnClose = _view.CreateRuntimeActionButton(
                card.transform,
                "BtnCloseSettings",
                "Đóng Cài đặt",
                UiSpriteKind.ButtonStandard,
                fontSize: 21,
                preferredWidth: 0f,
                preferredHeight: 56f,
                siblingIndex: card.transform.childCount);
            btnClose.onClick.AddListener(TriggerCloseSettings);

            _view.SettingsModalPanel = overlay;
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
            HudView.ApplySlicedUiSprite(box.GetComponent<Image>(), _view.ResolveUiSprite(UiSpriteKind.SubPanel));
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

            Text lbl = _view.CreateRuntimeText("Label", headerRow.transform, labelText, 19, FontStyle.Bold, new Color(0.96f, 0.93f, 0.86f, 1.0f), TextAnchor.MiddleLeft, 28f);
            lbl.GetComponent<LayoutElement>().flexibleWidth = 1f;

            valueText = _view.CreateRuntimeText(valueTextName, headerRow.transform, "100%", 19, FontStyle.Bold, new Color(0.95f, 0.80f, 0.44f, 1.0f), TextAnchor.MiddleRight, 28f);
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
            HudView.ApplySlicedUiSprite(hImg, _view.ResolveUiSprite(UiSpriteKind.ButtonBronze));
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
            HudView.ApplySlicedUiSprite(bg, _view.ResolveUiSprite(UiSpriteKind.SubPanel));
            bg.color = new Color(0.18f, 0.14f, 0.11f, 0.98f);
            LayoutElement le = inputGo.GetComponent<LayoutElement>();
            le.preferredHeight = 50f;
            le.minHeight = 50f;

            Text ph = _view.CreateRuntimeStretchedText(
                "Placeholder",
                inputGo.transform,
                placeholderText,
                18,
                FontStyle.Italic,
                new Color(0.65f, 0.59f, 0.51f, 0.85f),
                TextAnchor.MiddleLeft,
                16f,
                6f);

            Text txt = _view.CreateRuntimeStretchedText(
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
            _view.PlaceOverlayBelowHelpAndNotif(overlay.transform, canvasParent);

            RectTransform overlayRt = overlay.GetComponent<RectTransform>();
            overlayRt.anchorMin = Vector2.zero;
            overlayRt.anchorMax = Vector2.one;
            overlayRt.offsetMin = Vector2.zero;
            overlayRt.offsetMax = Vector2.zero;

            Image backdrop = overlay.GetComponent<Image>();
            backdrop.sprite = _view.ResolveUiSprite(UiSpriteKind.BackdropVignette);
            backdrop.type = Image.Type.Simple;
            backdrop.color = new Color(0.62f, 0.54f, 0.46f, 0.88f);
            backdrop.raycastTarget = true;
            _view.ApplyBackdropTheme(overlay, isOverlay: true);

            var card = new GameObject("PlayerNameCard", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            card.transform.SetParent(overlay.transform, worldPositionStays: false);
            RectTransform cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(650f, 360f);
            Image cardBg = card.GetComponent<Image>();
            HudView.ApplySlicedUiSprite(cardBg, _view.ResolveUiSprite(UiSpriteKind.PanelCard));
            cardBg.color = new Color(1.0f, 1.0f, 1.0f, 0.98f);

            VerticalLayoutGroup vlg = card.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 14f;
            vlg.padding = new RectOffset(40, 40, 28, 28);
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            _view.CreateRuntimeText("PlayerNameTitle", card.transform, "CHIẾN DỊCH MỚI", 30, FontStyle.Bold, new Color(0.95f, 0.80f, 0.44f, 1.0f), TextAnchor.MiddleCenter, 40f);
            _view.CreateRuntimeText("PlayerNamePromptText", card.transform, "Tên của ngài là:", 22, FontStyle.Bold, new Color(0.97f, 0.94f, 0.87f, 1.0f), TextAnchor.MiddleLeft, 32f);

            _view.PlayerNameInputField = BuildRuntimeInputField("PlayerNameInputField", card.transform, "Nhập tên chỉ huy (1–20 ký tự)...", 28);
            _view.PlayerNameValidationText = _view.CreateRuntimeText("PlayerNameValidationText", card.transform, "Nhập từ 1 đến 20 ký tự (tự động cắt khoảng trắng đầu/cuối).", 16, FontStyle.Normal, new Color(0.84f, 0.78f, 0.68f, 1.0f), TextAnchor.MiddleLeft, 28f);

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

            Button confirmBtn = _view.CreateRuntimeActionButton(
                footerRow.transform,
                "BtnConfirmPlayerName",
                "Bắt đầu Chiến dịch",
                UiSpriteKind.ButtonPrimary,
                fontSize: 21,
                preferredWidth: 0f,
                preferredHeight: 56f,
                siblingIndex: 0);
            confirmBtn.onClick.AddListener(TriggerConfirmPlayerName);
            _view.PlayerNameConfirmButton = confirmBtn;

            Button btnCancel = _view.CreateRuntimeActionButton(
                footerRow.transform,
                "BtnCancelPlayerName",
                "Hủy",
                UiSpriteKind.ButtonStandard,
                fontSize: 21,
                preferredWidth: 0f,
                preferredHeight: 56f,
                siblingIndex: 1);
            btnCancel.onClick.AddListener(TriggerCancelPlayerName);

            _view.PlayerNameModalPanel = overlay;
            overlay.SetActive(false);
        }
    }
}
