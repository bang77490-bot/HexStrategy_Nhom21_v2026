using System;
using System.Collections.Generic;
using System.Text;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Interfaces;
using HexStrategy.Data;
using UnityEngine;
using UnityEngine.UI;

namespace HexStrategy.App.View
{
    public enum AppScreenState
    {
        MainMenu = 0,
        SquadPrep = 1,
        Battle = 2,
        Paused = 3,
        Result = 4,
        HighScores = 5,
        StartupError = 6
    }

    /// <summary>
    /// Thin HUD & Menu UI Adapter implementing IGameObserver.
    /// Displays Main Menu, Squad Prep (7-level selector with red active border, enemy formation preview,
    /// visual unit logo roster queue, fixed slot selection), Battle HUD with skill icons,
    /// Combat Preview, live AI action status banner, Pause Menu, Result Overlay, High Scores, and Help Reference.
    /// Contains ZERO domain logic.
    /// </summary>
    public sealed partial class HudView : MonoBehaviour, IGameObserver
    {
        private const string SquadPrepDeploymentPrompt =
            "Ấn vào quân để sắp xếp đội hình (giới hạn 2 hàng đầu), sau đó nhấn BẮT ĐẦU TRẬN [Enter]!";

        private static readonly Color ColLevelSelectedBorder = new Color(0.92f, 0.22f, 0.20f, 1.0f);
        private static readonly Color ColLevelSelectedBg = Color.white;
        private static readonly Color ColLevelNormalBg = Color.white;

        // Distinct medieval Victory (radiant gold + royal emerald) vs Defeat (deep crimson + somber ash) palettes
        private static readonly Color ColVictoryTitle = new Color(1.0f, 0.87f, 0.34f, 1.0f);
        private static readonly Color ColVictoryTitleOutline = new Color(0.24f, 0.15f, 0.03f, 0.96f);
        private static readonly Color ColVictoryTitleShadow = new Color(0.04f, 0.10f, 0.07f, 0.86f);
        private static readonly Color ColVictorySubtitle = new Color(0.62f, 0.94f, 0.76f, 1.0f);
        private static readonly Color ColVictoryBannerBg = new Color(0.13f, 0.30f, 0.23f, 0.96f);
        private static readonly Color ColVictoryBannerBorder = new Color(0.98f, 0.82f, 0.34f, 0.96f);
        private static readonly Color ColVictoryDivider = new Color(0.96f, 0.80f, 0.36f, 0.92f);
        private static readonly Color ColVictoryCardBg = new Color(1.0f, 0.98f, 0.92f, 0.98f);
        private static readonly Color ColVictorySummaryText = new Color(0.98f, 0.953f, 0.878f, 1.0f);

        private static readonly Color ColDefeatTitle = new Color(0.88f, 0.26f, 0.24f, 1.0f);
        private static readonly Color ColDefeatTitleOutline = new Color(0.14f, 0.04f, 0.05f, 0.96f);
        private static readonly Color ColDefeatTitleShadow = new Color(0.04f, 0.03f, 0.03f, 0.90f);
        private static readonly Color ColDefeatSubtitle = new Color(0.75f, 0.70f, 0.70f, 1.0f);
        private static readonly Color ColDefeatBannerBg = new Color(0.24f, 0.11f, 0.12f, 0.96f);
        private static readonly Color ColDefeatBannerBorder = new Color(0.68f, 0.24f, 0.24f, 0.88f);
        private static readonly Color ColDefeatDivider = new Color(0.62f, 0.25f, 0.25f, 0.84f);
        private static readonly Color ColDefeatCardBg = new Color(0.78f, 0.68f, 0.66f, 0.98f);
        private static readonly Color ColDefeatSummaryText = new Color(0.84f, 0.80f, 0.80f, 1.0f);

        [Header("Top-Level Panels (Optional Inspector Bindings)")]
        [SerializeField] private GameObject _mainMenuPanel;
        [SerializeField] private GameObject _squadPrepPanel;
        [SerializeField] private GameObject _battleHudPanel;
        [SerializeField] private GameObject _pauseOverlayPanel;
        [SerializeField] private GameObject _resultOverlayPanel;
        [SerializeField] private GameObject _highScoresPanel;
        [SerializeField] private GameObject _helpReferencePanel;
        [SerializeField] private GameObject _combatPreviewPanel;
        [SerializeField] private GameObject _notificationPanel;

        [Header("Text & Button Outputs (Optional Inspector Bindings)")]
        [SerializeField] private Text _turnHeaderText;
        [SerializeField] private Text _objectiveText;
        [SerializeField] private Text _selectedUnitText;
        [SerializeField] private GameObject _selectedUnitMpBadgeRoot;
        [SerializeField] private Text _selectedUnitMpText;
        [SerializeField] private Image _selectedUnitMpFill;
        [SerializeField] private Text _combatPreviewText;
        [SerializeField] private Text _resultTitleText;
        [SerializeField] private Text _resultSubtitleText;
        [SerializeField] private Image _resultBannerBackground;
        [SerializeField] private Image _resultBannerBorder;
        [SerializeField] private Image _resultDividerImage;
        [SerializeField] private Text _resultSummaryText;
        [SerializeField] private Text _highScoresText;
        [SerializeField] private Button[] _highScoreTabButtons;
        [SerializeField] private Text _squadPrepSummaryText;
        [SerializeField] private Text _notificationText;
        [SerializeField] private Button _continueCampaignButton;
        [SerializeField] private Button _continueButton;
        [SerializeField] private Image _mainMenuLogoImage;
        [SerializeField] private Button _replaySquadTutorialButton;
        [SerializeField] private Button _replayBattleTutorialButton;
        [SerializeField] private Button _nextLevelButton;
        [SerializeField] private Button _skill1Button;
        [SerializeField] private Button _skill2Button;
        [SerializeField] private Button _tacticalSkill1Button;
        [SerializeField] private Button _tacticalSkill2Button;
        [SerializeField] private Image _skill2ReadyGlow;
        [SerializeField] private Image _tacticalSkill1ReadyGlow;
        [SerializeField] private Image _tacticalSkill2ReadyGlow;
        [SerializeField] private Button _endTurnButton;
        [SerializeField] private Button _battleSquadPrepButton;
        [SerializeField] private Button _pauseSquadPrepButton;
        [SerializeField] private Button _battleMuteAllButton;
        [SerializeField] private Button _pauseToggleBgmButton;
        [SerializeField] private Button _pauseToggleSfxButton;
        [SerializeField] private Button _mainMenuMuteButton;
        [SerializeField] private Button _mainMenuSettingsButton;
        [SerializeField] private Button _mainMenuDifficultyButton;
        [SerializeField] private GameObject _difficultyModalPanel;
        [SerializeField] private Button[] _difficultyModalButtons;
        [SerializeField] private Button _startBattleButton;

        [Header("Settings & Player Name Modals (Optional Inspector Bindings)")]
        [SerializeField] private GameObject _settingsModalPanel;
        [SerializeField] private Slider _settingsBgmSlider;
        [SerializeField] private Text _settingsBgmValueText;
        [SerializeField] private Slider _settingsSfxSlider;
        [SerializeField] private Text _settingsSfxValueText;
        [SerializeField] private Button[] _difficultyButtons;
        [SerializeField] private Text _difficultyDescriptionText;
        [SerializeField] private Text _settingsUnlockStatusText;
        [SerializeField] private InputField _unlockCodeInputField;
        [SerializeField] private Button _unlockCodeConfirmButton;
        [SerializeField] private Text _unlockCodeFeedbackText;
        [SerializeField] private GameObject _playerNameModalPanel;
        [SerializeField] private InputField _playerNameInputField;
        [SerializeField] private Text _playerNameValidationText;
        [SerializeField] private Button _playerNameConfirmButton;

        [Header("Enhanced Squad Prep & Skill Icons (Optional Inspector Bindings)")]
        [SerializeField] private Button[] _levelButtons;
        [SerializeField] private Text _squadQueueTitleText;
        [SerializeField] private Transform _squadQueueContainer;
        [SerializeField] private Text _enemyPreviewHeaderText;
        [SerializeField] private Transform _enemyPreviewContainer;
        [SerializeField] private Image _skill1Icon;
        [SerializeField] private Image _skill2Icon;
        [SerializeField] private Image _tacticalSkill1Icon;
        [SerializeField] private Image _tacticalSkill2Icon;
        [SerializeField] private Text _skill1HealInfoText;
        [SerializeField] private Text _skill2HintText;
        [SerializeField] private GameObject _skillDetailTooltipPanel;
        [SerializeField] private RectTransform _skillDetailTooltipRect;
        [SerializeField] private Image _skillDetailTooltipIcon;
        [SerializeField] private Text _skillDetailTooltipTitleText;
        [SerializeField] private Text _skillDetailTooltipBodyText;
        [SerializeField] private Text _skillDetailTooltipStatusText;

        [Header("Notification Timing")]
        [SerializeField] private float _notificationDuration = 3.5f;

        [Header("5-Slot Save/Load Modal (Optional Inspector Bindings)")]
        [SerializeField] private GameObject _saveLoadModalPanel;
        [SerializeField] private Text _saveLoadTitleText;
        [SerializeField] private Text _saveLoadSubtitleText;
        [SerializeField] private GameObject _saveNameInputBox;
        [SerializeField] private InputField _saveNameInputField;
        [SerializeField] private Transform _saveSlotListContainer;
        [SerializeField] private Button _saveLoadConfirmButton;
        [SerializeField] private Text _saveLoadConfirmButtonText;
        [SerializeField] private Button _saveLoadCancelButton;
        [SerializeField] private Text _saveLoadCancelButtonText;

