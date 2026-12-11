using System;
using HexStrategy.Core.Entities;
using UnityEngine;
using UnityEngine.UI;

namespace HexStrategy.App.View.Presenters
{
    /// <summary>
    /// Presents the Main Menu screen, heraldic game logo, continue-level CTA,
    /// audio mute buttons across screens, and the startup configuration/storage error overlay.
    /// </summary>
    public sealed class MainMenuPresenter
    {
        private readonly HudView _view;

        private bool _hasSavedBattle;
        private int _mainMenuUnlockedLevelIndex = 1;
        private bool _lastBgmMuted;
        private bool _lastSfxMuted;
        private GameObject _startupErrorPanel;
        private Text _startupErrorBodyText;
        private string _lastStartupErrorMessage = string.Empty;

        public MainMenuPresenter(HudView view)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
        }

        public int UnlockedLevelIndex => _mainMenuUnlockedLevelIndex;
        public string LastStartupErrorMessage => _lastStartupErrorMessage;
        public bool HasSavedBattle => _hasSavedBattle;

        public void ShowMainMenu(bool hasSavedBattle)
        {
            _hasSavedBattle = hasSavedBattle;
            _view.HideSaveLoadModal();
            _view.HideSettingsModal();
            _view.HideDifficultyModal();
            _view.HidePlayerNameModal();
            _view.HideSkillDetailTooltip();
            _view.ShowAiActionBanner(null);
            _view.SetScreen(AppScreenState.MainMenu);
            HideLegacyMainMenuSubtitle();
            EnsureMainMenuSettingsButtonBound();
            EnsureMainMenuLogoAndContinueButtonBound();
            _view.SettingsPresenter.EnsureMainMenuDifficultyButtonBound();
            _view.SettingsPresenter.RefreshDifficultySelectionVisuals();
            RefreshMainMenuContinueLabels();
            RefreshAudioButtonStates(_lastBgmMuted, _lastSfxMuted);
            if (_view.ContinueButton != null)
            {
                _view.ContinueButton.interactable = true;
            }
        }

        public void SetMainMenuContinueLevel(int unlockedLevelIndex)
        {
            _mainMenuUnlockedLevelIndex = Mathf.Clamp(unlockedLevelIndex, CampaignProfile.MinLevelIndex, CampaignProfile.MaxLevelIndex);
            _view.SettingsPresenter.SyncUnlockedLevelIndex(_mainMenuUnlockedLevelIndex);
            EnsureMainMenuLogoAndContinueButtonBound();
            RefreshMainMenuContinueLabels();
        }

        public void RefreshMainMenuContinueLabels()
        {
            if (_view.ContinueCampaignButton != null)
            {
                Text continueCampaignTxt = _view.ContinueCampaignButton.GetComponentInChildren<Text>();
                if (continueCampaignTxt != null)
                {
                    continueCampaignTxt.text = $"Tiếp tục (Màn {_mainMenuUnlockedLevelIndex})";
                }
            }

            if (_view.ContinueButton != null)
            {
                Text loadTxt = _view.ContinueButton.GetComponentInChildren<Text>();
                if (loadTxt != null)
                {
                    loadTxt.text = "Tải trận đã lưu (5 ô lưu)";
                }
            }
        }

        public void RefreshAudioButtonStates() => RefreshAudioButtonStates(_lastBgmMuted, _lastSfxMuted);

