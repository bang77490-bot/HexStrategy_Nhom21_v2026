using System;
using System.Collections.Generic;
using HexStrategy.App.Audio;
using HexStrategy.App.Input;
using HexStrategy.App.View;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Interfaces;
using HexStrategy.Core.Rules;
using HexStrategy.Data;
using UnityEngine;

namespace HexStrategy.App.Bootstrap
{
    /// <summary>
    /// Thin Battle Adapter MonoBehaviour connecting IInputProvider, TurnManager, Views, and ISaveStorage.
    /// Zero combat formulas, pathfinding logic, or win/loss rules exist here; every rule query and mutation
    /// delegates directly to HexStrategy.Core services injected by GameBootstrap.
    /// </summary>
    public sealed class BattleController : MonoBehaviour
    {
        private IInputProvider _inputProvider;
        private UnityInputAdapter _unityInputAdapter;
        private TurnManager _turnManager;
        private RuleEngine _ruleEngine;
        private IPathfinder _pathfinder;
        private MoveValidator _moveValidator;
        private ISaveStorage _saveStorage;
        private BattleView _battleView;
        private HudView _hudView;
        private AudioController _audioController;

        private Func<int> _getUnlockedLevelIndex;
        private Func<int> _getCampaignScore;
        private Func<string> _getPlayerName;
        private Action _onQuickLoadRequested;
        private Action _onQuickSaveRequested;

        private string _selectedUnitId;
        private string _activeSkillId;
        private string _activeTacticalSkillId;
        private bool _isPaused;
        private bool _isInitialized;
        private bool _hasNotifiedFirstPlayerMove;

        public bool IsPaused => _isPaused;
        public string SelectedUnitId => _selectedUnitId;
        public string ActiveSkillId => _activeSkillId;
        public string ActiveTacticalSkillId => _activeTacticalSkillId;
        public TurnManager TurnManager => _turnManager;
        public event Action<string> OnDeploymentUnitSelected;
        public event Action<string> OnPlayerUnitSelected;
        public event Action<string, int, int, int> OnPlayerFirstMoveCompleted;
        private bool IsEnemyTurnPlaying => _battleView != null && _battleView.IsPlayingEnemyTurn;
        private bool IsBattleConcluded =>
            _turnManager != null &&
            (_turnManager.Session.CurrentPhase == TurnPhase.Victory ||
             _turnManager.Session.CurrentPhase == TurnPhase.Defeat);

        public void Initialize(
            IInputProvider inputProvider,
            TurnManager turnManager,
            RuleEngine ruleEngine,
            IPathfinder pathfinder,
            ISaveStorage saveStorage,
            BattleView battleView,
            HudView hudView,
            AudioController audioController,
            Func<int> getUnlockedLevelIndex,
            Func<int> getCampaignScore,
            Action onQuickLoadRequested,
            UnityInputAdapter unityInputAdapter = null,
            Action onQuickSaveRequested = null,
            MoveValidator moveValidator = null,
            Func<string> getPlayerName = null)
        {
            DetachInputEvents();

            _inputProvider = inputProvider ?? throw new ArgumentNullException(nameof(inputProvider));
            _turnManager = turnManager ?? throw new ArgumentNullException(nameof(turnManager));
            _ruleEngine = ruleEngine ?? throw new ArgumentNullException(nameof(ruleEngine));
            _pathfinder = pathfinder ?? throw new ArgumentNullException(nameof(pathfinder));
            _moveValidator = moveValidator ?? new MoveValidator(_pathfinder);
            _saveStorage = saveStorage ?? throw new ArgumentNullException(nameof(saveStorage));
            _battleView = battleView;
            _hudView = hudView;
            _audioController = audioController;
            _getUnlockedLevelIndex = getUnlockedLevelIndex;
            _getCampaignScore = getCampaignScore;
            _getPlayerName = getPlayerName;
            _onQuickLoadRequested = onQuickLoadRequested;
            _unityInputAdapter = unityInputAdapter;
            _onQuickSaveRequested = onQuickSaveRequested;

            _selectedUnitId = null;
            _activeSkillId = null;
            _activeTacticalSkillId = null;
            _isPaused = false;
            _isInitialized = true;
            _hasNotifiedFirstPlayerMove = false;

            AttachInputEvents();
            if (_unityInputAdapter != null)
            {
                _unityInputAdapter.SetBoardInputEnabled(true);
            }

            if (_turnManager.Session.CurrentPhase == TurnPhase.SquadPrep)
            {
                RefreshSelectionHighlights();
            }
        }

