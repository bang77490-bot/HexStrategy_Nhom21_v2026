using System;
using System.Collections.Generic;
using HexStrategy.App.Audio;
using HexStrategy.App.View;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Interfaces;
using HexStrategy.Core.Rules;

namespace HexStrategy.App.Bootstrap
{
    /// <summary>
    /// Routes battlefield pointer clicks, hover previews, right-click cancel, Esc dismiss stack,
    /// skill targeting states, and tile highlights without holding domain rules.
    /// </summary>
    public sealed class BattleInputRouter
    {
        private readonly TurnManager _turnManager;
        private readonly RuleEngine _ruleEngine;
        private readonly IPathfinder _pathfinder;
        private readonly MoveValidator _moveValidator;
        private readonly BattleView _battleView;
        private readonly HudView _hudView;
        private readonly AudioController _audioController;
        private readonly Action<BattleCommand> _dispatchCommand;
        private readonly Action _togglePauseCallback;

        private string _selectedUnitId;
        private string _activeSkillId;
        private string _activeTacticalSkillId;

        public BattleInputRouter(
            TurnManager turnManager,
            RuleEngine ruleEngine,
            IPathfinder pathfinder,
            MoveValidator moveValidator,
            BattleView battleView,
            HudView hudView,
            AudioController audioController,
            Action<BattleCommand> dispatchCommand,
            Action togglePauseCallback)
        {
            _turnManager = turnManager ?? throw new ArgumentNullException(nameof(turnManager));
            _ruleEngine = ruleEngine ?? throw new ArgumentNullException(nameof(ruleEngine));
            _pathfinder = pathfinder ?? throw new ArgumentNullException(nameof(pathfinder));
            _moveValidator = moveValidator ?? throw new ArgumentNullException(nameof(moveValidator));
            _battleView = battleView;
            _hudView = hudView;
            _audioController = audioController;
            _dispatchCommand = dispatchCommand ?? throw new ArgumentNullException(nameof(dispatchCommand));
            _togglePauseCallback = togglePauseCallback;
        }

        public string SelectedUnitId => _selectedUnitId;
        public string ActiveSkillId => _activeSkillId;
        public string ActiveTacticalSkillId => _activeTacticalSkillId;

        public event Action<string> OnDeploymentUnitSelected;
        public event Action<string> OnPlayerUnitSelected;

        public void HandleHexClicked(HexCoord clickedCoord, bool isBlocked)
        {
            if (isBlocked)
            {
                return;
            }

            BattleSession session = _turnManager.Session;
            if (!session.Grid.IsInBounds(clickedCoord))
            {
                return;
            }

            if (session.CurrentPhase == TurnPhase.SquadPrep)
            {
                HandleDeploymentHexClicked(session, clickedCoord);
                return;
            }

            if (session.CurrentPhase != TurnPhase.PlayerPhase)
            {
                return;
            }

            if (!string.IsNullOrEmpty(_activeTacticalSkillId))
            {
                _dispatchCommand(BattleCommand.CreateTacticalSkill(_activeTacticalSkillId, clickedCoord));
                return;
            }

            HexTile clickedTile = session.Grid.GetTile(clickedCoord);
            Unit occupant = clickedTile.Occupant;

            if (TryHandleActiveSelectedAction(session, clickedCoord, clickedTile, occupant))
            {
                return;
            }

            if (occupant != null && occupant.IsAlive && occupant.Faction == Faction.Player && !occupant.HasActed)
            {
                SelectUnit(occupant.Id);
                _audioController?.PlayUiClick();
            }
            else if (occupant != null && occupant.IsAlive)
            {
                _hudView?.ShowSelectedUnit(occupant, clickedTile.TerrainType);
            }
            else if (clickedTile.HasAliveDefenseStructure)
            {
                ClearSelection();
                _hudView?.ShowDefenseStructureInfo(clickedTile.DefenseStructure, clickedTile);
                _audioController?.PlayUiClick();
            }
            else
            {
                ClearSelection();
            }
        }