        public void RefreshAudioButtonStates(bool isBgmMuted, bool isSfxMuted)
        {
            _lastBgmMuted = isBgmMuted;
            _lastSfxMuted = isSfxMuted;
            EnsureAudioButtonsBound();

            bool allMuted = isBgmMuted && isSfxMuted;
            bool partialMuted = isBgmMuted != isSfxMuted;

            const UiSpriteKind activeKind = UiSpriteKind.ButtonIron;
            const UiSpriteKind partialKind = UiSpriteKind.ButtonBronze;
            const UiSpriteKind mutedKind = UiSpriteKind.ButtonCrimson;

            UpdateAudioToggleButton(
                _view.BattleMuteAllButton,
                allMuted ? "Loa: TẮT" : (partialMuted ? "Loa: 1 PHẦN" : "Loa: BẬT"),
                allMuted ? mutedKind : (partialMuted ? partialKind : activeKind));

            UpdateAudioToggleButton(
                _view.MainMenuMuteButton,
                allMuted ? "Âm thanh: TẮT" : (partialMuted ? "Âm thanh: 1 PHẦN" : "Âm thanh: BẬT"),
                allMuted ? mutedKind : (partialMuted ? partialKind : activeKind));

            UpdateAudioToggleButton(
                _view.PauseToggleBgmButton,
                isBgmMuted ? "BGM: TẮT" : "BGM: BẬT",
                isBgmMuted ? mutedKind : activeKind);

            UpdateAudioToggleButton(
                _view.PauseToggleSfxButton,
                isSfxMuted ? "SFX: TẮT" : "SFX: BẬT",
                isSfxMuted ? mutedKind : activeKind);
        }

        public void ShowStartupError(string message)
        {
            _lastStartupErrorMessage = string.IsNullOrWhiteSpace(message)
                ? "Không thể nạp dữ liệu khởi động trò chơi. Vui lòng kiểm tra lại tệp cấu hình và thử lại."
                : message;

            _view.ShowAiActionBanner(null);
            _view.HideCombatPreview();
            _view.ForceCloseHelpOverlay();
            _view.BattlePresenter.ResetNotificationTimer();
            HudView.SetActiveSafe(_view.NotificationPanel, false);

            EnsureStartupErrorOverlayCreated();
            if (_startupErrorBodyText != null)
            {
                _startupErrorBodyText.text = _lastStartupErrorMessage;
            }

            _view.SetScreen(AppScreenState.StartupError);
        }

        public void HideStartupError()
        {
            _lastStartupErrorMessage = string.Empty;
            HudView.SetActiveSafe(_startupErrorPanel, false);
        }

        public GameObject StartupErrorPanel => _startupErrorPanel;

        private void HideLegacyMainMenuSubtitle()
        {
            if (_view.MainMenuPanel == null)
            {
                return;
            }

            Transform subtitle = _view.MainMenuPanel.transform.Find("MenuCard/SubtitleText");
            if (subtitle != null && subtitle.gameObject.activeSelf)
            {
                subtitle.gameObject.SetActive(false);
            }
        }

        private void EnsureMainMenuLogoAndContinueButtonBound()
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