        public void Detach()
        {
            DetachInputEvents();
            _battleView?.ClearHighlights();
            _battleView?.SetPlaybackPaused(false);
            _audioController?.SetPausedDucking(false);
            _turnManager = null;
            _isInitialized = false;
            _hasNotifiedFirstPlayerMove = false;
            _selectedUnitId = null;
            _activeSkillId = null;
            _activeTacticalSkillId = null;
            _isPaused = false;
        }

        private void Update()
        {
            if (!_isInitialized)
            {
                return;
            }

            if (_unityInputAdapter != null)
            {
                _unityInputAdapter.PollUnityInputs(Time.deltaTime);
            }

            ProcessInputTick();
        }

        private void OnDestroy()
        {
            Detach();
        }

        public void ProcessInputTick()
        {
            if (!_isInitialized || _isPaused || IsEnemyTurnPlaying || (_hudView != null && _hudView.IsSaveLoadModalOpen))
            {
                return;
            }

            TurnPhase phase = _turnManager.Session.CurrentPhase;
            if (phase == TurnPhase.Victory || phase == TurnPhase.Defeat)
            {
                return;
            }

            while (_inputProvider.HasPendingCommand())
            {
                BattleCommand cmd = _inputProvider.PollNextCommand();
                ExecuteBattleCommand(cmd);

                TurnPhase updatedPhase = _turnManager.Session.CurrentPhase;
                if (updatedPhase == TurnPhase.Victory || updatedPhase == TurnPhase.Defeat)
                {
                    ClearSelection();
                    break;
                }
            }
        }

        public void TogglePause()
        {
            if (!_isInitialized)
            {
                return;
            }

            TurnPhase phase = _turnManager.Session.CurrentPhase;
            if (phase == TurnPhase.Victory || phase == TurnPhase.Defeat)
            {
                return;
            }

            SetPaused(!_isPaused);
        }

        public void SetPaused(bool paused)
        {
            _isPaused = paused;
            _battleView?.SetPlaybackPaused(paused);
            _audioController?.SetPausedDucking(paused);
            if (_unityInputAdapter != null)
            {
                _unityInputAdapter.SetBoardInputEnabled(!paused);
            }

            if (_hudView != null)
            {
                _hudView.SetPausedOverlay(paused);
            }
        }

        public bool TryCreatePendingSaveSnapshot(out BattleSnapshot snapshot, out string defaultSaveName)
        {
            snapshot = null;
            defaultSaveName = string.Empty;

            if (!_isInitialized || IsEnemyTurnPlaying)
            {
                if (IsEnemyTurnPlaying)
                {
                    _hudView?.ShowNotification("Vui lòng đợi lượt Địch (AI) kết thúc trước khi lưu trận.", isError: true);
                }

                return false;
            }

            try
            {
                int unlockedLevel = _getUnlockedLevelIndex != null ? _getUnlockedLevelIndex() : _turnManager.Session.LevelIndex;
                int campaignScore = _getCampaignScore != null ? _getCampaignScore() : 0;
                string playerName = _getPlayerName != null ? _getPlayerName() : CampaignProfile.DefaultPlayerName;
                snapshot = _turnManager.Session.CreateSnapshot(unlockedLevel, campaignScore, savedAtUtc: null, playerName: playerName);
                defaultSaveName = JsonSaveStorage.FormatDefaultSaveName(snapshot.LevelId, snapshot.CurrentRound);
                return true;
            }
            catch (InvalidMoveException ex)
            {
                Debug.LogWarning($"[BattleController] Save rejected: {ex.Message}");
                _audioController?.PlayErrorCue();
                _hudView?.ShowNotification(UserFacingErrorFormatter.FormatSaveError(ex), isError: true);
                return false;
            }
        }