        public void HandleHexHovered(HexCoord? hoveredCoord, bool isBlocked)
        {
            _battleView?.ClearHoverPathPreview();

            if (isBlocked || !hoveredCoord.HasValue)
            {
                _hudView?.HideCombatPreview();
                return;
            }

            BattleSession session = _turnManager.Session;
            if (!session.Grid.IsInBounds(hoveredCoord.Value))
            {
                _hudView?.HideCombatPreview();
                return;
            }

            HexCoord coord = hoveredCoord.Value;
            HexTile hoveredTile = session.Grid.GetTile(coord);
            Unit hoveredUnit = hoveredTile.Occupant;

            if (session.CurrentPhase == TurnPhase.SquadPrep)
            {
                _hudView?.ShowTerrainPreview(hoveredTile, hoveredUnit);
                return;
            }

            if (session.CurrentPhase != TurnPhase.PlayerPhase)
            {
                _hudView?.HideCombatPreview();
                return;
            }

            if (!string.IsNullOrEmpty(_activeTacticalSkillId))
            {
                ShowTacticalSkillHoverPreview(session, coord);
                return;
            }

            if (string.IsNullOrEmpty(_selectedUnitId))
            {
                _hudView?.ShowTerrainPreview(hoveredTile, hoveredUnit);
                return;
            }

            Unit selected = session.GetUnitById(_selectedUnitId);
            if (selected == null || !selected.IsAlive || selected.HasActed)
            {
                _hudView?.ShowTerrainPreview(hoveredTile, hoveredUnit);
                return;
            }

            if (!string.IsNullOrEmpty(_activeSkillId))
            {
                ShowUnitSkillHoverPreview(session, selected, coord);
                return;
            }

            if (hoveredUnit != null && hoveredUnit.IsAlive && hoveredUnit.Faction == Faction.Enemy)
            {
                HexTile attackerTile = session.Grid.GetTile(selected.Position);
                int dist = selected.Position.DistanceTo(hoveredUnit.Position);
                int maxRange = selected.GetEffectiveMaxRange(attackerTile.TerrainType);
                if (dist >= selected.MinRange && dist <= maxRange)
                {
                    CombatPreview preview = _ruleEngine.CalculateAttackPreview(session, selected, selected.Position, hoveredUnit);
                    _hudView?.ShowCombatPreview(preview, selected, hoveredUnit);
                    return;
                }

                _hudView?.ShowTerrainPreview(hoveredTile, hoveredUnit);
                return;
            }

            if (hoveredUnit == null && !hoveredTile.HasAliveDefenseStructure)
            {
                ShowMoveHoverPreview(session, selected, coord);
                return;
            }

            _hudView?.ShowTerrainPreview(hoveredTile, hoveredUnit);
        }

        public void HandleCancelRequested()
        {
            if (_hudView != null && _hudView.ConsumeSkillDetailTooltipOnCancel())
            {
                _audioController?.PlayUiClick();
                return;
            }

            if (TryClearActiveSkillModes())
            {
                return;
            }

            if (!string.IsNullOrEmpty(_selectedUnitId))
            {
                _audioController?.PlayUiClick();
            }

            ClearSelection();
        }

        public void HandlePauseHotkey()
        {
            if (_hudView != null && _hudView.IsSaveLoadModalOpen)
            {
                _hudView.TriggerCancelSaveLoadModal();
                return;
            }

            if (_hudView != null && _hudView.IsSkillDetailTooltipOpen)
            {
                _hudView.HideSkillDetailTooltip();
                _audioController?.PlayUiClick();
                return;
            }

            if (TryClearActiveSkillModes())
            {
                return;
            }

            _audioController?.PlayUiClick();
            _togglePauseCallback?.Invoke();
        }

        public void RequestSkillSlot(int slotIndex)
        {
            _hudView?.HideSkillDetailTooltip();
            if (string.IsNullOrEmpty(_selectedUnitId))
            {
                _hudView?.ShowNotification("Hãy chọn 1 đơn vị đồng minh trước khi dùng kỹ năng.");
                return;
            }

            Unit unit = _turnManager.Session.GetUnitById(_selectedUnitId);
            if (unit == null || !unit.IsAlive || unit.HasActed)
            {
                return;
            }

            if (slotIndex < 0 || slotIndex >= unit.Skills.Count)
            {
                _hudView?.ShowNotification($"Đơn vị {unit.Id} không có kỹ năng ở ô số {slotIndex + 1}.");
                return;
            }

            ISkill skill = unit.Skills[slotIndex];
            if (skill.IsExhausted)
            {
                _audioController?.PlayErrorCue();
                _hudView?.ShowNotification(
                    $"Kỹ năng {skill.SkillId} chỉ dùng tối đa {skill.MaxUsesPerBattle} lần mỗi trận (đã hết lượt dùng).",
                    isError: true);
                return;
            }

            if (!skill.IsReady)
            {
                _audioController?.PlayErrorCue();
                _hudView?.ShowNotification(
                    $"Kỹ năng {skill.SkillId} đang hồi chiêu ({skill.CurrentCooldown} lượt).",
                    isError: true);
                return;
            }

            bool activating = !string.Equals(_activeSkillId, skill.SkillId, StringComparison.Ordinal);
            _activeSkillId = activating ? skill.SkillId : null;
            _activeTacticalSkillId = null;
            _audioController?.PlayUiClick();
            _hudView?.ShowNotification(activating
                ? $"Đã bật kỹ năng {skill.SkillId} — Nhấp ô mục tiêu sáng tím trên bản đồ (Chuột phải để hủy)."
                : $"Đã hủy chọn kỹ năng {skill.SkillId}.");
            RefreshSelectionHighlights();
        }