            if (_view.MainMenuLogoImage == null)
            {
                Transform existingLogo = menuCard.Find("MainMenuLogo");
                if (existingLogo != null)
                {
                    _view.MainMenuLogoImage = existingLogo.GetComponent<Image>();
                }
                else
                {
                    var logoGo = new GameObject("MainMenuLogo", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                    logoGo.transform.SetParent(menuCard, worldPositionStays: false);
                    logoGo.transform.SetSiblingIndex(0);
                    LayoutElement logoLe = logoGo.GetComponent<LayoutElement>();
                    logoLe.preferredHeight = 116f;
                    logoLe.minHeight = 96f;
                    logoLe.flexibleHeight = 0f;
                    Image logoImg = logoGo.GetComponent<Image>();
                    logoImg.preserveAspect = true;
                    logoImg.raycastTarget = false;
                    _view.MainMenuLogoImage = logoImg;

                    RectTransform cardRt = menuCard.GetComponent<RectTransform>();
                    if (cardRt != null && cardRt.sizeDelta.y < 760f)
                    {
                        cardRt.sizeDelta = new Vector2(cardRt.sizeDelta.x, 760f);
                    }
                }
            }

            if (_view.MainMenuLogoImage != null && _view.MainMenuLogoImage.sprite == null)
            {
                _view.MainMenuLogoImage.sprite = _view.ResolveGameLogoSprite();
                _view.MainMenuLogoImage.preserveAspect = true;
                _view.MainMenuLogoImage.color = Color.white;
            }

            if (_view.ContinueCampaignButton == null)
            {
                Transform existingBtn = menuCard.Find("BtnContinueCampaign");
                if (existingBtn != null)
                {
                    _view.ContinueCampaignButton = existingBtn.GetComponent<Button>();
                }
                else
                {
                    Transform btnNew = menuCard.Find("BtnNewCampaign");
                    int insertIdx = btnNew != null ? btnNew.GetSiblingIndex() + 1 : 2;
                    Button btn = _view.CreateRuntimeActionButton(
                        menuCard,
                        "BtnContinueCampaign",
                        $"Tiếp tục (Màn {_mainMenuUnlockedLevelIndex})",
                        UiSpriteKind.ButtonBronze,
                        fontSize: 23,
                        preferredWidth: 0f,
                        preferredHeight: 60f,
                        siblingIndex: insertIdx);
                    btn.onClick.AddListener(_view.TriggerContinueCampaign);
                    _view.ContinueCampaignButton = btn;

                    RectTransform cardRt = menuCard.GetComponent<RectTransform>();
                    if (cardRt != null && cardRt.sizeDelta.y < 780f)
                    {
                        cardRt.sizeDelta = new Vector2(cardRt.sizeDelta.x, 780f);
                    }
                }
            }
        }

        private void EnsureMainMenuSettingsButtonBound()
        {
            if (_view.MainMenuSettingsButton != null || _view.MainMenuPanel == null)
            {
                return;
            }

            Transform utilityRow = _view.MainMenuPanel.transform.Find("MenuCard/MainMenuUtilityRow");
            if (utilityRow == null)
            {
                return;
            }

            Transform existing = utilityRow.Find("BtnMainMenuSettings");
            if (existing != null)
            {
                _view.MainMenuSettingsButton = existing.GetComponent<Button>();
                return;
            }

            Button btn = _view.CreateRuntimeActionButton(
                utilityRow,
                "BtnMainMenuSettings",
                "Cài đặt",
                UiSpriteKind.ButtonBronze,
                fontSize: 20,
                preferredWidth: 0f,
                preferredHeight: 58f,
                siblingIndex: 0);
            btn.onClick.AddListener(_view.TriggerOpenSettings);
            _view.MainMenuSettingsButton = btn;
        }

        private void EnsureAudioButtonsBound()
        {
            if (_view.BattleMuteAllButton == null && _view.BattleHudPanel != null)
            {
                Transform tf = _view.BattleHudPanel.transform.Find("TopBar/BtnMuteAudio");
                if (tf != null) _view.BattleMuteAllButton = tf.GetComponent<Button>();
            }

            if (_view.PauseToggleBgmButton == null && _view.PauseOverlayPanel != null)
            {
                Transform tf = _view.PauseOverlayPanel.transform.Find("PauseCard/AudioMuteRow/BtnToggleBgmMute");
                if (tf != null) _view.PauseToggleBgmButton = tf.GetComponent<Button>();
            }

            if (_view.PauseToggleSfxButton == null && _view.PauseOverlayPanel != null)
            {
                Transform tf = _view.PauseOverlayPanel.transform.Find("PauseCard/AudioMuteRow/BtnToggleSfxMute");
                if (tf != null) _view.PauseToggleSfxButton = tf.GetComponent<Button>();
            }

            if (_view.MainMenuMuteButton == null && _view.MainMenuPanel != null)
            {
                Transform tf = _view.MainMenuPanel.transform.Find("MenuCard/MainMenuUtilityRow/BtnMainMenuAudio");
                if (tf != null) _view.MainMenuMuteButton = tf.GetComponent<Button>();
            }
        }

