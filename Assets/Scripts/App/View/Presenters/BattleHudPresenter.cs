using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Interfaces;
using UnityEngine;
using UnityEngine.UI;

namespace HexStrategy.App.View.Presenters
{
    /// <summary>
    /// Presents the active Battle HUD (turn/objective headers, unit inspection & MP gauge,
    /// Move/Terrain/Combat/Skill previews, unit & tactical skill buttons with ready glows,
    /// AI banner, timed notifications, Pause overlay, and Victory/Defeat result screen).
    /// </summary>
    public sealed class BattleHudPresenter
    {
        private const string SquadPrepDeploymentPrompt =
            "Ấn vào quân để sắp xếp đội hình (giới hạn 2 hàng đầu), sau đó nhấn BẮT ĐẦU TRẬN [Enter]!";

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

        private readonly HudView _view;

        private BattleSession _activeSession;
        private Unit _inspectedUnit;
        private string _activeLevelTitle = string.Empty;
        private string _lastNotification = string.Empty;
        private float _notificationTimer;
        private float _lastNotificationDuration;
        private bool _isAiActionBannerActive;
        private float _skillReadyFlashTimer;
        private bool _isSkill2RecentlyReady;
        private bool _isTactical1RecentlyReady;
        private bool _isTactical2RecentlyReady;

        public BattleHudPresenter(HudView view)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
        }

        public BattleSession ActiveSession => _activeSession;
        public Unit InspectedUnit => _inspectedUnit;
        public string LastNotification => _lastNotification;
        public float LastNotificationDuration => _lastNotificationDuration;

        public void ResetNotificationTimer()
        {
            _notificationTimer = 0f;
            _isAiActionBannerActive = false;
        }

        public void TickTimers(float unscaledDeltaTime)
        {
            if (!_isAiActionBannerActive && _notificationTimer > 0f)
            {
                _notificationTimer -= unscaledDeltaTime;
                if (_notificationTimer <= 0f && _view.NotificationPanel != null)
                {
                    _view.NotificationPanel.SetActive(false);
                }
            }

            if (_skillReadyFlashTimer > 0f)
            {
                _skillReadyFlashTimer = Mathf.Max(0f, _skillReadyFlashTimer - unscaledDeltaTime);
            }

            UpdateSkillReadyGlowVisuals();
        }

        public void RefreshBalanceConfig()
        {
            bool canAct = _inspectedUnit != null &&
                          _inspectedUnit.IsAlive &&
                          _inspectedUnit.Faction == Faction.Player &&
                          !_inspectedUnit.HasActed;
            _view.TooltipPresenter.RefreshSkill1HealSubtitle(_inspectedUnit, canAct);
        }

        public void ShowBattleHud(BattleSession session, string levelTitle)
        {
            _view.HideSkillDetailTooltip();
            _view.SetScreen(AppScreenState.Battle);
            _activeSession = session;
            _activeLevelTitle = levelTitle ?? string.Empty;
            EnsureBattleHudActionButtonsBound();
            EnsureSkillButtonIconsBound();
            _view.MainMenuPresenter.RefreshAudioButtonStates();
            if (_view.ReplayBattleTutorialButton != null)
            {
                _view.ReplayBattleTutorialButton.gameObject.SetActive(session != null && session.LevelIndex == 1);
            }

            if (session == null)
            {
                return;
            }

            UpdateTurnHeader(session.CurrentRound, session.CurrentPhase);
            UpdateEndTurnButtonLabel(session.CurrentPhase);
            RefreshTacticalSkillButtons(session, null);
            UpdateObjectiveHeader();

            ShowSelectedUnit(null, TerrainType.Plain);
            HideCombatPreview();
        }

        public void SetPausedOverlay(bool paused)
        {
            if (paused)
            {
                _view.HideSkillDetailTooltip();
                EnsurePauseOverlaySquadPrepButtonBound();
                _view.SetScreen(AppScreenState.Paused);
                _view.MainMenuPresenter.RefreshAudioButtonStates();
            }
            else if (_view.CurrentScreen == AppScreenState.Paused)
            {
                _view.SetScreen(AppScreenState.Battle);
                _view.MainMenuPresenter.RefreshAudioButtonStates();
            }
        }

        public void ClearActiveBattleState()
        {
            _activeSession = null;
            _activeLevelTitle = string.Empty;
            _inspectedUnit = null;
            _skillReadyFlashTimer = 0f;
            _isSkill2RecentlyReady = false;
            _isTactical1RecentlyReady = false;
            _isTactical2RecentlyReady = false;
            _view.HideSkillDetailTooltip();
            _view.HideSaveLoadModal();
            ShowAiActionBanner(null);
            HideCombatPreview();
            _view.ForceCloseHelpOverlay();
            _notificationTimer = 0f;
            HudView.SetActiveSafe(_view.NotificationPanel, false);
        }

        public void ShowAiActionBanner(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                bool wasActive = _isAiActionBannerActive;
                _isAiActionBannerActive = false;
                if (wasActive && _notificationTimer <= 0f && _view.NotificationPanel != null)
                {
                    _view.NotificationPanel.SetActive(false);
                }

                return;
            }

            _isAiActionBannerActive = true;
            _lastNotification = message;
            _notificationTimer = 0f;

            if (_view.NotificationPanel != null)
            {
                _view.NotificationPanel.SetActive(true);
            }

            if (_view.NotificationText != null)
            {
                _view.NotificationText.text = message;
                _view.NotificationText.color = new Color(1.0f, 0.86f, 0.34f, 1f);
            }

            if (_view.SelectedUnitText != null)
            {
                _view.SelectedUnitText.text = $"ĐANG DIỄN RA LƯỢT ĐỊCH (AI):\n{message}";
            }