        [Header("Optional Custom Medieval UI Sprites (Để trống sẽ dùng họa tiết Trung cổ 9-slice)")]
        [SerializeField] private Sprite _customBackdropVignetteSprite;
        [SerializeField] private Sprite _customBackdropPatternSprite;
        [SerializeField] private Sprite _customBackdropFrameSprite;
        [SerializeField] private Sprite _customPanelCardSprite;
        [SerializeField] private Sprite _customSubPanelSprite;
        [SerializeField] private Sprite _customHudBarSprite;
        [SerializeField] private Sprite _customButtonStandardSprite;
        [SerializeField] private Sprite _customButtonPrimarySprite;
        [SerializeField] private Sprite _customButtonIronSprite;
        [SerializeField] private Sprite _customButtonCrimsonSprite;
        [SerializeField] private Sprite _customButtonBronzeSprite;
        [SerializeField] private Sprite _customSelectionFrameSprite;
        [SerializeField] private Sprite _customDividerLineSprite;
        [SerializeField] private Sprite _customChromeTabSprite;
        [SerializeField] private Sprite _gameLogoSprite;

        private AppScreenState _currentScreen = AppScreenState.MainMenu;
        private string _lastNotification = string.Empty;
        private float _notificationTimer;
        private float _lastNotificationDuration;
        private bool _isAiActionBannerActive;
        private bool _isHelpVisible;
        private bool _hasSavedBattle;
        private int _mainMenuUnlockedLevelIndex = 1;
        private bool _lastBgmMuted;
        private bool _lastSfxMuted;
        private int _activeMaxTurnLimit;
        private string _activeLevelTitle = string.Empty;
        private BattleSession _activeSession;
        private BalanceConfig _balanceConfig;
        private LevelDefinition _prepLevel;
        private int _prepUnlockedLevelIndex = 1;
        private string _currentPlayerName = CampaignProfile.DefaultPlayerName;
        private float _skillReadyFlashTimer;
        private bool _isSkill2RecentlyReady;
        private bool _isTactical1RecentlyReady;
        private bool _isTactical2RecentlyReady;
        private readonly List<UnitClass> _prepDraftClasses = new List<UnitClass>();

        private BattleView _visualSource;
        private ProceduralHexSpriteFactory _fallbackSprites;
        private ProceduralUiSpriteFactory _uiSprites;
        private readonly Dictionary<Button, Image> _levelSelectionBorders = new Dictionary<Button, Image>();
        private GameObject _startupErrorPanel;
        private Text _startupErrorBodyText;
        private string _lastStartupErrorMessage = string.Empty;
        private Unit _inspectedUnit;

        public event Action OnNewCampaignClicked;
        public event Action OnContinueCampaignClicked;
        public event Action OnContinueClicked;
        public event Action OnHighScoresClicked;
        public event Action OnExitGameClicked;
        public event Action<string> OnLevelSelected;
        public event Action<IReadOnlyList<SquadSlotSelection>> OnStartBattleClicked;
        public event Action OnBackToMenuClicked;
        public event Action OnReturnToSquadPrepClicked;
        public event Action OnPauseClicked;
        public event Action OnResumeClicked;
        public event Action OnSaveClicked;
        public event Action OnLoadClicked;
        public event Action OnRestartClicked;
        public event Action OnNextLevelClicked;
        public event Action OnEndTurnClicked;
        public event Action OnWaitClicked;
        public event Action OnCycleUnitClicked;
        public event Action<int> OnSkillSlotClicked;
        public event Action<int> OnTacticalSkillSlotClicked;
        public event Action OnRetryBootstrapClicked;
        public event Action OnResetHighScoresClicked;
        public event Action<string> OnResetHighScoresForLevelClicked;
        public event Action<float> OnBgmVolumeChanged;
        public event Action<float> OnSfxVolumeChanged;
        public event Action OnToggleBgmMuteClicked;
        public event Action OnToggleSfxMuteClicked;
        public event Action OnToggleAllAudioMuteClicked;
        public event Action<DifficultyLevel> OnDifficultyChanged;
        public event Action OnReplaySquadTutorialClicked;
        public event Action OnReplayBattleTutorialClicked;
        public event Action OnUiFeedbackClicked;
        public event Action<int, string> OnSaveToEmptySlotConfirmed;
        public event Action<int, string> OnSaveReplaceSlotConfirmed;
        public event Action<int> OnLoadSlotSelected;
        public event Action<int> OnDeleteSaveSlotRequested;
        public event Action OnSaveLoadModalCancelled;
        public event Action OnOpenSettingsClicked;
        public event Action OnCloseSettingsClicked;
        public event Action<string> OnUnlockCodeSubmitted;
        public event Action<string> OnPlayerNameConfirmed;
        public event Action OnPlayerNameCancelled;

        public AppScreenState CurrentScreen => _currentScreen;
        public string CurrentPlayerName => _currentPlayerName;
        internal BalanceConfig BoundBalanceConfig => _balanceConfig;
        public string LastNotification => _lastNotification;
        public string LastStartupErrorMessage => _lastStartupErrorMessage;
        public float LastNotificationDuration => _lastNotificationDuration;
        public bool IsHelpVisible => _isHelpVisible;
        public IReadOnlyList<UnitClass> PrepDraftClasses => _prepDraftClasses;
        public IReadOnlyList<Button> HighScoreTabButtons => _highScoreTabButtons ?? Array.Empty<Button>();
        public Button MainMenuDifficultyButton => _mainMenuDifficultyButton;
        public IReadOnlyList<Button> DifficultyModalButtons => _difficultyModalButtons ?? Array.Empty<Button>();

        public RectTransform UiCanvasRoot =>
            _battleHudPanel != null
                ? _battleHudPanel.transform.parent as RectTransform
                : (_squadPrepPanel != null ? _squadPrepPanel.transform.parent as RectTransform : null);
        public RectTransform BattleHudCanvasRoot => UiCanvasRoot;
        public RectTransform TopBarRect => _battleHudPanel != null ? _battleHudPanel.transform.Find("TopBar") as RectTransform : null;
        public RectTransform BottomBarRect => _battleHudPanel != null ? _battleHudPanel.transform.Find("BottomBar") as RectTransform : null;
        public RectTransform SelectedUnitMpBadgeRect =>
            _selectedUnitMpBadgeRoot != null && _selectedUnitMpBadgeRoot.activeInHierarchy
                ? _selectedUnitMpBadgeRoot.GetComponent<RectTransform>()
                : null;
        public RectTransform Skill1ButtonRect => _skill1Button != null ? _skill1Button.GetComponent<RectTransform>() : null;
        public RectTransform Skill2ButtonRect => _skill2Button != null ? _skill2Button.GetComponent<RectTransform>() : null;
        public RectTransform TacticalSkill1ButtonRect => _tacticalSkill1Button != null ? _tacticalSkill1Button.GetComponent<RectTransform>() : null;
        public RectTransform TacticalSkill2ButtonRect => _tacticalSkill2Button != null ? _tacticalSkill2Button.GetComponent<RectTransform>() : null;
        public RectTransform NotificationPanelRect => _notificationPanel != null && _notificationPanel.activeInHierarchy
            ? _notificationPanel.GetComponent<RectTransform>()
            : null;
        public RectTransform CombatPreviewPanelRect => _combatPreviewPanel != null && _combatPreviewPanel.activeInHierarchy
            ? _combatPreviewPanel.GetComponent<RectTransform>()
            : null;

        public RectTransform SquadPrepClassPickerRowRect => FindSquadPrepChildRect("SquadPrepCard/ClassPickerRow");
        public RectTransform SquadPrepFooterRowRect => FindSquadPrepChildRect("SquadPrepCard/SquadFooterRow");
        public RectTransform SquadPrepQueueBoxRect =>
            _squadQueueContainer != null
                ? (_squadQueueContainer.parent as RectTransform ?? _squadQueueContainer.GetComponent<RectTransform>())
                : FindSquadPrepChildRect("SquadPrepCard/SquadQueueBox");
        public RectTransform SquadPrepQueueSlotsContainer => _squadQueueContainer as RectTransform;
        public RectTransform SquadPrepEnemyPreviewRect =>
            _enemyPreviewContainer != null
                ? (_enemyPreviewContainer.parent as RectTransform ?? _enemyPreviewContainer.GetComponent<RectTransform>())
                : FindSquadPrepChildRect("SquadPrepCard/InfoAndEnemyRow/EnemyPreviewBox");
        public RectTransform SquadPrepStartBattleButtonRect => _startBattleButton != null ? _startBattleButton.GetComponent<RectTransform>() : null;
        public RectTransform SquadPrepAddTargetRect => FindSquadPrepChildRect("SquadPrepCard/ClassPickerRow/ClassCard_Sword/BtnAdd_Sword");
        public RectTransform SquadPrepRemoveButtonRect => FindSquadPrepChildRect("SquadPrepCard/ClassPickerRow/ClassCard_Sword/BtnRemove_Sword");

        private RectTransform FindSquadPrepChildRect(string relativePath)
        {
            if (_squadPrepPanel == null || string.IsNullOrEmpty(relativePath))
            {
                return null;
            }

            Transform tf = _squadPrepPanel.transform.Find(relativePath);
            return tf != null ? tf.GetComponent<RectTransform>() : null;
        }