        public bool SaveCurrentBattle()
        {
            if (!TryCreatePendingSaveSnapshot(out BattleSnapshot snapshot, out string defaultSaveName))
            {
                return false;
            }

            try
            {
                if (_saveStorage is ISaveSlotStorage slotStorage)
                {
                    int emptySlot = slotStorage.FindFirstEmptySlot();
                    if (emptySlot < 1)
                    {
                        _audioController?.PlayErrorCue();
                        _hudView?.ShowNotification("Cả 5 ô lưu đều đã đầy. Vui lòng chọn 1 tệp cũ để xóa trước khi lưu mới.", isError: true);
                        return false;
                    }

                    SaveSlotInfo saved = slotStorage.SaveBattleToSlot(emptySlot, snapshot, defaultSaveName);
                    _audioController?.PlayUiClick();
                    _hudView?.ShowNotification($"Đã lưu \"{saved.SaveName}\" vào Ô {saved.SlotIndex}/{slotStorage.MaxSaveSlots}!");
                    return true;
                }

                _saveStorage.SaveBattle(snapshot);
                _audioController?.PlayUiClick();
                _hudView?.ShowNotification("Đã lưu trạng thái trận đấu thành công!");
                return true;
            }
            catch (SaveCorruptedException ex)
            {
                Debug.LogError($"[BattleController] Save failed: {ex.Message}");
                _audioController?.PlayErrorCue();
                _hudView?.ShowNotification(UserFacingErrorFormatter.FormatSaveError(ex), isError: true);
                return false;
            }
        }

        public void RequestEndTurn()
        {
            if (!_isInitialized || _isPaused || IsEnemyTurnPlaying || IsBattleConcluded)
            {
                return;
            }

            _hudView?.HideSkillDetailTooltip();
            if (_turnManager.Session.CurrentPhase == TurnPhase.SquadPrep)
            {
                EnqueueOrExecute(BattleCommand.CreateConfirmDeployment());
                return;
            }

            EnqueueOrExecute(BattleCommand.CreateEndTurn());
        }

