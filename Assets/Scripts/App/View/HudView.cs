using System;
using System.Collections.Generic;
using System.Text;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Interfaces;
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
        HighScores = 5
    }

    /// <summary>
    /// Thin HUD & Menu UI Adapter implementing IGameObserver.
    /// Displays Main Menu, Squad Prep (7-level selector with red active border, enemy formation preview,
    /// visual unit logo roster queue, fixed slot selection), Battle HUD with skill icons,
    /// Combat Preview, live AI action status banner, Pause Menu, Result Overlay, High Scores, and Help Reference.
    /// Contains ZERO domain logic.
    /// </summary>
    public sealed class HudView : MonoBehaviour, IGameObserver
    {
        private const string SquadPrepDeploymentPrompt =
            "Ấn vào quân để sắp xếp đội hình (giới hạn 2 hàng đầu), sau đó nhấn BẮT ĐẦU TRẬN [Enter]!";

        private static readonly Color ColLevelSelectedBorder = new Color(0.92f, 0.22f, 0.20f, 1.0f);
        private static readonly Color ColLevelSelectedBg = new Color(0.54f, 0.39f, 0.22f, 1.0f);
        private static readonly Color ColLevelNormalBg = new Color(0.35f, 0.41f, 0.48f, 1.0f);

        // Distinct medieval Victory (radiant gold + royal emerald) vs Defeat (deep crimson + somber ash) palettes
        private static readonly Color ColVictoryTitle = new Color(1.0f, 0.87f, 0.34f, 1.0f);
        private static readonly Color ColVictoryTitleOutline = new Color(0.24f, 0.15f, 0.03f, 0.96f);
        private static readonly Color ColVictoryTitleShadow = new Color(0.04f, 0.10f, 0.07f, 0.86f);
        private static readonly Color ColVictorySubtitle = new Color(0.62f, 0.94f, 0.76f, 1.0f);
        private static readonly Color ColVictoryBannerBg = new Color(0.13f, 0.30f, 0.23f, 0.96f);
        private static readonly Color ColVictoryBannerBorder = new Color(0.98f, 0.82f, 0.34f, 0.96f);
        private static readonly Color ColVictoryDivider = new Color(0.96f, 0.80f, 0.36f, 0.92f);
        private static readonly Color ColVictoryCardBg = new Color(0.35f, 0.28f, 0.19f, 0.97f);
        private static readonly Color ColVictorySummaryText = new Color(0.97f, 0.95f, 0.88f, 1.0f);

        private static readonly Color ColDefeatTitle = new Color(0.88f, 0.26f, 0.24f, 1.0f);
        private static readonly Color ColDefeatTitleOutline = new Color(0.14f, 0.04f, 0.05f, 0.96f);
        private static readonly Color ColDefeatTitleShadow = new Color(0.04f, 0.03f, 0.03f, 0.90f);
        private static readonly Color ColDefeatSubtitle = new Color(0.75f, 0.70f, 0.70f, 1.0f);
        private static readonly Color ColDefeatBannerBg = new Color(0.24f, 0.11f, 0.12f, 0.96f);
        private static readonly Color ColDefeatBannerBorder = new Color(0.68f, 0.24f, 0.24f, 0.88f);
        private static readonly Color ColDefeatDivider = new Color(0.62f, 0.25f, 0.25f, 0.84f);
        private static readonly Color ColDefeatCardBg = new Color(0.25f, 0.21f, 0.21f, 0.97f);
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
        [SerializeField] private Text _combatPreviewText;
        [SerializeField] private Text _resultTitleText;
        [SerializeField] private Text _resultSubtitleText;
        [SerializeField] private Image _resultBannerBackground;
        [SerializeField] private Image _resultBannerBorder;
        [SerializeField] private Image _resultDividerImage;
        [SerializeField] private Text _resultSummaryText;
        [SerializeField] private Text _highScoresText;
        [SerializeField] private Text _squadPrepSummaryText;
        [SerializeField] private Text _notificationText;
        [SerializeField] private Button _continueButton;
        [SerializeField] private Button _nextLevelButton;
        [SerializeField] private Button _skill1Button;
        [SerializeField] private Button _skill2Button;
        [SerializeField] private Button _tacticalSkill1Button;
        [SerializeField] private Button _tacticalSkill2Button;
        [SerializeField] private Button _endTurnButton;
        [SerializeField] private Button _battleSquadPrepButton;
        [SerializeField] private Button _pauseSquadPrepButton;
        [SerializeField] private Button _battleMuteAllButton;
        [SerializeField] private Button _pauseToggleBgmButton;
        [SerializeField] private Button _pauseToggleSfxButton;
        [SerializeField] private Button _mainMenuMuteButton;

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

        [Header("Notification Timing")]
        [SerializeField] private float _notificationDuration = 3.5f;

        [Header("Optional Custom Medieval UI Sprites (Để trống sẽ dùng họa tiết Trung cổ 9-slice)")]
        [SerializeField] private Sprite _customBackdropVignetteSprite;
        [SerializeField] private Sprite _customBackdropPatternSprite;
        [SerializeField] private Sprite _customPanelCardSprite;
        [SerializeField] private Sprite _customSubPanelSprite;
        [SerializeField] private Sprite _customHudBarSprite;
        [SerializeField] private Sprite _customButtonStandardSprite;
        [SerializeField] private Sprite _customButtonPrimarySprite;
        [SerializeField] private Sprite _customSelectionFrameSprite;
        [SerializeField] private Sprite _customDividerLineSprite;

        private AppScreenState _currentScreen = AppScreenState.MainMenu;
        private string _lastNotification = string.Empty;
        private float _notificationTimer;
        private float _lastNotificationDuration;
        private bool _isAiActionBannerActive;
        private bool _isHelpVisible;
        private bool _hasSavedBattle;
        private bool _lastBgmMuted;
        private bool _lastSfxMuted;
        private int _activeMaxTurnLimit;
        private BattleSession _activeSession;
        private LevelDefinition _prepLevel;
        private int _prepUnlockedLevelIndex = 1;
        private readonly List<UnitClass> _prepDraftClasses = new List<UnitClass>();

        private BattleView _visualSource;
        private ProceduralHexSpriteFactory _fallbackSprites;
        private ProceduralUiSpriteFactory _uiSprites;
        private readonly Dictionary<Button, Image> _levelSelectionBorders = new Dictionary<Button, Image>();

        public event Action OnNewCampaignClicked;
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
        public event Action<string> OnSubmitHighScoreClicked;
        public event Action OnResetHighScoresClicked;
        public event Action<float> OnBgmVolumeChanged;
        public event Action<float> OnSfxVolumeChanged;
        public event Action OnToggleBgmMuteClicked;
        public event Action OnToggleSfxMuteClicked;
        public event Action OnToggleAllAudioMuteClicked;
        public event Action OnUiFeedbackClicked;

        public AppScreenState CurrentScreen => _currentScreen;
        public string LastNotification => _lastNotification;
        public float LastNotificationDuration => _lastNotificationDuration;
        public bool IsHelpVisible => _isHelpVisible;
        public IReadOnlyList<UnitClass> PrepDraftClasses => _prepDraftClasses;

        public RectTransform BattleHudCanvasRoot => _battleHudPanel != null ? _battleHudPanel.transform.parent as RectTransform : null;
        public RectTransform TopBarRect => _battleHudPanel != null ? _battleHudPanel.transform.Find("TopBar") as RectTransform : null;
        public RectTransform BottomBarRect => _battleHudPanel != null ? _battleHudPanel.transform.Find("BottomBar") as RectTransform : null;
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

        private void Awake()
        {
            _isHelpVisible = false;
            SetActiveSafe(_helpReferencePanel, false);
            SetActiveSafe(_combatPreviewPanel, false);
            SetActiveSafe(_notificationPanel, false);
            ApplyMinimalistUiThemeFallback();
        }

        private void OnDestroy()
        {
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
            if (!_isAiActionBannerActive && _notificationTimer > 0f)
            {
                _notificationTimer -= Time.unscaledDeltaTime;
                if (_notificationTimer <= 0f && _notificationPanel != null)
                {
                    _notificationPanel.SetActive(false);
                }
            }
        }

        public void BindVisualSource(BattleView battleView)
        {
            _visualSource = battleView;
        }

        public void ShowMainMenu(bool hasSavedBattle)
        {
            _hasSavedBattle = hasSavedBattle;
            ShowAiActionBanner(null);
            SetScreen(AppScreenState.MainMenu);
            HideLegacyMainMenuSubtitle();
            RefreshAudioButtonStates(_lastBgmMuted, _lastSfxMuted);
            if (_continueButton != null)
            {
                _continueButton.interactable = _hasSavedBattle;
            }
        }

        public void ShowSquadPrep(LevelDefinition level, int unlockedLevelIndex, IReadOnlyList<SquadSlotSelection> currentSelections)
        {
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
            RefreshSelectedLevelHighlight(level != null ? level.LevelIndex : 1);
            RefreshClassCardIcons();
            RefreshSquadPrepSummary();
            RefreshSquadQueueVisuals();
            RefreshEnemyPreviewVisuals();
        }

        public void ShowBattleHud(BattleSession session, string levelTitle)
        {
            SetScreen(AppScreenState.Battle);
            EnsureBattleHudActionButtonsBound();
            EnsureSkillButtonIconsBound();
            RefreshAudioButtonStates(_lastBgmMuted, _lastSfxMuted);
            _activeSession = session;
            if (session == null)
            {
                return;
            }

            _activeMaxTurnLimit = session.MaxTurnLimit;
            UpdateTurnHeader(session.CurrentRound, session.CurrentPhase, _activeMaxTurnLimit);
            UpdateEndTurnButtonLabel(session.CurrentPhase);
            RefreshTacticalSkillButtons(session, null);
            if (_objectiveText != null)
            {
                _objectiveText.text = $"{levelTitle} — {FormatObjective(session.ObjectiveType, session.TargetTurns)}";
            }

            ShowSelectedUnit(null, TerrainType.Plain);
            HideCombatPreview();
        }

        public void SetPausedOverlay(bool paused)
        {
            if (paused)
            {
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
            _activeMaxTurnLimit = 0;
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

            Color activeCol = new Color(0.25f, 0.56f, 0.34f, 1.0f);
            Color partialCol = new Color(0.72f, 0.48f, 0.21f, 1.0f);
            Color mutedCol = new Color(0.68f, 0.24f, 0.22f, 1.0f);

            UpdateAudioToggleButton(
                _battleMuteAllButton,
                allMuted ? "Loa: TẮT" : (partialMuted ? "Loa: 1 PHẦN" : "Loa: BẬT"),
                allMuted ? mutedCol : (partialMuted ? partialCol : activeCol));

            UpdateAudioToggleButton(
                _mainMenuMuteButton,
                allMuted ? "Âm thanh: TẮT" : (partialMuted ? "Âm thanh: 1 PHẦN" : "Âm thanh: BẬT"),
                allMuted ? mutedCol : (partialMuted ? partialCol : activeCol));

            UpdateAudioToggleButton(
                _pauseToggleBgmButton,
                isBgmMuted ? "BGM: TẮT" : "BGM: BẬT",
                isBgmMuted ? mutedCol : activeCol);

            UpdateAudioToggleButton(
                _pauseToggleSfxButton,
                isSfxMuted ? "SFX: TẮT" : "SFX: BẬT",
                isSfxMuted ? mutedCol : activeCol);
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

        private static void UpdateAudioToggleButton(Button button, string labelText, Color bgColor)
        {
            if (button == null)
            {
                return;
            }

            Text txt = button.GetComponentInChildren<Text>();
            if (txt != null)
            {
                txt.text = labelText;
            }

            Image img = button.GetComponent<Image>();
            if (img != null)
            {
                img.color = bgColor;
            }
        }

        public readonly struct HelpSectionSpec
        {
            public readonly string CardName;
            public readonly string Title;
            public readonly string BodyRichText;
            public readonly Color AccentColor;
            public readonly Color HeaderBgColor;

            public HelpSectionSpec(string cardName, string title, string bodyRichText, Color accentColor, Color headerBgColor)
            {
                CardName = cardName;
                Title = title;
                BodyRichText = bodyRichText;
                AccentColor = accentColor;
                HeaderBgColor = headerBgColor;
            }
        }

        public static HelpSectionSpec[] GetHelpSectionSpecs()
        {
            return new[]
            {
                new HelpSectionSpec(
                    "Card_CombatTerrain",
                    "I. CHIẾN ĐẤU, KHẮC CHẾ & ĐỊA HÌNH",
                    "<color=#F6C756><b>• Tam giác Vũ khí:</b></color> Kiếm (Sword) > Rìu (Axe) > Thương (Lance) > Kiếm\n" +
                    "  Khắc chế: <b>+25%</b> sát thương  |  Bị khắc: <b>-20%</b> sát thương.\n" +
                    "<color=#F6C756><b>• Đánh sườn / Kẹp đôi (Flanking):</b></color> Khi đánh cận chiến chủ động có đồng minh đứng cạnh mục tiêu ở góc sườn 120° hoặc đối diện 180° được <b>+20% ATK</b>.\n" +
                    "<color=#F6C756><b>• Cung thủ (Archer):</b></color> Tầm bắn <b>2 ô</b> (<b>2–3 ô</b> trên Đồi), bắn tầm xa <b>không bị cận chiến phản công</b>; không phản công cận chiến.\n" +
                    "<color=#F6C756><b>• Địa hình chiến thuật:</b></color>\n" +
                    "  - <b>Đồng bằng (Plain):</b> 1 MP, +0 DEF.\n" +
                    "  - <b>Rừng (Forest):</b> 2 MP, <b>+3 DEF</b> — lý tưởng để phòng thủ giữ tuyến.\n" +
                    "  - <b>Đồi (Hill):</b> 2 MP, <b>+2 DEF</b>, <b>+10% ATK</b>, <b>+1 tầm bắn</b> cho Cung thủ.\n" +
                    "  - <b>Chướng ngại (Obstacle):</b> Chặn di chuyển & đâm xuyên; Cung thủ bắn qua được.\n" +
                    "  - <b>Chốt Phòng thủ (DefensePoint):</b> Ô cờ vàng cần bảo vệ trong màn Thủ thành.",
                    new Color(0.95f, 0.80f, 0.44f, 1.0f),
                    new Color(0.22f, 0.17f, 0.12f, 0.98f)),
                new HelpSectionSpec(
                    "Card_UnitSkills",
                    "II. KỸ NĂNG ĐƠN VỊ (SKILL 1 & SKILL 2)",
                    "<color=#9AD4EB><b>• Skill 1 [1] — Hồi máu (Heal, mọi binh chủng):</b></color>\n" +
                    "  Hồi <b>+25 HP</b> cho bản thân hoặc đồng minh kề cận (tầm 0–1), <b>tối đa 1 lần/trận</b>.\n" +
                    "<color=#9AD4EB><b>• Skill 2 [2] — Kỹ năng riêng từng lớp:</b></color>\n" +
                    "  - <b>Kiếm (Sword, CD 3):</b> Tăng <b>+35% ATK</b> cho đòn kế tiếp và <b>đánh ngay trong lượt</b> (không mất lượt hành động).\n" +
                    "  - <b>Rìu (Axe, CD 4):</b> Chém quay gây sát thương lên toàn bộ địch trong <b>1 ô xung quanh (6 ô kề)</b>, không bị phản công.\n" +
                    "  - <b>Thương (Lance, CD 4):</b> Đâm xuyên thẳng <b>2 ô liên tiếp</b> theo hướng chọn, không phản công (dừng ngay khi gặp Obstacle).\n" +
                    "  - <b>Khiên (Shield, CD 5):</b> Cấp cho bản thân và mỗi đồng minh trong <b>1 ô lục giác xung quanh (6 ô kề)</b> khả năng <b>đỡ 1 lần sát thương (0 ST)</b>, hết hiệu lực sau khi đỡ 1 đòn.\n" +
                    "  - <b>Cung (Archer, CD 4):</b> Bắn mục tiêu (không phản công) rồi <b>nhảy lùi tối đa 2 ô</b> ngược hướng bắn (dừng khi gặp Obstacle, biên hoặc đơn vị khác).",
                    new Color(0.60f, 0.83f, 0.92f, 1.0f),
                    new Color(0.16f, 0.18f, 0.21f, 0.98f)),
                new HelpSectionSpec(
                    "Card_RulesObjectives",
                    "III. XẾP QUÂN, DI CHUYỂN & MỤC TIÊU",
                    "<color=#8AD89A><b>• Xếp đội hình đầu trận:</b></color> Nhấp quân phe ta rồi chọn ô sáng xanh ngọc để di chuyển hoặc hoán đổi vị trí trong <b>2 hàng đầu</b>, sau đó nhấn <b>BẮT ĐẦU TRẬN [Enter]</b>.\n" +
                    "<color=#8AD89A><b>• Di chuyển & Đường vòng:</b></color> Mỗi đơn vị có <b>2 MP/lượt</b>; hệ thống tự tính <b>đường vòng</b> qua ô trống khi bị Obstacle, địch hoặc đồng minh chắn lối.\n" +
                    "<color=#8AD89A><b>• 2 Kỹ năng Chiến thuật của Người chơi:</b></color>\n" +
                    "  - <b>[3] Pháo Bắn Đá (CD 5, tầm 6):</b> Oanh tạc sát thương mạnh diện rộng 1 vòng.\n" +
                    "  - <b>[4] Mưa Tên Lửa (CD 4, tầm 7):</b> Mưa tên tầm xa diện rộng 1 vòng lên cụm địch.\n" +
                    "<color=#8AD89A><b>• Mục tiêu Chiến dịch 7 Màn:</b></color>\n" +
                    "  - <b>Tiêu diệt:</b> Hạ hết quân địch trong giới hạn lượt.\n" +
                    "  - <b>Thủ thành:</b> Giữ chốt cờ vàng đủ số lượt (hoặc diệt hết địch sớm).\n" +
                    "  - <b>Hạ Thủ lĩnh (Màn 7):</b> Hạ Boss (chuyển Pha 2 mạnh hơn khi HP ≤ 50%).",
                    new Color(0.54f, 0.85f, 0.60f, 1.0f),
                    new Color(0.14f, 0.20f, 0.14f, 0.98f)),
                new HelpSectionSpec(
                    "Card_ControlsHotkeys",
                    "IV. ĐIỀU KHIỂN & PHÍM TẮT WINDOWS",
                    "<color=#F2A66B><b>• Chuột trái (LMB):</b></color> Chọn quân / Di chuyển (ô xanh) / Tấn công (ô đỏ hoặc cam Flank) / Dùng kỹ năng (ô tím).\n" +
                    "<color=#F2A66B><b>• Chuột phải (RMB):</b></color> Hủy chọn đơn vị hoặc hủy chế độ chọn mục tiêu kỹ năng.\n" +
                    "<color=#F2A66B><b>• WASD / Mũi tên:</b></color> Di chuyển Camera  |  <color=#F2A66B><b>Cuộn chuột (Scroll):</b></color> Phóng to / thu nhỏ.\n" +
                    "<color=#F2A66B><b>• Tab:</b></color> Đổi nhanh sang đơn vị đồng minh tiếp theo chưa hành động.\n" +
                    "<color=#F2A66B><b>• Phím 1 / 2:</b></color> Bật Skill 1 (Heal) / Skill 2 riêng của đơn vị đang chọn.\n" +
                    "<color=#F2A66B><b>• Phím 3 / 4:</b></color> Bật Kỹ năng Chiến thuật (Pháo Bắn Đá / Mưa Tên Lửa).\n" +
                    "<color=#F2A66B><b>• Space / E:</b></color> Chờ kết thúc lượt đơn vị đang chọn (tự qua lượt khi cả đội xong).\n" +
                    "<color=#F2A66B><b>• Enter:</b></color> Bắt đầu trận (lúc xếp quân) / Kết thúc lượt Người chơi ngay.\n" +
                    "<color=#F2A66B><b>• F5 / F9:</b></color> Lưu nhanh (Save) / Nạp nhanh (Load) trận đấu.\n" +
                    "<color=#F2A66B><b>• H:</b></color> Mở / Đóng bảng Hướng dẫn này  |  <color=#F2A66B><b>Esc:</b></color> Tạm dừng (Pause).",
                    new Color(0.95f, 0.65f, 0.42f, 1.0f),
                    new Color(0.24f, 0.14f, 0.12f, 0.98f))
            };
        }

        public void ToggleHelpReference()
        {
            _isHelpVisible = !_isHelpVisible;
            OnUiFeedbackClicked?.Invoke();
            if (_helpReferencePanel != null)
            {
                if (_isHelpVisible)
                {
                    SyncHelpReferenceCopy();
                }

                _helpReferencePanel.SetActive(_isHelpVisible);
            }
        }

        private void SyncHelpReferenceCopy()
        {
            if (_helpReferencePanel == null)
            {
                return;
            }

            Transform helpCard = _helpReferencePanel.transform.Find("HelpCard");
            if (helpCard == null)
            {
                return;
            }

            HelpSectionSpec[] specs = GetHelpSectionSpecs();
            Transform gridContainer = helpCard.Find("HelpGridContainer");

            // Upgrade older single-box HelpReferencePanel at runtime to the 4-card structured layout
            if (gridContainer == null)
            {
                Transform legacyBodyBox = helpCard.Find("HelpBodyBox");
                if (legacyBodyBox != null)
                {
                    RectTransform cardRt = helpCard.GetComponent<RectTransform>();
                    if (cardRt != null)
                    {
                        cardRt.sizeDelta = new Vector2(1560f, 980f);
                    }

                    VerticalLayoutGroup cardVlg = helpCard.GetComponent<VerticalLayoutGroup>();
                    if (cardVlg != null)
                    {
                        cardVlg.spacing = 12f;
                        cardVlg.padding = new RectOffset(32, 32, 22, 22);
                    }

                    int insertIdx = legacyBodyBox.GetSiblingIndex();
                    Destroy(legacyBodyBox.gameObject);
                    gridContainer = BuildRuntimeHelpGrid(helpCard, insertIdx, specs);
                }
            }

            if (gridContainer == null)
            {
                return;
            }

            for (int i = 0; i < specs.Length; i++)
            {
                HelpSectionSpec spec = specs[i];
                Transform row = i < 2 ? gridContainer.Find("HelpRowTop") : gridContainer.Find("HelpRowBottom");
                Transform sectionCard = row != null ? row.Find(spec.CardName) : null;
                if (sectionCard == null)
                {
                    continue;
                }

                Transform titleTf = sectionCard.Find("CardHeader/CardTitle");
                if (titleTf != null)
                {
                    Text titleTxt = titleTf.GetComponent<Text>();
                    if (titleTxt != null)
                    {
                        titleTxt.text = spec.Title;
                    }
                }

                Transform bodyTf = sectionCard.Find("CardBody/CardBodyText");
                if (bodyTf != null)
                {
                    Text bodyTxt = bodyTf.GetComponent<Text>();
                    if (bodyTxt != null)
                    {
                        bodyTxt.supportRichText = true;
                        bodyTxt.text = spec.BodyRichText;
                    }
                }
            }
        }

        private Transform BuildRuntimeHelpGrid(Transform helpCard, int siblingIndex, HelpSectionSpec[] specs)
        {
            var gridGo = new GameObject("HelpGridContainer", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            gridGo.transform.SetParent(helpCard, worldPositionStays: false);
            gridGo.transform.SetSiblingIndex(Mathf.Clamp(siblingIndex, 0, helpCard.childCount - 1));

            LayoutElement gridLe = gridGo.GetComponent<LayoutElement>();
            gridLe.preferredHeight = 790f;
            gridLe.flexibleHeight = 1f;

            VerticalLayoutGroup gridVlg = gridGo.GetComponent<VerticalLayoutGroup>();
            gridVlg.spacing = 14f;
            gridVlg.childAlignment = TextAnchor.UpperCenter;
            gridVlg.childControlWidth = true;
            gridVlg.childControlHeight = true;
            gridVlg.childForceExpandWidth = true;
            gridVlg.childForceExpandHeight = false;

            Transform topRow = CreateRuntimeHelpRow("HelpRowTop", gridGo.transform, preferredHeight: 416f);
            Transform bottomRow = CreateRuntimeHelpRow("HelpRowBottom", gridGo.transform, preferredHeight: 358f);

            for (int i = 0; i < specs.Length; i++)
            {
                Transform targetRow = i < 2 ? topRow : bottomRow;
                CreateRuntimeHelpSectionCard(targetRow, specs[i]);
            }

            return gridGo.transform;
        }

        private static Transform CreateRuntimeHelpRow(string name, Transform parent, float preferredHeight)
        {
            var rowGo = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            rowGo.transform.SetParent(parent, worldPositionStays: false);

            LayoutElement le = rowGo.GetComponent<LayoutElement>();
            le.preferredHeight = preferredHeight;
            le.minHeight = preferredHeight;
            le.flexibleHeight = 1f;

            HorizontalLayoutGroup hlg = rowGo.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 16f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;
            return rowGo.transform;
        }

        private void CreateRuntimeHelpSectionCard(Transform rowParent, HelpSectionSpec spec)
        {
            var cardGo = new GameObject(spec.CardName, typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            cardGo.transform.SetParent(rowParent, worldPositionStays: false);
            cardGo.GetComponent<Image>().color = new Color(0.08f, 0.11f, 0.18f, 0.96f);

            VerticalLayoutGroup vlg = cardGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 0f;
            vlg.padding = new RectOffset(0, 0, 0, 0);
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var accentGo = new GameObject("TopAccentBar", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            accentGo.transform.SetParent(cardGo.transform, worldPositionStays: false);
            accentGo.GetComponent<Image>().color = spec.AccentColor;
            LayoutElement accentLe = accentGo.GetComponent<LayoutElement>();
            accentLe.preferredHeight = 4f;
            accentLe.minHeight = 4f;

            var headerGo = new GameObject("CardHeader", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            headerGo.transform.SetParent(cardGo.transform, worldPositionStays: false);
            headerGo.GetComponent<Image>().color = spec.HeaderBgColor;
            LayoutElement headerLe = headerGo.GetComponent<LayoutElement>();
            headerLe.preferredHeight = 38f;
            headerLe.minHeight = 38f;

            var titleGo = new GameObject("CardTitle", typeof(RectTransform), typeof(Text));
            titleGo.transform.SetParent(headerGo.transform, worldPositionStays: false);
            RectTransform trt = titleGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(16f, 4f);
            trt.offsetMax = new Vector2(-16f, -4f);
            Text titleTxt = titleGo.GetComponent<Text>();
            titleTxt.font = ResolveUiFont();
            titleTxt.text = spec.Title;
            titleTxt.fontSize = 18;
            titleTxt.fontStyle = FontStyle.Bold;
            titleTxt.color = spec.AccentColor;
            titleTxt.alignment = TextAnchor.MiddleLeft;
            titleTxt.raycastTarget = false;

            var bodyGo = new GameObject("CardBody", typeof(RectTransform), typeof(LayoutElement));
            bodyGo.transform.SetParent(cardGo.transform, worldPositionStays: false);
            LayoutElement bodyLe = bodyGo.GetComponent<LayoutElement>();
            bodyLe.flexibleHeight = 1f;

            var bodyTxtGo = new GameObject("CardBodyText", typeof(RectTransform), typeof(Text));
            bodyTxtGo.transform.SetParent(bodyGo.transform, worldPositionStays: false);
            RectTransform brt = bodyTxtGo.GetComponent<RectTransform>();
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.offsetMin = new Vector2(18f, 12f);
            brt.offsetMax = new Vector2(-18f, -12f);
            Text bodyTxt = bodyTxtGo.GetComponent<Text>();
            bodyTxt.font = ResolveUiFont();
            bodyTxt.text = spec.BodyRichText;
            bodyTxt.fontSize = 15;
            bodyTxt.fontStyle = FontStyle.Normal;
            bodyTxt.lineSpacing = 1.16f;
            bodyTxt.supportRichText = true;
            bodyTxt.color = new Color(0.94f, 0.96f, 0.99f, 1.0f);
            bodyTxt.alignment = TextAnchor.UpperLeft;
            bodyTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyTxt.verticalOverflow = VerticalWrapMode.Overflow;
            bodyTxt.raycastTarget = false;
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
        }

        public void ShowSelectedUnit(Unit unit, TerrainType currentTerrain)
        {
            UpdateSkillButtons(unit);

            if (_selectedUnitText == null)
            {
                return;
            }

            if (unit == null)
            {
                if (_activeSession != null && _activeSession.CurrentPhase == TurnPhase.SquadPrep)
                {
                    _selectedUnitText.text =
                        "XẾP ĐỘI HÌNH: Ấn vào quân đồng minh rồi nhấp ô sáng xanh ngọc (giới hạn 2 hàng đầu).\n" +
                        "Nhấn BẮT ĐẦU TRẬN [Enter] khi đã hoàn tất bố trí.";
                }
                else
                {
                    _selectedUnitText.text = "Chưa chọn đơn vị (Nhấp quân đồng minh hoặc nhấn Tab)";
                }

                return;
            }

            var sb = new StringBuilder();
            sb.Append($"{unit.Id} [{FormatUnitClassLabel(unit.UnitClass)}] ({unit.Faction})  ");
            sb.Append($"HP: {unit.CurrentHp}/{unit.MaxHp} | ATK: {unit.Atk} | DEF: {unit.Def}\n");
            sb.Append($"Di chuyển: {unit.RemainingMovePoints}/{unit.GetEffectiveMovePoints()} | Tầm: {unit.MinRange}..{unit.GetEffectiveMaxRange(currentTerrain)} ({currentTerrain})");

            if (unit.Skills.Count > 0)
            {
                sb.Append("\nKỹ năng: ");
                for (int i = 0; i < unit.Skills.Count; i++)
                {
                    ISkill skill = unit.Skills[i];
                    string statusText = FormatSkillStatus(skill);
                    sb.Append($"[{i + 1}] {skill.SkillId} ({statusText})  ");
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

            if (unit.IsEnragedPhase)
            {
                sb.Append(" | BOSS PHA 2");
            }

            _selectedUnitText.text = sb.ToString();
        }

        public void ShowCombatPreview(CombatPreview preview, Unit attacker, Unit defender)
        {
            if (_combatPreviewPanel != null)
            {
                _combatPreviewPanel.SetActive(true);
            }

            if (_combatPreviewText != null && attacker != null && defender != null)
            {
                string triLabel = preview.TriangleRelation == TriangleRelation.Advantage
                    ? "Khắc chế (+25%)"
                    : (preview.TriangleRelation == TriangleRelation.Disadvantage ? "Bị khắc (-20%)" : "Trung tính");
                string flankLabel = preview.IsFlanking ? " | FLANKING (+20%)" : string.Empty;
                string hillLabel = preview.HasHillAttackBonus ? " | HILL (+10%)" : string.Empty;
                string counterLabel = preview.WillTriggerCounter
                    ? $"Phản công: -{preview.ExpectedCounterDamage} HP"
                    : "Không bị phản công";
                string lethalLabel = preview.IsLethal ? " [KẾT LIỄU]" : string.Empty;

                _combatPreviewText.text =
                    $"{attacker.UnitClass} -> {defender.UnitClass}: -{preview.ExpectedDamage} HP{lethalLabel}\n" +
                    $"{triLabel}{flankLabel}{hillLabel}\n" +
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
                switch (preview.SkillType)
                {
                    case SkillType.Heal:
                        _combatPreviewText.text = $"{skillId}: Hồi +{preview.EstimatedHeal} HP (1 lần/trận)";
                        break;
                    case SkillType.Whirlwind:
                        _combatPreviewText.text = $"{skillId}: Chém quay {preview.AffectedTargetsCount} địch xung quanh — Tổng -{preview.EstimatedDamage} HP (Không phản công)";
                        break;
                    case SkillType.PiercingThrust:
                        _combatPreviewText.text = $"{skillId}: Đâm xuyên 2 ô trúng {preview.AffectedTargetsCount} địch — Tổng -{preview.EstimatedDamage} HP (Không phản công)";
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

        public void ShowHighScores(IReadOnlyList<HighScoreEntry> entries)
        {
            ShowAiActionBanner(null);
            SetScreen(AppScreenState.HighScores);
            if (_highScoresText == null)
            {
                return;
            }

            if (entries == null || entries.Count == 0)
            {
                _highScoresText.text = "Chưa có kỷ lục nào — Hãy hoàn thành màn đầu tiên!";
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine("BẢNG XẾP HẠNG TOP 10");
            for (int i = 0; i < entries.Count; i++)
            {
                HighScoreEntry e = entries[i];
                sb.AppendLine(
                    $"#{i + 1}  {e.PlayerName} | {e.LevelId} | {e.Score} điểm | {e.TurnsUsed} lượt | Sống: {e.SurvivingUnits}");
            }

            _highScoresText.text = sb.ToString();
        }

        public void ShowBattleResult(
            BattleOutcome outcome,
            ScoreBreakdown breakdown,
            int levelIndex,
            bool hasNextLevel)
        {
            ShowAiActionBanner(null);
            SetScreen(AppScreenState.Result);
            EnsureResultHeaderElementsBound();

            bool isVictory = outcome == BattleOutcome.Victory;
            if (_nextLevelButton != null)
            {
                _nextLevelButton.gameObject.SetActive(isVictory && hasNextLevel);
            }

            ApplyResultBannerTheme(isVictory, levelIndex, hasNextLevel);

            if (_resultSummaryText != null)
            {
                _resultSummaryText.supportRichText = true;
                _resultSummaryText.color = isVictory ? ColVictorySummaryText : ColDefeatSummaryText;

                if (isVictory)
                {
                    _resultSummaryText.text = FormatVictorySummary(breakdown);
                }
                else
                {
                    _resultSummaryText.text =
                        "<color=#D96A66><b>Tổng điểm màn: 0</b></color>\n\n" +
                        "Phòng tuyến đã thất thủ trước quân địch.\n" +
                        "Hãy điều chỉnh đội hình hoặc vị trí chiến thuật rồi thử lại!";
                }
            }
        }

        public static string FormatVictorySummary(ScoreBreakdown breakdown)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Điểm hoàn thành: +{breakdown.BaseClearScore}");
            sb.AppendLine($"Tiêu diệt địch: +{breakdown.KillScore}");
            sb.AppendLine($"Quân sống sót: +{breakdown.SurvivalScore}");
            sb.AppendLine($"Thưởng vượt lượt chuẩn: +{breakdown.ParTurnScore}");
            sb.AppendLine($"Đánh kẹp đôi (Flank): +{breakdown.FlankScore}");
            if (breakdown.CollisionScore > 0)
            {
                sb.AppendLine($"Đẩy va chạm (Collision): +{breakdown.CollisionScore}");
            }

            sb.AppendLine();
            sb.Append($"<color=#FFE066><b>TỔNG ĐIỂM: {breakdown.TotalScore}</b></color>");
            return sb.ToString();
        }

        private void ApplyResultBannerTheme(bool isVictory, int levelIndex, bool hasNextLevel)
        {
            if (_resultTitleText != null)
            {
                _resultTitleText.text = isVictory ? "VICTORY" : "DEFEAT";
                _resultTitleText.fontSize = 64;
                _resultTitleText.fontStyle = FontStyle.Bold;
                _resultTitleText.color = isVictory ? ColVictoryTitle : ColDefeatTitle;

                Outline outline = _resultTitleText.GetComponent<Outline>();
                if (outline == null)
                {
                    outline = _resultTitleText.gameObject.AddComponent<Outline>();
                    outline.effectDistance = new Vector2(2.5f, -2.5f);
                }
                outline.effectColor = isVictory ? ColVictoryTitleOutline : ColDefeatTitleOutline;

                Shadow shadow = _resultTitleText.GetComponent<Shadow>();
                if (shadow == null || ReferenceEquals(shadow, outline))
                {
                    Shadow[] shadows = _resultTitleText.GetComponents<Shadow>();
                    shadow = null;
                    for (int i = 0; i < shadows.Length; i++)
                    {
                        if (!(shadows[i] is Outline))
                        {
                            shadow = shadows[i];
                            break;
                        }
                    }

                    if (shadow == null)
                    {
                        shadow = _resultTitleText.gameObject.AddComponent<Shadow>();
                        shadow.effectDistance = new Vector2(0f, -5f);
                    }
                }
                shadow.effectColor = isVictory ? ColVictoryTitleShadow : ColDefeatTitleShadow;
            }

            if (_resultSubtitleText != null)
            {
                _resultSubtitleText.text = isVictory
                    ? (!hasNextLevel ? "CHIẾN THẮNG CHIẾN DỊCH — TOÀN THẮNG 7 MÀN!" : $"CHIẾN THẮNG MÀN {levelIndex}")
                    : $"THẤT BẠI Ở MÀN {levelIndex}";
                _resultSubtitleText.color = isVictory ? ColVictorySubtitle : ColDefeatSubtitle;
            }

            if (_resultBannerBackground != null)
            {
                _resultBannerBackground.color = isVictory ? ColVictoryBannerBg : ColDefeatBannerBg;
            }

            if (_resultBannerBorder != null)
            {
                _resultBannerBorder.color = isVictory ? ColVictoryBannerBorder : ColDefeatBannerBorder;
            }

            if (_resultDividerImage != null)
            {
                _resultDividerImage.color = isVictory ? ColVictoryDivider : ColDefeatDivider;
            }

            if (_resultOverlayPanel != null)
            {
                Transform cardTf = _resultOverlayPanel.transform.Find("ResultCard");
                if (cardTf != null)
                {
                    Image cardImg = cardTf.GetComponent<Image>();
                    if (cardImg != null)
                    {
                        cardImg.color = isVictory ? ColVictoryCardBg : ColDefeatCardBg;
                    }
                }
            }
        }

        private void EnsureResultHeaderElementsBound()
        {
            if (_resultOverlayPanel == null)
            {
                return;
            }

            Transform card = _resultOverlayPanel.transform.Find("ResultCard");
            if (card == null)
            {
                return;
            }

            if (_resultDividerImage == null)
            {
                Transform divTf = card.Find("ResultTitleDivider");
                if (divTf != null)
                {
                    _resultDividerImage = divTf.GetComponent<Image>();
                }
            }

            Transform bannerBox = card.Find("ResultBannerBox");
            if (bannerBox != null)
            {
                if (_resultBannerBackground == null) _resultBannerBackground = bannerBox.GetComponent<Image>();
                if (_resultBannerBorder == null)
                {
                    Transform borderTf = bannerBox.Find("ResultBannerBorder");
                    if (borderTf != null) _resultBannerBorder = borderTf.GetComponent<Image>();
                }

                Transform contentTf = bannerBox.Find("ResultBannerContent");
                if (contentTf != null)
                {
                    if (_resultTitleText == null)
                    {
                        Transform titleTf = contentTf.Find("ResultTitle");
                        if (titleTf != null) _resultTitleText = titleTf.GetComponent<Text>();
                    }

                    if (_resultSubtitleText == null)
                    {
                        Transform subTf = contentTf.Find("ResultSubtitle");
                        if (subTf != null) _resultSubtitleText = subTf.GetComponent<Text>();
                    }
                }

                return;
            }

            // Runtime upgrade for older saved scenes that still have a plain single-line ResultTitle
            Transform legacyTitle = card.Find("ResultTitle");
            if (legacyTitle == null)
            {
                return;
            }

            RectTransform cardRt = card.GetComponent<RectTransform>();
            if (cardRt != null && cardRt.sizeDelta.y < 756f)
            {
                cardRt.sizeDelta = new Vector2(Mathf.Max(cardRt.sizeDelta.x, 780f), 756f);
            }

            int insertIdx = legacyTitle.GetSiblingIndex();
            var bannerGo = new GameObject("ResultBannerBox", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            bannerGo.transform.SetParent(card, worldPositionStays: false);
            bannerGo.transform.SetSiblingIndex(insertIdx);
            Image bannerImg = bannerGo.GetComponent<Image>();
            ApplySlicedUiSprite(bannerImg, ResolveUiSprite(UiSpriteKind.SubPanel));
            bannerImg.color = ColVictoryBannerBg;
            bannerImg.raycastTarget = false;
            LayoutElement bannerLe = bannerGo.GetComponent<LayoutElement>();
            bannerLe.preferredHeight = 128f;
            bannerLe.minHeight = 128f;
            _resultBannerBackground = bannerImg;

            var borderGo = new GameObject("ResultBannerBorder", typeof(RectTransform), typeof(Image));
            borderGo.transform.SetParent(bannerGo.transform, worldPositionStays: false);
            RectTransform brt = borderGo.GetComponent<RectTransform>();
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;
            Image borderImg = borderGo.GetComponent<Image>();
            ApplySlicedUiSprite(borderImg, ResolveBorderFrameSprite());
            borderImg.color = ColVictoryBannerBorder;
            borderImg.raycastTarget = false;
            _resultBannerBorder = borderImg;

            var contentGo = new GameObject("ResultBannerContent", typeof(RectTransform), typeof(VerticalLayoutGroup));
            contentGo.transform.SetParent(bannerGo.transform, worldPositionStays: false);
            RectTransform crt = contentGo.GetComponent<RectTransform>();
            crt.anchorMin = Vector2.zero;
            crt.anchorMax = Vector2.one;
            crt.offsetMin = Vector2.zero;
            crt.offsetMax = Vector2.zero;
            VerticalLayoutGroup cvlg = contentGo.GetComponent<VerticalLayoutGroup>();
            cvlg.spacing = 2f;
            cvlg.padding = new RectOffset(16, 16, 10, 10);
            cvlg.childAlignment = TextAnchor.MiddleCenter;
            cvlg.childControlWidth = true;
            cvlg.childControlHeight = true;
            cvlg.childForceExpandWidth = true;
            cvlg.childForceExpandHeight = false;

            legacyTitle.SetParent(contentGo.transform, worldPositionStays: false);
            _resultTitleText = legacyTitle.GetComponent<Text>();
            if (_resultTitleText != null)
            {
                _resultTitleText.fontSize = 64;
                _resultTitleText.fontStyle = FontStyle.Bold;
                _resultTitleText.alignment = TextAnchor.MiddleCenter;
                _resultTitleText.raycastTarget = false;
            }
            LayoutElement titleLe = legacyTitle.GetComponent<LayoutElement>() ?? legacyTitle.gameObject.AddComponent<LayoutElement>();
            titleLe.preferredHeight = 74f;
            titleLe.minHeight = 74f;

            _resultSubtitleText = CreateRuntimeText(
                "ResultSubtitle",
                contentGo.transform,
                string.Empty,
                20,
                FontStyle.Bold,
                ColVictorySubtitle,
                TextAnchor.MiddleCenter,
                preferredHeight: 28f);
        }

        public void ShowNotification(string message, bool isError = false, float? durationOverride = null)
        {
            _isAiActionBannerActive = false;
            _lastNotification = message ?? string.Empty;
            float duration = durationOverride ?? _notificationDuration;
            _lastNotificationDuration = duration;
            _notificationTimer = duration;

            if (_notificationPanel != null)
            {
                _notificationPanel.SetActive(!string.IsNullOrEmpty(_lastNotification));
            }

            if (_notificationText != null)
            {
                _notificationText.text = _lastNotification;
                _notificationText.color = isError
                    ? new Color(1.0f, 0.35f, 0.35f, 1f)
                    : new Color(0.92f, 0.96f, 1.0f, 1f);
            }
        }

        // --- UI Button Forwarding Entry Points ---
        public void TriggerNewCampaign() => OnNewCampaignClicked?.Invoke();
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
        public void TriggerEndTurn() => OnEndTurnClicked?.Invoke();
        public void TriggerWait() => OnWaitClicked?.Invoke();
        public void TriggerCycleNextUnit() => OnCycleUnitClicked?.Invoke();
        public void TriggerSkillSlot(int slotIndex) => OnSkillSlotClicked?.Invoke(slotIndex);
        public void TriggerTacticalSkillSlot(int slotIndex) => OnTacticalSkillSlotClicked?.Invoke(slotIndex);
        public void TriggerSubmitHighScore(string playerName) => OnSubmitHighScoreClicked?.Invoke(playerName);
        public void TriggerResetHighScores() => OnResetHighScoresClicked?.Invoke();
        public void TriggerBgmVolumeChanged(float volume) => OnBgmVolumeChanged?.Invoke(volume);
        public void TriggerSfxVolumeChanged(float volume) => OnSfxVolumeChanged?.Invoke(volume);
        public void TriggerToggleBgmMute() => OnToggleBgmMuteClicked?.Invoke();
        public void TriggerToggleSfxMute() => OnToggleSfxMuteClicked?.Invoke();
        public void TriggerToggleAllAudioMute() => OnToggleAllAudioMuteClicked?.Invoke();

        // --- IGameObserver Implementation ---
        public void OnUnitMoved(string unitId, IReadOnlyList<HexCoord> path)
        {
            HideCombatPreview();
        }

        public void OnUnitDamaged(string attackerId, string targetId, int damage, bool isCounter, bool isFlanking)
        {
            HideCombatPreview();
        }

        public void OnSkillUsed(string casterId, SkillType skillType, HexCoord targetCoord, int collisionDamage)
        {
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
            UpdateTurnHeader(round, phase, _activeMaxTurnLimit);
            UpdateEndTurnButtonLabel(phase);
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
            ShowAiActionBanner(null);
            HideCombatPreview();
        }

        private void UpdateTurnHeader(int round, TurnPhase phase, int maxTurns)
        {
            if (_turnHeaderText == null)
            {
                return;
            }

            if (phase == TurnPhase.SquadPrep)
            {
                _turnHeaderText.text = "XẾP ĐỘI HÌNH ĐẦU TRẬN (2 HÀNG ĐẦU)";
                return;
            }

            string phaseLabel = phase == TurnPhase.PlayerPhase
                ? "Lượt Người chơi"
                : (phase == TurnPhase.EnemyPhase ? "Lượt Địch (AI)" : phase.ToString());
            string roundPart = maxTurns > 0 ? $"Vòng {round}/{maxTurns}" : $"Vòng {round}";
            _turnHeaderText.text = $"{roundPart} — {phaseLabel}";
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
            UpdateTacticalButton(_tacticalSkill1Button, _tacticalSkill1Icon, tactical, 0, "[3] Pháo Bắn Đá", SkillType.StoneBarrage, canCast, activeTacticalSkillId);
            UpdateTacticalButton(_tacticalSkill2Button, _tacticalSkill2Icon, tactical, 1, "[4] Mưa Tên Lửa", SkillType.FireArrowVolley, canCast, activeTacticalSkillId);
        }

        // =====================================================================
        // SQUAD PREP ENHANCEMENTS (RED LEVEL FRAME, ROSTER QUEUE, ENEMY PREVIEW)
        // =====================================================================
        private void EnsureSquadPrepEnhancements()
        {
            if (_squadPrepPanel == null)
            {
                return;
            }

            Transform card = _squadPrepPanel.transform.Find("SquadPrepCard");
            if (card == null)
            {
                return;
            }

            // 1. Auto-discover level buttons if not wired on Inspector
            if (_levelButtons == null || _levelButtons.Length == 0)
            {
                Transform levelRow = card.Find("LevelButtonsRow");
                if (levelRow != null)
                {
                    var found = new List<Button>(7);
                    for (int i = 0; i < levelRow.childCount; i++)
                    {
                        Button b = levelRow.GetChild(i).GetComponent<Button>();
                        if (b != null)
                        {
                            found.Add(b);
                        }
                    }

                    _levelButtons = found.ToArray();
                }
            }

            EnsureLevelButtonFrames();

            // 2. Auto-discover or build Enemy Preview Container alongside SummaryBox (backward-compatible with existing scenes)
            if (_enemyPreviewContainer == null)
            {
                Transform infoRow = card.Find("InfoAndEnemyRow");
                if (infoRow != null)
                {
                    Transform previewBox = infoRow.Find("EnemyPreviewBox");
                    if (previewBox != null)
                    {
                        Transform headerTf = previewBox.Find("EnemyPreviewHeader");
                        if (headerTf != null) _enemyPreviewHeaderText = headerTf.GetComponent<Text>();
                        _enemyPreviewContainer = previewBox.Find("EnemyPreviewList");
                    }
                }
                else
                {
                    Transform existingSummary = card.Find("SummaryBox");
                    if (existingSummary != null)
                    {
                        CreateRuntimeEnemyPreviewAlongsideSummary(card, existingSummary);
                    }
                }
            }

            // 3. Auto-discover or build Squad Roster Queue Bar
            if (_squadQueueContainer == null)
            {
                Transform queueBox = card.Find("SquadQueueBox");
                if (queueBox != null)
                {
                    Transform titleTf = queueBox.Find("SquadQueueTitle");
                    if (titleTf != null) _squadQueueTitleText = titleTf.GetComponent<Text>();
                    _squadQueueContainer = queueBox.Find("SquadQueueSlots");
                }
                else
                {
                    CreateRuntimeSquadQueueBar(card);
                }
            }

            // 4. Enforce non-overlapping SquadPrep layout & clean copy even on older saved scenes
            EnforceSquadPrepLayoutAndCopy(card);
        }

        private void HideLegacyMainMenuSubtitle()
        {
            if (_mainMenuPanel == null)
            {
                return;
            }

            Transform subtitle = _mainMenuPanel.transform.Find("MenuCard/SubtitleText");
            if (subtitle != null && subtitle.gameObject.activeSelf)
            {
                subtitle.gameObject.SetActive(false);
            }
        }

        private static void EnforceSquadPrepLayoutAndCopy(Transform card)
        {
            if (card == null)
            {
                return;
            }

            RectTransform cardRt = card.GetComponent<RectTransform>();
            if (cardRt != null)
            {
                Vector2 size = cardRt.sizeDelta;
                cardRt.sizeDelta = new Vector2(Mathf.Max(size.x, 1560f), Mathf.Max(size.y, 1000f));
            }

            VerticalLayoutGroup cardVlg = card.GetComponent<VerticalLayoutGroup>();
            if (cardVlg != null)
            {
                cardVlg.spacing = 10f;
                cardVlg.padding = new RectOffset(32, 32, 20, 22);
                cardVlg.childControlHeight = true;
                cardVlg.childForceExpandHeight = false;
            }

            Transform ruleNoteTf = card.Find("RuleNoteText");
            if (ruleNoteTf != null)
            {
                Text ruleNoteText = ruleNoteTf.GetComponent<Text>();
                if (ruleNoteText != null)
                {
                    ruleNoteText.text = "Chọn màn chơi (1–7), xem trước đội hình đối thủ và sắp xếp binh chủng vào các slot đội hình.";
                }
            }

            Transform classRow = card.Find("ClassPickerRow");
            if (classRow != null)
            {
                LayoutElement classRowLe = classRow.GetComponent<LayoutElement>() ?? classRow.gameObject.AddComponent<LayoutElement>();
                classRowLe.minHeight = 344f;
                classRowLe.preferredHeight = 344f;
                classRowLe.flexibleHeight = 0f;

                for (int i = 0; i < classRow.childCount; i++)
                {
                    Transform col = classRow.GetChild(i);
                    LayoutElement colLe = col.GetComponent<LayoutElement>() ?? col.gameObject.AddComponent<LayoutElement>();
                    colLe.minHeight = 340f;
                    colLe.preferredHeight = 340f;

                    Transform shieldRole = col.name == "ClassCard_Shield" ? col.Find("ClassRole") : null;
                    if (shieldRole != null)
                    {
                        Text roleTxt = shieldRole.GetComponent<Text>();
                        if (roleTxt != null)
                        {
                            roleTxt.text = "Giữ tuyến DEF cao\nS1: Hồi máu | S2: Khiên đỡ 1 đòn (6 ô kề)";
                        }
                    }
                }
            }

            Transform footerRow = card.Find("SquadFooterRow");
            if (footerRow != null)
            {
                LayoutElement footerLe = footerRow.GetComponent<LayoutElement>() ?? footerRow.gameObject.AddComponent<LayoutElement>();
                footerLe.minHeight = 62f;
                footerLe.preferredHeight = 62f;
                footerLe.flexibleHeight = 0f;

                Transform spacer = card.Find("FooterSpacer");
                if (spacer == null)
                {
                    var spacerGo = new GameObject("FooterSpacer", typeof(RectTransform), typeof(LayoutElement));
                    spacerGo.transform.SetParent(card, worldPositionStays: false);
                    spacer = spacerGo.transform;
                }

                LayoutElement spacerLe = spacer.GetComponent<LayoutElement>() ?? spacer.gameObject.AddComponent<LayoutElement>();
                spacerLe.minHeight = 16f;
                spacerLe.preferredHeight = 20f;
                spacerLe.flexibleHeight = 1f;

                footerRow.SetAsLastSibling();
                spacer.SetSiblingIndex(Mathf.Max(0, footerRow.GetSiblingIndex() - 1));
            }
        }

        private void EnsureLevelButtonFrames()
        {
            if (_levelButtons == null)
            {
                return;
            }

            Sprite borderSprite = ResolveBorderFrameSprite();
            for (int i = 0; i < _levelButtons.Length; i++)
            {
                Button btn = _levelButtons[i];
                if (btn == null)
                {
                    continue;
                }

                if (_levelSelectionBorders.TryGetValue(btn, out Image cached) && cached != null)
                {
                    if (cached.sprite == null)
                    {
                        cached.sprite = borderSprite;
                        cached.type = Image.Type.Sliced;
                    }

                    continue;
                }

                Transform existing = btn.transform.Find("SelectedBorder");
                Image borderImg;
                if (existing != null)
                {
                    borderImg = existing.GetComponent<Image>();
                }
                else
                {
                    var borderGo = new GameObject("SelectedBorder", typeof(RectTransform), typeof(Image));
                    borderGo.transform.SetParent(btn.transform, worldPositionStays: false);
                    RectTransform brt = borderGo.GetComponent<RectTransform>();
                    brt.anchorMin = Vector2.zero;
                    brt.anchorMax = Vector2.one;
                    brt.offsetMin = Vector2.zero;
                    brt.offsetMax = Vector2.zero;
                    borderImg = borderGo.GetComponent<Image>();
                }

                if (borderImg != null)
                {
                    borderImg.transform.SetAsLastSibling();
                    borderImg.sprite = borderSprite;
                    borderImg.type = Image.Type.Sliced;
                    borderImg.color = ColLevelSelectedBorder;
                    borderImg.raycastTarget = false;
                    borderImg.enabled = false;
                    _levelSelectionBorders[btn] = borderImg;
                }
            }
        }

        private void RefreshSelectedLevelHighlight(int selectedLevelIndex)
        {
            if (_levelButtons == null)
            {
                return;
            }

            for (int i = 0; i < _levelButtons.Length; i++)
            {
                Button btn = _levelButtons[i];
                if (btn == null)
                {
                    continue;
                }

                bool isSelected = (i + 1) == selectedLevelIndex;
                Image bg = btn.GetComponent<Image>();
                if (bg != null)
                {
                    bg.color = isSelected ? ColLevelSelectedBg : ColLevelNormalBg;
                }

                if (_levelSelectionBorders.TryGetValue(btn, out Image border) && border != null)
                {
                    border.enabled = isSelected;
                    border.color = ColLevelSelectedBorder;
                }
            }
        }

        private void CreateRuntimeEnemyPreviewAlongsideSummary(Transform card, Transform existingSummary)
        {
            int summarySibling = existingSummary.GetSiblingIndex();
            var rowGo = new GameObject("InfoAndEnemyRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            rowGo.transform.SetParent(card, worldPositionStays: false);
            rowGo.transform.SetSiblingIndex(summarySibling);

            LayoutElement rowLe = rowGo.GetComponent<LayoutElement>();
            rowLe.preferredHeight = 148f;
            rowLe.minHeight = 140f;

            HorizontalLayoutGroup hlg = rowGo.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 14f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            existingSummary.SetParent(rowGo.transform, worldPositionStays: false);
            LayoutElement sumLe = existingSummary.GetComponent<LayoutElement>() ?? existingSummary.gameObject.AddComponent<LayoutElement>();
            sumLe.preferredHeight = 148f;
            sumLe.minHeight = 136f;
            sumLe.flexibleWidth = 1.25f;

            var enemyBox = new GameObject("EnemyPreviewBox", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            enemyBox.transform.SetParent(rowGo.transform, worldPositionStays: false);
            Image enemyBoxImg = enemyBox.GetComponent<Image>();
            ApplySlicedUiSprite(enemyBoxImg, ResolveUiSprite(UiSpriteKind.SubPanel));
            enemyBoxImg.color = new Color(0.42f, 0.20f, 0.18f, 0.96f);

            LayoutElement enemyLe = enemyBox.GetComponent<LayoutElement>();
            enemyLe.preferredHeight = 148f;
            enemyLe.minHeight = 136f;
            enemyLe.flexibleWidth = 1.0f;

            VerticalLayoutGroup vlg = enemyBox.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.padding = new RectOffset(14, 14, 10, 10);
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            _enemyPreviewHeaderText = CreateRuntimeText(
                "EnemyPreviewHeader",
                enemyBox.transform,
                "ĐỘI HÌNH ĐỐI THỦ",
                17,
                FontStyle.Bold,
                new Color(1.0f, 0.62f, 0.44f, 1f),
                TextAnchor.MiddleLeft,
                preferredHeight: 24f);

            var listGo = new GameObject("EnemyPreviewList", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            listGo.transform.SetParent(enemyBox.transform, worldPositionStays: false);
            LayoutElement listLe = listGo.GetComponent<LayoutElement>();
            listLe.preferredHeight = 96f;
            listLe.flexibleHeight = 1f;

            HorizontalLayoutGroup listLayout = listGo.GetComponent<HorizontalLayoutGroup>();
            listLayout.spacing = 8f;
            listLayout.childAlignment = TextAnchor.MiddleLeft;
            listLayout.childControlWidth = true;
            listLayout.childControlHeight = true;
            listLayout.childForceExpandWidth = false;
            listLayout.childForceExpandHeight = true;

            _enemyPreviewContainer = listGo.transform;
        }

        private void CreateRuntimeSquadQueueBar(Transform card)
        {
            Transform classSectionTitle = card.Find("ClassSectionTitle");
            int insertIndex = classSectionTitle != null ? classSectionTitle.GetSiblingIndex() : card.childCount - 2;

            var queueBox = new GameObject("SquadQueueBox", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            queueBox.transform.SetParent(card, worldPositionStays: false);
            queueBox.transform.SetSiblingIndex(Mathf.Clamp(insertIndex, 0, card.childCount - 1));
            Image queueBoxImg = queueBox.GetComponent<Image>();
            ApplySlicedUiSprite(queueBoxImg, ResolveUiSprite(UiSpriteKind.SubPanel));
            queueBoxImg.color = new Color(0.31f, 0.25f, 0.19f, 0.96f);

            LayoutElement qLe = queueBox.GetComponent<LayoutElement>();
            qLe.preferredHeight = 104f;
            qLe.minHeight = 96f;

            VerticalLayoutGroup vlg = queueBox.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 4f;
            vlg.padding = new RectOffset(16, 16, 8, 8);
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            _squadQueueTitleText = CreateRuntimeText(
                "SquadQueueTitle",
                queueBox.transform,
                "HÀNG CHỜ ĐỘI HÌNH ĐÃ CHỌN:",
                17,
                FontStyle.Bold,
                new Color(0.96f, 0.78f, 0.34f, 1f),
                TextAnchor.MiddleLeft,
                preferredHeight: 22f);

            var slotsGo = new GameObject("SquadQueueSlots", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            slotsGo.transform.SetParent(queueBox.transform, worldPositionStays: false);
            LayoutElement slotsLe = slotsGo.GetComponent<LayoutElement>();
            slotsLe.preferredHeight = 64f;
            slotsLe.flexibleHeight = 1f;

            HorizontalLayoutGroup slotsLayout = slotsGo.GetComponent<HorizontalLayoutGroup>();
            slotsLayout.spacing = 10f;
            slotsLayout.childAlignment = TextAnchor.MiddleLeft;
            slotsLayout.childControlWidth = true;
            slotsLayout.childControlHeight = true;
            slotsLayout.childForceExpandWidth = false;
            slotsLayout.childForceExpandHeight = true;

            _squadQueueContainer = slotsGo.transform;
        }

        private void RefreshClassCardIcons()
        {
            if (_squadPrepPanel == null)
            {
                return;
            }

            Transform card = _squadPrepPanel.transform.Find("SquadPrepCard");
            Transform classRow = card != null ? card.Find("ClassPickerRow") : null;
            if (classRow == null)
            {
                return;
            }

            UnitClass[] playerClasses =
            {
                UnitClass.Sword,
                UnitClass.Axe,
                UnitClass.Lance,
                UnitClass.Archer,
                UnitClass.Shield
            };

            for (int i = 0; i < playerClasses.Length; i++)
            {
                UnitClass uc = playerClasses[i];
                Transform col = classRow.Find($"ClassCard_{uc}");
                if (col == null)
                {
                    continue;
                }

                Transform iconContainer = col.Find("ClassIconContainer");
                Image iconImg = null;
                if (iconContainer != null)
                {
                    Transform backdropTf = iconContainer.Find("IconBackdrop");
                    if (backdropTf != null)
                    {
                        Image bdImg = backdropTf.GetComponent<Image>();
                        if (bdImg != null)
                        {
                            bdImg.sprite = ResolveUnitDiscSprite();
                            bdImg.color = HasCustomUnitSprite(uc)
                                ? new Color(0.18f, 0.44f, 0.84f, 0.40f)
                                : new Color(0.20f, 0.54f, 0.96f, 0.94f);
                        }

                        Transform nestedIconTf = backdropTf.Find("ClassIcon");
                        if (nestedIconTf != null)
                        {
                            iconImg = nestedIconTf.GetComponent<Image>();
                        }
                    }

                    if (iconImg == null)
                    {
                        Transform directIconTf = iconContainer.Find("ClassIcon");
                        if (directIconTf != null)
                        {
                            iconImg = directIconTf.GetComponent<Image>();
                        }
                    }
                }
                else
                {
                    // Runtime fallback for older scene hierarchies
                    var holder = new GameObject("ClassIconContainer", typeof(RectTransform), typeof(LayoutElement));
                    holder.transform.SetParent(col, worldPositionStays: false);
                    holder.transform.SetSiblingIndex(0);
                    LayoutElement holderLe = holder.GetComponent<LayoutElement>();
                    holderLe.preferredHeight = 46f;
                    holderLe.minHeight = 42f;

                    var discGo = new GameObject("IconBackdrop", typeof(RectTransform), typeof(Image));
                    discGo.transform.SetParent(holder.transform, worldPositionStays: false);
                    RectTransform drt = discGo.GetComponent<RectTransform>();
                    drt.anchorMin = new Vector2(0.5f, 0.5f);
                    drt.anchorMax = new Vector2(0.5f, 0.5f);
                    drt.sizeDelta = new Vector2(44f, 44f);
                    Image discImg = discGo.GetComponent<Image>();
                    discImg.sprite = ResolveUnitDiscSprite();
                    discImg.color = new Color(0.20f, 0.52f, 0.94f, 0.92f);

                    var imgGo = new GameObject("ClassIcon", typeof(RectTransform), typeof(Image));
                    imgGo.transform.SetParent(discGo.transform, worldPositionStays: false);
                    RectTransform irt = imgGo.GetComponent<RectTransform>();
                    irt.anchorMin = new Vector2(0.14f, 0.14f);
                    irt.anchorMax = new Vector2(0.86f, 0.86f);
                    irt.offsetMin = Vector2.zero;
                    irt.offsetMax = Vector2.zero;
                    iconImg = imgGo.GetComponent<Image>();
                    iconImg.preserveAspect = true;
                }

                if (iconImg != null)
                {
                    iconImg.sprite = ResolveUnitSprite(uc);
                    iconImg.color = Color.white;
                    iconImg.preserveAspect = true;
                }
            }
        }

        private void RefreshSquadQueueVisuals()
        {
            if (_squadQueueContainer == null || _prepLevel == null)
            {
                return;
            }

            if (_squadQueueTitleText != null)
            {
                _squadQueueTitleText.text =
                    $"HÀNG CHỜ ĐỘI HÌNH ĐÃ CHỌN ({_prepDraftClasses.Count}/{_prepLevel.MaxSquadSlots} slot) — Nhấp logo để bỏ khỏi đội hình:";
            }

            ClearChildren(_squadQueueContainer);

            int maxSlots = Math.Max(1, _prepLevel.MaxSquadSlots);
            Sprite subPanelSprite = ResolveUiSprite(UiSpriteKind.SubPanel);
            Sprite frameSprite = ResolveBorderFrameSprite();
            Sprite discSprite = ResolveUnitDiscSprite();

            for (int i = 0; i < maxSlots; i++)
            {
                bool isFilled = i < _prepDraftClasses.Count;
                var slotGo = new GameObject($"QueueSlot_{i + 1}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                slotGo.transform.SetParent(_squadQueueContainer, worldPositionStays: false);

                LayoutElement le = slotGo.GetComponent<LayoutElement>();
                le.preferredWidth = 134f;
                le.minWidth = 108f;
                le.flexibleWidth = 0f;

                Image bg = slotGo.GetComponent<Image>();
                ApplySlicedUiSprite(bg, subPanelSprite);
                bg.color = isFilled
                    ? new Color(0.42f, 0.33f, 0.23f, 0.98f)
                    : new Color(0.24f, 0.20f, 0.16f, 0.80f);

                // Crisp medieval iron/bronze slot border
                var borderGo = new GameObject("SlotBorder", typeof(RectTransform), typeof(Image));
                borderGo.transform.SetParent(slotGo.transform, worldPositionStays: false);
                RectTransform brt = borderGo.GetComponent<RectTransform>();
                brt.anchorMin = Vector2.zero;
                brt.anchorMax = Vector2.one;
                brt.offsetMin = Vector2.zero;
                brt.offsetMax = Vector2.zero;
                Image borderImg = borderGo.GetComponent<Image>();
                borderImg.sprite = frameSprite;
                borderImg.type = Image.Type.Sliced;
                borderImg.color = isFilled
                    ? new Color(0.90f, 0.72f, 0.36f, 0.92f)
                    : new Color(0.46f, 0.39f, 0.31f, 0.55f);
                borderImg.raycastTarget = false;

                if (isFilled)
                {
                    UnitClass uc = _prepDraftClasses[i];
                    int capturedIndex = i;
                    Button btn = slotGo.AddComponent<Button>();
                    btn.targetGraphic = bg;
                    btn.onClick.AddListener(() => TriggerRemoveSquadSlotAt(capturedIndex));

                    // Circular faction backdrop + class logo on left
                    var badgeGo = new GameObject("UnitBadge", typeof(RectTransform), typeof(Image));
                    badgeGo.transform.SetParent(slotGo.transform, worldPositionStays: false);
                    RectTransform badgeRt = badgeGo.GetComponent<RectTransform>();
                    badgeRt.anchorMin = new Vector2(0f, 0.5f);
                    badgeRt.anchorMax = new Vector2(0f, 0.5f);
                    badgeRt.pivot = new Vector2(0f, 0.5f);
                    badgeRt.anchoredPosition = new Vector2(8f, 0f);
                    badgeRt.sizeDelta = new Vector2(44f, 44f);
                    Image badgeImg = badgeGo.GetComponent<Image>();
                    badgeImg.sprite = discSprite;
                    badgeImg.color = HasCustomUnitSprite(uc)
                        ? new Color(0.18f, 0.46f, 0.88f, 0.40f)
                        : new Color(0.20f, 0.54f, 0.96f, 0.96f);
                    badgeImg.raycastTarget = false;

                    var logoGo = new GameObject("UnitLogo", typeof(RectTransform), typeof(Image));
                    logoGo.transform.SetParent(badgeGo.transform, worldPositionStays: false);
                    RectTransform logoRt = logoGo.GetComponent<RectTransform>();
                    logoRt.anchorMin = new Vector2(0.10f, 0.10f);
                    logoRt.anchorMax = new Vector2(0.90f, 0.90f);
                    logoRt.offsetMin = Vector2.zero;
                    logoRt.offsetMax = Vector2.zero;
                    Image logoImg = logoGo.GetComponent<Image>();
                    logoImg.sprite = ResolveUnitSprite(uc);
                    logoImg.color = Color.white;
                    logoImg.preserveAspect = true;
                    logoImg.raycastTarget = false;

                    // Slot label on right
                    var labelGo = new GameObject("SlotText", typeof(RectTransform), typeof(Text));
                    labelGo.transform.SetParent(slotGo.transform, worldPositionStays: false);
                    RectTransform lrt = labelGo.GetComponent<RectTransform>();
                    lrt.anchorMin = Vector2.zero;
                    lrt.anchorMax = Vector2.one;
                    lrt.offsetMin = new Vector2(56f, 4f);
                    lrt.offsetMax = new Vector2(-6f, -4f);
                    Text txt = labelGo.GetComponent<Text>();
                    txt.font = ResolveUiFont();
                    txt.text = $"#{i + 1}\n{FormatShortVietnameseClass(uc)}";
                    txt.fontSize = 15;
                    txt.fontStyle = FontStyle.Bold;
                    txt.color = Color.white;
                    txt.alignment = TextAnchor.MiddleLeft;
                    txt.raycastTarget = false;
                }
                else
                {
                    var emptyGo = new GameObject("EmptyText", typeof(RectTransform), typeof(Text));
                    emptyGo.transform.SetParent(slotGo.transform, worldPositionStays: false);
                    RectTransform ert = emptyGo.GetComponent<RectTransform>();
                    ert.anchorMin = Vector2.zero;
                    ert.anchorMax = Vector2.one;
                    ert.offsetMin = new Vector2(6f, 4f);
                    ert.offsetMax = new Vector2(-6f, -4f);
                    Text txt = emptyGo.GetComponent<Text>();
                    txt.font = ResolveUiFont();
                    txt.text = $"Slot #{i + 1}\n(Trống)";
                    txt.fontSize = 14;
                    txt.fontStyle = FontStyle.Italic;
                    txt.color = new Color(0.55f, 0.62f, 0.72f, 0.85f);
                    txt.alignment = TextAnchor.MiddleCenter;
                    txt.raycastTarget = false;
                }
            }
        }

        private void RefreshEnemyPreviewVisuals()
        {
            if (_enemyPreviewContainer == null || _prepLevel == null)
            {
                return;
            }

            ClearChildren(_enemyPreviewContainer);

            var counts = new Dictionary<UnitClass, int>();
            bool hasBoss = false;
            IReadOnlyList<EnemySpawnDefinition> enemies = _prepLevel.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                UnitClass uc = enemies[i].UnitClass;
                if (uc == UnitClass.Boss)
                {
                    hasBoss = true;
                }

                counts.TryGetValue(uc, out int cur);
                counts[uc] = cur + 1;
            }

            if (_enemyPreviewHeaderText != null)
            {
                _enemyPreviewHeaderText.text = hasBoss
                    ? $"ĐỘI HÌNH ĐỐI THỦ ({enemies.Count} quân — CÓ THỦ LĨNH BOSS!)"
                    : $"ĐỘI HÌNH ĐỐI THỦ ({enemies.Count} quân địch)";
                _enemyPreviewHeaderText.color = hasBoss
                    ? new Color(1.0f, 0.42f, 0.36f, 1f)
                    : new Color(1.0f, 0.74f, 0.42f, 1f);
            }

            UnitClass[] displayOrder =
            {
                UnitClass.Boss,
                UnitClass.Sword,
                UnitClass.Axe,
                UnitClass.Lance,
                UnitClass.Archer,
                UnitClass.Shield
            };

            Sprite subPanelSprite = ResolveUiSprite(UiSpriteKind.SubPanel);
            Sprite frameSprite = ResolveBorderFrameSprite();
            Sprite discSprite = ResolveUnitDiscSprite();

            for (int i = 0; i < displayOrder.Length; i++)
            {
                UnitClass uc = displayOrder[i];
                if (!counts.TryGetValue(uc, out int count) || count <= 0)
                {
                    continue;
                }

                bool isBoss = uc == UnitClass.Boss;
                var chipGo = new GameObject($"EnemyChip_{uc}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                chipGo.transform.SetParent(_enemyPreviewContainer, worldPositionStays: false);

                LayoutElement le = chipGo.GetComponent<LayoutElement>();
                le.preferredWidth = isBoss ? 104f : 86f;
                le.minWidth = 72f;
                le.flexibleWidth = 0f;

                Image bg = chipGo.GetComponent<Image>();
                ApplySlicedUiSprite(bg, subPanelSprite);
                bg.color = isBoss
                    ? new Color(0.56f, 0.18f, 0.18f, 0.96f)
                    : new Color(0.45f, 0.21f, 0.19f, 0.95f);

                var borderGo = new GameObject("ChipBorder", typeof(RectTransform), typeof(Image));
                borderGo.transform.SetParent(chipGo.transform, worldPositionStays: false);
                RectTransform brt = borderGo.GetComponent<RectTransform>();
                brt.anchorMin = Vector2.zero;
                brt.anchorMax = Vector2.one;
                brt.offsetMin = Vector2.zero;
                brt.offsetMax = Vector2.zero;
                Image borderImg = borderGo.GetComponent<Image>();
                borderImg.sprite = frameSprite;
                borderImg.type = Image.Type.Sliced;
                borderImg.color = isBoss
                    ? new Color(1.0f, 0.78f, 0.24f, 0.95f)
                    : new Color(0.86f, 0.26f, 0.28f, 0.85f);
                borderImg.raycastTarget = false;

                var discGo = new GameObject("EnemyDisc", typeof(RectTransform), typeof(Image));
                discGo.transform.SetParent(chipGo.transform, worldPositionStays: false);
                RectTransform drt = discGo.GetComponent<RectTransform>();
                drt.anchorMin = new Vector2(0.5f, 1f);
                drt.anchorMax = new Vector2(0.5f, 1f);
                drt.pivot = new Vector2(0.5f, 1f);
                drt.anchoredPosition = new Vector2(0f, -8f);
                drt.sizeDelta = isBoss ? new Vector2(44f, 44f) : new Vector2(38f, 38f);
                Image discImg = discGo.GetComponent<Image>();
                discImg.sprite = discSprite;
                discImg.color = isBoss
                    ? new Color(0.64f, 0.10f, 0.24f, 0.96f)
                    : new Color(0.84f, 0.22f, 0.24f, 0.94f);
                discImg.raycastTarget = false;

                var logoGo = new GameObject("EnemyLogo", typeof(RectTransform), typeof(Image));
                logoGo.transform.SetParent(discGo.transform, worldPositionStays: false);
                RectTransform lrt = logoGo.GetComponent<RectTransform>();
                lrt.anchorMin = new Vector2(0.10f, 0.10f);
                lrt.anchorMax = new Vector2(0.90f, 0.90f);
                lrt.offsetMin = Vector2.zero;
                lrt.offsetMax = Vector2.zero;
                Image logoImg = logoGo.GetComponent<Image>();
                logoImg.sprite = ResolveUnitSprite(uc);
                logoImg.color = isBoss && !HasCustomUnitSprite(uc) ? new Color(1.0f, 0.90f, 0.48f, 1f) : Color.white;
                logoImg.preserveAspect = true;
                logoImg.raycastTarget = false;

                var txtGo = new GameObject("EnemyCountText", typeof(RectTransform), typeof(Text));
                txtGo.transform.SetParent(chipGo.transform, worldPositionStays: false);
                RectTransform trt = txtGo.GetComponent<RectTransform>();
                trt.anchorMin = new Vector2(0f, 0f);
                trt.anchorMax = new Vector2(1f, 0f);
                trt.pivot = new Vector2(0.5f, 0f);
                trt.anchoredPosition = new Vector2(0f, 6f);
                trt.sizeDelta = new Vector2(0f, 34f);
                Text txt = txtGo.GetComponent<Text>();
                txt.font = ResolveUiFont();
                txt.text = $"{FormatShortVietnameseClass(uc)}\n×{count}";
                txt.fontSize = 14;
                txt.fontStyle = FontStyle.Bold;
                txt.color = isBoss ? new Color(1.0f, 0.88f, 0.42f, 1f) : Color.white;
                txt.alignment = TextAnchor.MiddleCenter;
                txt.raycastTarget = false;
            }
        }

        // =====================================================================
        // BATTLE HUD ACTION & SKILL ICON BINDING
        // =====================================================================
        private void EnsureBattleHudActionButtonsBound()
        {
            if (_battleHudPanel == null)
            {
                return;
            }

            Transform topBar = _battleHudPanel.transform.Find("TopBar");
            if (topBar != null && _battleSquadPrepButton == null)
            {
                Transform existing = topBar.Find("BtnBattleSquadPrep");
                if (existing != null)
                {
                    _battleSquadPrepButton = existing.GetComponent<Button>();
                }
                else
                {
                    Transform btnLoad = topBar.Find("BtnLoad");
                    int squadIdx = btnLoad != null ? btnLoad.GetSiblingIndex() + 1 : Mathf.Max(1, topBar.childCount - 3);
                    _battleSquadPrepButton = CreateRuntimeActionButton(
                        topBar,
                        "BtnBattleSquadPrep",
                        "Đổi đội hình",
                        new Color(0.72f, 0.48f, 0.21f, 1.0f),
                        fontSize: 18,
                        preferredWidth: 148f,
                        preferredHeight: 0f,
                        siblingIndex: squadIdx);
                    _battleSquadPrepButton.onClick.AddListener(TriggerReturnToSquadPrep);
                }
            }

            Transform bottomBar = _battleHudPanel.transform.Find("BottomBar");
            if (bottomBar == null)
            {
                return;
            }

            if (_endTurnButton == null)
            {
                Transform endTurnTf = bottomBar.Find("BtnEndTurn");
                if (endTurnTf != null)
                {
                    _endTurnButton = endTurnTf.GetComponent<Button>();
                }
            }

            int insertIndex = _skill2Button != null
                ? _skill2Button.transform.GetSiblingIndex() + 1
                : bottomBar.childCount;

            if (_tacticalSkill1Button == null)
            {
                Transform existing = bottomBar.Find("BtnTacticalSkill1");
                if (existing != null)
                {
                    _tacticalSkill1Button = existing.GetComponent<Button>();
                }
                else
                {
                    _tacticalSkill1Button = CreateRuntimeTacticalButton(
                        bottomBar,
                        "BtnTacticalSkill1",
                        "[3] Pháo Bắn Đá\n(Sẵn sàng)",
                        new Color(0.18f, 0.29f, 0.44f, 1.0f),
                        insertIndex);
                    _tacticalSkill1Button.onClick.AddListener(() => TriggerTacticalSkillSlot(0));
                }
            }

            if (_tacticalSkill2Button == null)
            {
                Transform existing = bottomBar.Find("BtnTacticalSkill2");
                if (existing != null)
                {
                    _tacticalSkill2Button = existing.GetComponent<Button>();
                }
                else
                {
                    int idx2 = _tacticalSkill1Button != null
                        ? _tacticalSkill1Button.transform.GetSiblingIndex() + 1
                        : insertIndex + 1;
                    _tacticalSkill2Button = CreateRuntimeTacticalButton(
                        bottomBar,
                        "BtnTacticalSkill2",
                        "[4] Mưa Tên Lửa\n(Sẵn sàng)",
                        new Color(0.58f, 0.18f, 0.20f, 1.0f),
                        idx2);
                    _tacticalSkill2Button.onClick.AddListener(() => TriggerTacticalSkillSlot(1));
                }
            }
        }

        private void EnsurePauseOverlaySquadPrepButtonBound()
        {
            if (_pauseOverlayPanel == null || _pauseSquadPrepButton != null)
            {
                return;
            }

            Transform card = _pauseOverlayPanel.transform.Find("PauseCard");
            if (card == null)
            {
                return;
            }

            Transform existing = card.Find("BtnPauseSquadPrep");
            if (existing != null)
            {
                _pauseSquadPrepButton = existing.GetComponent<Button>();
                return;
            }

            RectTransform cardRt = card.GetComponent<RectTransform>();
            if (cardRt != null && cardRt.sizeDelta.y < 748f)
            {
                cardRt.sizeDelta = new Vector2(cardRt.sizeDelta.x, 748f);
            }

            VerticalLayoutGroup vlg = card.GetComponent<VerticalLayoutGroup>();
            if (vlg != null)
            {
                vlg.spacing = 12f;
            }

            Transform restartTf = card.Find("BtnPauseRestart");
            int insertIdx = restartTf != null ? restartTf.GetSiblingIndex() + 1 : Mathf.Max(0, card.childCount - 3);
            _pauseSquadPrepButton = CreateRuntimeActionButton(
                card,
                "BtnPauseSquadPrep",
                "Chọn lại đội hình màn này",
                new Color(0.72f, 0.48f, 0.21f, 1.0f),
                fontSize: 21,
                preferredWidth: 0f,
                preferredHeight: 52f,
                siblingIndex: insertIdx);
            _pauseSquadPrepButton.onClick.AddListener(TriggerReturnToSquadPrep);
        }

        private Button CreateRuntimeActionButton(
            Transform parent,
            string name,
            string labelText,
            Color bgColor,
            int fontSize,
            float preferredWidth,
            float preferredHeight,
            int siblingIndex)
        {
            var btnGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            btnGo.transform.SetParent(parent, worldPositionStays: false);
            btnGo.transform.SetSiblingIndex(Mathf.Clamp(siblingIndex, 0, parent.childCount - 1));

            Image img = btnGo.GetComponent<Image>();
            ApplySlicedUiSprite(img, ResolveUiSprite(UiSpriteKind.ButtonStandard));
            img.color = bgColor;

            LayoutElement le = btnGo.GetComponent<LayoutElement>();
            if (preferredWidth > 0f)
            {
                le.preferredWidth = preferredWidth;
                le.minWidth = preferredWidth;
                le.flexibleWidth = 0f;
            }

            if (preferredHeight > 0f)
            {
                le.preferredHeight = preferredHeight;
                le.minHeight = preferredHeight;
            }

            Button btn = btnGo.GetComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock colors = btn.colors;
            colors.normalColor = new Color(0.88f, 0.90f, 0.93f, 1f);
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.72f, 0.74f, 0.78f, 1f);
            colors.disabledColor = new Color(0.45f, 0.47f, 0.52f, 0.62f);
            btn.colors = colors;

            var textGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(btnGo.transform, worldPositionStays: false);
            RectTransform trt = textGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(10f, 4f);
            trt.offsetMax = new Vector2(-10f, -4f);

            Text txt = textGo.GetComponent<Text>();
            txt.font = ResolveUiFont();
            txt.text = labelText;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.color = new Color(0.96f, 0.93f, 0.86f, 1.0f);
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;

            return btn;
        }

        private void EnsureSkillButtonIconsBound()
        {
            EnsureSingleSkillButtonIcon(_skill1Button, ref _skill1Icon);
            EnsureSingleSkillButtonIcon(_skill2Button, ref _skill2Icon);
            EnsureSingleSkillButtonIcon(_tacticalSkill1Button, ref _tacticalSkill1Icon);
            EnsureSingleSkillButtonIcon(_tacticalSkill2Button, ref _tacticalSkill2Icon);
        }

        private static void EnsureSingleSkillButtonIcon(Button button, ref Image iconRef)
        {
            if (button == null)
            {
                return;
            }

            if (iconRef == null)
            {
                Transform existing = button.transform.Find("SkillIcon");
                if (existing != null)
                {
                    iconRef = existing.GetComponent<Image>();
                }
                else
                {
                    var iconGo = new GameObject("SkillIcon", typeof(RectTransform), typeof(Image));
                    iconGo.transform.SetParent(button.transform, worldPositionStays: false);
                    RectTransform irt = iconGo.GetComponent<RectTransform>();
                    irt.anchorMin = new Vector2(0f, 0.5f);
                    irt.anchorMax = new Vector2(0f, 0.5f);
                    irt.pivot = new Vector2(0f, 0.5f);
                    irt.anchoredPosition = new Vector2(8f, 0f);
                    irt.sizeDelta = new Vector2(44f, 44f);
                    iconRef = iconGo.GetComponent<Image>();
                    iconRef.preserveAspect = true;
                    iconRef.raycastTarget = false;

                    Text label = button.GetComponentInChildren<Text>();
                    if (label != null)
                    {
                        RectTransform lrt = label.rectTransform;
                        lrt.anchorMin = Vector2.zero;
                        lrt.anchorMax = Vector2.one;
                        lrt.offsetMin = new Vector2(56f, 4f);
                        lrt.offsetMax = new Vector2(-6f, -4f);
                        label.alignment = TextAnchor.MiddleLeft;
                    }
                }
            }
        }

        private Button CreateRuntimeTacticalButton(
            Transform parent,
            string name,
            string labelText,
            Color bgColor,
            int siblingIndex)
        {
            var btnGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            btnGo.transform.SetParent(parent, worldPositionStays: false);
            btnGo.transform.SetSiblingIndex(Mathf.Clamp(siblingIndex, 0, parent.childCount - 1));

            Image img = btnGo.GetComponent<Image>();
            ApplySlicedUiSprite(img, ResolveUiSprite(UiSpriteKind.ButtonStandard));
            img.color = bgColor;

            LayoutElement le = btnGo.GetComponent<LayoutElement>();
            le.preferredWidth = 178f;
            le.minWidth = 160f;
            le.flexibleWidth = 0f;

            Button btn = btnGo.GetComponent<Button>();
            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            colors.disabledColor = new Color(0.48f, 0.48f, 0.48f, 0.72f);
            btn.colors = colors;

            var textGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(btnGo.transform, worldPositionStays: false);
            RectTransform trt = textGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(8f, 6f);
            trt.offsetMax = new Vector2(-8f, -6f);

            Text txt = textGo.GetComponent<Text>();
            txt.font = ResolveUiFont();
            txt.text = labelText;
            txt.fontSize = 15;
            txt.fontStyle = FontStyle.Bold;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;

            return btn;
        }

        private void UpdateTacticalButton(
            Button button,
            Image icon,
            IReadOnlyList<ISkill> tacticalSkills,
            int index,
            string displayTitle,
            SkillType fallbackType,
            bool canCast,
            string activeTacticalSkillId)
        {
            if (button == null)
            {
                return;
            }

            Text label = button.GetComponentInChildren<Text>();
            if (tacticalSkills != null && index < tacticalSkills.Count)
            {
                ISkill skill = tacticalSkills[index];
                bool readyNow = canCast && skill.IsReady;
                button.interactable = readyNow;
                bool isArmed = !string.IsNullOrEmpty(activeTacticalSkillId) &&
                               string.Equals(activeTacticalSkillId, skill.SkillId, StringComparison.Ordinal);
                if (label != null)
                {
                    string statusText = isArmed ? "Đang chọn..." : FormatSkillStatus(skill);
                    label.text = $"{displayTitle}\n({statusText})";
                }

                if (icon != null)
                {
                    icon.enabled = true;
                    icon.sprite = ResolveSkillIconSprite(skill.SkillType);
                    icon.color = readyNow ? Color.white : new Color(0.60f, 0.60f, 0.64f, 0.72f);
                }
            }
            else
            {
                button.interactable = false;
                if (label != null)
                {
                    label.text = $"{displayTitle}\n(Trống)";
                }

                if (icon != null)
                {
                    icon.enabled = true;
                    icon.sprite = ResolveSkillIconSprite(fallbackType);
                    icon.color = new Color(0.50f, 0.50f, 0.55f, 0.50f);
                }
            }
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

            var sb = new StringBuilder();
            sb.AppendLine($"Màn {_prepLevel.LevelIndex}/7: {_prepLevel.Title}");
            sb.AppendLine($"Bản đồ: {_prepLevel.GridWidth}x{_prepLevel.GridHeight} | Mục tiêu: {FormatObjective(_prepLevel.ObjectiveType, _prepLevel.TargetTurns)}");
            sb.AppendLine($"Lượt chuẩn: {_prepLevel.ParTurns} (Tối đa {_prepLevel.MaxTurnLimit}) | Mở khóa: Màn {_prepUnlockedLevelIndex}");
            sb.Append($"Giới hạn đội hình: {_prepDraftClasses.Count}/{_prepLevel.MaxSquadSlots} slot");

            _squadPrepSummaryText.text = sb.ToString();
        }

        private void UpdateSkillButtons(Unit unit)
        {
            EnsureSkillButtonIconsBound();
            bool canAct = unit != null && unit.IsAlive && unit.Faction == Faction.Player && !unit.HasActed;
            UpdateSingleSkillButton(_skill1Button, _skill1Icon, unit, 0, canAct);
            UpdateSingleSkillButton(_skill2Button, _skill2Icon, unit, 1, canAct);
        }

        private void UpdateSingleSkillButton(Button button, Image icon, Unit unit, int slotIndex, bool canAct)
        {
            if (button == null)
            {
                return;
            }

            Text label = button.GetComponentInChildren<Text>();
            if (unit != null && slotIndex < unit.Skills.Count)
            {
                ISkill skill = unit.Skills[slotIndex];
                bool readyNow = canAct && skill.IsReady;
                button.interactable = readyNow;
                if (label != null)
                {
                    string status = FormatSkillStatus(skill);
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
        }

        private Sprite ResolveUnitSprite(UnitClass unitClass)
        {
            if (_visualSource != null)
            {
                return _visualSource.GetUnitDisplaySprite(unitClass);
            }

            return EnsureFallbackSprites().GetUnitClassEmblemSprite(unitClass);
        }

        private bool HasCustomUnitSprite(UnitClass unitClass)
        {
            return _visualSource != null && _visualSource.HasCustomUnitSprite(unitClass);
        }

        private Sprite ResolveSkillIconSprite(SkillType skillType)
        {
            if (_visualSource != null)
            {
                return _visualSource.GetSkillIconSprite(skillType);
            }

            return EnsureFallbackSprites().GetSkillIconSprite(skillType);
        }

        private Sprite ResolveBorderFrameSprite()
        {
            return ResolveUiSprite(UiSpriteKind.SelectionFrame);
        }

        private Sprite ResolveUnitDiscSprite()
        {
            return EnsureFallbackSprites().GetUnitDiscSprite();
        }

        private ProceduralHexSpriteFactory EnsureFallbackSprites()
        {
            if (_fallbackSprites == null)
            {
                _fallbackSprites = new ProceduralHexSpriteFactory();
            }

            return _fallbackSprites;
        }

        private ProceduralUiSpriteFactory EnsureUiSprites()
        {
            if (_uiSprites == null)
            {
                _uiSprites = new ProceduralUiSpriteFactory();
            }

            return _uiSprites;
        }

        private Sprite GetCustomUiSpriteOverride(UiSpriteKind kind)
        {
            switch (kind)
            {
                case UiSpriteKind.HexPatternTile: return _customBackdropPatternSprite;
                case UiSpriteKind.BackdropVignette: return _customBackdropVignetteSprite;
                case UiSpriteKind.PanelCard: return _customPanelCardSprite;
                case UiSpriteKind.SubPanel: return _customSubPanelSprite;
                case UiSpriteKind.HudBar: return _customHudBarSprite;
                case UiSpriteKind.ButtonStandard: return _customButtonStandardSprite;
                case UiSpriteKind.ButtonPrimary: return _customButtonPrimarySprite;
                case UiSpriteKind.SelectionFrame: return _customSelectionFrameSprite;
                case UiSpriteKind.DividerLine: return _customDividerLineSprite;
                default: return null;
            }
        }

        internal Sprite ResolveSharedUiSprite(UiSpriteKind kind)
        {
            return ResolveUiSprite(kind);
        }

        internal Font ResolveSharedUiFont()
        {
            return ResolveUiFont();
        }

        private Sprite ResolveUiSprite(UiSpriteKind kind)
        {
            Sprite custom = GetCustomUiSpriteOverride(kind);
            return custom != null ? custom : EnsureUiSprites().GetSprite(kind);
        }

        private static void ApplySlicedUiSprite(Image img, Sprite sprite)
        {
            if (img == null || sprite == null)
            {
                return;
            }

            img.sprite = sprite;
            img.type = Image.Type.Sliced;
        }

        private void ApplyMinimalistUiThemeFallback()
        {
            ApplyBackdropTheme(_mainMenuPanel, isOverlay: false);
            ApplyBackdropTheme(_squadPrepPanel, isOverlay: false);
            ApplyBackdropTheme(_highScoresPanel, isOverlay: false);
            ApplyBackdropTheme(_pauseOverlayPanel, isOverlay: true);
            ApplyBackdropTheme(_resultOverlayPanel, isOverlay: true);
            ApplyBackdropTheme(_helpReferencePanel, isOverlay: true);

            ApplyPanelCardTheme(_mainMenuPanel, "MenuCard");
            ApplyPanelCardTheme(_squadPrepPanel, "SquadPrepCard");
            ApplyPanelCardTheme(_pauseOverlayPanel, "PauseCard");
            ApplyPanelCardTheme(_resultOverlayPanel, "ResultCard");
            ApplyPanelCardTheme(_highScoresPanel, "HighScoresCard");
            ApplyPanelCardTheme(_helpReferencePanel, "HelpCard");

            ApplySubPanelTheme(_combatPreviewPanel);
            ApplySubPanelTheme(_notificationPanel);

            if (_battleHudPanel != null)
            {
                Sprite customHudBar = GetCustomUiSpriteOverride(UiSpriteKind.HudBar);
                Transform topBar = _battleHudPanel.transform.Find("TopBar");
                if (topBar != null)
                {
                    Image img = topBar.GetComponent<Image>();
                    if (img != null && (customHudBar != null || img.sprite == null))
                    {
                        ApplySlicedUiSprite(img, ResolveUiSprite(UiSpriteKind.HudBar));
                        if (customHudBar == null)
                        {
                            img.color = new Color(0.25f, 0.20f, 0.16f, 0.94f);
                        }
                    }
                }

                Transform bottomBar = _battleHudPanel.transform.Find("BottomBar");
                if (bottomBar != null)
                {
                    Image img = bottomBar.GetComponent<Image>();
                    if (img != null && (customHudBar != null || img.sprite == null))
                    {
                        ApplySlicedUiSprite(img, ResolveUiSprite(UiSpriteKind.HudBar));
                        if (customHudBar == null)
                        {
                            img.color = new Color(0.25f, 0.20f, 0.16f, 0.94f);
                        }
                    }

                    Transform selectedBox = bottomBar.Find("SelectedUnitBox");
                    if (selectedBox != null)
                    {
                        ApplySubPanelTheme(selectedBox.gameObject);
                    }
                }
            }

            ApplyButtonsTheme(_mainMenuPanel);
            ApplyButtonsTheme(_squadPrepPanel);
            ApplyButtonsTheme(_battleHudPanel);
            ApplyButtonsTheme(_pauseOverlayPanel);
            ApplyButtonsTheme(_resultOverlayPanel);
            ApplyButtonsTheme(_highScoresPanel);
            ApplyButtonsTheme(_helpReferencePanel);
        }

        private void ApplyBackdropTheme(GameObject panel, bool isOverlay)
        {
            if (panel == null)
            {
                return;
            }

            Sprite customBackdrop = GetCustomUiSpriteOverride(UiSpriteKind.BackdropVignette);
            Image bg = panel.GetComponent<Image>();
            if (bg != null && (customBackdrop != null || bg.sprite == null))
            {
                bg.sprite = ResolveUiSprite(UiSpriteKind.BackdropVignette);
                bg.type = Image.Type.Simple;
                if (customBackdrop == null)
                {
                    bg.color = isOverlay
                        ? new Color(0.07f, 0.055f, 0.045f, 0.84f)
                        : new Color(0.11f, 0.085f, 0.065f, 0.96f);
                }
            }

            Sprite customPattern = GetCustomUiSpriteOverride(UiSpriteKind.HexPatternTile);
            Transform existingPattern = panel.transform.Find("HexPatternOverlay");
            if (existingPattern != null)
            {
                if (customPattern != null)
                {
                    Image patternImg = existingPattern.GetComponent<Image>();
                    if (patternImg != null)
                    {
                        patternImg.sprite = customPattern;
                        patternImg.type = Image.Type.Tiled;
                    }
                }
            }
            else
            {
                var patternGo = new GameObject("HexPatternOverlay", typeof(RectTransform), typeof(Image));
                patternGo.transform.SetParent(panel.transform, worldPositionStays: false);
                patternGo.transform.SetAsFirstSibling();
                RectTransform rt = patternGo.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                Image patternImg = patternGo.GetComponent<Image>();
                patternImg.sprite = ResolveUiSprite(UiSpriteKind.HexPatternTile);
                patternImg.type = Image.Type.Tiled;
                patternImg.pixelsPerUnitMultiplier = 1.0f;
                patternImg.color = isOverlay
                    ? new Color(0.72f, 0.57f, 0.38f, 0.09f)
                    : new Color(0.72f, 0.57f, 0.38f, 0.14f);
                patternImg.raycastTarget = false;
            }
        }

        private void ApplyPanelCardTheme(GameObject panel, string cardName)
        {
            if (panel == null)
            {
                return;
            }

            Transform card = panel.transform.Find(cardName);
            if (card == null)
            {
                return;
            }

            Sprite customCard = GetCustomUiSpriteOverride(UiSpriteKind.PanelCard);
            Image img = card.GetComponent<Image>();
            if (img != null && (customCard != null || img.sprite == null))
            {
                ApplySlicedUiSprite(img, ResolveUiSprite(UiSpriteKind.PanelCard));
                if (customCard == null)
                {
                    img.color = new Color(0.35f, 0.27f, 0.20f, 0.97f);
                }
            }

            Sprite customDivider = GetCustomUiSpriteOverride(UiSpriteKind.DividerLine);
            if (customDivider != null)
            {
                for (int i = 0; i < card.childCount; i++)
                {
                    Transform child = card.GetChild(i);
                    if (child.name.EndsWith("Divider", StringComparison.Ordinal) ||
                        child.name == "HelpAccentRule")
                    {
                        ApplySlicedUiSprite(child.GetComponent<Image>(), customDivider);
                    }
                }
            }
        }

        private void ApplySubPanelTheme(GameObject box)
        {
            if (box == null)
            {
                return;
            }

            Sprite customSub = GetCustomUiSpriteOverride(UiSpriteKind.SubPanel);
            Image img = box.GetComponent<Image>();
            if (img != null && (customSub != null || img.sprite == null))
            {
                ApplySlicedUiSprite(img, ResolveUiSprite(UiSpriteKind.SubPanel));
                if (customSub == null)
                {
                    img.color = new Color(0.28f, 0.22f, 0.17f, 0.96f);
                }
            }
        }

        private void ApplyButtonsTheme(GameObject panel)
        {
            if (panel == null)
            {
                return;
            }

            Sprite customStd = GetCustomUiSpriteOverride(UiSpriteKind.ButtonStandard);
            Sprite customPri = GetCustomUiSpriteOverride(UiSpriteKind.ButtonPrimary);
            Button[] buttons = panel.GetComponentsInChildren<Button>(includeInactive: true);
            for (int i = 0; i < buttons.Length; i++)
            {
                Image img = buttons[i].GetComponent<Image>();
                if (img == null)
                {
                    continue;
                }

                string n = buttons[i].name;
                bool isPrimary =
                    n == "BtnNewCampaign" ||
                    n == "BtnStartBattle" ||
                    n == "BtnEndTurn" ||
                    n == "BtnResume" ||
                    n == "BtnNextLevel" ||
                    n == "BtnHighScoresBack" ||
                    n == "BtnCloseHelp";

                Sprite custom = isPrimary ? customPri : customStd;
                if (custom != null)
                {
                    ApplySlicedUiSprite(img, custom);
                }
                else if (img.sprite == null)
                {
                    ApplySlicedUiSprite(img, ResolveUiSprite(isPrimary ? UiSpriteKind.ButtonPrimary : UiSpriteKind.ButtonStandard));
                    Color c = img.color;
                    img.color = new Color(
                        Mathf.Min(1f, c.r * 1.32f),
                        Mathf.Min(1f, c.g * 1.32f),
                        Mathf.Min(1f, c.b * 1.32f),
                        c.a);
                }
            }
        }

        private Font ResolveUiFont()
        {
            if (_squadPrepSummaryText != null && _squadPrepSummaryText.font != null)
            {
                return _squadPrepSummaryText.font;
            }

            if (_selectedUnitText != null && _selectedUnitText.font != null)
            {
                return _selectedUnitText.font;
            }

            Font builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return builtin != null ? builtin : Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private Text CreateRuntimeText(
            string name,
            Transform parent,
            string content,
            int fontSize,
            FontStyle style,
            Color color,
            TextAnchor alignment,
            float preferredHeight)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            go.transform.SetParent(parent, worldPositionStays: false);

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

            LayoutElement le = go.GetComponent<LayoutElement>();
            le.preferredHeight = preferredHeight;
            le.minHeight = preferredHeight;
            return txt;
        }

        private static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Destroy(parent.GetChild(i).gameObject);
            }
        }

        private static string FormatShortSkillTitle(SkillType skillType, string fallbackId)
        {
            switch (skillType)
            {
                case SkillType.Heal: return "Hồi máu";
                case SkillType.AttackBuff: return "Tăng Công";
                case SkillType.Whirlwind: return "Chém Quay";
                case SkillType.PiercingThrust: return "Đâm Xuyên";
                case SkillType.Guard: return "Khiên Đỡ 1Đ";
                case SkillType.RetreatShot: return "Bắn & Lùi";
                case SkillType.SiegeQuake: return "Địa Chấn";
                case SkillType.StoneBarrage: return "Pháo Bắn Đá";
                case SkillType.FireArrowVolley: return "Mưa Tên Lửa";
                default: return fallbackId;
            }
        }

        private static string FormatSkillStatus(ISkill skill)
        {
            if (skill.IsExhausted)
            {
                return $"Hết 0/{skill.MaxUsesPerBattle}";
            }

            if (skill.CurrentCooldown > 0)
            {
                return $"CD {skill.CurrentCooldown}";
            }

            return skill.HasUsageLimit
                ? $"Sẵn sàng {skill.RemainingUses}/{skill.MaxUsesPerBattle}"
                : "Sẵn sàng";
        }

        private static string FormatShortVietnameseClass(UnitClass unitClass)
        {
            switch (unitClass)
            {
                case UnitClass.Sword: return "Kiếm";
                case UnitClass.Axe: return "Rìu";
                case UnitClass.Lance: return "Thương";
                case UnitClass.Archer: return "Cung";
                case UnitClass.Shield: return "Khiên";
                case UnitClass.Boss: return "Boss";
                default: return unitClass.ToString();
            }
        }

        private static string FormatUnitClassLabel(UnitClass unitClass)
        {
            switch (unitClass)
            {
                case UnitClass.Sword: return "Kiếm (Sword)";
                case UnitClass.Axe: return "Rìu (Axe)";
                case UnitClass.Lance: return "Thương (Lance)";
                case UnitClass.Archer: return "Cung (Archer)";
                case UnitClass.Shield: return "Khiên (Shield)";
                case UnitClass.Boss: return "Thủ lĩnh (Boss)";
                default: return unitClass.ToString();
            }
        }

        private static string FormatObjective(ObjectiveType objectiveType, int targetTurns)
        {
            switch (objectiveType)
            {
                case ObjectiveType.Elimination:
                    return "Tiêu diệt toàn bộ địch";
                case ObjectiveType.Defense:
                    return $"Thủ thành giữ chốt {targetTurns} lượt";
                case ObjectiveType.BossKill:
                    return "Hạ gục Thủ lĩnh Công thành (Boss)";
                default:
                    return objectiveType.ToString();
            }
        }
    }
}
