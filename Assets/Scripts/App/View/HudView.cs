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
        private GameObject _startupErrorPanel;
        private Text _startupErrorBodyText;
        private string _lastStartupErrorMessage = string.Empty;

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
        public event Action OnRetryBootstrapClicked;
        public event Action OnResetHighScoresClicked;
        public event Action<float> OnBgmVolumeChanged;
        public event Action<float> OnSfxVolumeChanged;
        public event Action OnToggleBgmMuteClicked;
        public event Action OnToggleSfxMuteClicked;
        public event Action OnToggleAllAudioMuteClicked;
        public event Action OnUiFeedbackClicked;
        public event Action<int, string> OnSaveToEmptySlotConfirmed;
        public event Action<int, string> OnSaveReplaceSlotConfirmed;
        public event Action<int> OnLoadSlotSelected;
        public event Action<int> OnDeleteSaveSlotRequested;
        public event Action OnSaveLoadModalCancelled;

        public AppScreenState CurrentScreen => _currentScreen;
        public string LastNotification => _lastNotification;
        public string LastStartupErrorMessage => _lastStartupErrorMessage;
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
            _saveLoadModalMode = SaveLoadModalMode.Hidden;
            SetActiveSafe(_helpReferencePanel, false);
            SetActiveSafe(_saveLoadModalPanel, false);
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
            HideSaveLoadModal();
            ShowAiActionBanner(null);
            SetScreen(AppScreenState.MainMenu);
            HideLegacyMainMenuSubtitle();
            RefreshAudioButtonStates(_lastBgmMuted, _lastSfxMuted);
            if (_continueButton != null)
            {
                _continueButton.interactable = true;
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
        public void TriggerRetryBootstrap() => OnRetryBootstrapClicked?.Invoke();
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

        public void OnSkillUsed(string casterId, SkillType skillType, HexCoord targetCoord)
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
    }
}