        public void RequestTacticalSkillSlot(int slotIndex)
        {
            _hudView?.HideSkillDetailTooltip();
            BattleSession session = _turnManager.Session;
            if (session.CurrentPhase != TurnPhase.PlayerPhase)
            {
                _audioController?.PlayErrorCue();
                _hudView?.ShowNotification("Chỉ có thể dùng kỹ năng chiến thuật trong Lượt Người chơi!", isError: true);
                return;
            }

            if (slotIndex < 0 || slotIndex >= session.PlayerTacticalSkills.Count)
            {
                return;
            }

            ISkill skill = session.PlayerTacticalSkills[slotIndex];
            if (!skill.IsReady)
            {
                _audioController?.PlayErrorCue();
                _hudView?.ShowNotification(
                    $"Kỹ năng {skill.SkillId} đang hồi chiêu ({skill.CurrentCooldown} lượt).",
                    isError: true);
                return;
            }

            bool activating = !string.Equals(_activeTacticalSkillId, skill.SkillId, StringComparison.Ordinal);
            if (activating && !HasAnyValidTacticalTarget(session, skill))
            {
                _activeTacticalSkillId = null;
                _audioController?.PlayErrorCue();
                _hudView?.ShowNotification(
                    $"Chưa có địch nào trong tầm thi triển {skill.SkillId} (tối đa {skill.MaxRange} ô tính từ quân phe ta).",
                    isError: true);
                _hudView?.RefreshTacticalSkillButtons(session, null);
                RefreshSelectionHighlights();
                return;
            }

            _activeTacticalSkillId = activating ? skill.SkillId : null;
            _activeSkillId = null;
            _audioController?.PlayUiClick();
            _hudView?.ShowNotification(activating
                ? $"Đã bật {skill.SkillId} — Nhấp ô mục tiêu sáng tím trên bản đồ (Chuột phải để hủy)."
                : $"Đã hủy chọn {skill.SkillId}.");
            _hudView?.RefreshTacticalSkillButtons(session, _activeTacticalSkillId);
            RefreshSelectionHighlights();
        }

        public void SelectUnit(string unitId)
        {
            _selectedUnitId = unitId;
            _activeSkillId = null;
            RefreshSelectionHighlights();

            TurnPhase phase = _turnManager.Session.CurrentPhase;
            if (phase == TurnPhase.SquadPrep)
            {
                OnDeploymentUnitSelected?.Invoke(unitId);
            }
            else if (phase == TurnPhase.PlayerPhase)
            {
                OnPlayerUnitSelected?.Invoke(unitId);
            }
        }

        public void ClearSelection()
        {
            _selectedUnitId = null;
            _activeSkillId = null;
            _activeTacticalSkillId = null;
            _battleView?.ClearHighlights();
            _hudView?.HideCombatPreview();
            _hudView?.ShowSelectedUnit(null, TerrainType.Plain);
            _hudView?.RefreshTacticalSkillButtons(_turnManager.Session, null);
            if (_turnManager.Session.CurrentPhase == TurnPhase.SquadPrep)
            {
                RefreshSelectionHighlights();
            }
        }