            SetSelectedUnitMpGaugeVisible(false);
        }

        public void ShowSelectedUnit(Unit unit, TerrainType currentTerrain)
        {
            _view.TooltipPresenter.CloseIfUnitChanged(unit, _inspectedUnit);

            _inspectedUnit = unit;
            UpdateSkillButtons(unit);
            EnsureSelectedUnitMpGaugeBound();

            if (_view.SelectedUnitText == null)
            {
                return;
            }

            _view.SelectedUnitText.supportRichText = true;

            if (unit == null)
            {
                SetSelectedUnitMpGaugeVisible(false);
                if (_activeSession != null && _activeSession.CurrentPhase == TurnPhase.SquadPrep)
                {
                    _view.SelectedUnitText.text =
                        "XẾP ĐỘI HÌNH: Ấn vào quân đồng minh rồi nhấp ô sáng xanh ngọc (giới hạn 2 hàng đầu).\n" +
                        "Nhấn BẮT ĐẦU TRẬN [Enter] khi đã hoàn tất bố trí.";
                }
                else
                {
                    _view.SelectedUnitText.text =
                        $"Chưa chọn đơn vị (Nhấp quân đồng minh hoặc nhấn Tab)\n{BuildTerrainCostLegend()}";
                }

                return;
            }

            int maxMp = unit.MovePoints;
            int remainingMp = unit.RemainingMovePoints;
            int mpAtkBonusPct = ComputeMpAttackBonusPercent(remainingMp);
            UpdateSelectedUnitMpGauge(remainingMp, maxMp);

            string mpHexColor = remainingMp <= 0
                ? "#E87A70"
                : (remainingMp < maxMp ? "#F6C756" : "#6CE6D2");
            string factionVi = unit.Faction == Faction.Player ? "Phe ta" : "Địch";

            var sb = new StringBuilder();
            sb.Append($"<b>{unit.Id}</b> [{HudView.FormatUnitClassLabel(unit.UnitClass)}] ({factionVi})  ");
            sb.Append($"HP: <b>{unit.CurrentHp}/{unit.MaxHp}</b> | ATK: {unit.Atk} | DEF: {unit.Def}\n");
            sb.Append($"<color={mpHexColor}><b>MP: {remainingMp}/{maxMp} (+{mpAtkBonusPct}% ATK)</b></color> | Tầm: {unit.MinRange}..{unit.GetEffectiveMaxRange(currentTerrain)} | Ô đứng: {FormatTerrainCompact(currentTerrain)}");

            if (unit.Skills.Count > 0)
            {
                sb.Append("\nKỹ năng: ");
                for (int i = 0; i < unit.Skills.Count; i++)
                {
                    ISkill skill = unit.Skills[i];
                    string statusText = HudView.FormatSkillStatus(skill);
                    sb.Append($"[{i + 1}] {HudView.FormatShortSkillTitle(skill.SkillType, skill.SkillId)} ({statusText})  ");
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

            if (!unit.HasMoved && !unit.HasActed && unit.RemainingMovePoints < unit.MovePoints)
            {
                int turnLoss = unit.MovePoints - unit.RemainingMovePoints;
                sb.Append($" | <color=#E87A70>GIẢM -{turnLoss} MP LƯỢT NÀY</color>");
            }

            if (unit.PendingMpPenalty > 0)
            {
                sb.Append($" | <color=#F2A66B>LƯỢT SAU -{unit.PendingMpPenalty} MP</color>");
            }

            if (unit.IsEnragedPhase)
            {
                sb.Append(" | BOSS PHA 2");
            }

            _view.SelectedUnitText.text = sb.ToString();
        }

        public void ShowDefenseStructureInfo(DefenseStructure structure, HexTile tile)
        {
            _inspectedUnit = null;
            _view.HideSkillDetailTooltip();
            UpdateSkillButtons(null);
            EnsureSelectedUnitMpGaugeBound();
            SetSelectedUnitMpGaugeVisible(false);

            if (_view.SelectedUnitText == null || structure == null)
            {
                return;
            }

            _view.SelectedUnitText.supportRichText = true;
            string terrainInfo = tile != null ? FormatTerrainCompact(tile.TerrainType) : "Chốt phòng thủ";
            string hpHex = structure.CurrentHp <= structure.MaxHp / 4
                ? "#FF6B60"
                : (structure.CurrentHp <= structure.MaxHp / 2 ? "#F6C756" : "#6CE6A0");

            var sb = new StringBuilder();
            sb.Append($"<b>{structure.DisplayName}</b> [Thành trì Thủ thành — Đứng yên]  ");
            sb.Append($"<color={hpHex}><b>HP: {structure.CurrentHp}/{structure.MaxHp}</b></color> | DEF: <b>{structure.Def}</b>\n");
            sb.Append($"Vị trí: {terrainInfo} | Không thể di chuyển hay phản công\n");
            sb.Append("Mục tiêu: Bảo vệ thành trì không để HP về 0 và tiêu diệt toàn bộ quân địch!");

            _view.SelectedUnitText.text = sb.ToString();
        }

        public void ShowMovePreview(MovePreview preview, Unit selectedUnit)
        {
            if (_view.CombatPreviewPanel != null)
            {
                _view.CombatPreviewPanel.SetActive(true);
            }

            if (_view.CombatPreviewText == null)
            {
                return;
            }

            _view.CombatPreviewText.supportRichText = true;
            string terrainName = FormatTerrainLabel(preview.TerrainType);
            string terrainBonus = FormatTerrainEffectsSuffix(preview.TerrainType, preview.TerrainDefenseBonus, preview.TerrainAttackMultiplier);

            if (preview.CanMove)
            {
                string stepLabel = preview.StepCount == 1 ? "1 bước" : $"{preview.StepCount} bước";
                int afterBonusPct = ComputeMpAttackBonusPercent(preview.RemainingMovePointsAfter);
                _view.CombatPreviewText.text =
                    $"<color=#6CE6D2><b>DI CHUYỂN → {terrainName}</b></color>\n" +
                    $"Địa hình: <b>{preview.TileMoveCost} MP</b>{terrainBonus}\n" +
                    $"Đường đi ({stepLabel}): <color=#FFE066><b>-{preview.PathMoveCost} MP</b></color> → Còn <b>{preview.RemainingMovePointsAfter}/{preview.MaxMovePoints} MP</b> (ATK +{afterBonusPct}%)";
                return;
            }

            switch (preview.BlockReason)
            {
                case MoveBlockReason.InsufficientMovePoints:
                    _view.CombatPreviewText.text =
                        $"<color=#FF7868><b>KHÔNG ĐỦ MP → {terrainName}</b></color>\n" +
                        $"Địa hình: <b>{preview.TileMoveCost} MP</b>{terrainBonus}\n" +
                        $"Cần <b>{preview.PathMoveCost} MP</b> (Hiện còn <b>{preview.RemainingMovePointsBefore}/{preview.MaxMovePoints} MP</b> — thiếu <b>{preview.MissingMovePoints} MP</b>)";
                    break;

                case MoveBlockReason.OutOfMovePoints:
                    _view.CombatPreviewText.text =
                        $"<color=#FF7868><b>ĐÃ HẾT MP → {terrainName}</b></color>\n" +
                        $"Địa hình: <b>{preview.TileMoveCost} MP</b>{terrainBonus}\n" +
                        $"Hiện còn <b>0/{preview.MaxMovePoints} MP</b> — Hãy Tấn công, Dùng kỹ năng hoặc Chờ";
                    break;

                case MoveBlockReason.ImpassableTerrain:
                    _view.CombatPreviewText.text =
                        $"<color=#F2A66B><b>CHƯỚNG NGẠI → {terrainName}</b></color>\n" +
                        "Không thể đi qua hay đâm xuyên\n" +
                        "(Cung thủ vẫn bắn cầu vồng vượt qua đá)";
                    break;

                case MoveBlockReason.PathBlocked:
                    _view.CombatPreviewText.text =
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

            if (_view.CombatPreviewPanel != null)
            {
                _view.CombatPreviewPanel.SetActive(true);
            }

            if (_view.CombatPreviewText == null)
            {
                return;
            }

            _view.CombatPreviewText.supportRichText = true;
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
                sb.Append($"\n{occupant.Id} [{HudView.FormatShortVietnameseClass(occupant.UnitClass)} - {factionLabel}] | HP {occupant.CurrentHp}/{occupant.MaxHp} | MP {occupant.RemainingMovePoints}/{occupant.MovePoints}");
            }

            _view.CombatPreviewText.text = sb.ToString();
        }

        public void ShowCombatPreview(CombatPreview preview, Unit attacker, Unit defender)
        {
            if (_view.CombatPreviewPanel != null)
            {
                _view.CombatPreviewPanel.SetActive(true);
            }

            if (_view.CombatPreviewText != null && attacker != null && defender != null)
            {
                _view.CombatPreviewText.supportRichText = true;
                string triLabel = preview.TriangleRelation == TriangleRelation.Advantage
                    ? "Khắc chế (+25%)"
                    : (preview.TriangleRelation == TriangleRelation.Disadvantage ? "Bị khắc (-20%)" : "Trung tính");
                string mpColor = preview.MpAttackBonusPercent > 0 ? "#6CE6D2" : "#D8CCB8";
                string mpLabel = $"<color={mpColor}><b>MP còn {preview.AttackerRemainingMp}/{attacker.MovePoints} (+{preview.MpAttackBonusPercent}% ATK)</b></color>";
                string flankLabel = preview.IsFlanking ? " | FLANKING (+20%)" : string.Empty;
                string hillLabel = preview.HasHillAttackBonus ? " | HILL (+10%)" : string.Empty;
                string counterLabel = preview.WillTriggerCounter
                    ? $"Phản công: -{preview.ExpectedCounterDamage} HP"
                    : "Không bị phản công";
                string lethalLabel = preview.IsLethal ? " <color=#FFE066><b>[KẾT LIỄU]</b></color>" : string.Empty;

                _view.CombatPreviewText.text =
                    $"<b>{attacker.UnitClass} → {defender.UnitClass}: <color=#FF7868>-{preview.ExpectedDamage} HP</color></b>{lethalLabel}\n" +
                    $"{mpLabel} | {triLabel}{flankLabel}{hillLabel}\n" +
                    $"{counterLabel}";
            }
        }

        public void ShowSkillPreview(SkillPreview preview, string skillId)
        {
            if (_view.CombatPreviewPanel != null)
            {
                _view.CombatPreviewPanel.SetActive(true);
            }

            if (_view.CombatPreviewText != null)
            {
                _view.CombatPreviewText.supportRichText = true;
                switch (preview.SkillType)
                {
                    case SkillType.Heal:
                        _view.CombatPreviewText.text = $"{skillId}: Hồi +{preview.EstimatedHeal} HP (1 lần/trận)";
                        break;
                    case SkillType.Whirlwind:
                        string healSuffix = preview.EstimatedHeal > 0
                            ? $" | <color=#6CE6A0><b>Hồi +{preview.EstimatedHeal} HP</b></color> (+2 HP/địch)"
                            : " | Hồi +2 HP/địch (đang đầy HP)";
                        _view.CombatPreviewText.text = $"{skillId}: Chém quay {preview.AffectedTargetsCount} địch xung quanh — Tổng -{preview.EstimatedDamage} HP{healSuffix} (Không phản công)";
                        break;
                    case SkillType.PiercingThrust:
                        string mpPenaltySuffix = preview.AppliedMovePointsPenalty > 0
                            ? $" | <color=#F2A66B><b>Trừ -{preview.AppliedMovePointsPenalty} MP địch lượt sau</b></color>"
                            : string.Empty;
                        _view.CombatPreviewText.text = $"{skillId}: Đâm xuyên 2 ô trúng {preview.AffectedTargetsCount} địch — Tổng -{preview.EstimatedDamage} HP{mpPenaltySuffix} (Không phản công)";
                        break;
                    case SkillType.AttackBuff:
                        int atkPct = Mathf.RoundToInt(preview.GrantedAttackBonusMultiplier * 100f);
                        _view.CombatPreviewText.text = $"{skillId}: Tăng +{atkPct}% sát thương đòn đánh tiếp theo trong lượt này (KHÔNG mất lượt hành động)";
                        break;
                    case SkillType.Guard:
                        if (preview.GrantedBlockHits > 0)
                        {
                            _view.CombatPreviewText.text = $"{skillId}: Cấp khiên đỡ {preview.GrantedBlockHits} lần sát thương cho bản thân & đồng minh 1 ô xung quanh ({preview.AffectedTargetsCount} đơn vị)";
                        }
                        else if (preview.GrantsDamageImmunity)
                        {
                            _view.CombatPreviewText.text = $"{skillId}: Bảo hộ 0 sát thương cho bản thân & đồng minh 1 ô xung quanh ({preview.AffectedTargetsCount} đơn vị)";
                        }
                        else
                        {
                            int guardPct = Mathf.RoundToInt(preview.GrantedDamageReduction * 100f);
                            _view.CombatPreviewText.text = $"{skillId}: +{preview.GrantedDefenseBonus} DEF & giảm {guardPct}% sát thương trong {preview.DurationRounds} lượt";
                        }
                        break;
                    case SkillType.RetreatShot:
                        _view.CombatPreviewText.text = $"{skillId}: Bắn mục tiêu (-{preview.EstimatedDamage} HP, không phản công) & nhảy lùi {preview.RetreatDistance} ô";
                        break;
                    case SkillType.SiegeQuake:
                        int bossGuardPct = Mathf.RoundToInt(preview.GrantedDamageReduction * 100f);
                        _view.CombatPreviewText.text = $"{skillId}: Địa chấn {preview.AffectedTargetsCount} địch (-{preview.EstimatedDamage} HP) & +{preview.GrantedDefenseBonus} DEF / -{bossGuardPct}% sát thương";
                        break;
                    case SkillType.StoneBarrage:
                        _view.CombatPreviewText.text = $"Pháo bắn đá: Oanh tạc diện rộng 1 vòng gây tổng -{preview.EstimatedDamage} HP lên {preview.AffectedTargetsCount} địch";
                        break;
                    case SkillType.FireArrowVolley:
                        _view.CombatPreviewText.text = $"Mưa tên lửa: Bắn mưa tên tầm xa 1 vòng gây tổng -{preview.EstimatedDamage} HP lên {preview.AffectedTargetsCount} địch";
                        break;
                }
            }
        }

        public void HideCombatPreview()
        {
            if (_view.CombatPreviewPanel != null)
            {
                _view.CombatPreviewPanel.SetActive(false);
            }
        }

        public void ShowNotification(string message, bool isError = false, float? durationOverride = null)
        {
            _isAiActionBannerActive = false;
            _lastNotification = message ?? string.Empty;
            float duration = durationOverride ?? _view.NotificationDuration;
            _lastNotificationDuration = duration;
            _notificationTimer = duration;

            if (_view.NotificationPanel != null)
            {
                _view.NotificationPanel.SetActive(!string.IsNullOrEmpty(_lastNotification));
            }

            if (_view.NotificationText != null)
            {
                _view.NotificationText.text = _lastNotification;
                _view.NotificationText.color = isError
                    ? new Color(1.0f, 0.35f, 0.35f, 1f)
                    : HudView.ColMedievalCreamText;
            }
        }

        public void ShowBattleResult(
            BattleOutcome outcome,
            ScoreBreakdown breakdown,
            int levelIndex,
            bool hasNextLevel)
        {
            ShowAiActionBanner(null);
            _view.SetScreen(AppScreenState.Result);
            EnsureResultHeaderElementsBound();

            bool isVictory = outcome == BattleOutcome.Victory;
            if (_view.NextLevelButton != null)
            {
                _view.NextLevelButton.gameObject.SetActive(isVictory && hasNextLevel);
            }

            ApplyResultBannerTheme(isVictory, levelIndex, hasNextLevel);

            if (_view.ResultSummaryText != null)
            {
                _view.ResultSummaryText.supportRichText = true;
                _view.ResultSummaryText.color = isVictory ? ColVictorySummaryText : ColDefeatSummaryText;

                string commanderLine = $"Chỉ huy: <b>{_view.CurrentPlayerName}</b>\n";
                if (isVictory)
                {
                    _view.ResultSummaryText.text = commanderLine + FormatVictorySummary(breakdown);
                }
                else
                {
                    _view.ResultSummaryText.text =
                        commanderLine +
                        "<color=#D96A66><b>Tổng điểm màn: 0</b></color>\n\n" +
                        "Phòng tuyến đã thất thủ trước quân địch.\n" +
                        "Hãy điều chỉnh đội hình hoặc vị trí chiến thuật rồi thử lại!";
                }
            }
        }

        public static string FormatDifficultyShortLabel(DifficultyLevel difficulty)
        {
            switch (difficulty)
            {
                case DifficultyLevel.Easy: return "Dễ";
                case DifficultyLevel.Hard: return "Khó";
                default: return "Trung bình";
            }
        }

        public static string FormatScoreMultiplierText(float multiplier)
        {
            return multiplier.ToString("0.0#", CultureInfo.InvariantCulture);
        }

        public static string FormatVictorySummary(ScoreBreakdown breakdown)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Điểm hoàn thành: +{breakdown.BaseClearScore}");
            sb.AppendLine($"Tiêu diệt địch: +{breakdown.KillScore}");
            sb.AppendLine($"Quân sống sót: +{breakdown.SurvivalScore}");
            sb.AppendLine($"Thưởng vượt lượt chuẩn: +{breakdown.ParTurnScore}");
            sb.AppendLine($"Đánh kẹp đôi (Flank): +{breakdown.FlankScore}");

            string diffLabel = FormatDifficultyShortLabel(breakdown.Difficulty);
            string multText = FormatScoreMultiplierText(breakdown.DifficultyMultiplier);
            if (breakdown.RawScore != breakdown.TotalScore)
            {
                sb.AppendLine($"Độ khó: {diffLabel} (x{multText} điểm) — Điểm gốc: {breakdown.RawScore}");
            }
            else
            {
                sb.AppendLine($"Độ khó: {diffLabel} (x{multText} điểm)");
            }

            sb.AppendLine();
            sb.Append($"<color=#FFE066><b>TỔNG ĐIỂM: {breakdown.TotalScore}</b></color>");
            return sb.ToString();
        }

        public void TriggerSkillReadyFlash(float duration = 1.6f)
        {
            _skillReadyFlashTimer = Mathf.Max(_skillReadyFlashTimer, Mathf.Max(0.4f, duration));
            if (_activeSession != null)
            {
                RefreshTacticalSkillButtons(_activeSession);
            }
        }

        public void RefreshTacticalSkillButtons(BattleSession session, string activeTacticalSkillId = null)
        {
            EnsureSkillButtonIconsBound();
            bool canCast = session != null && session.CurrentPhase == TurnPhase.PlayerPhase;
            IReadOnlyList<ISkill> tactical = session != null ? session.PlayerTacticalSkills : null;
            _isTactical1RecentlyReady = UpdateTacticalButton(_view.TacticalSkill1Button, _view.TacticalSkill1Icon, _view.TacticalSkill1ReadyGlow, tactical, 0, "[3] Pháo Bắn Đá", SkillType.StoneBarrage, canCast, activeTacticalSkillId);
            _isTactical2RecentlyReady = UpdateTacticalButton(_view.TacticalSkill2Button, _view.TacticalSkill2Icon, _view.TacticalSkill2ReadyGlow, tactical, 1, "[4] Mưa Tên Lửa", SkillType.FireArrowVolley, canCast, activeTacticalSkillId);
        }

        public void OnUnitMoved(string unitId, IReadOnlyList<HexCoord> path)
        {
            _view.HideSkillDetailTooltip();
            HideCombatPreview();
        }

        public void OnUnitDamaged(string attackerId, string targetId, int damage, bool isCounter, bool isFlanking)
        {
            _view.HideSkillDetailTooltip();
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
            _view.HideSkillDetailTooltip();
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
            _view.HideSkillDetailTooltip();
            UpdateTurnHeader(round, phase);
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
            _view.HideSkillDetailTooltip();
            ShowAiActionBanner(null);
            HideCombatPreview();
        }

        private void UpdateObjectiveHeader()
        {
            if (_view.ObjectiveText == null || _activeSession == null)
            {
                return;
            }

            if (_activeSession.DefenseStructure != null)
            {
                DefenseStructure keep = _activeSession.DefenseStructure;
                _view.ObjectiveText.text = keep.IsAlive
                    ? $"{_activeLevelTitle} — Bảo vệ {keep.DisplayName} ({keep.CurrentHp}/{keep.MaxHp} HP, {keep.Def} DEF) & diệt hết địch"
                    : $"{_activeLevelTitle} — {keep.DisplayName}: ĐÃ THẤT THỦ (0 HP)";
            }
            else
            {
                string objText = !string.IsNullOrWhiteSpace(_activeSession.ObjectiveDescription)
                    ? _activeSession.ObjectiveDescription
                    : HudView.FormatObjective(_activeSession.ObjectiveType);
                _view.ObjectiveText.text = $"{_activeLevelTitle} — {objText}";
            }
        }

        private void UpdateTurnHeader(int round, TurnPhase phase)
        {
            if (_view.TurnHeaderText == null)
            {
                return;
            }

            string commanderSuffix = !string.IsNullOrWhiteSpace(_view.CurrentPlayerName)
                ? $"  |  Chỉ huy: {_view.CurrentPlayerName}"
                : string.Empty;

            if (phase == TurnPhase.SquadPrep)
            {
                _view.TurnHeaderText.text = $"XẾP ĐỘI HÌNH ĐẦU TRẬN (2 HÀNG ĐẦU){commanderSuffix}";
                return;
            }

            string phaseLabel = phase == TurnPhase.PlayerPhase
                ? "Lượt Người chơi"
                : (phase == TurnPhase.EnemyPhase ? "Lượt Địch (AI)" : phase.ToString());
            _view.TurnHeaderText.text = $"Lượt {round} — {phaseLabel}{commanderSuffix}";
        }

        private void UpdateEndTurnButtonLabel(TurnPhase phase)
        {
            if (_view.EndTurnButton == null)
            {
                return;
            }

            Text label = _view.EndTurnButton.GetComponentInChildren<Text>();
            if (label != null)
            {
                label.text = phase == TurnPhase.SquadPrep
                    ? "BẮT ĐẦU TRẬN\n[Enter]"
                    : "KẾT THÚC LƯỢT\n[Enter]";
            }
        }

        private void UpdateSkillButtons(Unit unit)
        {
            EnsureSkillButtonIconsBound();
            bool canAct = unit != null && unit.IsAlive && unit.Faction == Faction.Player && !unit.HasActed;
            UpdateSingleSkillButton(_view.Skill1Button, _view.Skill1Icon, null, unit, 0, canAct, out _);
            UpdateSingleSkillButton(_view.Skill2Button, _view.Skill2Icon, _view.Skill2ReadyGlow, unit, 1, canAct, out _isSkill2RecentlyReady);
            _view.TooltipPresenter.RefreshSkill1HealSubtitle(unit, canAct);
            _view.TooltipPresenter.RefreshSkill2HintSubtitle(unit);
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

            Text label = HudView.FindPrimaryButtonLabel(button);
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
                    string status = isRecentlyReady ? "Sẵn sàng ★" : HudView.FormatSkillStatus(skill);
                    label.text = $"[{slotIndex + 1}] {HudView.FormatShortSkillTitle(skill.SkillType, skill.SkillId)}\n({status})";
                }

                if (icon != null)
                {
                    icon.enabled = true;
                    icon.sprite = _view.ResolveSkillIconSprite(skill.SkillType);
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

        private void EnsureSelectedUnitMpGaugeBound()
        {
            if (_view.SelectedUnitMpBadgeRoot != null && _view.SelectedUnitMpText != null && _view.SelectedUnitMpFill != null)
            {
                return;
            }

            if (_view.BattleHudPanel == null)
            {
                return;
            }

            Transform unitBox = _view.BattleHudPanel.transform.Find("BottomBar/SelectedUnitBox");
            if (unitBox == null)
            {
                return;
            }

            Transform existingBadge = unitBox.Find("MpGaugeBadge");
            if (existingBadge != null)
            {
                _view.SelectedUnitMpBadgeRoot = existingBadge.gameObject;
                Transform labelTf = existingBadge.Find("MpGaugeText");
                if (labelTf != null) _view.SelectedUnitMpText = labelTf.GetComponent<Text>();
                Transform fillTf = existingBadge.Find("MpBarTrack/MpBarFill");
                if (fillTf != null) _view.SelectedUnitMpFill = fillTf.GetComponent<Image>();
                return;
            }

            var badgeGo = new GameObject("MpGaugeBadge", typeof(RectTransform), typeof(Image));
            badgeGo.transform.SetParent(unitBox, worldPositionStays: false);
            RectTransform brt = badgeGo.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(1f, 0.5f);
            brt.anchorMax = new Vector2(1f, 0.5f);
            brt.pivot = new Vector2(1f, 0.5f);
            brt.anchoredPosition = new Vector2(-12f, 0f);
            brt.sizeDelta = new Vector2(128f, 66f);

            Image badgeBg = badgeGo.GetComponent<Image>();
            HudView.ApplySlicedUiSprite(badgeBg, _view.ResolveUiSprite(UiSpriteKind.SubPanel));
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
            txt.font = _view.ResolveUiFont();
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

            if (_view.SelectedUnitText != null)
            {
                RectTransform srt = _view.SelectedUnitText.rectTransform;
                if (srt.offsetMax.x > -146f)
                {
                    srt.offsetMax = new Vector2(-148f, srt.offsetMax.y);
                }
            }

            _view.SelectedUnitMpBadgeRoot = badgeGo;
            _view.SelectedUnitMpText = txt;
            _view.SelectedUnitMpFill = fillImg;
        }

        private void SetSelectedUnitMpGaugeVisible(bool visible)
        {
            if (_view.SelectedUnitMpBadgeRoot != null)
            {
                _view.SelectedUnitMpBadgeRoot.SetActive(visible);
            }
        }

        private void UpdateSelectedUnitMpGauge(int remainingMp, int maxMp)
        {
            if (_view.SelectedUnitMpBadgeRoot == null)
            {
                return;
            }

            _view.SelectedUnitMpBadgeRoot.SetActive(true);
            float ratio = maxMp > 0 ? Mathf.Clamp01((float)remainingMp / maxMp) : 0f;
            Color accent = remainingMp <= 0
                ? new Color(0.88f, 0.36f, 0.32f, 1.0f)
                : (remainingMp < maxMp
                    ? new Color(0.96f, 0.78f, 0.34f, 1.0f)
                    : new Color(0.42f, 0.90f, 0.82f, 1.0f));

            if (_view.SelectedUnitMpText != null)
            {
                _view.SelectedUnitMpText.text = $"MP {remainingMp}/{maxMp}";
                _view.SelectedUnitMpText.color = accent;
            }

            if (_view.SelectedUnitMpFill != null)
            {
                _view.SelectedUnitMpFill.color = accent;
                RectTransform rt = _view.SelectedUnitMpFill.rectTransform;
                rt.anchorMin = new Vector2(0f, 0f);
                rt.anchorMax = new Vector2(ratio, 1f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }
        }

        private string BuildTerrainCostLegend()
        {
            BalanceConfig balance = _view.BoundBalanceConfig;
            int plainCost = balance != null ? balance.GetTerrainConfig(TerrainType.Plain).MoveCost : 1;
            int forestCost = balance != null ? balance.GetTerrainConfig(TerrainType.Forest).MoveCost : 2;
            int forestDef = balance != null ? balance.GetTerrainConfig(TerrainType.Forest).DefenseBonus : 3;
            int hillCost = balance != null ? balance.GetTerrainConfig(TerrainType.Hill).MoveCost : 2;
            int hillDef = balance != null ? balance.GetTerrainConfig(TerrainType.Hill).DefenseBonus : 2;
            return $"<color=#D8CCB8>Chi phí MP: Đồng bằng {plainCost} MP | Rừng {forestCost} MP (+{forestDef} DEF) | Đồi {hillCost} MP (+{hillDef} DEF, +10% ATK, +1 Tầm Cung)</color>";
        }

        private string FormatTerrainCompact(TerrainType terrain)
        {
            BalanceConfig balance = _view.BoundBalanceConfig;
            if (balance != null && balance.Terrains.TryGetValue(terrain, out TerrainConfig cfg))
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

            BalanceConfig balance = _view.BoundBalanceConfig;
            int archerBonus = balance != null && balance.Terrains.TryGetValue(terrain, out TerrainConfig cfg)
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

            BalanceConfig balance = _view.BoundBalanceConfig;
            float perMp = balance != null ? balance.Combat.RemainingMpAttackBonusPerPoint : 0.08f;
            return Mathf.RoundToInt(perMp * remainingMp * 100f);
        }

        private void EnsureBattleHudActionButtonsBound()
        {
            if (_view.BattleHudPanel == null)
            {
                return;
            }

            Transform topBar = _view.BattleHudPanel.transform.Find("TopBar");
            if (topBar != null && _view.BattleSquadPrepButton == null)
            {
                Transform existing = topBar.Find("BtnBattleSquadPrep");
                if (existing != null)
                {
                    _view.BattleSquadPrepButton = existing.GetComponent<Button>();
                }
                else
                {
                    Transform btnLoad = topBar.Find("BtnLoad");
                    int squadIdx = btnLoad != null ? btnLoad.GetSiblingIndex() + 1 : Mathf.Max(1, topBar.childCount - 3);
                    Button btn = _view.CreateRuntimeActionButton(
                        topBar,
                        "BtnBattleSquadPrep",
                        "Đổi đội hình",
                        UiSpriteKind.ButtonBronze,
                        fontSize: 18,
                        preferredWidth: 148f,
                        preferredHeight: 0f,
                        siblingIndex: squadIdx);
                    btn.onClick.AddListener(_view.TriggerReturnToSquadPrep);
                    _view.BattleSquadPrepButton = btn;
                }
            }

            if (topBar != null && _view.ReplayBattleTutorialButton == null)
            {
                Transform existingReplay = topBar.Find("BtnReplayBattleTutorial");
                if (existingReplay != null)
                {
                    _view.ReplayBattleTutorialButton = existingReplay.GetComponent<Button>();
                }
                else
                {
                    Transform btnHelp = topBar.Find("BtnHelp");
                    int hdIdx = btnHelp != null ? btnHelp.GetSiblingIndex() : Mathf.Max(1, topBar.childCount - 2);
                    Button replayBtn = _view.CreateRuntimeActionButton(
                        topBar,
                        "BtnReplayBattleTutorial",
                        "? HD",
                        UiSpriteKind.ButtonBronze,
                        fontSize: 16,
                        preferredWidth: 74f,
                        preferredHeight: 0f,
                        siblingIndex: hdIdx);
                    replayBtn.onClick.AddListener(_view.TriggerReplayBattleTutorial);
                    _view.ReplayBattleTutorialButton = replayBtn;
                }
            }

            Transform bottomBar = _view.BattleHudPanel.transform.Find("BottomBar");
            if (bottomBar == null)
            {
                return;
            }

            if (_view.EndTurnButton == null)
            {
                Transform endTurnTf = bottomBar.Find("BtnEndTurn");
                if (endTurnTf != null)
                {
                    _view.EndTurnButton = endTurnTf.GetComponent<Button>();
                }
            }

            int insertIndex = _view.Skill2Button != null
                ? _view.Skill2Button.transform.GetSiblingIndex() + 1
                : bottomBar.childCount;

            if (_view.TacticalSkill1Button == null)
            {
                Transform existing = bottomBar.Find("BtnTacticalSkill1");
                if (existing != null)
                {
                    _view.TacticalSkill1Button = existing.GetComponent<Button>();
                }
                else
                {
                    Button t1 = CreateRuntimeTacticalButton(
                        bottomBar,
                        "BtnTacticalSkill1",
                        "[3] Pháo Bắn Đá\n(Sẵn sàng)",
                        UiSpriteKind.ButtonIron,
                        insertIndex);
                    t1.onClick.AddListener(() => _view.TriggerTacticalSkillSlot(0));
                    _view.TacticalSkill1Button = t1;
                }
            }

            if (_view.TacticalSkill2Button == null)
            {
                Transform existing = bottomBar.Find("BtnTacticalSkill2");
                if (existing != null)
                {
                    _view.TacticalSkill2Button = existing.GetComponent<Button>();
                }
                else
                {
                    int idx2 = _view.TacticalSkill1Button != null
                        ? _view.TacticalSkill1Button.transform.GetSiblingIndex() + 1
                        : insertIndex + 1;
                    Button t2 = CreateRuntimeTacticalButton(
                        bottomBar,
                        "BtnTacticalSkill2",
                        "[4] Mưa Tên Lửa\n(Sẵn sàng)",
                        UiSpriteKind.ButtonCrimson,
                        idx2);
                    t2.onClick.AddListener(() => _view.TriggerTacticalSkillSlot(1));
                    _view.TacticalSkill2Button = t2;
                }
            }
        }

        private void EnsurePauseOverlaySquadPrepButtonBound()
        {
            if (_view.PauseOverlayPanel == null || _view.PauseSquadPrepButton != null)
            {
                return;
            }

            Transform card = _view.PauseOverlayPanel.transform.Find("PauseCard");
            if (card == null)
            {
                return;
            }

            Transform existing = card.Find("BtnPauseSquadPrep");
            if (existing != null)
            {
                _view.PauseSquadPrepButton = existing.GetComponent<Button>();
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
            Button btn = _view.CreateRuntimeActionButton(
                card,
                "BtnPauseSquadPrep",
                "Chọn lại đội hình màn này",
                UiSpriteKind.ButtonBronze,
                fontSize: 21,
                preferredWidth: 0f,
                preferredHeight: 52f,
                siblingIndex: insertIdx);
            btn.onClick.AddListener(_view.TriggerReturnToSquadPrep);
            _view.PauseSquadPrepButton = btn;
        }

        private void EnsureSkillButtonIconsBound()
        {
            Image s1Icon = _view.Skill1Icon;
            EnsureSingleSkillButtonIcon(_view.Skill1Button, ref s1Icon);
            _view.Skill1Icon = s1Icon;

            Image s2Icon = _view.Skill2Icon;
            EnsureSingleSkillButtonIcon(_view.Skill2Button, ref s2Icon);
            _view.Skill2Icon = s2Icon;

            Image t1Icon = _view.TacticalSkill1Icon;
            EnsureSingleSkillButtonIcon(_view.TacticalSkill1Button, ref t1Icon);
            _view.TacticalSkill1Icon = t1Icon;

            Image t2Icon = _view.TacticalSkill2Icon;
            EnsureSingleSkillButtonIcon(_view.TacticalSkill2Button, ref t2Icon);
            _view.TacticalSkill2Icon = t2Icon;

            Image s2Glow = _view.Skill2ReadyGlow;
            EnsureSingleSkillReadyGlow(_view.Skill2Button, ref s2Glow);
            _view.Skill2ReadyGlow = s2Glow;

            Image t1Glow = _view.TacticalSkill1ReadyGlow;
            EnsureSingleSkillReadyGlow(_view.TacticalSkill1Button, ref t1Glow);
            _view.TacticalSkill1ReadyGlow = t1Glow;

            Image t2Glow = _view.TacticalSkill2ReadyGlow;
            EnsureSingleSkillReadyGlow(_view.TacticalSkill2Button, ref t2Glow);
            _view.TacticalSkill2ReadyGlow = t2Glow;

            _view.TooltipPresenter.EnsureSkill1HealSubtitleBound();
            _view.TooltipPresenter.EnsureSkill2HintBound();
            _view.TooltipPresenter.EnsureSkillRightClickHandlersBound();
        }

        private void EnsureSingleSkillReadyGlow(Button button, ref Image glowRef)
        {
            if (button == null || glowRef != null)
            {
                return;
            }

            Transform existing = button.transform.Find("SkillReadyGlow");
            if (existing != null)
            {
                glowRef = existing.GetComponent<Image>();
                return;
            }

            var glowGo = new GameObject("SkillReadyGlow", typeof(RectTransform), typeof(Image));
            glowGo.transform.SetParent(button.transform, worldPositionStays: false);
            glowGo.transform.SetAsLastSibling();
            RectTransform grt = glowGo.GetComponent<RectTransform>();
            grt.anchorMin = Vector2.zero;
            grt.anchorMax = Vector2.one;
            grt.offsetMin = new Vector2(-3f, -3f);
            grt.offsetMax = new Vector2(3f, 3f);

            glowRef = glowGo.GetComponent<Image>();
            HudView.ApplySlicedUiSprite(glowRef, _view.ResolveBorderFrameSprite());
            glowRef.color = new Color(1.0f, 0.84f, 0.24f, 0.92f);
            glowRef.raycastTarget = false;
            glowRef.enabled = false;
        }

        private void UpdateSkillReadyGlowVisuals()
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6.5f);
            float flashBoost = _skillReadyFlashTimer > 0f ? Mathf.Clamp01(_skillReadyFlashTimer / 0.8f) : 0f;
            Color glowColor = Color.Lerp(
                new Color(0.95f, 0.72f, 0.20f, 0.72f + 0.24f * pulse),
                new Color(1.0f, 0.97f, 0.68f, 1.0f),
                Mathf.Max(pulse * 0.55f, flashBoost));

            ApplyGlowState(_view.Skill2ReadyGlow, _isSkill2RecentlyReady, glowColor);
            ApplyGlowState(_view.TacticalSkill1ReadyGlow, _isTactical1RecentlyReady, glowColor);
            ApplyGlowState(_view.TacticalSkill2ReadyGlow, _isTactical2RecentlyReady, glowColor);
        }

        private static void ApplyGlowState(Image glow, bool visible, Color glowColor)
        {
            if (glow == null)
            {
                return;
            }

            glow.enabled = visible;
            if (visible)
            {
                glow.color = glowColor;
            }
        }

        private static void EnsureSingleSkillButtonIcon(Button button, ref Image iconRef)
        {
            if (button == null || iconRef != null)
            {
                return;
            }

            Transform existing = button.transform.Find("SkillIcon");
            if (existing != null)
            {
                iconRef = existing.GetComponent<Image>();
                return;
            }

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

            Text label = HudView.FindPrimaryButtonLabel(button);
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

        private Button CreateRuntimeTacticalButton(
            Transform parent,
            string name,
            string labelText,
            UiSpriteKind buttonKind,
            int siblingIndex)
        {
            var btnGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            btnGo.transform.SetParent(parent, worldPositionStays: false);
            btnGo.transform.SetSiblingIndex(Mathf.Clamp(siblingIndex, 0, parent.childCount - 1));

            Image img = btnGo.GetComponent<Image>();
            HudView.ApplySlicedUiSprite(img, _view.ResolveUiSprite(buttonKind));
            img.color = Color.white;

            LayoutElement le = btnGo.GetComponent<LayoutElement>();
            le.preferredWidth = 178f;
            le.minWidth = 160f;
            le.flexibleWidth = 0f;

            Button btn = btnGo.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.colors = HudView.CreateMedievalButtonColorBlock();

            var textGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(btnGo.transform, worldPositionStays: false);
            RectTransform trt = textGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(8f, 6f);
            trt.offsetMax = new Vector2(-8f, -6f);

            Text txt = textGo.GetComponent<Text>();
            txt.font = _view.ResolveUiFont();
            txt.text = labelText;
            txt.fontSize = 15;
            txt.fontStyle = FontStyle.Bold;
            txt.color = HudView.ColMedievalCreamText;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            HudView.ApplyMedievalButtonTextStyle(btn);

            return btn;
        }

        private bool UpdateTacticalButton(
            Button button,
            Image icon,
            Image readyGlow,
            IReadOnlyList<ISkill> tacticalSkills,
            int index,
            string displayTitle,
            SkillType fallbackType,
            bool canCast,
            string activeTacticalSkillId)
        {
            if (button == null)
            {
                return false;
            }

            bool isRecentlyReady = false;
            Text label = HudView.FindPrimaryButtonLabel(button);
            if (tacticalSkills != null && index < tacticalSkills.Count)
            {
                ISkill skill = tacticalSkills[index];
                bool readyNow = canCast && skill.IsReady;
                button.interactable = readyNow;
                bool isArmed = !string.IsNullOrEmpty(activeTacticalSkillId) &&
                               string.Equals(activeTacticalSkillId, skill.SkillId, StringComparison.Ordinal);
                isRecentlyReady = readyNow &&
                                  !isArmed &&
                                  _activeSession != null &&
                                  _activeSession.IsTacticalSkillRecentlyReady(skill.SkillId);
                if (label != null)
                {
                    string statusText = isArmed
                        ? "Đang chọn..."
                        : (isRecentlyReady ? "Sẵn sàng ★" : HudView.FormatSkillStatus(skill));
                    label.text = $"{displayTitle}\n({statusText})";
                }

                if (icon != null)
                {
                    icon.enabled = true;
                    icon.sprite = _view.ResolveSkillIconSprite(skill.SkillType);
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
                    icon.sprite = _view.ResolveSkillIconSprite(fallbackType);
                    icon.color = new Color(0.50f, 0.50f, 0.55f, 0.50f);
                }
            }

            if (readyGlow != null)
            {
                readyGlow.enabled = isRecentlyReady;
            }

            return isRecentlyReady;
        }

        private void ApplyResultBannerTheme(bool isVictory, int levelIndex, bool hasNextLevel)
        {
            if (_view.ResultTitleText != null)
            {
                _view.ResultTitleText.text = isVictory ? "VICTORY" : "DEFEAT";
                _view.ResultTitleText.fontSize = 64;
                _view.ResultTitleText.fontStyle = FontStyle.Bold;
                _view.ResultTitleText.color = isVictory ? ColVictoryTitle : ColDefeatTitle;

                Outline outline = _view.ResultTitleText.GetComponent<Outline>();
                if (outline == null)
                {
                    outline = _view.ResultTitleText.gameObject.AddComponent<Outline>();
                    outline.effectDistance = new Vector2(2.5f, -2.5f);
                }
                outline.effectColor = isVictory ? ColVictoryTitleOutline : ColDefeatTitleOutline;

                Shadow shadow = _view.ResultTitleText.GetComponent<Shadow>();
                if (shadow == null || ReferenceEquals(shadow, outline))
                {
                    Shadow[] shadows = _view.ResultTitleText.GetComponents<Shadow>();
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
                        shadow = _view.ResultTitleText.gameObject.AddComponent<Shadow>();
                        shadow.effectDistance = new Vector2(0f, -5f);
                    }
                }
                shadow.effectColor = isVictory ? ColVictoryTitleShadow : ColDefeatTitleShadow;
            }

            if (_view.ResultSubtitleText != null)
            {
                _view.ResultSubtitleText.text = isVictory
                    ? (!hasNextLevel ? "CHIẾN THẮNG CHIẾN DỊCH — TOÀN THẮNG 7 MÀN!" : $"CHIẾN THẮNG MÀN {levelIndex}")
                    : $"THẤT BẠI Ở MÀN {levelIndex}";
                _view.ResultSubtitleText.color = isVictory ? ColVictorySubtitle : ColDefeatSubtitle;
            }

            if (_view.ResultBannerBackground != null)
            {
                _view.ResultBannerBackground.color = isVictory ? ColVictoryBannerBg : ColDefeatBannerBg;
            }

            if (_view.ResultBannerBorder != null)
            {
                _view.ResultBannerBorder.color = isVictory ? ColVictoryBannerBorder : ColDefeatBannerBorder;
            }

            if (_view.ResultDividerImage != null)
            {
                _view.ResultDividerImage.color = isVictory ? ColVictoryDivider : ColDefeatDivider;
            }

            if (_view.ResultOverlayPanel != null)
            {
                Transform cardTf = _view.ResultOverlayPanel.transform.Find("ResultCard");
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
            if (_view.ResultOverlayPanel == null)
            {
                return;
            }

            Transform card = _view.ResultOverlayPanel.transform.Find("ResultCard");
            if (card == null)
            {
                return;
            }

            if (_view.ResultDividerImage == null)
            {
                Transform divTf = card.Find("ResultTitleDivider");
                if (divTf != null)
                {
                    _view.ResultDividerImage = divTf.GetComponent<Image>();
                }
            }

            Transform bannerBox = card.Find("ResultBannerBox");
            if (bannerBox != null)
            {
                if (_view.ResultBannerBackground == null) _view.ResultBannerBackground = bannerBox.GetComponent<Image>();
                if (_view.ResultBannerBorder == null)
                {
                    Transform borderTf = bannerBox.Find("ResultBannerBorder");
                    if (borderTf != null) _view.ResultBannerBorder = borderTf.GetComponent<Image>();
                }

                Transform contentTf = bannerBox.Find("ResultBannerContent");
                if (contentTf != null)
                {
                    if (_view.ResultTitleText == null)
                    {
                        Transform titleTf = contentTf.Find("ResultTitle");
                        if (titleTf != null) _view.ResultTitleText = titleTf.GetComponent<Text>();
                    }

                    if (_view.ResultSubtitleText == null)
                    {
                        Transform subTf = contentTf.Find("ResultSubtitle");
                        if (subTf != null) _view.ResultSubtitleText = subTf.GetComponent<Text>();
                    }
                }

                return;
            }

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
            HudView.ApplySlicedUiSprite(bannerImg, _view.ResolveUiSprite(UiSpriteKind.SubPanel));
            bannerImg.color = ColVictoryBannerBg;
            bannerImg.raycastTarget = false;
            LayoutElement bannerLe = bannerGo.GetComponent<LayoutElement>();
            bannerLe.preferredHeight = 128f;
            bannerLe.minHeight = 128f;
            _view.ResultBannerBackground = bannerImg;

            var borderGo = new GameObject("ResultBannerBorder", typeof(RectTransform), typeof(Image));
            borderGo.transform.SetParent(bannerGo.transform, worldPositionStays: false);
            RectTransform brt = borderGo.GetComponent<RectTransform>();
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;
            Image borderImg = borderGo.GetComponent<Image>();
            HudView.ApplySlicedUiSprite(borderImg, _view.ResolveBorderFrameSprite());
            borderImg.color = ColVictoryBannerBorder;
            borderImg.raycastTarget = false;
            _view.ResultBannerBorder = borderImg;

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
            Text titleText = legacyTitle.GetComponent<Text>();
            if (titleText != null)
            {
                titleText.fontSize = 64;
                titleText.fontStyle = FontStyle.Bold;
                titleText.alignment = TextAnchor.MiddleCenter;
                titleText.raycastTarget = false;
            }
            _view.ResultTitleText = titleText;

            LayoutElement titleLe = HudView.GetOrAddComponent<LayoutElement>(legacyTitle);
            titleLe.preferredHeight = 74f;
            titleLe.minHeight = 74f;

            _view.ResultSubtitleText = _view.CreateRuntimeText(
                "ResultSubtitle",
                contentGo.transform,
                string.Empty,
                20,
                FontStyle.Bold,
                ColVictorySubtitle,
                TextAnchor.MiddleCenter,
                preferredHeight: 28f);
        }
    }
}
