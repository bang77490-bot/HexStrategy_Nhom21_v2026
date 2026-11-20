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
    /// Displays Main Menu, Squad Prep (fixed slot selection without currency), Battle HUD,
    /// Combat Preview, Pause Menu, Result Overlay, High Scores, Help Reference, and polite error notices.
    /// Contains ZERO domain logic.
    /// </summary>
    public sealed class HudView : MonoBehaviour, IGameObserver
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

        [Header("Text Outputs (Optional Inspector Bindings)")]
        [SerializeField] private Text _turnHeaderText;
        [SerializeField] private Text _objectiveText;
        [SerializeField] private Text _selectedUnitText;
        [SerializeField] private Text _combatPreviewText;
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

        [Header("Notification Timing")]
        [SerializeField] private float _notificationDuration = 3.5f;

        private AppScreenState _currentScreen = AppScreenState.MainMenu;
        private string _lastNotification = string.Empty;
        private float _notificationTimer;
        private float _lastNotificationDuration;
        private bool _isHelpVisible;
        private bool _hasSavedBattle;
        private int _activeMaxTurnLimit;
        private BattleSession _activeSession;
        private LevelDefinition _prepLevel;
        private int _prepUnlockedLevelIndex = 1;
        private readonly List<UnitClass> _prepDraftClasses = new List<UnitClass>();

        public event Action OnNewCampaignClicked;
        public event Action OnContinueClicked;
        public event Action OnHighScoresClicked;
        public event Action OnExitGameClicked;
        public event Action<string> OnLevelSelected;
        public event Action<IReadOnlyList<SquadSlotSelection>> OnStartBattleClicked;
        public event Action OnBackToMenuClicked;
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

        public AppScreenState CurrentScreen => _currentScreen;
        public string LastNotification => _lastNotification;
        public float LastNotificationDuration => _lastNotificationDuration;
        public bool IsHelpVisible => _isHelpVisible;
        public IReadOnlyList<UnitClass> PrepDraftClasses => _prepDraftClasses;

        private void Awake()
        {
            _isHelpVisible = false;
            SetActiveSafe(_helpReferencePanel, false);
            SetActiveSafe(_combatPreviewPanel, false);
            SetActiveSafe(_notificationPanel, false);
        }

        private void Update()
        {
            if (_notificationTimer > 0f)
            {
                _notificationTimer -= Time.unscaledDeltaTime;
                if (_notificationTimer <= 0f && _notificationPanel != null)
                {
                    _notificationPanel.SetActive(false);
                }
            }
        }

        public void ShowMainMenu(bool hasSavedBattle)
        {
            _hasSavedBattle = hasSavedBattle;
            SetScreen(AppScreenState.MainMenu);
            if (_continueButton != null)
            {
                _continueButton.interactable = _hasSavedBattle;
            }
        }

        public void ShowSquadPrep(LevelDefinition level, int unlockedLevelIndex, IReadOnlyList<SquadSlotSelection> currentSelections)
        {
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

            RefreshSquadPrepSummary();
        }

        public void ShowBattleHud(BattleSession session, string levelTitle)
        {
            SetScreen(AppScreenState.Battle);
            EnsureBattleHudActionButtonsBound();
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
                SetScreen(AppScreenState.Paused);
            }
            else if (_currentScreen == AppScreenState.Paused)
            {
                SetScreen(AppScreenState.Battle);
            }
        }

        public void ToggleHelpReference()
        {
            _isHelpVisible = !_isHelpVisible;
            if (_helpReferencePanel != null)
            {
                _helpReferencePanel.SetActive(_isHelpVisible);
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
                _selectedUnitText.text = "Chưa chọn đơn vị (Nhấp quân đồng minh hoặc nhấn Tab)";
                return;
            }

            var sb = new StringBuilder();
            sb.Append($"{unit.Id} [{unit.UnitClass}] ({unit.Faction})  ");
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

            if (unit.IsDamageImmune())
            {
                sb.Append(" | MIỄN SÁT THƯƠNG (0 ST)");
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
                        if (preview.GrantsDamageImmunity)
                        {
                            _combatPreviewText.text = $"{skillId}: Miễn 100% sát thương (0 ST) cho bản thân & đồng minh 1 ô xung quanh ({preview.AffectedTargetsCount} đơn vị) trong {preview.DurationRounds} lượt";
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
            SetScreen(AppScreenState.Result);
            if (_nextLevelButton != null)
            {
                _nextLevelButton.gameObject.SetActive(outcome == BattleOutcome.Victory && hasNextLevel);
            }

            if (_resultSummaryText != null)
            {
                if (outcome == BattleOutcome.Victory)
                {
                    string header = !hasNextLevel
                        ? "CHIẾN THẮNG CHIẾN DỊCH! (CAMPAIGN CLEARED)"
                        : $"CHIẾN THẮNG MÀN {levelIndex}!";
                    _resultSummaryText.text =
                        $"{header}\n" +
                        $"Điểm hoàn thành: +{breakdown.BaseClearScore}\n" +
                        $"Tiêu diệt địch: +{breakdown.KillScore}\n" +
                        $"Quân sống sót: +{breakdown.SurvivalScore}\n" +
                        $"Thưởng vượt lượt chuẩn: +{breakdown.ParTurnScore}\n" +
                        $"Đánh kẹp đôi (Flank): +{breakdown.FlankScore}\n" +
                        $"Đẩy va chạm (Collision): +{breakdown.CollisionScore}\n" +
                        $"TỔNG ĐIỂM: {breakdown.TotalScore}";
                }
                else
                {
                    _resultSummaryText.text =
                        $"THẤT BẠI Ở MÀN {levelIndex}\n" +
                        "Tổng điểm màn: 0\n" +
                        "Hãy điều chỉnh đội hình hoặc vị trí chiến thuật rồi thử lại!";
                }
            }
        }

        public void ShowNotification(string message, bool isError = false, float? durationOverride = null)
        {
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
            RefreshSquadPrepSummary();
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
            RefreshSquadPrepSummary();
        }

        public void TriggerRemoveLastSquadUnit()
        {
            if (_prepDraftClasses.Count == 0)
            {
                return;
            }

            _prepDraftClasses.RemoveAt(_prepDraftClasses.Count - 1);
            RefreshSquadPrepSummary();
        }

        public void TriggerClearSquad()
        {
            _prepDraftClasses.Clear();
            RefreshSquadPrepSummary();
        }

        public void TriggerBackToMenu() => OnBackToMenuClicked?.Invoke();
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
            ShowNotification($"Đơn vị {unitId} đã bị hạ gục!");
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
                ShowNotification(
                    "GIAI ĐOẠN XẾP QUÂN: Nhấp chọn quân và đặt vào 2 hàng đầu (vùng sáng xanh ngọc), sau đó nhấn BẮT ĐẦU TRẬN [Enter]!",
                    isError: false,
                    durationOverride: 4.5f);
            }
        }

        public void OnBattleEnded(BattleOutcome outcome, ScoreBreakdown breakdown)
        {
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
            bool canCast = session != null && session.CurrentPhase == TurnPhase.PlayerPhase;
            IReadOnlyList<ISkill> tactical = session != null ? session.PlayerTacticalSkills : null;
            UpdateTacticalButton(_tacticalSkill1Button, tactical, 0, "[3] Pháo Bắn Đá", canCast, activeTacticalSkillId);
            UpdateTacticalButton(_tacticalSkill2Button, tactical, 1, "[4] Mưa Tên Lửa", canCast, activeTacticalSkillId);
        }

        private void EnsureBattleHudActionButtonsBound()
        {
            if (_battleHudPanel == null)
            {
                return;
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
            img.color = bgColor;

            LayoutElement le = btnGo.GetComponent<LayoutElement>();
            le.preferredWidth = 162f;
            le.minWidth = 148f;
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
            Font referenceFont = _selectedUnitText != null
                ? _selectedUnitText.font
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.font = referenceFont;
            txt.text = labelText;
            txt.fontSize = 16;
            txt.fontStyle = FontStyle.Bold;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;

            return btn;
        }

        private static void UpdateTacticalButton(
            Button button,
            IReadOnlyList<ISkill> tacticalSkills,
            int index,
            string displayTitle,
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
                button.interactable = canCast && skill.IsReady;
                bool isArmed = !string.IsNullOrEmpty(activeTacticalSkillId) &&
                               string.Equals(activeTacticalSkillId, skill.SkillId, StringComparison.Ordinal);
                if (label != null)
                {
                    string statusText = isArmed ? "Đang chọn..." : FormatSkillStatus(skill);
                    label.text = $"{displayTitle}\n({statusText})";
                }
            }
            else
            {
                button.interactable = false;
                if (label != null)
                {
                    label.text = $"{displayTitle}\n(Trống)";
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
            sb.AppendLine($"Bản đồ: {_prepLevel.GridWidth}x{_prepLevel.GridHeight} | Mục tiêu: {FormatObjective(_prepLevel.ObjectiveType, _prepLevel.TargetTurns)} | Lượt chuẩn: {_prepLevel.ParTurns} (Tối đa {_prepLevel.MaxTurnLimit})");
            sb.AppendLine($"Đội hình hiện tại: {_prepDraftClasses.Count}/{_prepLevel.MaxSquadSlots} slot (Tiến độ mở khóa: Màn {_prepUnlockedLevelIndex})");

            if (_prepDraftClasses.Count == 0)
            {
                sb.Append("Slot đã chọn: [Trống] — Nhấn nút '+' bên dưới để thêm binh chủng.");
            }
            else
            {
                sb.Append("Slot đã chọn: ");
                for (int i = 0; i < _prepDraftClasses.Count; i++)
                {
                    if (i > 0)
                    {
                        sb.Append("  |  ");
                    }

                    sb.Append($"#{i + 1} {FormatUnitClassLabel(_prepDraftClasses[i])}");
                }
            }

            _squadPrepSummaryText.text = sb.ToString();
        }

        private void UpdateSkillButtons(Unit unit)
        {
            bool canAct = unit != null && unit.IsAlive && unit.Faction == Faction.Player && !unit.HasActed;
            UpdateSingleSkillButton(_skill1Button, unit, 0, canAct);
            UpdateSingleSkillButton(_skill2Button, unit, 1, canAct);
        }

        private static void UpdateSingleSkillButton(Button button, Unit unit, int slotIndex, bool canAct)
        {
            if (button == null)
            {
                return;
            }

            Text label = button.GetComponentInChildren<Text>();
            if (unit != null && slotIndex < unit.Skills.Count)
            {
                ISkill skill = unit.Skills[slotIndex];
                button.interactable = canAct && skill.IsReady;
                if (label != null)
                {
                    string status = FormatSkillStatus(skill);
                    label.text = $"[{slotIndex + 1}] {skill.SkillId}\n({status})";
                }
            }
            else
            {
                button.interactable = false;
                if (label != null)
                {
                    label.text = $"Kỹ năng {slotIndex + 1} [{slotIndex + 1}]\n(Trống)";
                }
            }
        }

        private static string FormatSkillStatus(ISkill skill)
        {
            if (skill.IsExhausted)
            {
                return $"Đã dùng 0/{skill.MaxUsesPerBattle}";
            }

            if (skill.CurrentCooldown > 0)
            {
                return $"CD {skill.CurrentCooldown}";
            }

            return skill.HasUsageLimit
                ? $"Sẵn sàng {skill.RemainingUses}/{skill.MaxUsesPerBattle}"
                : "Sẵn sàng";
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