        private void Awake()
        {
            _isHelpVisible = false;
            _saveLoadModalMode = SaveLoadModalMode.Hidden;
            _isSettingsModalOpen = false;
            _isDifficultyModalOpen = false;
            _isPlayerNameModalOpen = false;
            _isSkillDetailTooltipOpen = false;
            SetActiveSafe(_helpReferencePanel, false);
            SetActiveSafe(_saveLoadModalPanel, false);
            SetActiveSafe(_settingsModalPanel, false);
            SetActiveSafe(_difficultyModalPanel, false);
            SetActiveSafe(_playerNameModalPanel, false);
            SetActiveSafe(_combatPreviewPanel, false);
            SetActiveSafe(_notificationPanel, false);
            SetActiveSafe(_skillDetailTooltipPanel, false);
            ApplyMinimalistUiThemeFallback();
        }

        private void OnDestroy()
        {
            UnbindSkillRightClickHandlers();
            if (_fallbackSprites != null)
            {
                _fallbackSprites.Dispose();
                _fallbackSprites = null;
            }

            if (_uiSprites != null)
            {
                _uiSprites.Dispose();
                _uiSprites = null;
            }
        }

        private void Update()
        {
            PollSkillDetailTooltipDismiss();

            if (!_isAiActionBannerActive && _notificationTimer > 0f)
            {
                _notificationTimer -= Time.unscaledDeltaTime;
                if (_notificationTimer <= 0f && _notificationPanel != null)
                {
                    _notificationPanel.SetActive(false);
                }
            }

            if (_skillReadyFlashTimer > 0f)
            {
                _skillReadyFlashTimer = Mathf.Max(0f, _skillReadyFlashTimer - Time.unscaledDeltaTime);
            }

            UpdateSkillReadyGlowVisuals();
        }

        public void BindVisualSource(BattleView battleView)
        {
            _visualSource = battleView;
        }

        public void BindBalanceConfig(BalanceConfig balanceConfig)
        {
            _balanceConfig = balanceConfig;
            bool canAct = _inspectedUnit != null &&
                          _inspectedUnit.IsAlive &&
                          _inspectedUnit.Faction == Faction.Player &&
                          !_inspectedUnit.HasActed;
            RefreshSkill1HealSubtitle(_inspectedUnit, canAct);
        }

        public void SetPlayerName(string playerName)
        {
            _currentPlayerName = CampaignProfile.TryValidatePlayerName(playerName, out string normalized, out _)
                ? normalized
                : CampaignProfile.DefaultPlayerName;
        }

        public void ShowMainMenu(bool hasSavedBattle)
        {
            _hasSavedBattle = hasSavedBattle;
            HideSaveLoadModal();
            HideSettingsModal();
            HideDifficultyModal();
            HidePlayerNameModal();
            HideSkillDetailTooltip();
            ShowAiActionBanner(null);
            SetScreen(AppScreenState.MainMenu);
            HideLegacyMainMenuSubtitle();
            EnsureMainMenuSettingsButtonBound();
            EnsureMainMenuLogoAndContinueButtonBound();
            EnsureMainMenuDifficultyButtonBound();
            RefreshDifficultySelectionVisuals();
            RefreshMainMenuContinueLabels();
            RefreshAudioButtonStates(_lastBgmMuted, _lastSfxMuted);
            if (_continueButton != null)
            {
                _continueButton.interactable = true;
            }
        }

        public void SetMainMenuContinueLevel(int unlockedLevelIndex)
        {
            _mainMenuUnlockedLevelIndex = Mathf.Clamp(unlockedLevelIndex, CampaignProfile.MinLevelIndex, CampaignProfile.MaxLevelIndex);
            EnsureMainMenuLogoAndContinueButtonBound();
            RefreshMainMenuContinueLabels();
        }

        private void RefreshMainMenuContinueLabels()
        {
            if (_continueCampaignButton != null)
            {
                Text continueCampaignTxt = _continueCampaignButton.GetComponentInChildren<Text>();
                if (continueCampaignTxt != null)
                {
                    continueCampaignTxt.text = $"Tiếp tục (Màn {_mainMenuUnlockedLevelIndex})";
                }
            }

            if (_continueButton != null)
            {
                Text loadTxt = _continueButton.GetComponentInChildren<Text>();
                if (loadTxt != null)
                {
                    loadTxt.text = "Tải trận đã lưu (5 ô lưu)";
                }
            }
        }

        private void EnsureMainMenuLogoAndContinueButtonBound()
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

            // Ensure heraldic game logo at top of MainMenuPanel
            if (_mainMenuLogoImage == null)
            {
                Transform existingLogo = menuCard.Find("MainMenuLogo");
                if (existingLogo != null)
                {
                    _mainMenuLogoImage = existingLogo.GetComponent<Image>();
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
                    _mainMenuLogoImage = logoGo.GetComponent<Image>();
                    _mainMenuLogoImage.preserveAspect = true;
                    _mainMenuLogoImage.raycastTarget = false;

                    RectTransform cardRt = menuCard.GetComponent<RectTransform>();
                    if (cardRt != null && cardRt.sizeDelta.y < 760f)
                    {
                        cardRt.sizeDelta = new Vector2(cardRt.sizeDelta.x, 760f);
                    }
                }
            }

            if (_mainMenuLogoImage != null && _mainMenuLogoImage.sprite == null)
            {
                _mainMenuLogoImage.sprite = ResolveGameLogoSprite();
                _mainMenuLogoImage.preserveAspect = true;
                _mainMenuLogoImage.color = Color.white;
            }

            // Ensure distinct "Tiếp tục" (resume highest unlocked level) button above "Tải trận đã lưu"
            if (_continueCampaignButton == null)
            {
                Transform existingBtn = menuCard.Find("BtnContinueCampaign");
                if (existingBtn != null)
                {
                    _continueCampaignButton = existingBtn.GetComponent<Button>();
                }
                else
                {
                    Transform btnNew = menuCard.Find("BtnNewCampaign");
                    int insertIdx = btnNew != null ? btnNew.GetSiblingIndex() + 1 : 2;
                    _continueCampaignButton = CreateRuntimeActionButton(
                        menuCard,
                        "BtnContinueCampaign",
                        $"Tiếp tục (Màn {_mainMenuUnlockedLevelIndex})",
                        UiSpriteKind.ButtonBronze,
                        fontSize: 23,
                        preferredWidth: 0f,
                        preferredHeight: 60f,
                        siblingIndex: insertIdx);
                    _continueCampaignButton.onClick.AddListener(TriggerContinueCampaign);

                    RectTransform cardRt = menuCard.GetComponent<RectTransform>();
                    if (cardRt != null && cardRt.sizeDelta.y < 780f)
                    {
                        cardRt.sizeDelta = new Vector2(cardRt.sizeDelta.x, 780f);
                    }
                }
            }
        }

        public void ShowSquadPrep(LevelDefinition level, int unlockedLevelIndex, IReadOnlyList<SquadSlotSelection> currentSelections)
        {
            HideDifficultyModal();
            HideSkillDetailTooltip();
            ShowAiActionBanner(null);
            SetScreen(AppScreenState.SquadPrep);
            _prepLevel = level;
            _prepUnlockedLevelIndex = unlockedLevelIndex;
            _prepDraftClasses.Clear();

            if (currentSelections != null)
            {
                for (int i = 0; i < currentSelections.Count; i++)
                {
                    _prepDraftClasses.Add(currentSelections[i].UnitClass);
                }
            }

            EnsureSquadPrepEnhancements();
            if (_replaySquadTutorialButton != null)
            {
                _replaySquadTutorialButton.gameObject.SetActive(level != null && level.LevelIndex == 1);
            }

            RefreshSelectedLevelHighlight(level != null ? level.LevelIndex : 1);
            RefreshClassCardIcons();
            RefreshSquadPrepSummary();
            RefreshSquadQueueVisuals();
            RefreshEnemyPreviewVisuals();
        }

        public void ShowBattleHud(BattleSession session, string levelTitle)
        {
            HideSkillDetailTooltip();
            SetScreen(AppScreenState.Battle);
            _activeSession = session;
            _activeLevelTitle = levelTitle ?? string.Empty;
            EnsureBattleHudActionButtonsBound();
            EnsureSkillButtonIconsBound();
            RefreshAudioButtonStates(_lastBgmMuted, _lastSfxMuted);
            if (_replayBattleTutorialButton != null)
            {
                _replayBattleTutorialButton.gameObject.SetActive(session != null && session.LevelIndex == 1);
            }

            if (session == null)
            {
                return;
            }

            _activeMaxTurnLimit = session.MaxTurnLimit;
            UpdateTurnHeader(session.CurrentRound, session.CurrentPhase, _activeMaxTurnLimit);
            UpdateEndTurnButtonLabel(session.CurrentPhase);
            RefreshTacticalSkillButtons(session, null);
            UpdateObjectiveHeader();

            ShowSelectedUnit(null, TerrainType.Plain);
            HideCombatPreview();
        }

        private void UpdateObjectiveHeader()
        {
            if (_objectiveText == null || _activeSession == null)
            {
                return;
            }

            if (_activeSession.DefenseStructure != null)
            {
                DefenseStructure keep = _activeSession.DefenseStructure;
                string keepHp = keep.IsAlive
                    ? $"{keep.DisplayName}: HP {keep.CurrentHp}/{keep.MaxHp} (DEF {keep.Def})"
                    : $"{keep.DisplayName}: ĐÃ THẤT THỦ (0 HP)";
                _objectiveText.text = $"{_activeLevelTitle} — Bảo vệ {keepHp} | Giữ {_activeSession.TargetTurns} lượt";
            }
            else
            {
                _objectiveText.text = $"{_activeLevelTitle} — {FormatObjective(_activeSession.ObjectiveType, _activeSession.TargetTurns)}";
            }
        }