        public void ApplyCommandResult(CommandDispatchResult result)
        {
            if (!result.Executed)
            {
                return;
            }

            switch (result.PostAction)
            {
                case CommandPostAction.RefreshSelection:
                    _activeSkillId = null;
                    RefreshSelectionHighlights();
                    break;

                case CommandPostAction.KeepSkillCasterSelected:
                    _selectedUnitId = result.ActiveCasterId;
                    _activeSkillId = null;
                    _activeTacticalSkillId = null;
                    RefreshSelectionHighlights();
                    break;

                case CommandPostAction.DeploymentRepositioned:
                    _selectedUnitId = null;
                    RefreshSelectionHighlights();
                    break;

                case CommandPostAction.ClearTacticalAndSelection:
                    _activeTacticalSkillId = null;
                    ClearSelection();
                    break;

                case CommandPostAction.ClearSelection:
                    ClearSelection();
                    break;
            }
        }

        public void RefreshSelectionHighlights()
        {
            if (_battleView == null)
            {
                return;
            }

            _battleView.ClearHighlights();
            BattleSession session = _turnManager.Session;

            if (session.CurrentPhase == TurnPhase.SquadPrep)
            {
                HighlightDeploymentPhase(session);
                return;
            }

            if (!string.IsNullOrEmpty(_activeTacticalSkillId))
            {
                HighlightTacticalSkillTargets(session);
                return;
            }

            if (string.IsNullOrEmpty(_selectedUnitId))
            {
                return;
            }

            Unit selected = session.GetUnitById(_selectedUnitId);
            if (selected == null || !selected.IsAlive || selected.HasActed)
            {
                ClearSelection();
                return;
            }

            HexTile currentTile = session.Grid.GetTile(selected.Position);
            _battleView.SetTileHighlight(selected.Position, TileHighlightKind.Selected);
            _hudView?.ShowSelectedUnit(selected, currentTile.TerrainType);

            if (!string.IsNullOrEmpty(_activeSkillId))
            {
                HighlightUnitSkillTargets(session, selected);
                return;
            }

            if (selected.CanMoveMore)
            {
                IReadOnlyDictionary<HexCoord, int> reachable = _pathfinder.GetReachableTiles(session.Grid, selected);
                _battleView.SetMoveReachableTiles(reachable);
            }

            HighlightAttackableEnemies(session, selected, currentTile);
        }

        private bool TryHandleActiveSelectedAction(
            BattleSession session,
            HexCoord clickedCoord,
            HexTile clickedTile,
            Unit occupant)
        {
            if (string.IsNullOrEmpty(_selectedUnitId))
            {
                return false;
            }

            Unit selected = session.GetUnitById(_selectedUnitId);
            if (selected == null || !selected.IsAlive || selected.HasActed)
            {
                return false;
            }

            if (!string.IsNullOrEmpty(_activeSkillId))
            {
                ISkill skill = selected.GetSkillById(_activeSkillId);
                if (skill != null && skill.CanExecute(session, selected, clickedCoord))
                {
                    _dispatchCommand(BattleCommand.CreateSkill(selected.Id, skill.SkillId, clickedCoord));
                    return true;
                }

                return false;
            }

            if (occupant != null && occupant.IsAlive && occupant.Faction == Faction.Enemy)
            {
                _dispatchCommand(BattleCommand.CreateAttack(selected.Id, occupant.Id));
                return true;
            }

            if (occupant == null && clickedTile.HasAliveDefenseStructure)
            {
                _selectedUnitId = null;
                _activeSkillId = null;
                _battleView?.ClearHighlights();
                _hudView?.HideCombatPreview();
                _hudView?.ShowDefenseStructureInfo(clickedTile.DefenseStructure, clickedTile);
                _audioController?.PlayUiClick();
                return true;
            }

            if (occupant != null)
            {
                return false;
            }

            MovePreview movePreview = _moveValidator.EvaluateMove(session, selected, clickedCoord);
            if (movePreview.CanMove)
            {
                _dispatchCommand(BattleCommand.CreateMove(selected.Id, clickedCoord));
                return true;
            }

            if (movePreview.BlockReason != MoveBlockReason.SameTile &&
                movePreview.BlockReason != MoveBlockReason.OutOfBounds)
            {
                _audioController?.PlayErrorCue();
                _battleView?.FlashRejectedMoveTile(clickedCoord);
                _hudView?.ShowNotification(
                    UserFacingErrorFormatter.FormatMoveBlockedReason(movePreview),
                    isError: true);
                return true;
            }

            return false;
        }