        public void RequestTacticalSkillSlot(int slotIndex)
        {
            if (!_isInitialized || _isPaused || IsEnemyTurnPlaying || IsBattleConcluded)
            {
                return;
            }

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

        public void RequestWaitSelectedUnit()
        {
            if (!_isInitialized || _isPaused || IsEnemyTurnPlaying || IsBattleConcluded)
            {
                return;
            }

            _hudView?.HideSkillDetailTooltip();
            if (string.IsNullOrEmpty(_selectedUnitId))
            {
                _hudView?.ShowNotification("Hãy chọn 1 đơn vị đồng minh trước khi dùng lệnh Chờ.");
                return;
            }

            EnqueueOrExecute(BattleCommand.CreateWait(_selectedUnitId));
        }

        public void RequestSkillSlot(int slotIndex)
        {
            if (!_isInitialized || _isPaused || IsEnemyTurnPlaying || IsBattleConcluded)
            {
                return;
            }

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

        public void CycleNextReadyPlayerUnit()
        {
            if (!_isInitialized || _isPaused || IsEnemyTurnPlaying || IsBattleConcluded)
            {
                return;
            }

            _hudView?.HideSkillDetailTooltip();
            IReadOnlyList<Unit> alivePlayers = _turnManager.Session.GetAliveUnits(Faction.Player);
            var readyUnits = new List<Unit>();
            for (int i = 0; i < alivePlayers.Count; i++)
            {
                if (!alivePlayers[i].HasActed)
                {
                    readyUnits.Add(alivePlayers[i]);
                }
            }

            if (readyUnits.Count == 0)
            {
                ClearSelection();
                return;
            }

            int currentIndex = readyUnits.FindIndex(u => string.Equals(u.Id, _selectedUnitId, StringComparison.Ordinal));
            Unit nextUnit = readyUnits[(currentIndex + 1) % readyUnits.Count];
            SelectUnit(nextUnit.Id);
        }

        private void ExecuteBattleCommand(BattleCommand cmd)
        {
            try
            {
                switch (cmd.CommandType)
                {
                    case BattleCommandType.Move:
                    {
                        Unit mover = _turnManager.Session.GetUnitById(cmd.ActorUnitId);
                        int mpBefore = mover != null ? mover.RemainingMovePoints : 0;
                        _turnManager.ExecutePlayerMove(cmd.ActorUnitId, cmd.TargetCoord.Value);
                        int mpAfter = mover != null ? mover.RemainingMovePoints : 0;
                        int mpSpent = Math.Max(0, mpBefore - mpAfter);
                        _activeSkillId = null;
                        RefreshSelectionHighlights();
                        if (!_hasNotifiedFirstPlayerMove && mover != null && mover.Faction == Faction.Player)
                        {
                            _hasNotifiedFirstPlayerMove = true;
                            OnPlayerFirstMoveCompleted?.Invoke(mover.Id, mpSpent, mpAfter, mover.GetEffectiveMovePoints());
                        }

                        break;
                    }

                    case BattleCommandType.Attack:
                        _turnManager.ExecutePlayerAttack(cmd.ActorUnitId, cmd.TargetUnitId);
                        ClearSelection();
                        break;

                    case BattleCommandType.UseSkill:
                        _turnManager.ExecutePlayerSkill(cmd.ActorUnitId, cmd.SkillId, cmd.TargetCoord.Value);
                        Unit afterSkillUnit = _turnManager.Session.GetUnitById(cmd.ActorUnitId);
                        if (afterSkillUnit != null &&
                            afterSkillUnit.IsAlive &&
                            !afterSkillUnit.HasActed &&
                            _turnManager.Session.CurrentPhase == TurnPhase.PlayerPhase)
                        {
                            _selectedUnitId = afterSkillUnit.Id;
                            _activeSkillId = null;
                            _activeTacticalSkillId = null;
                            _hudView?.ShowNotification(
                                $"{afterSkillUnit.Id} đã kích hoạt {cmd.SkillId} — Vẫn còn lượt đánh ngay trong lượt này!");
                            RefreshSelectionHighlights();
                        }
                        else
                        {
                            ClearSelection();
                        }
                        break;

                    case BattleCommandType.UseTacticalSkill:
                        _turnManager.ExecutePlayerTacticalSkill(cmd.SkillId, cmd.TargetCoord.Value);
                        _activeTacticalSkillId = null;
                        _hudView?.RefreshTacticalSkillButtons(_turnManager.Session, null);
                        ClearSelection();
                        break;

                    case BattleCommandType.RepositionDeployment:
                        _turnManager.RepositionDeploymentUnit(cmd.ActorUnitId, cmd.TargetCoord.Value);
                        _selectedUnitId = null;
                        RefreshSelectionHighlights();
                        break;

                    case BattleCommandType.ConfirmDeployment:
                        _turnManager.ConfirmDeployment();
                        ClearSelection();
                        break;

                    case BattleCommandType.Wait:
                        _turnManager.ExecutePlayerWait(cmd.ActorUnitId);
                        ClearSelection();
                        break;

                    case BattleCommandType.EndTurn:
                        ClearSelection();
                        _turnManager.EndPlayerTurn();
                        break;
                }
            }
            catch (InvalidMoveException ex)
            {
                Debug.LogWarning($"[BattleController] Invalid move rejected by Core: {ex.Message}");
                _audioController?.PlayErrorCue();
                _hudView?.ShowNotification(UserFacingErrorFormatter.FormatInvalidMoveError(ex), isError: true);
            }
            catch (GameException ex)
            {
                Debug.LogError($"[BattleController] Domain error: {ex.Message}");
                _audioController?.PlayErrorCue();
                _hudView?.ShowNotification(UserFacingErrorFormatter.FormatGeneralDomainError(ex), isError: true);
            }
        }

        private void HandleHexClicked(HexCoord clickedCoord)
        {
            if (!_isInitialized || _isPaused || IsEnemyTurnPlaying)
            {
                return;
            }

            BattleSession session = _turnManager.Session;
            if (!session.Grid.IsInBounds(clickedCoord))
            {
                return;
            }

            // Pre-battle deployment phase: allow selecting & repositioning friendly units within the first 2 rows only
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
                EnqueueOrExecute(BattleCommand.CreateTacticalSkill(_activeTacticalSkillId, clickedCoord));
                return;
            }

            HexTile clickedTile = session.Grid.GetTile(clickedCoord);
            Unit occupant = clickedTile.Occupant;

            if (!string.IsNullOrEmpty(_selectedUnitId))
            {
                Unit selected = session.GetUnitById(_selectedUnitId);
                if (selected != null && selected.IsAlive && !selected.HasActed)
                {
                    if (!string.IsNullOrEmpty(_activeSkillId))
                    {
                        ISkill skill = selected.GetSkillById(_activeSkillId);
                        if (skill != null && skill.CanExecute(session, selected, clickedCoord))
                        {
                            EnqueueOrExecute(BattleCommand.CreateSkill(selected.Id, skill.SkillId, clickedCoord));
                            return;
                        }
                    }
                    else if (occupant != null && occupant.IsAlive && occupant.Faction == Faction.Enemy)
                    {
                        EnqueueOrExecute(BattleCommand.CreateAttack(selected.Id, occupant.Id));
                        return;
                    }
                    else if (occupant == null && clickedTile.HasAliveDefenseStructure)
                    {
                        _selectedUnitId = null;
                        _activeSkillId = null;
                        _battleView?.ClearHighlights();
                        _hudView?.HideCombatPreview();
                        _hudView?.ShowDefenseStructureInfo(clickedTile.DefenseStructure, clickedTile);
                        _audioController?.PlayUiClick();
                        return;
                    }
                    else if (occupant == null)
                    {
                        MovePreview movePreview = _moveValidator.EvaluateMove(session, selected, clickedCoord);
                        if (movePreview.CanMove)
                        {
                            EnqueueOrExecute(BattleCommand.CreateMove(selected.Id, clickedCoord));
                            return;
                        }

                        if (movePreview.BlockReason != MoveBlockReason.SameTile &&
                            movePreview.BlockReason != MoveBlockReason.OutOfBounds)
                        {
                            _audioController?.PlayErrorCue();
                            _battleView?.FlashRejectedMoveTile(clickedCoord);
                            _hudView?.ShowNotification(
                                UserFacingErrorFormatter.FormatMoveBlockedReason(movePreview),
                                isError: true);
                            return;
                        }
                    }
                }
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

        private void HandleHexHovered(HexCoord? hoveredCoord)
        {
            _battleView?.ClearHoverPathPreview();

            if (!_isInitialized || _isPaused || IsEnemyTurnPlaying || !hoveredCoord.HasValue)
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
                ISkill tacticalSkill = session.GetPlayerTacticalSkillById(_activeTacticalSkillId);
                if (tacticalSkill != null && tacticalSkill.CanExecute(session, null, coord))
                {
                    _battleView?.ShowHoverSkillArea(
                        CollectSkillPreviewCoords(session, casterPos: coord, targetCoord: coord, tacticalSkill.SkillType),
                        TileHighlightKind.SkillAreaPreview);
                    SkillPreview preview = tacticalSkill.PreviewEffect(session, null, coord, coord);
                    _hudView?.ShowSkillPreview(preview, tacticalSkill.SkillId);
                    return;
                }

                _hudView?.HideCombatPreview();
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
                ISkill skill = selected.GetSkillById(_activeSkillId);
                if (skill != null && skill.CanExecute(session, selected, coord))
                {
                    _battleView?.ShowHoverSkillArea(
                        CollectSkillPreviewCoords(session, casterPos: selected.Position, targetCoord: coord, skill.SkillType),
                        TileHighlightKind.SkillAreaPreview);
                    SkillPreview skillPreview = skill.PreviewEffect(session, selected, selected.Position, coord);
                    _hudView?.ShowSkillPreview(skillPreview, skill.SkillId);
                    return;
                }

                _hudView?.HideCombatPreview();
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

            if (hoveredUnit == null && hoveredTile.HasAliveDefenseStructure)
            {
                _hudView?.ShowTerrainPreview(hoveredTile, null);
                return;
            }

            if (hoveredUnit == null)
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
                return;
            }

            _hudView?.ShowTerrainPreview(hoveredTile, hoveredUnit);
        }

        private void HandleCancelRequested()
        {
            if (_hudView != null && _hudView.ConsumeSkillDetailTooltipOnCancel())
            {
                _audioController?.PlayUiClick();
                return;
            }

            if (!string.IsNullOrEmpty(_activeTacticalSkillId))
            {
                _activeTacticalSkillId = null;
                _audioController?.PlayUiClick();
                _hudView?.RefreshTacticalSkillButtons(_turnManager?.Session, null);
                RefreshSelectionHighlights();
                return;
            }

            if (!string.IsNullOrEmpty(_activeSkillId))
            {
                _activeSkillId = null;
                _audioController?.PlayUiClick();
                RefreshSelectionHighlights();
                return;
            }

            if (!string.IsNullOrEmpty(_selectedUnitId))
            {
                _audioController?.PlayUiClick();
            }

            ClearSelection();
        }

        private void HandlePauseHotkey()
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

            if (!string.IsNullOrEmpty(_activeTacticalSkillId))
            {
                _activeTacticalSkillId = null;
                _audioController?.PlayUiClick();
                _hudView?.RefreshTacticalSkillButtons(_turnManager?.Session, null);
                RefreshSelectionHighlights();
                return;
            }

            if (!string.IsNullOrEmpty(_activeSkillId))
            {
                _activeSkillId = null;
                _audioController?.PlayUiClick();
                RefreshSelectionHighlights();
                return;
            }

            _audioController?.PlayUiClick();
            TogglePause();
        }

        private void HandleQuickSaveHotkey()
        {
            if (_onQuickSaveRequested != null)
            {
                _onQuickSaveRequested.Invoke();
                return;
            }

            SaveCurrentBattle();
        }

        private void HandleQuickLoadHotkey()
        {
            _onQuickLoadRequested?.Invoke();
        }

        private void HandleToggleHelpHotkey()
        {
            _hudView?.ToggleHelpReference();
        }

        private void SelectUnit(string unitId)
        {
            _selectedUnitId = unitId;
            _activeSkillId = null;
            RefreshSelectionHighlights();
            if (_turnManager != null && _turnManager.Session.CurrentPhase == TurnPhase.SquadPrep)
            {
                OnDeploymentUnitSelected?.Invoke(unitId);
            }
            else if (_turnManager != null && _turnManager.Session.CurrentPhase == TurnPhase.PlayerPhase)
            {
                OnPlayerUnitSelected?.Invoke(unitId);
            }
        }

        private void ClearSelection()
        {
            _selectedUnitId = null;
            _activeSkillId = null;
            _activeTacticalSkillId = null;
            _battleView?.ClearHighlights();
            _hudView?.HideCombatPreview();
            _hudView?.ShowSelectedUnit(null, TerrainType.Plain);
            _hudView?.RefreshTacticalSkillButtons(_turnManager?.Session, null);
            if (_turnManager != null && _turnManager.Session.CurrentPhase == TurnPhase.SquadPrep)
            {
                RefreshSelectionHighlights();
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

            EnqueueOrExecute(BattleCommand.CreateRepositionDeployment(_selectedUnitId, clickedCoord));
        }

        private void RefreshSelectionHighlights()
        {
            if (_battleView == null)
            {
                return;
            }

            _battleView.ClearHighlights();
            BattleSession session = _turnManager.Session;

            if (session.CurrentPhase == TurnPhase.SquadPrep)
            {
                foreach (KeyValuePair<HexCoord, HexTile> entry in session.Grid.Tiles)
                {
                    if (session.Grid.IsInPlayerDeploymentZone(entry.Key) && entry.Value.IsPassable)
                    {
                        _battleView.SetTileHighlight(entry.Key, TileHighlightKind.Deployment);
                    }
                }

                if (!string.IsNullOrEmpty(_selectedUnitId))
                {
                    Unit deploySelected = session.GetUnitById(_selectedUnitId);
                    if (deploySelected != null && deploySelected.IsAlive)
                    {
                        _battleView.SetTileHighlight(deploySelected.Position, TileHighlightKind.Selected);
                        _hudView?.ShowSelectedUnit(deploySelected, session.Grid.GetTile(deploySelected.Position).TerrainType);
                    }
                }

                return;
            }

            if (!string.IsNullOrEmpty(_activeTacticalSkillId))
            {
                ISkill tacticalSkill = session.GetPlayerTacticalSkillById(_activeTacticalSkillId);
                if (tacticalSkill != null && tacticalSkill.IsReady)
                {
                    foreach (KeyValuePair<HexCoord, HexTile> entry in session.Grid.Tiles)
                    {
                        if (tacticalSkill.CanExecute(session, null, entry.Key))
                        {
                            _battleView.SetTileHighlight(entry.Key, TileHighlightKind.Skill);
                        }
                    }
                }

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
                ISkill skill = selected.GetSkillById(_activeSkillId);
                if (skill != null && skill.IsReady)
                {
                    foreach (KeyValuePair<HexCoord, HexTile> entry in session.Grid.Tiles)
                    {
                        if (skill.CanExecute(session, selected, entry.Key))
                        {
                            _battleView.SetTileHighlight(entry.Key, TileHighlightKind.Skill);
                        }
                    }
                }

                return;
            }

            if (selected.CanMoveMore)
            {
                IReadOnlyDictionary<HexCoord, int> reachable = _pathfinder.GetReachableTiles(session.Grid, selected);
                _battleView.SetMoveReachableTiles(reachable);
            }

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

        private void EnqueueOrExecute(BattleCommand command)
        {
            if (_unityInputAdapter != null)
            {
                _unityInputAdapter.EnqueueCommand(command);
            }
            else
            {
                ExecuteBattleCommand(command);
            }
        }

        private void AttachInputEvents()
        {
            if (_unityInputAdapter == null)
            {
                return;
            }

            _unityInputAdapter.OnHexClicked += HandleHexClicked;
            _unityInputAdapter.OnHexHovered += HandleHexHovered;
            _unityInputAdapter.OnCancelRequested += HandleCancelRequested;
            _unityInputAdapter.OnSkillSlotHotkeyPressed += RequestSkillSlot;
            _unityInputAdapter.OnTacticalSkillHotkeyPressed += RequestTacticalSkillSlot;
            _unityInputAdapter.OnWaitHotkeyPressed += RequestWaitSelectedUnit;
            _unityInputAdapter.OnCycleUnitHotkeyPressed += CycleNextReadyPlayerUnit;
            _unityInputAdapter.OnEndTurnHotkeyPressed += RequestEndTurn;
            _unityInputAdapter.OnPauseHotkeyPressed += HandlePauseHotkey;
            _unityInputAdapter.OnQuickSaveHotkeyPressed += HandleQuickSaveHotkey;
            _unityInputAdapter.OnQuickLoadHotkeyPressed += HandleQuickLoadHotkey;
            _unityInputAdapter.OnToggleHelpHotkeyPressed += HandleToggleHelpHotkey;
        }

        private void DetachInputEvents()
        {
            if (_unityInputAdapter == null)
            {
                return;
            }

            _unityInputAdapter.OnHexClicked -= HandleHexClicked;
            _unityInputAdapter.OnHexHovered -= HandleHexHovered;
            _unityInputAdapter.OnCancelRequested -= HandleCancelRequested;
            _unityInputAdapter.OnSkillSlotHotkeyPressed -= RequestSkillSlot;
            _unityInputAdapter.OnTacticalSkillHotkeyPressed -= RequestTacticalSkillSlot;
            _unityInputAdapter.OnWaitHotkeyPressed -= RequestWaitSelectedUnit;
            _unityInputAdapter.OnCycleUnitHotkeyPressed -= CycleNextReadyPlayerUnit;
            _unityInputAdapter.OnEndTurnHotkeyPressed -= RequestEndTurn;
            _unityInputAdapter.OnPauseHotkeyPressed -= HandlePauseHotkey;
            _unityInputAdapter.OnQuickSaveHotkeyPressed -= HandleQuickSaveHotkey;
            _unityInputAdapter.OnQuickLoadHotkeyPressed -= HandleQuickLoadHotkey;
            _unityInputAdapter.OnToggleHelpHotkeyPressed -= HandleToggleHelpHotkey;
        }
    }
}
