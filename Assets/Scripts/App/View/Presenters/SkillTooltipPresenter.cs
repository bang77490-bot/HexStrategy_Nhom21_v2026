using System;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Interfaces;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HexStrategy.App.View.Presenters
{
    /// <summary>
    /// Presents dynamic right-click skill inspection tooltips, Heal subtitle amounts,
    /// Skill 2 inspection hints, and viewport-clamped tooltip positioning.
    /// </summary>
    public sealed class SkillTooltipPresenter
    {
        private enum SkillTooltipSource
        {
            None = 0,
            UnitSkill2 = 1,
            TacticalSkill1 = 2,
            TacticalSkill2 = 3
        }

        private static readonly Color ColSkill1HealReadyText = new Color(0.56f, 0.95f, 0.66f, 1.0f);
        private static readonly Color ColSkill1HealMutedText = new Color(0.46f, 0.72f, 0.52f, 0.74f);
        private static readonly Color ColSkill2HintActiveText = new Color(0.95f, 0.85f, 0.58f, 0.94f);
        private static readonly Color ColSkill2HintMutedText = new Color(0.80f, 0.72f, 0.54f, 0.58f);

        private readonly HudView _view;
        private readonly Vector3[] _tooltipWorldCorners = new Vector3[4];

        private bool _isSkillDetailTooltipOpen;
        private SkillTooltipSource _activeTooltipSource;
        private string _activeTooltipUnitId;
        private int _skillTooltipOpenedFrame = -1;
        private int _lastSkillTooltipRightClickDismissFrame = -1;
        private SkillButtonRightClickHandler _skill2RightClickHandler;
        private SkillButtonRightClickHandler _tacticalSkill1RightClickHandler;
        private SkillButtonRightClickHandler _tacticalSkill2RightClickHandler;
        private string _lastSkillTooltipTitle = string.Empty;
        private string _lastSkillTooltipBody = string.Empty;
        private string _lastSkillTooltipStatus = string.Empty;

        public SkillTooltipPresenter(HudView view)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
        }

        public bool IsOpen => _isSkillDetailTooltipOpen;
        public string ActiveTitle => _isSkillDetailTooltipOpen ? _lastSkillTooltipTitle : string.Empty;
        public string ActiveBody => _isSkillDetailTooltipOpen ? _lastSkillTooltipBody : string.Empty;
        public string ActiveStatus => _isSkillDetailTooltipOpen ? _lastSkillTooltipStatus : string.Empty;

        public static int ResolveHealAmount(BalanceConfig balanceConfig, ISkill skill = null)
        {
            if (balanceConfig == null)
            {
                return 0;
            }

            if (skill != null &&
                !string.IsNullOrEmpty(skill.SkillId) &&
                balanceConfig.Skills.TryGetValue(skill.SkillId, out SkillConfig exactCfg) &&
                exactCfg.SkillType == SkillType.Heal)
            {
                return exactCfg.HealAmount;
            }

            if (balanceConfig.Skills.TryGetValue("HealSkill", out SkillConfig defaultHeal) &&
                defaultHeal.SkillType == SkillType.Heal)
            {
                return defaultHeal.HealAmount;
            }

            foreach (SkillConfig cfg in balanceConfig.Skills.Values)
            {
                if (cfg.SkillType == SkillType.Heal)
                {
                    return cfg.HealAmount;
                }
            }

            return 0;
        }

        public static string FormatHealSubtitle(BalanceConfig balanceConfig, ISkill skill = null)
        {
            int healAmount = ResolveHealAmount(balanceConfig, skill);
            return healAmount > 0 ? $"Hồi +{healAmount} HP" : string.Empty;
        }

        public static SkillDetailTooltipModel BuildSkillDetailTooltipModel(
            ISkill skill,
            Unit ownerUnit,
            BalanceConfig balanceConfig,
            TurnPhase currentPhase = TurnPhase.PlayerPhase)
        {
            if (skill == null)
            {
                return new SkillDetailTooltipModel(string.Empty, string.Empty, string.Empty, SkillType.Heal);
            }

            SkillConfig cfg = null;
            if (balanceConfig != null &&
                !string.IsNullOrEmpty(skill.SkillId) &&
                balanceConfig.Skills.TryGetValue(skill.SkillId, out SkillConfig found))
            {
                cfg = found;
            }

            int cooldownTurns = cfg != null ? cfg.CooldownTurns : skill.MaxCooldown;
            int minRange = cfg != null ? cfg.MinRange : skill.MinRange;
            int maxRange = cfg != null ? cfg.MaxRange : skill.MaxRange;
            string noCounterNote = (cfg == null || !cfg.TriggersCounter) ? ", không bị phản công" : string.Empty;

            string title;
            string body;

            switch (skill.SkillType)
            {
                case SkillType.AttackBuff:
                {
                    string ownerLabel = ownerUnit != null
                        ? FormatClassDisplayNameForTooltip(ownerUnit.UnitClass)
                        : "Kiếm sĩ";
                    int atkPct = cfg != null ? Mathf.RoundToInt(cfg.AttackBonusMultiplier * 100f) : 0;
                    title = $"TĂNG CÔNG — {ownerLabel} [2]";
                    body =
                        $"<b>Tác dụng:</b> Tăng <b>+{atkPct}% ATK</b> cho đòn đánh kế tiếp và <b>đánh ngay trong lượt này</b> (không mất lượt hành động).\n" +
                        $"<b>Phạm vi:</b> Bản thân  |  <b>Hồi chiêu:</b> {cooldownTurns} lượt";
                    break;
                }

                case SkillType.Whirlwind:
                {
                    string ownerLabel = ownerUnit != null
                        ? FormatClassDisplayNameForTooltip(ownerUnit.UnitClass)
                        : "Rìu chiến";
                    int dmgPct = cfg != null ? Mathf.RoundToInt(cfg.DamageMultiplier * 100f) : 0;
                    int healPerHit = cfg != null ? cfg.HealPerTargetHit : 0;
                    title = $"CHÉM QUAY — {ownerLabel} [2]";
                    body =
                        $"<b>Tác dụng:</b> Chém quay toàn bộ <b>6 ô xung quanh</b> ({dmgPct}% ATK{noCounterNote}), hồi <b>+{healPerHit} HP</b> cho mỗi địch trúng chiêu (không vượt Max HP).\n" +
                        $"<b>Phạm vi:</b> 6 ô kề cận  |  <b>Hồi chiêu:</b> {cooldownTurns} lượt";
                    break;
                }

                case SkillType.PiercingThrust:
                {
                    string ownerLabel = ownerUnit != null
                        ? FormatClassDisplayNameForTooltip(ownerUnit.UnitClass)
                        : "Thương binh";
                    int dmgPct = cfg != null ? Mathf.RoundToInt(cfg.DamageMultiplier * 100f) : 0;
                    int lineLen = cfg != null ? cfg.LineLength : maxRange;
                    int mpPenalty = cfg != null ? cfg.MovePointsPenalty : 0;
                    title = $"ĐÂM XUYÊN — {ownerLabel} [2]";
                    body =
                        $"<b>Tác dụng:</b> Đâm xuyên thẳng <b>{lineLen} ô liên tiếp</b> ({dmgPct}% ATK{noCounterNote}, dừng khi gặp Đá) và <b>trừ -{mpPenalty} MP</b> của địch trúng chiêu trong đúng 1 lượt sau (không giảm Max MP).\n" +
                        $"<b>Phạm vi:</b> Đường thẳng {lineLen} ô  |  <b>Hồi chiêu:</b> {cooldownTurns} lượt";
                    break;
                }

                case SkillType.Guard:
                {
                    string ownerLabel = ownerUnit != null
                        ? FormatClassDisplayNameForTooltip(ownerUnit.UnitClass)
                        : "Hiệp sĩ Khiên";
                    int radius = cfg != null ? cfg.AoeRadius : 1;
                    int blockHits = cfg != null ? cfg.BlockHits : 0;
                    title = $"KHIÊN BẢO HỘ — {ownerLabel} [2]";
                    if (blockHits > 0)
                    {
                        body =
                            $"<b>Tác dụng:</b> Tạo khiên <b>đỡ {blockHits} đòn tấn công</b> (0 sát thương) cho bản thân và đồng minh đứng <b>quanh {radius} ô</b>.\n" +
                            $"<b>Phạm vi:</b> Bản thân & quanh {radius} ô  |  <b>Hồi chiêu:</b> {cooldownTurns} lượt";
                    }
                    else
                    {
                        int defBonus = cfg != null ? cfg.DefenseBonus : 0;
                        int dmgRedPct = cfg != null ? Mathf.RoundToInt(cfg.DamageReduction * 100f) : 0;
                        int durationRounds = cfg != null ? cfg.DurationRounds : 1;
                        body =
                            $"<b>Tác dụng:</b> Tăng <b>+{defBonus} DEF</b> và giảm <b>{dmgRedPct}% sát thương</b> trong <b>{durationRounds} lượt</b> cho bản thân & đồng minh quanh <b>{radius} ô</b>.\n" +
                            $"<b>Phạm vi:</b> Bản thân & quanh {radius} ô  |  <b>Hồi chiêu:</b> {cooldownTurns} lượt";
                    }

                    break;
                }

                case SkillType.RetreatShot:
                {
                    string ownerLabel = ownerUnit != null
                        ? FormatClassDisplayNameForTooltip(ownerUnit.UnitClass)
                        : "Cung thủ";
                    int dmgPct = cfg != null ? Mathf.RoundToInt(cfg.DamageMultiplier * 100f) : 0;
                    int retreatDist = cfg != null ? cfg.RetreatDistance : 0;
                    int hillBonus = balanceConfig != null &&
                                    balanceConfig.Terrains.TryGetValue(TerrainType.Hill, out TerrainConfig hillCfg)
                        ? hillCfg.ArcherRangeBonus
                        : 0;
                    string hillSuffix = hillBonus > 0 ? $" ({minRange}–{maxRange + hillBonus} ô trên Đồi)" : string.Empty;
                    title = $"BẮN & NHẢY LÙI — {ownerLabel} [2]";
                    body =
                        $"<b>Tác dụng:</b> Bắn 1 địch ({dmgPct}% ATK{noCounterNote}) rồi <b>nhảy lùi tối đa {retreatDist} ô</b> ngược hướng bắn (dừng trước Đá/quân/mép bản đồ).\n" +
                        $"<b>Phạm vi:</b> {minRange}–{maxRange} ô{hillSuffix}  |  <b>Hồi chiêu:</b> {cooldownTurns} lượt";
                    break;
                }

                case SkillType.StoneBarrage:
                {
                    int baseDmg = cfg != null ? cfg.BaseDamage : 0;
                    int radius = cfg != null ? cfg.AoeRadius : 1;
                    int aoeTiles = 1 + 3 * radius * (radius + 1);
                    title = "PHÁO BẮN ĐÁ — Chiến thuật [3]";
                    body =
                        $"<b>Tác dụng:</b> Oanh tạc diện rộng vùng bán kính <b>{radius} ô</b> (tối đa {aoeTiles} ô), gây sát thương cơ bản <b>{baseDmg}</b> (trừ DEF địch, không bị phản công).\n" +
                        $"<b>Phạm vi:</b> {minRange}–{maxRange} ô từ quân phe ta  |  <b>Hồi chiêu:</b> {cooldownTurns} lượt";
                    break;
                }

                case SkillType.FireArrowVolley:
                {
                    int baseDmg = cfg != null ? cfg.BaseDamage : 0;
                    int radius = cfg != null ? cfg.AoeRadius : 1;
                    int aoeTiles = 1 + 3 * radius * (radius + 1);
                    title = "MƯA TÊN LỬA — Chiến thuật [4]";
                    body =
                        $"<b>Tác dụng:</b> Bắn mưa tên lửa diện rộng vùng bán kính <b>{radius} ô</b> (tối đa {aoeTiles} ô), gây sát thương cơ bản <b>{baseDmg}</b> (trừ DEF địch, không bị phản công).\n" +
                        $"<b>Phạm vi:</b> {minRange}–{maxRange} ô từ quân phe ta  |  <b>Hồi chiêu:</b> {cooldownTurns} lượt";
                    break;
                }

                case SkillType.Heal:
                {
                    string ownerLabel = ownerUnit != null
                        ? FormatClassDisplayNameForTooltip(ownerUnit.UnitClass)
                        : "Đơn vị";
                    int healAmt = ResolveHealAmount(balanceConfig, skill);
                    int maxUses = cfg != null ? cfg.MaxUsesPerBattle : skill.MaxUsesPerBattle;
                    title = $"HỒI MÁU — {ownerLabel} [1]";
                    body =
                        $"<b>Tác dụng:</b> Hồi <b>+{healAmt} HP</b> cho bản thân hoặc đồng minh đứng cạnh (tối đa <b>{maxUses} lần/trận</b>).\n" +
                        $"<b>Phạm vi:</b> {minRange}–{maxRange} ô  |  <b>Hồi chiêu:</b> {cooldownTurns} lượt";
                    break;
                }

                case SkillType.SiegeQuake:
                {
                    int dmgPct = cfg != null ? Mathf.RoundToInt(cfg.DamageMultiplier * 100f) : 0;
                    int defBonus = cfg != null ? cfg.DefenseBonus : 0;
                    int dmgRedPct = cfg != null ? Mathf.RoundToInt(cfg.DamageReduction * 100f) : 0;
                    int durationRounds = cfg != null ? cfg.DurationRounds : 1;
                    title = "ĐỊA CHẤN — Thủ lĩnh";
                    body =
                        $"<b>Tác dụng:</b> Đập đất gây <b>{dmgPct}% ATK</b> lên 6 ô xung quanh{noCounterNote}, đồng thời tăng <b>+{defBonus} DEF</b> và giảm <b>{dmgRedPct}% sát thương</b> trong <b>{durationRounds} lượt</b>.\n" +
                        $"<b>Phạm vi:</b> 6 ô kề cận  |  <b>Hồi chiêu:</b> {cooldownTurns} lượt";
                    break;
                }

                default:
                {
                    title = HudView.FormatShortSkillTitle(skill.SkillType, skill.SkillId);
                    body = $"<b>Phạm vi:</b> {minRange}–{maxRange} ô  |  <b>Hồi chiêu:</b> {cooldownTurns} lượt";
                    break;
                }
            }

            string status;
            if (skill.IsExhausted)
            {
                status = $"Trạng thái: <color=#E87A70><b>Đã hết lượt dùng (0/{skill.MaxUsesPerBattle})</b></color>";
            }
            else if (skill.CurrentCooldown > 0)
            {
                status = $"Trạng thái: <color=#F6C756><b>Còn {skill.CurrentCooldown} lượt hồi</b></color>";
            }
            else if (currentPhase == TurnPhase.SquadPrep)
            {
                status = "Trạng thái: <color=#6CE6A0><b>Sẵn sàng</b></color> <color=#C8BFA8>(kích hoạt khi vào trận)</color>";
            }
            else if (ownerUnit != null && ownerUnit.HasActed)
            {
                status = "Trạng thái: <color=#6CE6A0><b>Sẵn sàng</b></color> <color=#C8BFA8>(đơn vị đã hành động lượt này)</color>";
            }
            else
            {
                status = "Trạng thái: <color=#6CE6A0><b>Sẵn sàng</b></color>";
            }

            return new SkillDetailTooltipModel(title, body, status, skill.SkillType);
        }

        public static Vector2 ComputeSkillDetailTooltipAnchoredPosition(
            Rect containerBounds,
            Rect buttonLocalRect,
            Vector2 tooltipSize,
            float topBarSafeCut = 104f,
            float edgePadding = 16f,
            float gapAboveButton = 14f)
        {
            float halfW = tooltipSize.x * 0.5f;
            float minX = containerBounds.xMin + edgePadding + halfW;
            float maxX = containerBounds.xMax - edgePadding - halfW;
            float x = minX <= maxX
                ? Mathf.Clamp(buttonLocalRect.center.x, minX, maxX)
                : containerBounds.center.x;

            float minY = containerBounds.yMin + edgePadding;
            float maxY = Mathf.Max(minY, containerBounds.yMax - topBarSafeCut - tooltipSize.y);
            float y = Mathf.Clamp(buttonLocalRect.yMax + gapAboveButton, minY, maxY);

            return new Vector2(x, y);
        }

        public void CloseIfUnitChanged(Unit nextUnit, Unit previousInspectedUnit)
        {
            if (!_isSkillDetailTooltipOpen || _activeTooltipSource != SkillTooltipSource.UnitSkill2)
            {
                return;
            }

            bool samePlayerUnit = nextUnit != null &&
                                  previousInspectedUnit != null &&
                                  string.Equals(nextUnit.Id, previousInspectedUnit.Id, StringComparison.Ordinal) &&
                                  nextUnit.Faction == Faction.Player;
            if (!samePlayerUnit)
            {
                HideSkillDetailTooltip();
            }
        }

        public void ToggleSelectedUnitSkill2Tooltip()
        {
            Unit inspected = _view.BattlePresenter.InspectedUnit;
            if (_view.CurrentScreen != AppScreenState.Battle ||
                inspected == null ||
                !inspected.IsAlive ||
                inspected.Faction != Faction.Player ||
                inspected.Skills.Count < 2)
            {
                HideSkillDetailTooltip();
                return;
            }

            if (_isSkillDetailTooltipOpen &&
                _activeTooltipSource == SkillTooltipSource.UnitSkill2 &&
                string.Equals(_activeTooltipUnitId, inspected.Id, StringComparison.Ordinal))
            {
                HideSkillDetailTooltip();
                _view.RaiseUiFeedbackClicked();
                return;
            }

            BattleSession session = _view.BattlePresenter.ActiveSession;
            TurnPhase currentPhase = session != null ? session.CurrentPhase : TurnPhase.PlayerPhase;
            SkillDetailTooltipModel model = BuildSkillDetailTooltipModel(
                inspected.Skills[1],
                inspected,
                _view.BoundBalanceConfig,
                currentPhase);

            ShowSkillDetailTooltip(
                model,
                SkillTooltipSource.UnitSkill2,
                inspected.Id,
                _view.Skill2ButtonRect);
            _view.RaiseUiFeedbackClicked();
        }

        public void ToggleTacticalSkillTooltip(int tacticalSlotIndex)
        {
            BattleSession session = _view.BattlePresenter.ActiveSession;
            if (_view.CurrentScreen != AppScreenState.Battle ||
                session == null ||
                tacticalSlotIndex < 0 ||
                tacticalSlotIndex >= session.PlayerTacticalSkills.Count)
            {
                HideSkillDetailTooltip();
                return;
            }

            SkillTooltipSource source = tacticalSlotIndex == 0
                ? SkillTooltipSource.TacticalSkill1
                : SkillTooltipSource.TacticalSkill2;

            if (_isSkillDetailTooltipOpen && _activeTooltipSource == source)
            {
                HideSkillDetailTooltip();
                _view.RaiseUiFeedbackClicked();
                return;
            }

            ISkill tacticalSkill = session.PlayerTacticalSkills[tacticalSlotIndex];
            SkillDetailTooltipModel model = BuildSkillDetailTooltipModel(
                tacticalSkill,
                ownerUnit: null,
                _view.BoundBalanceConfig,
                session.CurrentPhase);

            RectTransform anchorRect = tacticalSlotIndex == 0 ? _view.TacticalSkill1ButtonRect : _view.TacticalSkill2ButtonRect;
            ShowSkillDetailTooltip(model, source, unitId: null, anchorRect);
            _view.RaiseUiFeedbackClicked();
        }

        public void HideSkillDetailTooltip()
        {
            _isSkillDetailTooltipOpen = false;
            _activeTooltipSource = SkillTooltipSource.None;
            _activeTooltipUnitId = null;
            _lastSkillTooltipTitle = string.Empty;
            _lastSkillTooltipBody = string.Empty;
            _lastSkillTooltipStatus = string.Empty;
            HudView.SetActiveSafe(_view.SkillDetailTooltipPanel, false);
        }

        public bool ConsumeSkillDetailTooltipOnCancel()
        {
            if (_isSkillDetailTooltipOpen)
            {
                HideSkillDetailTooltip();
                _lastSkillTooltipRightClickDismissFrame = Time.frameCount;
                return true;
            }

            return _lastSkillTooltipRightClickDismissFrame == Time.frameCount;
        }

        public void PollDismiss()
        {
            if (!_isSkillDetailTooltipOpen || Time.frameCount == _skillTooltipOpenedFrame)
            {
                return;
            }

            if (WasLeftMousePressedThisFrame())
            {
                if (!TryGetPointerScreenPosition(out Vector2 screenPos) ||
                    !IsScreenPointInsideRect(_view.SkillDetailTooltipRect, screenPos))
                {
                    HideSkillDetailTooltip();
                }

                return;
            }

            if (WasRightMousePressedThisFrame())
            {
                if (TryGetPointerScreenPosition(out Vector2 screenPos) &&
                    IsScreenPointOverInspectableSkillButton(screenPos))
                {
                    return;
                }

                HideSkillDetailTooltip();
                _lastSkillTooltipRightClickDismissFrame = Time.frameCount;
            }
        }

        public void EnsureSkill1HealSubtitleBound()
        {
            Text infoText = _view.Skill1HealInfoText;
            EnsureSkillSubLabelLayout(
                _view.Skill1Button,
                ref infoText,
                fontSize: 13,
                FontStyle.Bold,
                ColSkill1HealMutedText,
                defaultText: FormatHealSubtitle(_view.BoundBalanceConfig));
            _view.Skill1HealInfoText = infoText;
        }

        public void EnsureSkill2HintBound()
        {
            Text hintText = _view.Skill2HintText;
            EnsureSkillSubLabelLayout(
                _view.Skill2Button,
                ref hintText,
                fontSize: 11,
                FontStyle.Italic,
                ColSkill2HintMutedText,
                defaultText: "Chuột phải: Xem chi tiết");
            _view.Skill2HintText = hintText;
        }

        public void RefreshSkill1HealSubtitle(Unit unit, bool canAct)
        {
            EnsureSkill1HealSubtitleBound();
            Text healInfo = _view.Skill1HealInfoText;
            if (healInfo == null)
            {
                return;
            }

            if (unit == null)
            {
                healInfo.text = FormatHealSubtitle(_view.BoundBalanceConfig);
                healInfo.color = ColSkill1HealMutedText;
                return;
            }

            if (unit.Skills.Count == 0 || unit.Skills[0].SkillType != SkillType.Heal)
            {
                healInfo.text = string.Empty;
                return;
            }

            ISkill skill0 = unit.Skills[0];
            healInfo.text = FormatHealSubtitle(_view.BoundBalanceConfig, skill0);
            bool readyNow = canAct && skill0.IsReady;
            healInfo.color = readyNow ? ColSkill1HealReadyText : ColSkill1HealMutedText;
        }

        public void RefreshSkill2HintSubtitle(Unit unit)
        {
            EnsureSkill2HintBound();
            Text hintText = _view.Skill2HintText;
            if (hintText == null)
            {
                return;
            }

            if (unit == null)
            {
                hintText.text = "Chuột phải: Xem chi tiết";
                hintText.color = ColSkill2HintMutedText;
                return;
            }

            bool canInspect = unit.IsAlive && unit.Faction == Faction.Player && unit.Skills.Count >= 2;
            hintText.text = canInspect ? "Chuột phải: Xem chi tiết" : string.Empty;
            hintText.color = canInspect ? ColSkill2HintActiveText : ColSkill2HintMutedText;
        }

        public void EnsureSkillRightClickHandlersBound()
        {
            BindRightClickHandler(_view.Skill2Button, ref _skill2RightClickHandler, ToggleSelectedUnitSkill2Tooltip);
            BindRightClickHandler(_view.TacticalSkill1Button, ref _tacticalSkill1RightClickHandler, HandleTactical1RightClicked);
            BindRightClickHandler(_view.TacticalSkill2Button, ref _tacticalSkill2RightClickHandler, HandleTactical2RightClicked);
        }

        public void UnbindSkillRightClickHandlers()
        {
            if (_skill2RightClickHandler != null)
            {
                _skill2RightClickHandler.OnRightClicked -= ToggleSelectedUnitSkill2Tooltip;
                _skill2RightClickHandler = null;
            }

            if (_tacticalSkill1RightClickHandler != null)
            {
                _tacticalSkill1RightClickHandler.OnRightClicked -= HandleTactical1RightClicked;
                _tacticalSkill1RightClickHandler = null;
            }

            if (_tacticalSkill2RightClickHandler != null)
            {
                _tacticalSkill2RightClickHandler.OnRightClicked -= HandleTactical2RightClicked;
                _tacticalSkill2RightClickHandler = null;
            }
        }

        private void ShowSkillDetailTooltip(
            SkillDetailTooltipModel model,
            SkillTooltipSource source,
            string unitId,
            RectTransform anchorButtonRect)
        {
            EnsureSkillDetailTooltipReady();
            _isSkillDetailTooltipOpen = true;
            _activeTooltipSource = source;
            _activeTooltipUnitId = unitId;
            _skillTooltipOpenedFrame = Time.frameCount;
            _lastSkillTooltipTitle = model.Title;
            _lastSkillTooltipBody = model.BodyRichText;
            _lastSkillTooltipStatus = model.StatusRichText;

            if (_view.SkillDetailTooltipPanel == null)
            {
                return;
            }

            if (_view.SkillDetailTooltipIcon != null)
            {
                _view.SkillDetailTooltipIcon.enabled = true;
                _view.SkillDetailTooltipIcon.sprite = _view.ResolveSkillIconSprite(model.SkillType);
                _view.SkillDetailTooltipIcon.color = Color.white;
            }

            if (_view.SkillDetailTooltipTitleText != null)
            {
                _view.SkillDetailTooltipTitleText.text = model.Title;
            }

            if (_view.SkillDetailTooltipBodyText != null)
            {
                _view.SkillDetailTooltipBodyText.supportRichText = true;
                _view.SkillDetailTooltipBodyText.text = model.BodyRichText;
            }

            if (_view.SkillDetailTooltipStatusText != null)
            {
                _view.SkillDetailTooltipStatusText.supportRichText = true;
                _view.SkillDetailTooltipStatusText.text = model.StatusRichText;
            }

            _view.SkillDetailTooltipPanel.transform.SetAsLastSibling();
            _view.SkillDetailTooltipPanel.SetActive(true);
            PositionSkillDetailTooltipAboveButton(anchorButtonRect);
        }

        private bool IsScreenPointOverInspectableSkillButton(Vector2 screenPos)
        {
            return IsScreenPointInsideRect(_view.Skill2ButtonRect, screenPos) ||
                   IsScreenPointInsideRect(_view.TacticalSkill1ButtonRect, screenPos) ||
                   IsScreenPointInsideRect(_view.TacticalSkill2ButtonRect, screenPos);
        }

        private void EnsureSkillSubLabelLayout(
            Button button,
            ref Text subTextRef,
            int fontSize,
            FontStyle fontStyle,
            Color initialColor,
            string defaultText)
        {
            if (button == null)
            {
                return;
            }

            if (subTextRef == null)
            {
                Transform existing = button.transform.Find("SkillSubLabel");
                if (existing != null)
                {
                    subTextRef = existing.GetComponent<Text>();
                }
                else
                {
                    var subGo = new GameObject("SkillSubLabel", typeof(RectTransform), typeof(Text));
                    subGo.transform.SetParent(button.transform, worldPositionStays: false);

                    Transform glowTf = button.transform.Find("SkillReadyGlow");
                    if (glowTf != null)
                    {
                        subGo.transform.SetSiblingIndex(glowTf.GetSiblingIndex());
                    }

                    RectTransform srt = subGo.GetComponent<RectTransform>();
                    srt.anchorMin = new Vector2(0f, 0f);
                    srt.anchorMax = new Vector2(1f, 0.27f);
                    srt.offsetMin = new Vector2(8f, 4f);
                    srt.offsetMax = new Vector2(-8f, 0f);

                    subTextRef = subGo.GetComponent<Text>();
                    subTextRef.font = _view.ResolveUiFont();
                    subTextRef.text = defaultText;
                    subTextRef.fontSize = fontSize;
                    subTextRef.fontStyle = fontStyle;
                    subTextRef.color = initialColor;
                    subTextRef.alignment = TextAnchor.MiddleCenter;
                    subTextRef.horizontalOverflow = HorizontalWrapMode.Wrap;
                    subTextRef.verticalOverflow = VerticalWrapMode.Overflow;
                    subTextRef.raycastTarget = false;

                    Shadow subShadow = subGo.AddComponent<Shadow>();
                    subShadow.effectColor = HudView.ColMedievalTextShadow;
                    subShadow.effectDistance = new Vector2(1f, -1.2f);
                }
            }

            Transform iconTf = button.transform.Find("SkillIcon");
            if (iconTf is RectTransform irt)
            {
                irt.anchorMin = new Vector2(0f, 0.5f);
                irt.anchorMax = new Vector2(0f, 0.5f);
                irt.pivot = new Vector2(0f, 0.5f);
                irt.anchoredPosition = new Vector2(8f, 10f);
                irt.sizeDelta = new Vector2(42f, 42f);
            }

            Text primaryLabel = HudView.FindPrimaryButtonLabel(button);
            if (primaryLabel != null)
            {
                RectTransform lrt = primaryLabel.rectTransform;
                lrt.anchorMin = new Vector2(0f, 0.27f);
                lrt.anchorMax = new Vector2(1f, 1f);
                lrt.offsetMin = new Vector2(54f, 0f);
                lrt.offsetMax = new Vector2(-6f, -4f);
                primaryLabel.alignment = TextAnchor.MiddleLeft;
            }
        }

        private void HandleTactical1RightClicked() => ToggleTacticalSkillTooltip(0);
        private void HandleTactical2RightClicked() => ToggleTacticalSkillTooltip(1);

        private static void BindRightClickHandler(
            Button button,
            ref SkillButtonRightClickHandler handlerRef,
            Action callback)
        {
            if (button == null)
            {
                return;
            }

            SkillButtonRightClickHandler component = HudView.GetOrAddComponent<SkillButtonRightClickHandler>(button);
            if (!ReferenceEquals(handlerRef, component))
            {
                if (handlerRef != null)
                {
                    handlerRef.OnRightClicked -= callback;
                }

                handlerRef = component;
                handlerRef.OnRightClicked -= callback;
                handlerRef.OnRightClicked += callback;
            }
        }

        private void EnsureSkillDetailTooltipReady()
        {
            if (_view.BattleHudPanel == null)
            {
                return;
            }

            if (_view.SkillDetailTooltipPanel == null)
            {
                Transform existing = _view.BattleHudPanel.transform.Find("SkillDetailTooltipPanel");
                if (existing != null)
                {
                    _view.SkillDetailTooltipPanel = existing.gameObject;
                    _view.SkillDetailTooltipRect = existing.GetComponent<RectTransform>();
                    _view.SkillDetailTooltipIcon = existing.Find("TooltipHeaderRow/TooltipSkillIcon")?.GetComponent<Image>();
                    _view.SkillDetailTooltipTitleText = existing.Find("TooltipHeaderRow/TooltipTitleText")?.GetComponent<Text>();
                    _view.SkillDetailTooltipBodyText = existing.Find("TooltipBodyText")?.GetComponent<Text>();
                    _view.SkillDetailTooltipStatusText = existing.Find("TooltipStatusText")?.GetComponent<Text>();
                }
                else
                {
                    BuildRuntimeSkillDetailTooltipPanel(_view.BattleHudPanel.transform);
                }
            }
            else if (_view.SkillDetailTooltipRect == null)
            {
                _view.SkillDetailTooltipRect = _view.SkillDetailTooltipPanel.GetComponent<RectTransform>();
            }
        }

        private void BuildRuntimeSkillDetailTooltipPanel(Transform battleHudTransform)
        {
            Font font = _view.ResolveUiFont();

            var panelGo = new GameObject(
                "SkillDetailTooltipPanel",
                typeof(RectTransform),
                typeof(Image),
                typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter));
            panelGo.transform.SetParent(battleHudTransform, worldPositionStays: false);
            panelGo.transform.SetAsLastSibling();

            RectTransform rt = panelGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(436f, 180f);

            Image bg = panelGo.GetComponent<Image>();
            HudView.ApplySlicedUiSprite(bg, _view.ResolveUiSprite(UiSpriteKind.PanelCard));
            bg.color = Color.white;
            bg.raycastTarget = true;

            VerticalLayoutGroup vlg = panelGo.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(18, 18, 14, 12);
            vlg.spacing = 6f;
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = panelGo.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var backingGo = new GameObject("TooltipOpaqueBacking", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            backingGo.transform.SetParent(panelGo.transform, worldPositionStays: false);
            backingGo.GetComponent<LayoutElement>().ignoreLayout = true;
            RectTransform backingRt = backingGo.GetComponent<RectTransform>();
            backingRt.anchorMin = Vector2.zero;
            backingRt.anchorMax = Vector2.one;
            backingRt.offsetMin = new Vector2(4f, 4f);
            backingRt.offsetMax = new Vector2(-4f, -4f);
            Image backingImg = backingGo.GetComponent<Image>();
            backingImg.color = new Color(0.11f, 0.085f, 0.065f, 0.99f);
            backingImg.raycastTarget = false;

            var borderGo = new GameObject("TooltipBronzeBorder", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            borderGo.transform.SetParent(panelGo.transform, worldPositionStays: false);
            borderGo.GetComponent<LayoutElement>().ignoreLayout = true;
            RectTransform borderRt = borderGo.GetComponent<RectTransform>();
            borderRt.anchorMin = Vector2.zero;
            borderRt.anchorMax = Vector2.one;
            borderRt.offsetMin = Vector2.zero;
            borderRt.offsetMax = Vector2.zero;
            Image borderImg = borderGo.GetComponent<Image>();
            HudView.ApplySlicedUiSprite(borderImg, _view.ResolveBorderFrameSprite());
            borderImg.color = new Color(0.84f, 0.62f, 0.30f, 1.0f);
            borderImg.raycastTarget = false;

            var headerGo = new GameObject("TooltipHeaderRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            headerGo.transform.SetParent(panelGo.transform, worldPositionStays: false);
            LayoutElement headerLe = headerGo.GetComponent<LayoutElement>();
            headerLe.minHeight = 30f;
            headerLe.preferredHeight = 30f;
            HorizontalLayoutGroup headerHlg = headerGo.GetComponent<HorizontalLayoutGroup>();
            headerHlg.spacing = 10f;
            headerHlg.childAlignment = TextAnchor.MiddleLeft;
            headerHlg.childControlWidth = true;
            headerHlg.childControlHeight = true;
            headerHlg.childForceExpandWidth = false;
            headerHlg.childForceExpandHeight = false;

            var iconGo = new GameObject("TooltipSkillIcon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            iconGo.transform.SetParent(headerGo.transform, worldPositionStays: false);
            LayoutElement iconLe = iconGo.GetComponent<LayoutElement>();
            iconLe.preferredWidth = 28f;
            iconLe.minWidth = 28f;
            iconLe.preferredHeight = 28f;
            iconLe.minHeight = 28f;
            Image iconImg = iconGo.GetComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            var titleGo = new GameObject("TooltipTitleText", typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            titleGo.transform.SetParent(headerGo.transform, worldPositionStays: false);
            titleGo.GetComponent<LayoutElement>().flexibleWidth = 1f;
            Text titleTxt = titleGo.GetComponent<Text>();
            titleTxt.font = font;
            titleTxt.text = string.Empty;
            titleTxt.fontSize = 18;
            titleTxt.fontStyle = FontStyle.Bold;
            titleTxt.color = new Color(0.95f, 0.80f, 0.44f, 1.0f);
            titleTxt.alignment = TextAnchor.MiddleLeft;
            titleTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            titleTxt.verticalOverflow = VerticalWrapMode.Overflow;
            titleTxt.raycastTarget = false;
            Shadow titleShadow = titleGo.AddComponent<Shadow>();
            titleShadow.effectColor = HudView.ColMedievalTextShadow;
            titleShadow.effectDistance = new Vector2(1f, -1.2f);

            var dividerGo = new GameObject("TooltipDivider", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            dividerGo.transform.SetParent(panelGo.transform, worldPositionStays: false);
            LayoutElement divLe = dividerGo.GetComponent<LayoutElement>();
            divLe.preferredHeight = 4f;
            divLe.minHeight = 4f;
            Image divImg = dividerGo.GetComponent<Image>();
            HudView.ApplySlicedUiSprite(divImg, _view.ResolveUiSprite(UiSpriteKind.DividerLine));
            divImg.color = new Color(0.88f, 0.70f, 0.36f, 0.78f);
            divImg.raycastTarget = false;

            var bodyGo = new GameObject("TooltipBodyText", typeof(RectTransform), typeof(Text));
            bodyGo.transform.SetParent(panelGo.transform, worldPositionStays: false);
            Text bodyTxt = bodyGo.GetComponent<Text>();
            bodyTxt.font = font;
            bodyTxt.text = string.Empty;
            bodyTxt.fontSize = 15;
            bodyTxt.fontStyle = FontStyle.Normal;
            bodyTxt.lineSpacing = 1.2f;
            bodyTxt.supportRichText = true;
            bodyTxt.color = HudView.ColMedievalCreamText;
            bodyTxt.alignment = TextAnchor.UpperLeft;
            bodyTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyTxt.verticalOverflow = VerticalWrapMode.Overflow;
            bodyTxt.raycastTarget = false;

            var statusGo = new GameObject("TooltipStatusText", typeof(RectTransform), typeof(Text));
            statusGo.transform.SetParent(panelGo.transform, worldPositionStays: false);
            Text statusTxt = statusGo.GetComponent<Text>();
            statusTxt.font = font;
            statusTxt.text = string.Empty;
            statusTxt.fontSize = 14;
            statusTxt.fontStyle = FontStyle.Bold;
            statusTxt.supportRichText = true;
            statusTxt.color = HudView.ColMedievalCreamText;
            statusTxt.alignment = TextAnchor.MiddleLeft;
            statusTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            statusTxt.verticalOverflow = VerticalWrapMode.Overflow;
            statusTxt.raycastTarget = false;

            var hintGo = new GameObject("TooltipFooterHintText", typeof(RectTransform), typeof(Text));
            hintGo.transform.SetParent(panelGo.transform, worldPositionStays: false);
            Text hintTxt = hintGo.GetComponent<Text>();
            hintTxt.font = font;
            hintTxt.text = "Chuột trái ra ngoài hoặc chuột phải để đóng";
            hintTxt.fontSize = 12;
            hintTxt.fontStyle = FontStyle.Italic;
            hintTxt.color = new Color(0.76f, 0.69f, 0.58f, 0.90f);
            hintTxt.alignment = TextAnchor.MiddleLeft;
            hintTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            hintTxt.verticalOverflow = VerticalWrapMode.Overflow;
            hintTxt.raycastTarget = false;

            panelGo.SetActive(false);

            _view.SkillDetailTooltipPanel = panelGo;
            _view.SkillDetailTooltipRect = rt;
            _view.SkillDetailTooltipIcon = iconImg;
            _view.SkillDetailTooltipTitleText = titleTxt;
            _view.SkillDetailTooltipBodyText = bodyTxt;
            _view.SkillDetailTooltipStatusText = statusTxt;
        }

        private void PositionSkillDetailTooltipAboveButton(RectTransform targetButtonRect)
        {
            if (_view.SkillDetailTooltipRect == null || _view.BattleHudPanel == null || targetButtonRect == null)
            {
                return;
            }

            var containerRect = _view.BattleHudPanel.GetComponent<RectTransform>();
            if (containerRect == null)
            {
                return;
            }

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_view.SkillDetailTooltipRect);

            Rect containerBounds = containerRect.rect;
            if (containerBounds.width < 100f || containerBounds.height < 100f)
            {
                return;
            }

            Rect buttonLocalRect = GetLocalRectInContainer(containerRect, targetButtonRect);
            Vector2 tooltipSize = _view.SkillDetailTooltipRect.rect.size;
            if (tooltipSize.x < 100f)
            {
                tooltipSize.x = 436f;
            }

            if (tooltipSize.y < 80f)
            {
                tooltipSize.y = 180f;
            }

            float topSafeCut = 104f;
            if (_view.TopBarRect != null)
            {
                Rect topLocalRect = GetLocalRectInContainer(containerRect, _view.TopBarRect);
                topSafeCut = Mathf.Max(topSafeCut, containerBounds.yMax - topLocalRect.yMin + 12f);
            }

            _view.SkillDetailTooltipRect.anchoredPosition = ComputeSkillDetailTooltipAnchoredPosition(
                containerBounds,
                buttonLocalRect,
                tooltipSize,
                topBarSafeCut: topSafeCut,
                edgePadding: 16f,
                gapAboveButton: 14f);
        }

        private Rect GetLocalRectInContainer(RectTransform container, RectTransform target)
        {
            target.GetWorldCorners(_tooltipWorldCorners);
            float minX = float.PositiveInfinity;
            float minY = float.PositiveInfinity;
            float maxX = float.NegativeInfinity;
            float maxY = float.NegativeInfinity;

            for (int i = 0; i < 4; i++)
            {
                Vector3 localPt = container.InverseTransformPoint(_tooltipWorldCorners[i]);
                if (localPt.x < minX) minX = localPt.x;
                if (localPt.y < minY) minY = localPt.y;
                if (localPt.x > maxX) maxX = localPt.x;
                if (localPt.y > maxY) maxY = localPt.y;
            }

            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }

        private static string FormatClassDisplayNameForTooltip(UnitClass unitClass)
        {
            switch (unitClass)
            {
                case UnitClass.Sword: return "Kiếm sĩ";
                case UnitClass.Axe: return "Rìu chiến";
                case UnitClass.Lance: return "Thương binh";
                case UnitClass.Archer: return "Cung thủ";
                case UnitClass.Shield: return "Hiệp sĩ Khiên";
                case UnitClass.Boss: return "Thủ lĩnh";
                default: return unitClass.ToString();
            }
        }

        private static bool IsScreenPointInsideRect(RectTransform rect, Vector2 screenPos)
        {
            if (rect == null || !rect.gameObject.activeInHierarchy)
            {
                return false;
            }

            Canvas canvas = rect.GetComponentInParent<Canvas>();
            Camera uiCam = null;
            if (canvas != null)
            {
                Canvas rootCanvas = canvas.rootCanvas != null ? canvas.rootCanvas : canvas;
                if (rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                {
                    uiCam = rootCanvas.worldCamera;
                }
            }

            return RectTransformUtility.RectangleContainsScreenPoint(rect, screenPos, uiCam);
        }

        private static bool TryGetPointerScreenPosition(out Vector2 screenPos)
        {
#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                screenPos = mouse.position.ReadValue();
                return true;
            }

            screenPos = Vector2.zero;
            return false;
#elif ENABLE_LEGACY_INPUT_MANAGER
            screenPos = UnityEngine.Input.mousePosition;
            return true;
#else
            screenPos = Vector2.zero;
            return false;
#endif
        }

        private static bool WasLeftMousePressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return UnityEngine.Input.GetMouseButtonDown(0);
#else
            return false;
#endif
        }

        private static bool WasRightMousePressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return UnityEngine.Input.GetMouseButtonDown(1);
#else
            return false;
#endif
        }
    }
}