        private void HandleDeploymentHexClicked(BattleSession session, HexCoord clickedCoord)
        {
            HexTile clickedTile = session.Grid.GetTile(clickedCoord);
            Unit occupant = clickedTile.Occupant;

            if (string.IsNullOrEmpty(_selectedUnitId))
            {
                if (occupant != null && occupant.IsAlive && occupant.Faction == Faction.Player)
                {
                    _selectedUnitId = occupant.Id;
                    _audioController?.PlayUiClick();
                    RefreshSelectionHighlights();
                    OnDeploymentUnitSelected?.Invoke(occupant.Id);
                }

                return;
            }

            if (occupant != null && string.Equals(occupant.Id, _selectedUnitId, StringComparison.Ordinal))
            {
                _selectedUnitId = null;
                _audioController?.PlayUiClick();
                RefreshSelectionHighlights();
                return;
            }

            _dispatchCommand(BattleCommand.CreateRepositionDeployment(_selectedUnitId, clickedCoord));
        }

        private bool TryClearActiveSkillModes()
        {
            if (!string.IsNullOrEmpty(_activeTacticalSkillId))
            {
                _activeTacticalSkillId = null;
                _audioController?.PlayUiClick();
                _hudView?.RefreshTacticalSkillButtons(_turnManager.Session, null);
                RefreshSelectionHighlights();
                return true;
            }

            if (!string.IsNullOrEmpty(_activeSkillId))
            {
                _activeSkillId = null;
                _audioController?.PlayUiClick();
                RefreshSelectionHighlights();
                return true;
            }

            return false;
        }

        private void ShowTacticalSkillHoverPreview(BattleSession session, HexCoord coord)
        {
            ISkill tacticalSkill = session.GetPlayerTacticalSkillById(_activeTacticalSkillId);
            if (tacticalSkill != null && tacticalSkill.CanExecute(session, null, coord))
            {
                _battleView?.ShowHoverSkillArea(
                    CollectSkillPreviewCoords(session, coord, coord, tacticalSkill.SkillType),
                    TileHighlightKind.SkillAreaPreview);
                SkillPreview preview = tacticalSkill.PreviewEffect(session, null, coord, coord);
                _hudView?.ShowSkillPreview(preview, tacticalSkill.SkillId);
                return;
            }

            _hudView?.HideCombatPreview();
        }

        private void ShowUnitSkillHoverPreview(BattleSession session, Unit selected, HexCoord coord)
        {
            ISkill skill = selected.GetSkillById(_activeSkillId);
            if (skill != null && skill.CanExecute(session, selected, coord))
            {
                _battleView?.ShowHoverSkillArea(
                    CollectSkillPreviewCoords(session, selected.Position, coord, skill.SkillType),
                    TileHighlightKind.SkillAreaPreview);
                SkillPreview skillPreview = skill.PreviewEffect(session, selected, selected.Position, coord);
                _hudView?.ShowSkillPreview(skillPreview, skill.SkillId);
                return;
            }

            _hudView?.HideCombatPreview();
        }

        private void ShowMoveHoverPreview(BattleSession session, Unit selected, HexCoord coord)
        {
            MovePreview movePreview = _moveValidator.EvaluateMove(session, selected, coord);
            if (movePreview.CanMove)
            {
                _battleView?.ShowHoverMovePath(movePreview.Path, movePreview.PathMoveCost);
            }
            else if (movePreview.BlockReason == MoveBlockReason.InsufficientMovePoints)
            {
                _battleView?.ShowHoverBlockedTile(coord, $"{movePreview.PathMoveCost}MP!");
            }
            else if (movePreview.BlockReason == MoveBlockReason.OutOfMovePoints)
            {
                _battleView?.ShowHoverBlockedTile(coord, "0 MP");
            }
            else if (movePreview.BlockReason == MoveBlockReason.PathBlocked ||
                     movePreview.BlockReason == MoveBlockReason.ImpassableTerrain)
            {
                _battleView?.ShowHoverBlockedTile(coord, "CHẶN");
            }

            _hudView?.ShowMovePreview(movePreview, selected);
        }

        private void HighlightDeploymentPhase(BattleSession session)
        {
            foreach (KeyValuePair<HexCoord, HexTile> entry in session.Grid.Tiles)
            {
                if (session.Grid.IsInPlayerDeploymentZone(entry.Key) && entry.Value.IsPassable)
                {
                    _battleView.SetTileHighlight(entry.Key, TileHighlightKind.Deployment);
                }
            }

            if (string.IsNullOrEmpty(_selectedUnitId))
            {
                return;
            }

            Unit deploySelected = session.GetUnitById(_selectedUnitId);
            if (deploySelected != null && deploySelected.IsAlive)
            {
                _battleView.SetTileHighlight(deploySelected.Position, TileHighlightKind.Selected);
                _hudView?.ShowSelectedUnit(deploySelected, session.Grid.GetTile(deploySelected.Position).TerrainType);
            }
        }