        public void SetPausedOverlay(bool paused)
        {
            if (paused)
            {
                HideSkillDetailTooltip();
                EnsurePauseOverlaySquadPrepButtonBound();
                SetScreen(AppScreenState.Paused);
                RefreshAudioButtonStates(_lastBgmMuted, _lastSfxMuted);
            }
            else if (_currentScreen == AppScreenState.Paused)
            {
                SetScreen(AppScreenState.Battle);
                RefreshAudioButtonStates(_lastBgmMuted, _lastSfxMuted);
            }
        }

        public void ClearActiveBattleState()
        {
            _activeSession = null;
            _activeLevelTitle = string.Empty;
            _activeMaxTurnLimit = 0;
            _inspectedUnit = null;
            _skillReadyFlashTimer = 0f;
            _isSkill2RecentlyReady = false;
            _isTactical1RecentlyReady = false;
            _isTactical2RecentlyReady = false;
            HideSkillDetailTooltip();
            HideSaveLoadModal();
            ShowAiActionBanner(null);
            HideCombatPreview();
            _isHelpVisible = false;
            SetActiveSafe(_helpReferencePanel, false);
            _notificationTimer = 0f;
            SetActiveSafe(_notificationPanel, false);
        }

        public void RefreshAudioButtonStates(bool isBgmMuted, bool isSfxMuted)
        {
            _lastBgmMuted = isBgmMuted;
            _lastSfxMuted = isSfxMuted;
            EnsureAudioButtonsBound();

            bool allMuted = isBgmMuted && isSfxMuted;
            bool partialMuted = isBgmMuted != isSfxMuted;

            UiSpriteKind activeKind = UiSpriteKind.ButtonIron;
            UiSpriteKind partialKind = UiSpriteKind.ButtonBronze;
            UiSpriteKind mutedKind = UiSpriteKind.ButtonCrimson;

            UpdateAudioToggleButton(
                _battleMuteAllButton,
                allMuted ? "Loa: TẮT" : (partialMuted ? "Loa: 1 PHẦN" : "Loa: BẬT"),
                allMuted ? mutedKind : (partialMuted ? partialKind : activeKind));

            UpdateAudioToggleButton(
                _mainMenuMuteButton,
                allMuted ? "Âm thanh: TẮT" : (partialMuted ? "Âm thanh: 1 PHẦN" : "Âm thanh: BẬT"),
                allMuted ? mutedKind : (partialMuted ? partialKind : activeKind));

            UpdateAudioToggleButton(
                _pauseToggleBgmButton,
                isBgmMuted ? "BGM: TẮT" : "BGM: BẬT",
                isBgmMuted ? mutedKind : activeKind);

            UpdateAudioToggleButton(
                _pauseToggleSfxButton,
                isSfxMuted ? "SFX: TẮT" : "SFX: BẬT",
                isSfxMuted ? mutedKind : activeKind);
        }

        private void EnsureAudioButtonsBound()
        {
            if (_battleMuteAllButton == null && _battleHudPanel != null)
            {
                Transform tf = _battleHudPanel.transform.Find("TopBar/BtnMuteAudio");
                if (tf != null) _battleMuteAllButton = tf.GetComponent<Button>();
            }

            if (_pauseToggleBgmButton == null && _pauseOverlayPanel != null)
            {
                Transform tf = _pauseOverlayPanel.transform.Find("PauseCard/AudioMuteRow/BtnToggleBgmMute");
                if (tf != null) _pauseToggleBgmButton = tf.GetComponent<Button>();
            }

            if (_pauseToggleSfxButton == null && _pauseOverlayPanel != null)
            {
                Transform tf = _pauseOverlayPanel.transform.Find("PauseCard/AudioMuteRow/BtnToggleSfxMute");
                if (tf != null) _pauseToggleSfxButton = tf.GetComponent<Button>();
            }

            if (_mainMenuMuteButton == null && _mainMenuPanel != null)
            {
                Transform tf = _mainMenuPanel.transform.Find("MenuCard/MainMenuUtilityRow/BtnMainMenuAudio");
                if (tf != null) _mainMenuMuteButton = tf.GetComponent<Button>();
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
                txt.color = ColMedievalCreamText;
            }

            Image img = button.GetComponent<Image>();
            if (img != null)
            {
                ApplySlicedUiSprite(img, ResolveUiSprite(spriteKind));
                img.color = Color.white;
            }
        }

        public void ShowAiActionBanner(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                bool wasActive = _isAiActionBannerActive;
                _isAiActionBannerActive = false;
                if (wasActive && _notificationTimer <= 0f && _notificationPanel != null)
                {
                    _notificationPanel.SetActive(false);
                }

                return;
            }

            _isAiActionBannerActive = true;
            _lastNotification = message;
            _notificationTimer = 0f;

            if (_notificationPanel != null)
            {
                _notificationPanel.SetActive(true);
            }

            if (_notificationText != null)
            {
                _notificationText.text = message;
                _notificationText.color = new Color(1.0f, 0.86f, 0.34f, 1f);
            }

            if (_selectedUnitText != null)
            {
                _selectedUnitText.text = $"ĐANG DIỄN RA LƯỢT ĐỊCH (AI):\n{message}";
            }

