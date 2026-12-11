using System;
using System.Collections.Generic;
using HexStrategy.App.View.Presenters;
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

    public enum SaveLoadModalMode
    {
        Hidden = 0,
        Load = 1,
        SaveNew = 2,
        SaveFullReplace = 3
    }

    public readonly struct SkillDetailTooltipModel
    {
        public readonly string Title;
        public readonly string BodyRichText;
        public readonly string StatusRichText;
        public readonly SkillType SkillType;

        public SkillDetailTooltipModel(
            string title,
            string bodyRichText,
            string statusRichText,
            SkillType skillType)
        {
            Title = title ?? string.Empty;
            BodyRichText = bodyRichText ?? string.Empty;
            StatusRichText = statusRichText ?? string.Empty;
            SkillType = skillType;
        }
    }

    /// <summary>
    /// Thin HUD &amp; Menu UI Adapter implementing <see cref="IGameObserver"/>.
    /// Retains scene/Inspector bindings and public event/forwarding entry points while delegating
    /// each screen/modal/cluster presentation concern to a dedicated SRP presenter under
    /// <see cref="HexStrategy.App.View.Presenters"/>.
    /// Contains ZERO domain logic.
    /// </summary>
    public sealed partial class HudView : MonoBehaviour, IGameObserver
    {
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
        [SerializeField] private InputField _difficultyModalUnlockCodeInputField;
        [SerializeField] private Button _difficultyModalUnlockCodeButton;
        [SerializeField] private Text _difficultyModalUnlockCodeFeedbackText;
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
        private bool _isHelpVisible;
        private BalanceConfig _balanceConfig;
        private string _currentPlayerName = CampaignProfile.DefaultPlayerName;
        private BattleView _visualSource;
        private ProceduralHexSpriteFactory _fallbackSprites;
        private ProceduralUiSpriteFactory _uiSprites;

        private MainMenuPresenter _mainMenuPresenter;
        private SettingsAndProfilePresenter _settingsPresenter;
        private SquadPrepPresenter _squadPrepPresenter;
        private HighScoreTabPresenter _highScorePresenter;
        private BattleHudPresenter _battlePresenter;
        private SkillTooltipPresenter _tooltipPresenter;
        private SaveLoadModalPresenter _saveLoadPresenter;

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

        internal MainMenuPresenter MainMenuPresenter => _mainMenuPresenter ??= new MainMenuPresenter(this);
        internal SettingsAndProfilePresenter SettingsPresenter => _settingsPresenter ??= new SettingsAndProfilePresenter(this);
        internal SquadPrepPresenter SquadPrepPresenter => _squadPrepPresenter ??= new SquadPrepPresenter(this);
        internal HighScoreTabPresenter HighScorePresenter => _highScorePresenter ??= new HighScoreTabPresenter(this);
        internal BattleHudPresenter BattlePresenter => _battlePresenter ??= new BattleHudPresenter(this);
        internal SkillTooltipPresenter TooltipPresenter => _tooltipPresenter ??= new SkillTooltipPresenter(this);
        internal SaveLoadModalPresenter SaveLoadPresenter => _saveLoadPresenter ??= new SaveLoadModalPresenter(this);

        // --- Public Read-Only Surface ---
        public AppScreenState CurrentScreen => _currentScreen;
        public string CurrentPlayerName => _currentPlayerName;
        public string LastNotification => BattlePresenter.LastNotification;
        public string LastStartupErrorMessage => MainMenuPresenter.LastStartupErrorMessage;
        public float LastNotificationDuration => BattlePresenter.LastNotificationDuration;
        public bool IsHelpVisible => _isHelpVisible;
        public IReadOnlyList<UnitClass> PrepDraftClasses => SquadPrepPresenter.PrepDraftClasses;
        public IReadOnlyList<Button> HighScoreTabButtons => _highScoreTabButtons ?? Array.Empty<Button>();
        public Button MainMenuDifficultyButton { get => _mainMenuDifficultyButton; internal set => _mainMenuDifficultyButton = value; }
        public IReadOnlyList<Button> DifficultyModalButtons => _difficultyModalButtons ?? Array.Empty<Button>();

        public int ActiveHighScoreTabLevelIndex => HighScorePresenter.ActiveHighScoreTabLevelIndex;
        public bool IsSettingsModalOpen => SettingsPresenter.IsSettingsModalOpen;
        public bool IsDifficultyModalOpen => SettingsPresenter.IsDifficultyModalOpen;
        public bool IsPlayerNameModalOpen => SettingsPresenter.IsPlayerNameModalOpen;
        public DifficultyLevel SelectedDifficulty => SettingsPresenter.SelectedDifficulty;
        public bool IsSaveLoadModalOpen => SaveLoadPresenter.IsOpen;
        public SaveLoadModalMode CurrentSaveLoadModalMode => SaveLoadPresenter.Mode;
        public IReadOnlyList<SaveSlotInfo> DisplayedSaveSlots => SaveLoadPresenter.DisplayedSaveSlots;
        public bool IsAnyOverlayModalOpen => IsSaveLoadModalOpen || IsSettingsModalOpen || IsDifficultyModalOpen || IsPlayerNameModalOpen;
        public bool IsSkillDetailTooltipOpen => TooltipPresenter.IsOpen;
        public string ActiveSkillDetailTooltipTitle => TooltipPresenter.ActiveTitle;
        public string ActiveSkillDetailTooltipBody => TooltipPresenter.ActiveBody;
        public string ActiveSkillDetailTooltipStatus => TooltipPresenter.ActiveStatus;

        public string CurrentUnlockCodeInput
        {
            get => SettingsPresenter.CurrentUnlockCodeInput;
            set => SettingsPresenter.CurrentUnlockCodeInput = value;
        }

        public string CurrentDifficultyModalUnlockCodeInput
        {
            get => SettingsPresenter.CurrentDifficultyModalUnlockCodeInput;
            set => SettingsPresenter.CurrentDifficultyModalUnlockCodeInput = value;
        }

        public string CurrentDifficultyModalUnlockCodeFeedback => SettingsPresenter.CurrentDifficultyModalUnlockCodeFeedback;

        public string CurrentPlayerNameInput
        {
            get => SettingsPresenter.CurrentPlayerNameInput;
            set => SettingsPresenter.CurrentPlayerNameInput = value;
        }

        public string CurrentSaveNameInput
        {
            get => SaveLoadPresenter.CurrentSaveNameInput;
            set => SaveLoadPresenter.CurrentSaveNameInput = value;
        }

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

        // --- Internal Presenter Bridges (Expose Inspector fields to SRP presenters without duplicating state) ---
        internal BalanceConfig BoundBalanceConfig => _balanceConfig;
        internal float NotificationDuration => _notificationDuration;
        internal GameObject MainMenuPanel => _mainMenuPanel;
        internal GameObject SquadPrepPanel => _squadPrepPanel;
        internal GameObject BattleHudPanel => _battleHudPanel;
        internal GameObject PauseOverlayPanel => _pauseOverlayPanel;
        internal GameObject ResultOverlayPanel => _resultOverlayPanel;
        internal GameObject HighScoresPanel => _highScoresPanel;
        internal GameObject CombatPreviewPanel => _combatPreviewPanel;
        internal GameObject NotificationPanel => _notificationPanel;

        internal Text TurnHeaderText => _turnHeaderText;
        internal Text ObjectiveText => _objectiveText;
        internal Text SelectedUnitText => _selectedUnitText;
        internal GameObject SelectedUnitMpBadgeRoot { get => _selectedUnitMpBadgeRoot; set => _selectedUnitMpBadgeRoot = value; }
        internal Text SelectedUnitMpText { get => _selectedUnitMpText; set => _selectedUnitMpText = value; }
        internal Image SelectedUnitMpFill { get => _selectedUnitMpFill; set => _selectedUnitMpFill = value; }
        internal Text CombatPreviewText => _combatPreviewText;
        internal Text ResultTitleText { get => _resultTitleText; set => _resultTitleText = value; }
        internal Text ResultSubtitleText { get => _resultSubtitleText; set => _resultSubtitleText = value; }
        internal Image ResultBannerBackground { get => _resultBannerBackground; set => _resultBannerBackground = value; }
        internal Image ResultBannerBorder { get => _resultBannerBorder; set => _resultBannerBorder = value; }
        internal Image ResultDividerImage { get => _resultDividerImage; set => _resultDividerImage = value; }
        internal Text ResultSummaryText => _resultSummaryText;
        internal Text HighScoresText => _highScoresText;
        internal Button[] HighScoreTabButtonsArray { get => _highScoreTabButtons; set => _highScoreTabButtons = value; }
        internal Text SquadPrepSummaryText => _squadPrepSummaryText;
        internal Text NotificationText => _notificationText;
        internal Button ContinueCampaignButton { get => _continueCampaignButton; set => _continueCampaignButton = value; }
        internal Button ContinueButton => _continueButton;
        internal Image MainMenuLogoImage { get => _mainMenuLogoImage; set => _mainMenuLogoImage = value; }
        internal Button ReplaySquadTutorialButton { get => _replaySquadTutorialButton; set => _replaySquadTutorialButton = value; }
        internal Button ReplayBattleTutorialButton { get => _replayBattleTutorialButton; set => _replayBattleTutorialButton = value; }
        internal Button NextLevelButton => _nextLevelButton;
        internal Button Skill1Button => _skill1Button;
        internal Button Skill2Button => _skill2Button;
        internal Button TacticalSkill1Button { get => _tacticalSkill1Button; set => _tacticalSkill1Button = value; }
        internal Button TacticalSkill2Button { get => _tacticalSkill2Button; set => _tacticalSkill2Button = value; }
        internal Image Skill2ReadyGlow { get => _skill2ReadyGlow; set => _skill2ReadyGlow = value; }
        internal Image TacticalSkill1ReadyGlow { get => _tacticalSkill1ReadyGlow; set => _tacticalSkill1ReadyGlow = value; }
        internal Image TacticalSkill2ReadyGlow { get => _tacticalSkill2ReadyGlow; set => _tacticalSkill2ReadyGlow = value; }
        internal Button EndTurnButton { get => _endTurnButton; set => _endTurnButton = value; }
        internal Button BattleSquadPrepButton { get => _battleSquadPrepButton; set => _battleSquadPrepButton = value; }
        internal Button PauseSquadPrepButton { get => _pauseSquadPrepButton; set => _pauseSquadPrepButton = value; }
        internal Button BattleMuteAllButton { get => _battleMuteAllButton; set => _battleMuteAllButton = value; }
        internal Button PauseToggleBgmButton { get => _pauseToggleBgmButton; set => _pauseToggleBgmButton = value; }
        internal Button PauseToggleSfxButton { get => _pauseToggleSfxButton; set => _pauseToggleSfxButton = value; }
        internal Button MainMenuMuteButton { get => _mainMenuMuteButton; set => _mainMenuMuteButton = value; }
        internal Button MainMenuSettingsButton { get => _mainMenuSettingsButton; set => _mainMenuSettingsButton = value; }

        internal GameObject DifficultyModalPanel { get => _difficultyModalPanel; set => _difficultyModalPanel = value; }
        internal Button[] DifficultyModalButtonsArray { get => _difficultyModalButtons; set => _difficultyModalButtons = value; }
        internal InputField DifficultyModalUnlockCodeInputField { get => _difficultyModalUnlockCodeInputField; set => _difficultyModalUnlockCodeInputField = value; }
        internal Button DifficultyModalUnlockCodeButton { get => _difficultyModalUnlockCodeButton; set => _difficultyModalUnlockCodeButton = value; }
        internal Text DifficultyModalUnlockCodeFeedbackText { get => _difficultyModalUnlockCodeFeedbackText; set => _difficultyModalUnlockCodeFeedbackText = value; }
        internal Button StartBattleButton { get => _startBattleButton; set => _startBattleButton = value; }

        internal GameObject SettingsModalPanel { get => _settingsModalPanel; set => _settingsModalPanel = value; }
        internal Slider SettingsBgmSlider { get => _settingsBgmSlider; set => _settingsBgmSlider = value; }
        internal Text SettingsBgmValueText { get => _settingsBgmValueText; set => _settingsBgmValueText = value; }
        internal Slider SettingsSfxSlider { get => _settingsSfxSlider; set => _settingsSfxSlider = value; }
        internal Text SettingsSfxValueText { get => _settingsSfxValueText; set => _settingsSfxValueText = value; }
        internal Button[] DifficultyButtonsArray { get => _difficultyButtons; set => _difficultyButtons = value; }
        internal Text DifficultyDescriptionText { get => _difficultyDescriptionText; set => _difficultyDescriptionText = value; }
        internal Text SettingsUnlockStatusText { get => _settingsUnlockStatusText; set => _settingsUnlockStatusText = value; }
        internal InputField UnlockCodeInputField { get => _unlockCodeInputField; set => _unlockCodeInputField = value; }
        internal Button UnlockCodeConfirmButton { get => _unlockCodeConfirmButton; set => _unlockCodeConfirmButton = value; }
        internal Text UnlockCodeFeedbackText { get => _unlockCodeFeedbackText; set => _unlockCodeFeedbackText = value; }
        internal GameObject PlayerNameModalPanel { get => _playerNameModalPanel; set => _playerNameModalPanel = value; }
        internal InputField PlayerNameInputField { get => _playerNameInputField; set => _playerNameInputField = value; }
        internal Text PlayerNameValidationText { get => _playerNameValidationText; set => _playerNameValidationText = value; }
        internal Button PlayerNameConfirmButton { get => _playerNameConfirmButton; set => _playerNameConfirmButton = value; }

        internal Button[] LevelButtonsArray { get => _levelButtons; set => _levelButtons = value; }
        internal Text SquadQueueTitleText { get => _squadQueueTitleText; set => _squadQueueTitleText = value; }
        internal Transform SquadQueueContainer { get => _squadQueueContainer; set => _squadQueueContainer = value; }
        internal Text EnemyPreviewHeaderText { get => _enemyPreviewHeaderText; set => _enemyPreviewHeaderText = value; }
        internal Transform EnemyPreviewContainer { get => _enemyPreviewContainer; set => _enemyPreviewContainer = value; }
        internal Image Skill1Icon { get => _skill1Icon; set => _skill1Icon = value; }
        internal Image Skill2Icon { get => _skill2Icon; set => _skill2Icon = value; }
        internal Image TacticalSkill1Icon { get => _tacticalSkill1Icon; set => _tacticalSkill1Icon = value; }
        internal Image TacticalSkill2Icon { get => _tacticalSkill2Icon; set => _tacticalSkill2Icon = value; }
        internal Text Skill1HealInfoText { get => _skill1HealInfoText; set => _skill1HealInfoText = value; }
        internal Text Skill2HintText { get => _skill2HintText; set => _skill2HintText = value; }
        internal GameObject SkillDetailTooltipPanel { get => _skillDetailTooltipPanel; set => _skillDetailTooltipPanel = value; }
        internal RectTransform SkillDetailTooltipRect { get => _skillDetailTooltipRect; set => _skillDetailTooltipRect = value; }
        internal Image SkillDetailTooltipIcon { get => _skillDetailTooltipIcon; set => _skillDetailTooltipIcon = value; }
        internal Text SkillDetailTooltipTitleText { get => _skillDetailTooltipTitleText; set => _skillDetailTooltipTitleText = value; }
        internal Text SkillDetailTooltipBodyText { get => _skillDetailTooltipBodyText; set => _skillDetailTooltipBodyText = value; }
        internal Text SkillDetailTooltipStatusText { get => _skillDetailTooltipStatusText; set => _skillDetailTooltipStatusText = value; }

        internal GameObject SaveLoadModalPanel { get => _saveLoadModalPanel; set => _saveLoadModalPanel = value; }
        internal Text SaveLoadTitleText { get => _saveLoadTitleText; set => _saveLoadTitleText = value; }
        internal Text SaveLoadSubtitleText { get => _saveLoadSubtitleText; set => _saveLoadSubtitleText = value; }
        internal GameObject SaveNameInputBox { get => _saveNameInputBox; set => _saveNameInputBox = value; }
        internal InputField SaveNameInputField { get => _saveNameInputField; set => _saveNameInputField = value; }
        internal Transform SaveSlotListContainer { get => _saveSlotListContainer; set => _saveSlotListContainer = value; }
        internal Button SaveLoadConfirmButton { get => _saveLoadConfirmButton; set => _saveLoadConfirmButton = value; }
        internal Text SaveLoadConfirmButtonText { get => _saveLoadConfirmButtonText; set => _saveLoadConfirmButtonText = value; }
        internal Button SaveLoadCancelButton { get => _saveLoadCancelButton; set => _saveLoadCancelButton = value; }
        internal Text SaveLoadCancelButtonText { get => _saveLoadCancelButtonText; set => _saveLoadCancelButtonText = value; }

        internal void RaiseDifficultyChanged(DifficultyLevel difficulty) => OnDifficultyChanged?.Invoke(difficulty);
        internal void RaiseUnlockCodeSubmitted(string code) => OnUnlockCodeSubmitted?.Invoke(code);
        internal void RaisePlayerNameConfirmed(string name) => OnPlayerNameConfirmed?.Invoke(name);
        internal void RaisePlayerNameCancelled() => OnPlayerNameCancelled?.Invoke();
        internal void RaiseBgmVolumeChanged(float value) => OnBgmVolumeChanged?.Invoke(value);
        internal void RaiseSfxVolumeChanged(float value) => OnSfxVolumeChanged?.Invoke(value);
        internal void RaiseUiFeedbackClicked() => OnUiFeedbackClicked?.Invoke();
        internal void RaiseOpenSettingsClicked() => OnOpenSettingsClicked?.Invoke();
        internal void RaiseCloseSettingsClicked() => OnCloseSettingsClicked?.Invoke();
        internal void RaiseSaveToEmptySlotConfirmed(int slotIndex, string customName) => OnSaveToEmptySlotConfirmed?.Invoke(slotIndex, customName);
        internal void RaiseSaveReplaceSlotConfirmed(int slotIndex, string customName) => OnSaveReplaceSlotConfirmed?.Invoke(slotIndex, customName);
        internal void RaiseLoadSlotSelected(int slotIndex) => OnLoadSlotSelected?.Invoke(slotIndex);
        internal void RaiseDeleteSaveSlotRequested(int slotIndex) => OnDeleteSaveSlotRequested?.Invoke(slotIndex);
        internal void RaiseSaveLoadModalCancelled() => OnSaveLoadModalCancelled?.Invoke();

        internal void ForceCloseHelpOverlay()
        {
            _isHelpVisible = false;
            SetActiveSafe(_helpReferencePanel, false);
        }

        internal void SetScreen(AppScreenState screen)
        {
            _currentScreen = screen;
            SetActiveSafe(_mainMenuPanel, screen == AppScreenState.MainMenu);
            SetActiveSafe(_squadPrepPanel, screen == AppScreenState.SquadPrep);
            SetActiveSafe(_battleHudPanel, screen == AppScreenState.Battle || screen == AppScreenState.Paused);
            SetActiveSafe(_pauseOverlayPanel, screen == AppScreenState.Paused);
            SetActiveSafe(_resultOverlayPanel, screen == AppScreenState.Result);
            SetActiveSafe(_highScoresPanel, screen == AppScreenState.HighScores);
            SetActiveSafe(MainMenuPresenter.StartupErrorPanel, screen == AppScreenState.StartupError);
        }

        internal static void SetActiveSafe(GameObject go, bool active)
        {
            if (go != null)
            {
                go.SetActive(active);
            }
        }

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
            ForceCloseHelpOverlay();
            HideSaveLoadModal();
            HideSettingsModal();
            HideDifficultyModal();
            HidePlayerNameModal();
            HideSkillDetailTooltip();
            SetActiveSafe(_combatPreviewPanel, false);
            SetActiveSafe(_notificationPanel, false);
            ApplyMinimalistUiThemeFallback();
        }

        private void OnDestroy()
        {
            TooltipPresenter.UnbindSkillRightClickHandlers();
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
            TooltipPresenter.PollDismiss();
            BattlePresenter.TickTimers(Time.unscaledDeltaTime);
        }

        // --- Binding & Presenter Forwarding ---
        public void BindVisualSource(BattleView battleView) => _visualSource = battleView;

        public void BindBalanceConfig(BalanceConfig balanceConfig)
        {
            _balanceConfig = balanceConfig;
            BattlePresenter.RefreshBalanceConfig();
        }

        public void SetPlayerName(string playerName)
        {
            _currentPlayerName = CampaignProfile.TryValidatePlayerName(playerName, out string normalized, out _)
                ? normalized
                : CampaignProfile.DefaultPlayerName;
        }

        public void ShowMainMenu(bool hasSavedBattle) => MainMenuPresenter.ShowMainMenu(hasSavedBattle);
        public void SetMainMenuContinueLevel(int unlockedLevelIndex) => MainMenuPresenter.SetMainMenuContinueLevel(unlockedLevelIndex);
        public void RefreshAudioButtonStates(bool isBgmMuted, bool isSfxMuted) => MainMenuPresenter.RefreshAudioButtonStates(isBgmMuted, isSfxMuted);
        public void ShowStartupError(string message) => MainMenuPresenter.ShowStartupError(message);
        public void HideStartupError() => MainMenuPresenter.HideStartupError();

        public void ShowSquadPrep(LevelDefinition level, int unlockedLevelIndex, IReadOnlyList<SquadSlotSelection> currentSelections) =>
            SquadPrepPresenter.ShowSquadPrep(level, unlockedLevelIndex, currentSelections);

        public static string FormatSquadPrepSummary(LevelDefinition level, int unlockedLevelIndex) =>
            SquadPrepPresenter.FormatSquadPrepSummary(level, unlockedLevelIndex);

        public void ShowBattleHud(BattleSession session, string levelTitle) => BattlePresenter.ShowBattleHud(session, levelTitle);
        public void SetPausedOverlay(bool paused) => BattlePresenter.SetPausedOverlay(paused);
        public void ClearActiveBattleState() => BattlePresenter.ClearActiveBattleState();
        public void ShowAiActionBanner(string message) => BattlePresenter.ShowAiActionBanner(message);
        public void ShowSelectedUnit(Unit unit, TerrainType currentTerrain) => BattlePresenter.ShowSelectedUnit(unit, currentTerrain);
        public void ShowDefenseStructureInfo(DefenseStructure structure, HexTile tile) => BattlePresenter.ShowDefenseStructureInfo(structure, tile);
        public void ShowMovePreview(MovePreview preview, Unit selectedUnit) => BattlePresenter.ShowMovePreview(preview, selectedUnit);
        public void ShowTerrainPreview(HexTile tile, Unit occupant = null) => BattlePresenter.ShowTerrainPreview(tile, occupant);
        public void ShowCombatPreview(CombatPreview preview, Unit attacker, Unit defender) => BattlePresenter.ShowCombatPreview(preview, attacker, defender);
        public void ShowSkillPreview(SkillPreview preview, string skillId) => BattlePresenter.ShowSkillPreview(preview, skillId);
        public void HideCombatPreview() => BattlePresenter.HideCombatPreview();
        public void ShowNotification(string message, bool isError = false, float? durationOverride = null) => BattlePresenter.ShowNotification(message, isError, durationOverride);
        public void ShowBattleResult(BattleOutcome outcome, ScoreBreakdown breakdown, int levelIndex, bool hasNextLevel) =>
            BattlePresenter.ShowBattleResult(outcome, breakdown, levelIndex, hasNextLevel);
        public void RefreshTacticalSkillButtons(BattleSession session, string activeTacticalSkillId = null) =>
            BattlePresenter.RefreshTacticalSkillButtons(session, activeTacticalSkillId);
        public void TriggerSkillReadyFlash(float duration = 1.6f) => BattlePresenter.TriggerSkillReadyFlash(duration);

        public static string FormatDifficultyShortLabel(DifficultyLevel difficulty) => BattleHudPresenter.FormatDifficultyShortLabel(difficulty);
        public static string FormatScoreMultiplierText(float multiplier) => BattleHudPresenter.FormatScoreMultiplierText(multiplier);
        public static string FormatVictorySummary(ScoreBreakdown breakdown) => BattleHudPresenter.FormatVictorySummary(breakdown);

        public void ShowHighScores(IReadOnlyList<HighScoreEntry> entries) => HighScorePresenter.ShowHighScores(entries);
        public void ShowHighScoresByLevel(IReadOnlyDictionary<string, IReadOnlyList<HighScoreEntry>> scoresByLevel, int initialLevelIndex = 1) =>
            HighScorePresenter.ShowHighScoresByLevel(scoresByLevel, initialLevelIndex);
        public void SelectHighScoreTab(int levelIndex) => HighScorePresenter.SelectHighScoreTab(levelIndex);

        public void ShowSettingsModal(float bgmVolume, float sfxVolume, int unlockedLevelIndex) =>
            SettingsPresenter.ShowSettingsModal(bgmVolume, sfxVolume, unlockedLevelIndex);
        public void ShowSettingsModal(float bgmVolume, float sfxVolume, int unlockedLevelIndex, DifficultyLevel difficulty) =>
            SettingsPresenter.ShowSettingsModal(bgmVolume, sfxVolume, unlockedLevelIndex, difficulty);
        public void HideSettingsModal() => SettingsPresenter.HideSettingsModal();
        public void ShowUnlockCodeResult(bool success, string message, int unlockedLevelIndex) =>
            SettingsPresenter.ShowUnlockCodeResult(success, message, unlockedLevelIndex);
        public void ShowPlayerNameModal(string currentPlayerName) => SettingsPresenter.ShowPlayerNameModal(currentPlayerName);
        public void HidePlayerNameModal() => SettingsPresenter.HidePlayerNameModal();
        public void ShowPlayerNameError(string errorMessage) => SettingsPresenter.ShowPlayerNameError(errorMessage);
        public void SetSelectedDifficulty(DifficultyLevel difficulty) => SettingsPresenter.SetSelectedDifficulty(difficulty);
        public void ShowDifficultyModal() => SettingsPresenter.ShowDifficultyModal();
        public void ShowDifficultyModal(DifficultyLevel difficulty) => SettingsPresenter.ShowDifficultyModal(difficulty);
        public void HideDifficultyModal() => SettingsPresenter.HideDifficultyModal();

        public void ShowLoadSlotsModal(IReadOnlyList<SaveSlotInfo> slots) => SaveLoadPresenter.ShowLoadSlotsModal(slots);
        public void ShowSaveNewModal(
            IReadOnlyList<SaveSlotInfo> slots,
            string defaultSaveName,
            int levelIndex,
            int currentRound) =>
            SaveLoadPresenter.ShowSaveNewModal(slots, defaultSaveName, levelIndex, currentRound);
        public void ShowSaveFullDeleteModal(
            IReadOnlyList<SaveSlotInfo> slots,
            string defaultSaveName,
            int levelIndex,
            int currentRound) =>
            SaveLoadPresenter.ShowSaveFullDeleteModal(slots, defaultSaveName, levelIndex, currentRound);
        public void HideSaveLoadModal() => SaveLoadPresenter.HideSaveLoadModal();

        public static int ResolveHealAmount(BalanceConfig balanceConfig, ISkill skill = null) =>
            SkillTooltipPresenter.ResolveHealAmount(balanceConfig, skill);
        public static string FormatHealSubtitle(BalanceConfig balanceConfig, ISkill skill = null) =>
            SkillTooltipPresenter.FormatHealSubtitle(balanceConfig, skill);
        public static SkillDetailTooltipModel BuildSkillDetailTooltipModel(
            ISkill skill,
            Unit ownerUnit,
            BalanceConfig balanceConfig,
            TurnPhase currentPhase = TurnPhase.PlayerPhase) =>
            SkillTooltipPresenter.BuildSkillDetailTooltipModel(skill, ownerUnit, balanceConfig, currentPhase);
        public static Vector2 ComputeSkillDetailTooltipAnchoredPosition(
            Rect containerBounds,
            Rect buttonLocalRect,
            Vector2 tooltipSize,
            float topBarSafeCut = 104f,
            float edgePadding = 16f,
            float gapAboveButton = 14f) =>
            SkillTooltipPresenter.ComputeSkillDetailTooltipAnchoredPosition(
                containerBounds,
                buttonLocalRect,
                tooltipSize,
                topBarSafeCut,
                edgePadding,
                gapAboveButton);
        public void ToggleSelectedUnitSkill2Tooltip() => TooltipPresenter.ToggleSelectedUnitSkill2Tooltip();
        public void ToggleTacticalSkillTooltip(int tacticalSlotIndex) => TooltipPresenter.ToggleTacticalSkillTooltip(tacticalSlotIndex);
        public void HideSkillDetailTooltip() => TooltipPresenter.HideSkillDetailTooltip();
        public bool ConsumeSkillDetailTooltipOnCancel() => TooltipPresenter.ConsumeSkillDetailTooltipOnCancel();

        // --- UI Button Forwarding Entry Points ---
        public void TriggerNewCampaign() => OnNewCampaignClicked?.Invoke();
        public void TriggerContinueCampaign() => OnContinueCampaignClicked?.Invoke();
        public void TriggerContinue() => OnContinueClicked?.Invoke();
        public void TriggerHighScores() => OnHighScoresClicked?.Invoke();
        public void TriggerExitGame() => OnExitGameClicked?.Invoke();
        public void TriggerSelectLevel(string levelId) => OnLevelSelected?.Invoke(levelId);
        public void TriggerStartBattle(IReadOnlyList<SquadSlotSelection> selections) => OnStartBattleClicked?.Invoke(selections);
        public void TriggerStartBattleCurrentSquad() => SquadPrepPresenter.TriggerStartBattleCurrentSquad();
        public void TriggerAddSquadUnit(string unitClassName) => SquadPrepPresenter.TriggerAddSquadUnit(unitClassName);
        public void TriggerRemoveSquadUnit(string unitClassName) => SquadPrepPresenter.TriggerRemoveSquadUnit(unitClassName);
        public void TriggerRemoveSquadSlotAt(int slotIndex) => SquadPrepPresenter.TriggerRemoveSquadSlotAt(slotIndex);
        public void TriggerRemoveLastSquadUnit() => SquadPrepPresenter.TriggerRemoveLastSquadUnit();
        public void TriggerClearSquad() => SquadPrepPresenter.TriggerClearSquad();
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
        public void TriggerResetActiveLevelHighScores() => OnResetHighScoresForLevelClicked?.Invoke($"level_{ActiveHighScoreTabLevelIndex:D2}");
        public void TriggerReplaySquadTutorial() => OnReplaySquadTutorialClicked?.Invoke();
        public void TriggerReplayBattleTutorial() => OnReplayBattleTutorialClicked?.Invoke();
        public void TriggerBgmVolumeChanged(float volume) => OnBgmVolumeChanged?.Invoke(volume);
        public void TriggerSfxVolumeChanged(float volume) => OnSfxVolumeChanged?.Invoke(volume);
        public void TriggerToggleBgmMute() => OnToggleBgmMuteClicked?.Invoke();
        public void TriggerToggleSfxMute() => OnToggleSfxMuteClicked?.Invoke();
        public void TriggerToggleAllAudioMute() => OnToggleAllAudioMuteClicked?.Invoke();

        public void TriggerOpenSettings() => SettingsPresenter.TriggerOpenSettings();
        public void TriggerCloseSettings() => SettingsPresenter.TriggerCloseSettings();
        public void TriggerSelectDifficulty(int difficultyIndex) => SettingsPresenter.TriggerSelectDifficulty(difficultyIndex);
        public void TriggerSelectDifficulty(DifficultyLevel difficulty) => SettingsPresenter.TriggerSelectDifficulty(difficulty);
        public void TriggerOpenDifficultyModal() => SettingsPresenter.TriggerOpenDifficultyModal();
        public void TriggerCloseDifficultyModal() => SettingsPresenter.TriggerCloseDifficultyModal();
        public void TriggerSelectDifficultyFromModal(int difficultyIndex) => SettingsPresenter.TriggerSelectDifficultyFromModal(difficultyIndex);
        public void TriggerSelectDifficultyFromModal(DifficultyLevel difficulty) => SettingsPresenter.TriggerSelectDifficultyFromModal(difficulty);
        public void TriggerSubmitUnlockCode() => SettingsPresenter.TriggerSubmitUnlockCode();
        public void TriggerSubmitDifficultyModalUnlockCode() => SettingsPresenter.TriggerSubmitDifficultyModalUnlockCode();
        public void TriggerConfirmPlayerName() => SettingsPresenter.TriggerConfirmPlayerName();
        public void TriggerCancelPlayerName() => SettingsPresenter.TriggerCancelPlayerName();
        public void TriggerSettingsBgmSliderChanged(float value) => SettingsPresenter.TriggerSettingsBgmSliderChanged(value);
        public void TriggerSettingsSfxSliderChanged(float value) => SettingsPresenter.TriggerSettingsSfxSliderChanged(value);

        public void TriggerConfirmSaveToFirstEmptySlot() => SaveLoadPresenter.TriggerConfirmSaveToFirstEmptySlot();
        public void TriggerSlotPrimaryAction(int slotIndex) => SaveLoadPresenter.TriggerSlotPrimaryAction(slotIndex);
        public void TriggerSlotDeleteAction(int slotIndex) => SaveLoadPresenter.TriggerSlotDeleteAction(slotIndex);
        public void TriggerCancelSaveLoadModal() => SaveLoadPresenter.TriggerCancelSaveLoadModal();

        // --- IGameObserver Implementation ---
        public void OnUnitMoved(string unitId, IReadOnlyList<HexCoord> path) => BattlePresenter.OnUnitMoved(unitId, path);
        public void OnUnitDamaged(string attackerId, string targetId, int damage, bool isCounter, bool isFlanking) =>
            BattlePresenter.OnUnitDamaged(attackerId, targetId, damage, isCounter, isFlanking);
        public void OnSkillUsed(string casterId, SkillType skillType, HexCoord targetCoord) =>
            BattlePresenter.OnSkillUsed(casterId, skillType, targetCoord);
        public void OnUnitDefeated(string unitId) => BattlePresenter.OnUnitDefeated(unitId);
        public void OnBossPhaseChanged(string bossId) => BattlePresenter.OnBossPhaseChanged(bossId);
        public void OnTurnChanged(int round, TurnPhase phase) => BattlePresenter.OnTurnChanged(round, phase);
        public void OnBattleEnded(BattleOutcome outcome, ScoreBreakdown breakdown) => BattlePresenter.OnBattleEnded(outcome, breakdown);
    }
}