        private void HighlightTacticalSkillTargets(BattleSession session)
        {
            ISkill tacticalSkill = session.GetPlayerTacticalSkillById(_activeTacticalSkillId);
            if (tacticalSkill == null || !tacticalSkill.IsReady)
            {
                return;
            }

            foreach (KeyValuePair<HexCoord, HexTile> entry in session.Grid.Tiles)
            {
                if (tacticalSkill.CanExecute(session, null, entry.Key))
                {
                    _battleView.SetTileHighlight(entry.Key, TileHighlightKind.Skill);
                }
            }
        }

        private void HighlightUnitSkillTargets(BattleSession session, Unit selected)
        {
            ISkill skill = selected.GetSkillById(_activeSkillId);
            if (skill == null || !skill.IsReady)
            {
                return;
            }

            foreach (KeyValuePair<HexCoord, HexTile> entry in session.Grid.Tiles)
            {
                if (skill.CanExecute(session, selected, entry.Key))
                {
                    _battleView.SetTileHighlight(entry.Key, TileHighlightKind.Skill);
                }
            }
        }

        private void HighlightAttackableEnemies(BattleSession session, Unit selected, HexTile currentTile)
        {
            int maxRange = selected.GetEffectiveMaxRange(currentTile.TerrainType);
            IReadOnlyList<Unit> enemies = session.GetAliveUnits(Faction.Enemy);
            for (int i = 0; i < enemies.Count; i++)
            {
                Unit enemy = enemies[i];
                int dist = selected.Position.DistanceTo(enemy.Position);
                if (dist >= selected.MinRange && dist <= maxRange)
                {
                    bool isFlank = session.Grid.IsFlanking(selected, selected.Position, enemy);
                    _battleView.SetTileHighlight(
                        enemy.Position,
                        isFlank ? TileHighlightKind.Flanking : TileHighlightKind.Attack);
                }
            }
        }

        private static List<HexCoord> CollectSkillPreviewCoords(
            BattleSession session,
            HexCoord casterPos,
            HexCoord targetCoord,
            SkillType skillType)
        {
            var coords = new List<HexCoord>(7);
            if (session == null)
            {
                return coords;
            }

            switch (skillType)
            {
                case SkillType.StoneBarrage:
                case SkillType.FireArrowVolley:
                case SkillType.Guard:
                case SkillType.SiegeQuake:
                case SkillType.Whirlwind:
                {
                    bool includeCenter = skillType != SkillType.Whirlwind;
                    if (includeCenter && session.Grid.IsInBounds(targetCoord))
                    {
                        coords.Add(targetCoord);
                    }

                    for (int i = 0; i < HexCoord.Directions.Count; i++)
                    {
                        HexCoord neighbor = targetCoord.Add(HexCoord.Directions[i]);
                        if (session.Grid.IsInBounds(neighbor))
                        {
                            coords.Add(neighbor);
                        }
                    }

                    break;
                }

                case SkillType.PiercingThrust:
                {
                    if (casterPos.TryGetRayDirection(targetCoord, 2, out HexCoord dir, out _))
                    {
                        for (int step = 1; step <= 2; step++)
                        {
                            HexCoord rayCoord = new HexCoord(casterPos.Q + dir.Q * step, casterPos.R + dir.R * step);
                            if (!session.Grid.IsInBounds(rayCoord) || !session.Grid.GetTile(rayCoord).IsPassable)
                            {
                                break;
                            }

                            coords.Add(rayCoord);
                        }
                    }

                    break;
                }

                default:
                    if (session.Grid.IsInBounds(targetCoord))
                    {
                        coords.Add(targetCoord);
                    }

                    break;
            }

            return coords;
        }

        private static bool HasAnyValidTacticalTarget(BattleSession session, ISkill tacticalSkill)
        {
            if (session == null || tacticalSkill == null || !tacticalSkill.IsReady)
            {
                return false;
            }

            foreach (KeyValuePair<HexCoord, HexTile> entry in session.Grid.Tiles)
            {
                if (tacticalSkill.CanExecute(session, null, entry.Key))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
