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

        [Header("Notification Timing")]
        [SerializeField] private float _notificationDuration = 3.5f;

        private AppScreenState _currentScreen = AppScreenState.MainMenu;
        private string _lastNotification = string.Empty;
        private float _notificationTimer;
        private bool _isHelpVisible;
        private bool _hasSavedBattle;

        public event Action OnNewCampaignClicked;
        public event Action OnContinueClicked;
        public event Action OnHighScoresClicked;
        public event Action OnExitGameClicked;
        public event Action<string> OnLevelSelected;
        public event Action<IReadOnlyList<SquadSlotSelection>> OnStartBattleClicked;
        public event Action OnBackToMenuClicked;
        public event Action OnResumeClicked;
        public event Action OnSaveClicked;
        public event Action OnLoadClicked;
        public event Action OnRestartClicked;
        public event Action OnNextLevelClicked;
        public event Action OnEndTurnClicked;
        public event Action OnWaitClicked;
        public event Action<int> OnSkillSlotClicked;
        public event Action<string> OnSubmitHighScoreClicked;
        public event Action OnResetHighScoresClicked;
        public event Action<float> OnBgmVolumeChanged;
        public event Action<float> OnSfxVolumeChanged;
        public event Action OnToggleBgmMuteClicked;
        public event Action OnToggleSfxMuteClicked;

        public AppScreenState CurrentScreen => _currentScreen;
        public string LastNotification => _lastNotification;
        public bool IsHelpVisible => _isHelpVisible;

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
            if (_squadPrepSummaryText != null && level != null)
            {
                int selectedCount = currentSelections != null ? currentSelections.Count : 0;
                _squadPrepSummaryText.text =
                    $"Màn {level.LevelIndex}/7: {level.Title}\n" +
                    $"Kích thước: {level.GridWidth}x{level.GridHeight} | Mục tiêu: {FormatObjective(level.ObjectiveType, level.TargetTurns)}\n" +
                    $"Đội hình: {selectedCount}/{level.MaxSquadSlots} slot (Mở khóa tới màn {unlockedLevelIndex})";
            }
        }

        public void ShowBattleHud(BattleSession session, string levelTitle)
        {
            SetScreen(AppScreenState.Battle);
            if (session == null)
            {
                return;
            }

            UpdateTurnHeader(session.CurrentRound, session.CurrentPhase, session.MaxTurnLimit);
            if (_objectiveText != null)
            {
                _objectiveText.text = $"{levelTitle} — {FormatObjective(session.ObjectiveType, session.TargetTurns)}";
            }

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
            sb.Append($"Di chuyển: {unit.RemainingMovePoints}/{unit.MovePoints} | Tầm: {unit.MinRange}..{unit.GetEffectiveMaxRange(currentTerrain)} ({currentTerrain})");

            if (unit.Skills.Count > 0)
            {
                sb.Append("\nKỹ năng: ");
                for (int i = 0; i < unit.Skills.Count; i++)
                {
                    ISkill skill = unit.Skills[i];
                    string cdText = skill.IsReady ? "Sẵn sàng" : $"CD {skill.CurrentCooldown}";
                    sb.Append($"[{i + 1}] {skill.SkillId} ({cdText})  ");
                }
            }

            if (unit.GetTotalDamageReduction() > 0f)
            {
                sb.Append($" | Đang Guard (-{Mathf.RoundToInt(unit.GetTotalDamageReduction() * 100f)}%)");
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
                    case SkillType.Push:
                        string crash = preview.CausesCollision ? " (+Va chạm)" : string.Empty;
                        _combatPreviewText.text = $"{skillId}: Dự kiến -{preview.EstimatedDamage} HP{crash} (Không phản công)";
                        break;
                    case SkillType.Guard:
                        _combatPreviewText.text = $"{skillId}: Giảm {Mathf.RoundToInt(preview.GrantedDamageReduction * 100f)}% sát thương trong 1 vòng";
                        break;
                    case SkillType.Heal:
                        _combatPreviewText.text = $"{skillId}: Hồi +{preview.EstimatedHeal} HP";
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

        public void ShowNotification(string message, bool isError = false)
        {
            _lastNotification = message ?? string.Empty;
            _notificationTimer = _notificationDuration;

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
        public void TriggerBackToMenu() => OnBackToMenuClicked?.Invoke();
        public void TriggerResume() => OnResumeClicked?.Invoke();
        public void TriggerSave() => OnSaveClicked?.Invoke();
        public void TriggerLoad() => OnLoadClicked?.Invoke();
        public void TriggerRestart() => OnRestartClicked?.Invoke();
        public void TriggerNextLevel() => OnNextLevelClicked?.Invoke();
        public void TriggerEndTurn() => OnEndTurnClicked?.Invoke();
        public void TriggerWait() => OnWaitClicked?.Invoke();
        public void TriggerSkillSlot(int slotIndex) => OnSkillSlotClicked?.Invoke(slotIndex);
        public void TriggerSubmitHighScore(string playerName) => OnSubmitHighScoreClicked?.Invoke(playerName);
        public void TriggerResetHighScores() => OnResetHighScoresClicked?.Invoke();
        public void TriggerBgmVolumeChanged(float volume) => OnBgmVolumeChanged?.Invoke(volume);
        public void TriggerSfxVolumeChanged(float volume) => OnSfxVolumeChanged?.Invoke(volume);
        public void TriggerToggleBgmMute() => OnToggleBgmMuteClicked?.Invoke();
        public void TriggerToggleSfxMute() => OnToggleSfxMuteClicked?.Invoke();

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
            UpdateTurnHeader(round, phase, maxTurns: 0);
            if (phase == TurnPhase.EnemyPhase)
            {
                HideCombatPreview();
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

            string phaseLabel = phase == TurnPhase.PlayerPhase
                ? "Lượt Người chơi"
                : (phase == TurnPhase.EnemyPhase ? "Lượt Địch (AI)" : phase.ToString());
            string roundPart = maxTurns > 0 ? $"Vòng {round}/{maxTurns}" : $"Vòng {round}";
            _turnHeaderText.text = $"{roundPart} — {phaseLabel}";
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