        private void UpdateAudioToggleButton(Button button, string labelText, UiSpriteKind spriteKind)
        {
            if (button == null)
            {
                return;
            }

            Text txt = button.GetComponentInChildren<Text>();
            if (txt != null)
            {
                txt.text = labelText;
                txt.color = HudView.ColMedievalCreamText;
            }

            Image img = button.GetComponent<Image>();
            if (img != null)
            {
                HudView.ApplySlicedUiSprite(img, _view.ResolveUiSprite(spriteKind));
                img.color = Color.white;
            }
        }

        private void EnsureStartupErrorOverlayCreated()
        {
            if (_startupErrorPanel != null)
            {
                return;
            }

            Transform canvasParent = _view.ResolveCanvasParent();
            if (canvasParent == null)
            {
                return;
            }

            var overlay = new GameObject("StartupErrorPanel", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(canvasParent, worldPositionStays: false);
            overlay.transform.SetAsLastSibling();
            RectTransform overlayRt = overlay.GetComponent<RectTransform>();
            overlayRt.anchorMin = Vector2.zero;
            overlayRt.anchorMax = Vector2.one;
            overlayRt.offsetMin = Vector2.zero;
            overlayRt.offsetMax = Vector2.zero;
            Image backdrop = overlay.GetComponent<Image>();
            backdrop.color = new Color(0.54f, 0.44f, 0.38f, 0.94f);
            backdrop.raycastTarget = true;
            _view.ApplyBackdropTheme(overlay, isOverlay: true);

            var card = new GameObject("StartupErrorCard", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            card.transform.SetParent(overlay.transform, worldPositionStays: false);
            RectTransform cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(760f, 340f);
            Image cardBg = card.GetComponent<Image>();
            cardBg.color = new Color(0.86f, 0.62f, 0.58f, 0.98f);
            HudView.ApplySlicedUiSprite(cardBg, _view.ResolveUiSprite(UiSpriteKind.PanelCard));

            VerticalLayoutGroup vlg = card.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(36, 36, 28, 28);
            vlg.spacing = 18f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            _view.CreateRuntimeText(
                "Title",
                card.transform,
                "LỖI DỮ LIỆU KHỞI ĐỘNG",
                30,
                FontStyle.Bold,
                new Color(1.0f, 0.78f, 0.42f, 1.0f),
                TextAnchor.MiddleCenter,
                preferredHeight: 44f);

            _startupErrorBodyText = _view.CreateRuntimeText(
                "Message",
                card.transform,
                _lastStartupErrorMessage,
                21,
                FontStyle.Normal,
                new Color(0.97f, 0.94f, 0.88f, 1.0f),
                TextAnchor.MiddleCenter,
                preferredHeight: 132f);

            var btnRow = new GameObject("ButtonRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            btnRow.transform.SetParent(card.transform, worldPositionStays: false);
            btnRow.GetComponent<LayoutElement>().preferredHeight = 56f;
            HorizontalLayoutGroup hlg = btnRow.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 24f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            Button retryBtn = _view.CreateRuntimeActionButton(
                btnRow.transform,
                "BtnRetryBootstrap",
                "THỬ NẠP LẠI",
                UiSpriteKind.ButtonPrimary,
                fontSize: 20,
                preferredWidth: 0f,
                preferredHeight: 54f,
                siblingIndex: 0);
            retryBtn.onClick.AddListener(_view.TriggerRetryBootstrap);

            Button exitBtn = _view.CreateRuntimeActionButton(
                btnRow.transform,
                "BtnExitOnStartupError",
                "THOÁT GAME",
                UiSpriteKind.ButtonCrimson,
                fontSize: 20,
                preferredWidth: 0f,
                preferredHeight: 54f,
                siblingIndex: 1);
            exitBtn.onClick.AddListener(_view.TriggerExitGame);

            _startupErrorPanel = overlay;
        }
    }
}