            SetSelectedUnitMpGaugeVisible(false);
        }

        public void ShowSelectedUnit(Unit unit, TerrainType currentTerrain)
        {
            if (_isSkillDetailTooltipOpen && _activeTooltipSource == SkillTooltipSource.UnitSkill2)
            {
                bool samePlayerUnit = unit != null &&
                                      _inspectedUnit != null &&
                                      string.Equals(unit.Id, _inspectedUnit.Id, StringComparison.Ordinal) &&
                                      unit.Faction == Faction.Player;
                if (!samePlayerUnit)
                {
                    HideSkillDetailTooltip();
                }
            }

            _inspectedUnit = unit;
            UpdateSkillButtons(unit);
            EnsureSelectedUnitMpGaugeBound();

            if (_selectedUnitText == null)
            {
                return;
            }

            _selectedUnitText.supportRichText = true;

            if (unit == null)
            {
                SetSelectedUnitMpGaugeVisible(false);
                if (_activeSession != null && _activeSession.CurrentPhase == TurnPhase.SquadPrep)
                {
                    _selectedUnitText.text =
                        "XẾP ĐỘI HÌNH: Ấn vào quân đồng minh rồi nhấp ô sáng xanh ngọc (giới hạn 2 hàng đầu).\n" +
                        "Nhấn BẮT ĐẦU TRẬN [Enter] khi đã hoàn tất bố trí.";
                }
                else
                {
                    _selectedUnitText.text =
                        $"Chưa chọn đơn vị (Nhấp quân đồng minh hoặc nhấn Tab)\n{BuildTerrainCostLegend()}";
                }

                return;
            }

            int maxMp = unit.GetEffectiveMovePoints();
            int remainingMp = unit.RemainingMovePoints;
            int mpAtkBonusPct = ComputeMpAttackBonusPercent(remainingMp);
            UpdateSelectedUnitMpGauge(remainingMp, maxMp);

            string mpHexColor = remainingMp <= 0
                ? "#E87A70"
                : (remainingMp < maxMp ? "#F6C756" : "#6CE6D2");
            string factionVi = unit.Faction == Faction.Player ? "Phe ta" : "Địch";

            var sb = new StringBuilder();
            sb.Append($"<b>{unit.Id}</b> [{FormatUnitClassLabel(unit.UnitClass)}] ({factionVi})  ");
            sb.Append($"HP: <b>{unit.CurrentHp}/{unit.MaxHp}</b> | ATK: {unit.Atk} | DEF: {unit.Def}\n");
            sb.Append($"<color={mpHexColor}><b>MP: {remainingMp}/{maxMp} (+{mpAtkBonusPct}% ATK)</b></color> | Tầm: {unit.MinRange}..{unit.GetEffectiveMaxRange(currentTerrain)} | Ô đứng: {FormatTerrainCompact(currentTerrain)}");

            if (unit.Skills.Count > 0)
            {
                sb.Append("\nKỹ năng: ");
                for (int i = 0; i < unit.Skills.Count; i++)
                {
                    ISkill skill = unit.Skills[i];
                    string statusText = FormatSkillStatus(skill);
                    sb.Append($"[{i + 1}] {FormatShortSkillTitle(skill.SkillType, skill.SkillId)} ({statusText})  ");
                }
            }

            if (unit.HasDamageBlock())
            {
                sb.Append($" | KHIÊN ĐỠ {unit.GetRemainingDamageBlocks()} ĐÒN");
            }
            else if (unit.IsDamageImmune())
            {
                sb.Append(" | KHIÊN BẢO HỘ (0 ST)");
            }
            else if (unit.GetTotalDamageReduction() > 0f || unit.GetTotalDefenseBonus() > 0)
            {
                sb.Append($" | Guard (+{unit.GetTotalDefenseBonus()} DEF, -{Mathf.RoundToInt(unit.GetTotalDamageReduction() * 100f)}%)");
            }

            if (unit.GetTotalAttackMultiplier() > 1.0f)
            {
                int bonusPct = Mathf.RoundToInt((unit.GetTotalAttackMultiplier() - 1.0f) * 100f);
                sb.Append($" | ATK +{bonusPct}%");
            }

            int activeMpPenalty = unit.GetActiveMovePointsPenalty();
            int pendingMpPenalty = unit.GetPendingMovePointsPenalty();
            if (activeMpPenalty > 0)
            {
                sb.Append($" | <color=#E87A70>-{activeMpPenalty} MP LƯỢT NÀY</color>");
            }
            else if (pendingMpPenalty > 0)
            {
                sb.Append($" | <color=#F2A66B>LƯỢT SAU -{pendingMpPenalty} MP</color>");
            }

            if (unit.IsEnragedPhase)
            {
                sb.Append(" | BOSS PHA 2");
            }

            _selectedUnitText.text = sb.ToString();
        }

        public void ShowDefenseStructureInfo(DefenseStructure structure, HexTile tile)
        {
            _inspectedUnit = null;
            HideSkillDetailTooltip();
            UpdateSkillButtons(null);
            EnsureSelectedUnitMpGaugeBound();
            SetSelectedUnitMpGaugeVisible(false);

            if (_selectedUnitText == null || structure == null)
            {
                return;
            }

            _selectedUnitText.supportRichText = true;
            string terrainInfo = tile != null ? FormatTerrainCompact(tile.TerrainType) : "Chốt phòng thủ";
            int remTurns = _activeSession != null
                ? Math.Max(0, _activeSession.TargetTurns - _activeSession.CurrentRound + 1)
                : 0;
            string hpHex = structure.CurrentHp <= structure.MaxHp / 4
                ? "#FF6B60"
                : (structure.CurrentHp <= structure.MaxHp / 2 ? "#F6C756" : "#6CE6A0");

            var sb = new StringBuilder();
            sb.Append($"<b>{structure.DisplayName}</b> [Thành trì Thủ thành — Đứng yên]  ");
            sb.Append($"<color={hpHex}><b>HP: {structure.CurrentHp}/{structure.MaxHp}</b></color> | DEF: <b>{structure.Def}</b>\n");
            sb.Append($"Vị trí: {terrainInfo} | Không thể di chuyển hay phản công\n");
            sb.Append(remTurns > 0
                ? $"Mục tiêu: Bảo vệ thành trì không để HP về 0 trong <b>{remTurns} lượt</b> nữa (hoặc hạ hết địch)!"
                : "Mục tiêu: Bảo vệ thành trì không để HP giảm về 0!");

            _selectedUnitText.text = sb.ToString();
        }

        public void ShowMovePreview(MovePreview preview, Unit selectedUnit)
        {
            if (_combatPreviewPanel != null)
            {
                _combatPreviewPanel.SetActive(true);
            }

            if (_combatPreviewText == null)
            {
                return;
            }

            _combatPreviewText.supportRichText = true;
            string terrainName = FormatTerrainLabel(preview.TerrainType);
            string terrainBonus = FormatTerrainEffectsSuffix(preview.TerrainType, preview.TerrainDefenseBonus, preview.TerrainAttackMultiplier);

            if (preview.CanMove)
            {
                string stepLabel = preview.StepCount == 1 ? "1 bước" : $"{preview.StepCount} bước";
                int afterBonusPct = ComputeMpAttackBonusPercent(preview.RemainingMovePointsAfter);
                _combatPreviewText.text =
                    $"<color=#6CE6D2><b>DI CHUYỂN → {terrainName}</b></color>\n" +
                    $"Địa hình: <b>{preview.TileMoveCost} MP</b>{terrainBonus}\n" +
                    $"Đường đi ({stepLabel}): <color=#FFE066><b>-{preview.PathMoveCost} MP</b></color> → Còn <b>{preview.RemainingMovePointsAfter}/{preview.MaxMovePoints} MP</b> (ATK +{afterBonusPct}%)";
                return;
            }

            switch (preview.BlockReason)
            {
                case MoveBlockReason.InsufficientMovePoints:
                    _combatPreviewText.text =
                        $"<color=#FF7868><b>KHÔNG ĐỦ MP → {terrainName}</b></color>\n" +
                        $"Địa hình: <b>{preview.TileMoveCost} MP</b>{terrainBonus}\n" +
                        $"Cần <b>{preview.PathMoveCost} MP</b> (Hiện còn <b>{preview.RemainingMovePointsBefore}/{preview.MaxMovePoints} MP</b> — thiếu <b>{preview.MissingMovePoints} MP</b>)";
                    break;

                case MoveBlockReason.OutOfMovePoints:
                    _combatPreviewText.text =
                        $"<color=#FF7868><b>ĐÃ HẾT MP → {terrainName}</b></color>\n" +
                        $"Địa hình: <b>{preview.TileMoveCost} MP</b>{terrainBonus}\n" +
                        $"Hiện còn <b>0/{preview.MaxMovePoints} MP</b> — Hãy Tấn công, Dùng kỹ năng hoặc Chờ";
                    break;

                case MoveBlockReason.ImpassableTerrain:
                    _combatPreviewText.text =
                        $"<color=#F2A66B><b>CHƯỚNG NGẠI → {terrainName}</b></color>\n" +
                        "Không thể đi qua hay đâm xuyên\n" +
                        "(Cung thủ vẫn bắn cầu vồng vượt qua đá)";
                    break;

                case MoveBlockReason.PathBlocked:
                    _combatPreviewText.text =
                        $"<color=#FF7868><b>BỊ CHẶN LỐI → {terrainName}</b></color>\n" +
                        $"Địa hình: <b>{preview.TileMoveCost} MP</b>{terrainBonus}\n" +
                        "Không có đường vòng trống do vật cản hoặc quân khác chắn kín";
                    break;

                default:
                    HideCombatPreview();
                    break;
            }
        }

        public void ShowTerrainPreview(HexTile tile, Unit occupant = null)
        {
            if (tile == null)
            {
                HideCombatPreview();
                return;
            }

            if (_combatPreviewPanel != null)
            {
                _combatPreviewPanel.SetActive(true);
            }

            if (_combatPreviewText == null)
            {
                return;
            }

            _combatPreviewText.supportRichText = true;
            string terrainName = FormatTerrainLabel(tile.TerrainType);
            string terrainCost = tile.IsPassable ? $"<b>{tile.MoveCost} MP</b>" : "<b>Không thể đi qua</b>";
            string terrainBonus = tile.IsPassable
                ? FormatTerrainEffectsSuffix(tile.TerrainType, tile.DefenseBonus, tile.AttackMultiplier)
                : " | Chặn di chuyển & đâm xuyên";

            var sb = new StringBuilder();
            sb.Append($"<color=#F6C756><b>ĐỊA HÌNH: {terrainName}</b></color>");
            if (tile.IsDefensePoint)
            {
                sb.Append("  <color=#FFE066>[CHỐT PHÒNG THỦ]</color>");
            }

            sb.Append($"\nChi phí di chuyển: {terrainCost}{terrainBonus}");

            if (tile.DefenseStructure != null)
            {
                DefenseStructure keep = tile.DefenseStructure;
                string keepState = keep.IsAlive
                    ? $"HP {keep.CurrentHp}/{keep.MaxHp} | DEF {keep.Def}"
                    : "ĐÃ THẤT THỦ (0 HP)";
                sb.Append($"\n<color=#FFE066><b>{keep.DisplayName}</b></color> ({keepState})");
            }

            if (occupant != null && occupant.IsAlive)
            {
                string factionLabel = occupant.Faction == Faction.Player ? "Phe ta" : "Địch";
                sb.Append($"\n{occupant.Id} [{FormatShortVietnameseClass(occupant.UnitClass)} - {factionLabel}] | HP {occupant.CurrentHp}/{occupant.MaxHp} | MP {occupant.RemainingMovePoints}/{occupant.GetEffectiveMovePoints()}");
            }

            _combatPreviewText.text = sb.ToString();
        }

        private void EnsureSelectedUnitMpGaugeBound()
        {
            if (_selectedUnitMpBadgeRoot != null && _selectedUnitMpText != null && _selectedUnitMpFill != null)
            {
                return;
            }

            if (_battleHudPanel == null)
            {
                return;
            }

            Transform unitBox = _battleHudPanel.transform.Find("BottomBar/SelectedUnitBox");
            if (unitBox == null)
            {
                return;
            }

            Transform existingBadge = unitBox.Find("MpGaugeBadge");
            if (existingBadge != null)
            {
                _selectedUnitMpBadgeRoot = existingBadge.gameObject;
                Transform labelTf = existingBadge.Find("MpGaugeText");
                if (labelTf != null) _selectedUnitMpText = labelTf.GetComponent<Text>();
                Transform fillTf = existingBadge.Find("MpBarTrack/MpBarFill");
                if (fillTf != null) _selectedUnitMpFill = fillTf.GetComponent<Image>();
                return;
            }

            // Runtime fallback for existing scenes not yet rebuilt by IronHexSceneUiBuilder
            var badgeGo = new GameObject("MpGaugeBadge", typeof(RectTransform), typeof(Image));
            badgeGo.transform.SetParent(unitBox, worldPositionStays: false);
            RectTransform brt = badgeGo.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(1f, 0.5f);
            brt.anchorMax = new Vector2(1f, 0.5f);
            brt.pivot = new Vector2(1f, 0.5f);
            brt.anchoredPosition = new Vector2(-12f, 0f);
            brt.sizeDelta = new Vector2(128f, 66f);

            Image badgeBg = badgeGo.GetComponent<Image>();
            ApplySlicedUiSprite(badgeBg, ResolveUiSprite(UiSpriteKind.SubPanel));
            badgeBg.color = new Color(0.16f, 0.14f, 0.11f, 0.96f);
            badgeBg.raycastTarget = false;

            var txtGo = new GameObject("MpGaugeText", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(badgeGo.transform, worldPositionStays: false);
            RectTransform trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0f, 0.42f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.offsetMin = new Vector2(6f, 0f);
            trt.offsetMax = new Vector2(-6f, -4f);
            Text txt = txtGo.GetComponent<Text>();
            txt.font = ResolveUiFont();
            txt.text = "MP 3/3";
            txt.fontSize = 19;
            txt.fontStyle = FontStyle.Bold;
            txt.color = new Color(0.42f, 0.90f, 0.82f, 1.0f);
            txt.alignment = TextAnchor.MiddleCenter;
            txt.raycastTarget = false;

            var trackGo = new GameObject("MpBarTrack", typeof(RectTransform), typeof(Image));
            trackGo.transform.SetParent(badgeGo.transform, worldPositionStays: false);
            RectTransform trackRt = trackGo.GetComponent<RectTransform>();
            trackRt.anchorMin = new Vector2(0f, 0f);
            trackRt.anchorMax = new Vector2(1f, 0f);
            trackRt.pivot = new Vector2(0.5f, 0f);
            trackRt.anchoredPosition = new Vector2(0f, 10f);
            trackRt.sizeDelta = new Vector2(-20f, 12f);
            Image trackImg = trackGo.GetComponent<Image>();
            trackImg.color = new Color(0.08f, 0.08f, 0.10f, 0.92f);
            trackImg.raycastTarget = false;

            var fillGo = new GameObject("MpBarFill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(trackGo.transform, worldPositionStays: false);
            RectTransform fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = new Vector2(0f, 0f);
            fillRt.anchorMax = new Vector2(1f, 1f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            Image fillImg = fillGo.GetComponent<Image>();
            fillImg.color = new Color(0.36f, 0.88f, 0.79f, 1.0f);
            fillImg.raycastTarget = false;

            if (_selectedUnitText != null)
            {
                RectTransform srt = _selectedUnitText.rectTransform;
                if (srt.offsetMax.x > -146f)
                {
                    srt.offsetMax = new Vector2(-148f, srt.offsetMax.y);
                }
            }

            _selectedUnitMpBadgeRoot = badgeGo;
            _selectedUnitMpText = txt;
            _selectedUnitMpFill = fillImg;
        }

        private void SetSelectedUnitMpGaugeVisible(bool visible)
        {
            if (_selectedUnitMpBadgeRoot != null)
            {
                _selectedUnitMpBadgeRoot.SetActive(visible);
            }
        }

        private void UpdateSelectedUnitMpGauge(int remainingMp, int maxMp)
        {
            if (_selectedUnitMpBadgeRoot == null)
            {
                return;
            }

            _selectedUnitMpBadgeRoot.SetActive(true);
            float ratio = maxMp > 0 ? Mathf.Clamp01((float)remainingMp / maxMp) : 0f;
            Color accent = remainingMp <= 0
                ? new Color(0.88f, 0.36f, 0.32f, 1.0f)
                : (remainingMp < maxMp
                    ? new Color(0.96f, 0.78f, 0.34f, 1.0f)
                    : new Color(0.42f, 0.90f, 0.82f, 1.0f));

            if (_selectedUnitMpText != null)
            {
                _selectedUnitMpText.text = $"MP {remainingMp}/{maxMp}";
                _selectedUnitMpText.color = accent;
            }

            if (_selectedUnitMpFill != null)
            {
                _selectedUnitMpFill.color = accent;
                RectTransform rt = _selectedUnitMpFill.rectTransform;
                rt.anchorMin = new Vector2(0f, 0f);
                rt.anchorMax = new Vector2(ratio, 1f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }
        }

        private string BuildTerrainCostLegend()
        {
            int plainCost = _balanceConfig != null ? _balanceConfig.GetTerrainConfig(TerrainType.Plain).MoveCost : 1;
            int forestCost = _balanceConfig != null ? _balanceConfig.GetTerrainConfig(TerrainType.Forest).MoveCost : 2;
            int forestDef = _balanceConfig != null ? _balanceConfig.GetTerrainConfig(TerrainType.Forest).DefenseBonus : 3;
            int hillCost = _balanceConfig != null ? _balanceConfig.GetTerrainConfig(TerrainType.Hill).MoveCost : 2;
            int hillDef = _balanceConfig != null ? _balanceConfig.GetTerrainConfig(TerrainType.Hill).DefenseBonus : 2;
            return $"<color=#D8CCB8>Chi phí MP: Đồng bằng {plainCost} MP | Rừng {forestCost} MP (+{forestDef} DEF) | Đồi {hillCost} MP (+{hillDef} DEF, +10% ATK, +1 Tầm Cung)</color>";
        }

        private string FormatTerrainCompact(TerrainType terrain)
        {
            if (_balanceConfig != null && _balanceConfig.Terrains.TryGetValue(terrain, out TerrainConfig cfg))
            {
                if (!cfg.IsPassable)
                {
                    return FormatTerrainLabel(terrain);
                }

                string bonus = FormatTerrainEffectsSuffix(terrain, cfg.DefenseBonus, cfg.AttackMultiplier);
                return $"{FormatTerrainLabel(terrain)} ({cfg.MoveCost} MP{bonus})";
            }

            return FormatTerrainLabel(terrain);
        }

        private string FormatTerrainEffectsSuffix(TerrainType terrain, int defBonus, float atkMult)
        {
            var parts = new List<string>(3);
            if (defBonus > 0)
            {
                parts.Add($"+{defBonus} DEF");
            }

            if (atkMult > 1.001f)
            {
                parts.Add($"+{Mathf.RoundToInt((atkMult - 1.0f) * 100f)}% ATK");
            }

            int archerBonus = _balanceConfig != null && _balanceConfig.Terrains.TryGetValue(terrain, out TerrainConfig cfg)
                ? cfg.ArcherRangeBonus
                : (terrain == TerrainType.Hill ? 1 : 0);
            if (archerBonus > 0)
            {
                parts.Add($"+{archerBonus} Tầm Cung");
            }

            return parts.Count > 0 ? $" | {string.Join(", ", parts)}" : string.Empty;
        }

        private static string FormatTerrainLabel(TerrainType terrain)
        {
            switch (terrain)
            {
                case TerrainType.Plain: return "Đồng bằng (Plain)";
                case TerrainType.Forest: return "Rừng (Forest)";
                case TerrainType.Hill: return "Đồi (Hill)";
                case TerrainType.Obstacle: return "Đá (Obstacle)";
                default: return terrain.ToString();
            }
        }

        private int ComputeMpAttackBonusPercent(int remainingMp)
        {
            if (remainingMp <= 0)
            {
                return 0;
            }

            float perMp = _balanceConfig != null ? _balanceConfig.Combat.RemainingMpAttackBonusPerPoint : 0.08f;
            return Mathf.RoundToInt(perMp * remainingMp * 100f);
        }

        public void ShowCombatPreview(CombatPreview preview, Unit attacker, Unit defender)
        {
            if (_combatPreviewPanel != null)
            {
                _combatPreviewPanel.SetActive(true);
            }

            if (_combatPreviewText != null && attacker != null && defender != null)
            {
                _combatPreviewText.supportRichText = true;
                string triLabel = preview.TriangleRelation == TriangleRelation.Advantage
                    ? "Khắc chế (+25%)"
                    : (preview.TriangleRelation == TriangleRelation.Disadvantage ? "Bị khắc (-20%)" : "Trung tính");
                string mpColor = preview.MpAttackBonusPercent > 0 ? "#6CE6D2" : "#D8CCB8";
                string mpLabel = $"<color={mpColor}><b>MP còn {preview.AttackerRemainingMp}/{attacker.GetEffectiveMovePoints()} (+{preview.MpAttackBonusPercent}% ATK)</b></color>";
                string flankLabel = preview.IsFlanking ? " | FLANKING (+20%)" : string.Empty;
                string hillLabel = preview.HasHillAttackBonus ? " | HILL (+10%)" : string.Empty;
                string counterLabel = preview.WillTriggerCounter
                    ? $"Phản công: -{preview.ExpectedCounterDamage} HP"
                    : "Không bị phản công";
                string lethalLabel = preview.IsLethal ? " <color=#FFE066><b>[KẾT LIỄU]</b></color>" : string.Empty;

                _combatPreviewText.text =
                    $"<b>{attacker.UnitClass} → {defender.UnitClass}: <color=#FF7868>-{preview.ExpectedDamage} HP</color></b>{lethalLabel}\n" +
                    $"{mpLabel} | {triLabel}{flankLabel}{hillLabel}\n" +
                    $"{counterLabel}";
            }
        }

        public void ShowSkillPreview(SkillPreview preview, string skillId)
        {
            if (_combatPreviewPanel != null)
            {
                _combatPreviewPanel.SetActive(true);
            }

            if (_combatPreviewText != null)
            {
                _combatPreviewText.supportRichText = true;
                switch (preview.SkillType)
                {
                    case SkillType.Heal:
                        _combatPreviewText.text = $"{skillId}: Hồi +{preview.EstimatedHeal} HP (1 lần/trận)";
                        break;
                    case SkillType.Whirlwind:
                        string healSuffix = preview.EstimatedHeal > 0
                            ? $" | <color=#6CE6A0><b>Hồi +{preview.EstimatedHeal} HP</b></color> (+2 HP/địch)"
                            : " | Hồi +2 HP/địch (đang đầy HP)";
                        _combatPreviewText.text = $"{skillId}: Chém quay {preview.AffectedTargetsCount} địch xung quanh — Tổng -{preview.EstimatedDamage} HP{healSuffix} (Không phản công)";
                        break;
                    case SkillType.PiercingThrust:
                        string mpPenaltySuffix = preview.AppliedMovePointsPenalty > 0
                            ? $" | <color=#F2A66B><b>Trừ -{preview.AppliedMovePointsPenalty} MP địch lượt sau</b></color>"
                            : string.Empty;
                        _combatPreviewText.text = $"{skillId}: Đâm xuyên 2 ô trúng {preview.AffectedTargetsCount} địch — Tổng -{preview.EstimatedDamage} HP{mpPenaltySuffix} (Không phản công)";
                        break;
                    case SkillType.AttackBuff:
                        int atkPct = Mathf.RoundToInt(preview.GrantedAttackBonusMultiplier * 100f);
                        _combatPreviewText.text = $"{skillId}: Tăng +{atkPct}% sát thương đòn đánh tiếp theo trong lượt này (KHÔNG mất lượt hành động)";
                        break;
                    case SkillType.Guard:
                        if (preview.GrantedBlockHits > 0)
                        {
                            _combatPreviewText.text = $"{skillId}: Cấp khiên đỡ {preview.GrantedBlockHits} lần sát thương cho bản thân & đồng minh 1 ô xung quanh ({preview.AffectedTargetsCount} đơn vị)";
                        }
                        else if (preview.GrantsDamageImmunity)
                        {
                            _combatPreviewText.text = $"{skillId}: Bảo hộ 0 sát thương cho bản thân & đồng minh 1 ô xung quanh ({preview.AffectedTargetsCount} đơn vị)";
                        }
                        else
                        {
                            int guardPct = Mathf.RoundToInt(preview.GrantedDamageReduction * 100f);
                            _combatPreviewText.text = $"{skillId}: +{preview.GrantedDefenseBonus} DEF & giảm {guardPct}% sát thương trong {preview.DurationRounds} lượt";
                        }
                        break;
                    case SkillType.RetreatShot:
                        _combatPreviewText.text = $"{skillId}: Bắn mục tiêu (-{preview.EstimatedDamage} HP, không phản công) & nhảy lùi {preview.RetreatDistance} ô";
                        break;
                    case SkillType.SiegeQuake:
                        int bossGuardPct = Mathf.RoundToInt(preview.GrantedDamageReduction * 100f);
                        _combatPreviewText.text = $"{skillId}: Địa chấn {preview.AffectedTargetsCount} địch (-{preview.EstimatedDamage} HP) & +{preview.GrantedDefenseBonus} DEF / -{bossGuardPct}% sát thương";
                        break;
                    case SkillType.StoneBarrage:
                        _combatPreviewText.text = $"Pháo bắn đá: Oanh tạc diện rộng 1 vòng gây tổng -{preview.EstimatedDamage} HP lên {preview.AffectedTargetsCount} địch";
                        break;
                    case SkillType.FireArrowVolley:
                        _combatPreviewText.text = $"Mưa tên lửa: Bắn mưa tên tầm xa 1 vòng gây tổng -{preview.EstimatedDamage} HP lên {preview.AffectedTargetsCount} địch";
                        break;
                }
            }
        }

        public void HideCombatPreview()
        {
            if (_combatPreviewPanel != null)
            {
                _combatPreviewPanel.SetActive(false);
            }
        }

        // --- UI Button Forwarding Entry Points ---
        public void TriggerNewCampaign() => OnNewCampaignClicked?.Invoke();
        public void TriggerContinueCampaign() => OnContinueCampaignClicked?.Invoke();
        public void TriggerContinue() => OnContinueClicked?.Invoke();
        public void TriggerHighScores() => OnHighScoresClicked?.Invoke();
        public void TriggerExitGame() => OnExitGameClicked?.Invoke();
        public void TriggerSelectLevel(string levelId) => OnLevelSelected?.Invoke(levelId);
        public void TriggerStartBattle(IReadOnlyList<SquadSlotSelection> selections) => OnStartBattleClicked?.Invoke(selections);

        public void TriggerStartBattleCurrentSquad()
        {
            var selections = new List<SquadSlotSelection>();
            if (_prepLevel != null)
            {
                int count = Math.Min(_prepDraftClasses.Count, _prepLevel.PlayerSpawnTiles.Count);
                for (int i = 0; i < count; i++)
                {
                    selections.Add(new SquadSlotSelection(_prepDraftClasses[i], _prepLevel.PlayerSpawnTiles[i]));
                }
            }

            TriggerStartBattle(selections);
        }

        public void TriggerAddSquadUnit(string unitClassName)
        {
            if (_prepLevel == null || string.IsNullOrWhiteSpace(unitClassName))
            {
                return;
            }

            if (!Enum.TryParse(unitClassName.Trim(), ignoreCase: true, out UnitClass parsed) || parsed == UnitClass.Boss)
            {
                ShowNotification($"Binh chủng '{unitClassName}' không hợp lệ cho đội hình người chơi.", isError: true);
                return;
            }

            if (_prepDraftClasses.Count >= _prepLevel.MaxSquadSlots)
            {
                ShowNotification($"Đã đạt giới hạn {_prepLevel.MaxSquadSlots} slot của Màn {_prepLevel.LevelIndex}!", isError: true);
                return;
            }

            _prepDraftClasses.Add(parsed);
            OnUiFeedbackClicked?.Invoke();
            RefreshSquadPrepSummary();
            RefreshSquadQueueVisuals();
        }

        public void TriggerRemoveSquadUnit(string unitClassName)
        {
            if (_prepLevel == null || string.IsNullOrWhiteSpace(unitClassName))
            {
                return;
            }

            if (!Enum.TryParse(unitClassName.Trim(), ignoreCase: true, out UnitClass parsed) || parsed == UnitClass.Boss)
            {
                return;
            }

            int lastIndex = _prepDraftClasses.LastIndexOf(parsed);
            if (lastIndex < 0)
            {
                ShowNotification($"Chưa có {FormatUnitClassLabel(parsed)} trong đội hình để xóa.");
                return;
            }

            _prepDraftClasses.RemoveAt(lastIndex);
            OnUiFeedbackClicked?.Invoke();
            RefreshSquadPrepSummary();
            RefreshSquadQueueVisuals();
        }

        public void TriggerRemoveSquadSlotAt(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _prepDraftClasses.Count)
            {
                return;
            }

            _prepDraftClasses.RemoveAt(slotIndex);
            OnUiFeedbackClicked?.Invoke();
            RefreshSquadPrepSummary();
            RefreshSquadQueueVisuals();
        }

        public void TriggerRemoveLastSquadUnit()
        {
            if (_prepDraftClasses.Count == 0)
            {
                return;
            }

            _prepDraftClasses.RemoveAt(_prepDraftClasses.Count - 1);
            OnUiFeedbackClicked?.Invoke();
            RefreshSquadPrepSummary();
            RefreshSquadQueueVisuals();
        }

        public void TriggerClearSquad()
        {
            _prepDraftClasses.Clear();
            OnUiFeedbackClicked?.Invoke();
            RefreshSquadPrepSummary();
            RefreshSquadQueueVisuals();
        }

        public void TriggerBackToMenu() => OnBackToMenuClicked?.Invoke();
        public void TriggerReturnToSquadPrep() => OnReturnToSquadPrepClicked?.Invoke();
        public void TriggerPause() => OnPauseClicked?.Invoke();
        public void TriggerResume() => OnResumeClicked?.Invoke();
        public void TriggerSave() => OnSaveClicked?.Invoke();
        public void TriggerLoad() => OnLoadClicked?.Invoke();
        public void TriggerRestart() => OnRestartClicked?.Invoke();
        public void TriggerNextLevel() => OnNextLevelClicked?.Invoke();
        public void TriggerEndTurn()
        {
            HideSkillDetailTooltip();
            OnEndTurnClicked?.Invoke();
        }

        public void TriggerWait()
        {
            HideSkillDetailTooltip();
            OnWaitClicked?.Invoke();
        }

        public void TriggerCycleNextUnit()
        {
            HideSkillDetailTooltip();
            OnCycleUnitClicked?.Invoke();
        }

        public void TriggerSkillSlot(int slotIndex)
        {
            HideSkillDetailTooltip();
            OnSkillSlotClicked?.Invoke(slotIndex);
        }

        public void TriggerTacticalSkillSlot(int slotIndex)
        {
            HideSkillDetailTooltip();
            OnTacticalSkillSlotClicked?.Invoke(slotIndex);
        }
        public void TriggerRetryBootstrap() => OnRetryBootstrapClicked?.Invoke();
        public void TriggerResetHighScores() => OnResetHighScoresClicked?.Invoke();
        public void TriggerResetActiveLevelHighScores() => OnResetHighScoresForLevelClicked?.Invoke($"level_{_activeHighScoreTabLevelIndex:D2}");
        public void TriggerReplaySquadTutorial() => OnReplaySquadTutorialClicked?.Invoke();
        public void TriggerReplayBattleTutorial() => OnReplayBattleTutorialClicked?.Invoke();
        public void TriggerBgmVolumeChanged(float volume) => OnBgmVolumeChanged?.Invoke(volume);
        public void TriggerSfxVolumeChanged(float volume) => OnSfxVolumeChanged?.Invoke(volume);
        public void TriggerToggleBgmMute() => OnToggleBgmMuteClicked?.Invoke();
        public void TriggerToggleSfxMute() => OnToggleSfxMuteClicked?.Invoke();
        public void TriggerToggleAllAudioMute() => OnToggleAllAudioMuteClicked?.Invoke();

        // --- IGameObserver Implementation ---
        public void OnUnitMoved(string unitId, IReadOnlyList<HexCoord> path)
        {
            HideSkillDetailTooltip();
            HideCombatPreview();
        }

        public void OnUnitDamaged(string attackerId, string targetId, int damage, bool isCounter, bool isFlanking)
        {
            HideSkillDetailTooltip();
            HideCombatPreview();
            if (_activeSession != null &&
                _activeSession.DefenseStructure != null &&
                string.Equals(targetId, _activeSession.DefenseStructure.Id, StringComparison.Ordinal))
            {
                UpdateObjectiveHeader();
            }
        }

        public void OnSkillUsed(string casterId, SkillType skillType, HexCoord targetCoord)
        {
            HideSkillDetailTooltip();
            HideCombatPreview();
            RefreshTacticalSkillButtons(_activeSession, null);
        }

        public void OnUnitDefeated(string unitId)
        {
            if (!_isAiActionBannerActive)
            {
                ShowNotification($"Đơn vị {unitId} đã bị hạ gục!");
            }
        }

        public void OnBossPhaseChanged(string bossId)
        {
            ShowNotification("CẢNH BÁO: Thủ lĩnh Công thành bước vào Pha 2 (Cố thủ & Kết liễu)!", isError: true);
        }

        public void OnTurnChanged(int round, TurnPhase phase)
        {
            HideSkillDetailTooltip();
            UpdateTurnHeader(round, phase, _activeMaxTurnLimit);
            UpdateEndTurnButtonLabel(phase);
            UpdateObjectiveHeader();
            RefreshTacticalSkillButtons(_activeSession);

            if (phase == TurnPhase.EnemyPhase)
            {
                HideCombatPreview();
            }
            else if (phase == TurnPhase.SquadPrep)
            {
                ShowSelectedUnit(null, TerrainType.Plain);
                ShowNotification(
                    SquadPrepDeploymentPrompt,
                    isError: false,
                    durationOverride: 6.0f);
            }
            else if (phase == TurnPhase.PlayerPhase)
            {
                ShowAiActionBanner(null);
                ShowSelectedUnit(null, TerrainType.Plain);
            }
        }

        public void OnBattleEnded(BattleOutcome outcome, ScoreBreakdown breakdown)
        {
            HideSkillDetailTooltip();
            ShowAiActionBanner(null);
            HideCombatPreview();
        }

        private void UpdateTurnHeader(int round, TurnPhase phase, int maxTurns)
        {
            if (_turnHeaderText == null)
            {
                return;
            }

            string commanderSuffix = !string.IsNullOrWhiteSpace(_currentPlayerName)
                ? $"  |  Chỉ huy: {_currentPlayerName}"
                : string.Empty;

            if (phase == TurnPhase.SquadPrep)
            {
                _turnHeaderText.text = $"XẾP ĐỘI HÌNH ĐẦU TRẬN (2 HÀNG ĐẦU){commanderSuffix}";
                return;
            }

            string phaseLabel = phase == TurnPhase.PlayerPhase
                ? "Lượt Người chơi"
                : (phase == TurnPhase.EnemyPhase ? "Lượt Địch (AI)" : phase.ToString());
            string roundPart = maxTurns > 0 ? $"Vòng {round}/{maxTurns}" : $"Vòng {round}";
            _turnHeaderText.text = $"{roundPart} — {phaseLabel}{commanderSuffix}";
        }

        private void UpdateEndTurnButtonLabel(TurnPhase phase)
        {
            if (_endTurnButton == null)
            {
                return;
            }

            Text label = _endTurnButton.GetComponentInChildren<Text>();
            if (label != null)
            {
                label.text = phase == TurnPhase.SquadPrep
                    ? "BẮT ĐẦU TRẬN\n[Enter]"
                    : "KẾT THÚC LƯỢT\n[Enter]";
            }
        }

        public void RefreshTacticalSkillButtons(BattleSession session, string activeTacticalSkillId = null)
        {
            EnsureSkillButtonIconsBound();
            bool canCast = session != null && session.CurrentPhase == TurnPhase.PlayerPhase;
            IReadOnlyList<ISkill> tactical = session != null ? session.PlayerTacticalSkills : null;
            _isTactical1RecentlyReady = UpdateTacticalButton(_tacticalSkill1Button, _tacticalSkill1Icon, _tacticalSkill1ReadyGlow, tactical, 0, "[3] Pháo Bắn Đá", SkillType.StoneBarrage, canCast, activeTacticalSkillId);
            _isTactical2RecentlyReady = UpdateTacticalButton(_tacticalSkill2Button, _tacticalSkill2Icon, _tacticalSkill2ReadyGlow, tactical, 1, "[4] Mưa Tên Lửa", SkillType.FireArrowVolley, canCast, activeTacticalSkillId);
        }

        private void SetScreen(AppScreenState screen)
        {
            _currentScreen = screen;
            SetActiveSafe(_mainMenuPanel, screen == AppScreenState.MainMenu);
            SetActiveSafe(_squadPrepPanel, screen == AppScreenState.SquadPrep);
            SetActiveSafe(_battleHudPanel, screen == AppScreenState.Battle || screen == AppScreenState.Paused);
            SetActiveSafe(_pauseOverlayPanel, screen == AppScreenState.Paused);
            SetActiveSafe(_resultOverlayPanel, screen == AppScreenState.Result);
            SetActiveSafe(_highScoresPanel, screen == AppScreenState.HighScores);
            SetActiveSafe(_startupErrorPanel, screen == AppScreenState.StartupError);
        }

        private static void SetActiveSafe(GameObject go, bool active)
        {
            if (go != null)
            {
                go.SetActive(active);
            }
        }

        private void RefreshSquadPrepSummary()
        {
            if (_squadPrepSummaryText == null || _prepLevel == null)
            {
                return;
            }

            bool isLocked = _prepLevel.LevelIndex > _prepUnlockedLevelIndex;
            string lockNote = isLocked ? " [ĐÃ KHÓA]" : string.Empty;
            var sb = new StringBuilder();
            sb.AppendLine($"Chỉ huy: {_currentPlayerName}  |  Màn {_prepLevel.LevelIndex}/7: {_prepLevel.Title}{lockNote}");
            if (_prepLevel.ObjectiveType == ObjectiveType.Defense && _prepLevel.DefenseObjective != null)
            {
                DefenseObjectiveDefinition defObj = _prepLevel.DefenseObjective;
                sb.AppendLine(
                    $"Bản đồ: {_prepLevel.GridWidth}x{_prepLevel.GridHeight} | Bảo vệ {defObj.Name} ({defObj.MaxHp} HP, {defObj.Def} DEF) trong {_prepLevel.TargetTurns} lượt");
            }
            else
            {
                sb.AppendLine($"Bản đồ: {_prepLevel.GridWidth}x{_prepLevel.GridHeight} | Mục tiêu: {FormatObjective(_prepLevel.ObjectiveType, _prepLevel.TargetTurns)}");
            }

            sb.AppendLine($"Lượt chuẩn: {_prepLevel.ParTurns} (Tối đa {_prepLevel.MaxTurnLimit}) | Đã mở khóa: Màn 1..{_prepUnlockedLevelIndex}/7");
            string hintSuffix = _prepDraftClasses.Count == 0 ? " — Bấm '+ Thêm ...' để chọn quân" : string.Empty;
            sb.Append($"Đội hình đã chọn: {_prepDraftClasses.Count}/{_prepLevel.MaxSquadSlots} slot{hintSuffix}");

            _squadPrepSummaryText.text = sb.ToString();
        }

        private void UpdateSkillButtons(Unit unit)
        {
            EnsureSkillButtonIconsBound();
            bool canAct = unit != null && unit.IsAlive && unit.Faction == Faction.Player && !unit.HasActed;
            UpdateSingleSkillButton(_skill1Button, _skill1Icon, null, unit, 0, canAct, out _);
            UpdateSingleSkillButton(_skill2Button, _skill2Icon, _skill2ReadyGlow, unit, 1, canAct, out _isSkill2RecentlyReady);
            RefreshSkill1HealSubtitle(unit, canAct);
            RefreshSkill2HintSubtitle(unit);
        }

        private void UpdateSingleSkillButton(
            Button button,
            Image icon,
            Image readyGlow,
            Unit unit,
            int slotIndex,
            bool canAct,
            out bool isRecentlyReady)
        {
            isRecentlyReady = false;
            if (button == null)
            {
                return;
            }

            Text label = FindPrimaryButtonLabel(button);
            if (unit != null && slotIndex < unit.Skills.Count)
            {
                ISkill skill = unit.Skills[slotIndex];
                bool readyNow = canAct && skill.IsReady;
                button.interactable = readyNow;
                isRecentlyReady = readyNow &&
                                  _activeSession != null &&
                                  _activeSession.IsSkillRecentlyReady(unit.Id, skill.SkillId);

                if (label != null)
                {
                    string status = isRecentlyReady ? "Sẵn sàng ★" : FormatSkillStatus(skill);
                    label.text = $"[{slotIndex + 1}] {FormatShortSkillTitle(skill.SkillType, skill.SkillId)}\n({status})";
                }

                if (icon != null)
                {
                    icon.enabled = true;
                    icon.sprite = ResolveSkillIconSprite(skill.SkillType);
                    icon.color = readyNow ? Color.white : new Color(0.58f, 0.58f, 0.62f, 0.70f);
                }
            }
            else
            {
                button.interactable = false;
                if (label != null)
                {
                    label.text = $"Kỹ năng {slotIndex + 1} [{slotIndex + 1}]\n(Trống)";
                }

                if (icon != null)
                {
                    icon.enabled = false;
                }
            }

            if (readyGlow != null)
            {
                readyGlow.enabled = isRecentlyReady;
            }
        }
    }
}
