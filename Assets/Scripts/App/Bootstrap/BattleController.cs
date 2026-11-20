using System;
using System.Collections.Generic;
using HexStrategy.App.Audio;
using HexStrategy.App.Input;
using HexStrategy.App.View;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Interfaces;
using HexStrategy.Core.Rules;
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
        private ISaveStorage _saveStorage;
        private BattleView _battleView;
        private HudView _hudView;
        private AudioController _audioController;

        private Func<int> _getUnlockedLevelIndex;
        private Func<int> _getCampaignScore;
        private Action _onQuickLoadRequested;

        private string _selectedUnitId;
        private string _activeSkillId;
        private bool _isPaused;
        private bool _isInitialized;

        public bool IsPaused => _isPaused;
        public string SelectedUnitId => _selectedUnitId;
        public string ActiveSkillId => _activeSkillId;
        public TurnManager TurnManager => _turnManager;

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
            UnityInputAdapter unityInputAdapter = null)
        {
            DetachInputEvents();

            _inputProvider = inputProvider ?? throw new ArgumentNullException(nameof(inputProvider));
            _turnManager = turnManager ?? throw new ArgumentNullException(nameof(turnManager));
            _ruleEngine = ruleEngine ?? throw new ArgumentNullException(nameof(ruleEngine));
            _pathfinder = pathfinder ?? throw new ArgumentNullException(nameof(pathfinder));
            _saveStorage = saveStorage ?? throw new ArgumentNullException(nameof(saveStorage));
            _battleView = battleView;
            _hudView = hudView;
            _audioController = audioController;
            _getUnlockedLevelIndex = getUnlockedLevelIndex;
            _getCampaignScore = getCampaignScore;
            _onQuickLoadRequested = onQuickLoadRequested;
            _unityInputAdapter = unityInputAdapter;

            _selectedUnitId = null;
            _activeSkillId = null;
            _isPaused = false;
            _isInitialized = true;

            AttachInputEvents();
            if (_unityInputAdapter != null)
            {
                _unityInputAdapter.SetBoardInputEnabled(true);
            }
        }

        public void Detach()
        {
            DetachInputEvents();
            _isInitialized = false;
            _selectedUnitId = null;
            _activeSkillId = null;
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
            if (!_isInitialized || _isPaused)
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
            if (_unityInputAdapter != null)
            {
                _unityInputAdapter.SetBoardInputEnabled(!paused);
            }

            if (_hudView != null)
            {
                _hudView.SetPausedOverlay(paused);
            }
        }

        public bool SaveCurrentBattle()
        {
            if (!_isInitialized)
            {
                return false;
            }

            try
            {
                int unlockedLevel = _getUnlockedLevelIndex != null ? _getUnlockedLevelIndex() : _turnManager.Session.LevelIndex;
                int campaignScore = _getCampaignScore != null ? _getCampaignScore() : 0;
                BattleSnapshot snapshot = _turnManager.Session.CreateSnapshot(unlockedLevel, campaignScore);
                _saveStorage.SaveBattle(snapshot);

                _audioController?.PlayUiClick();
                _hudView?.ShowNotification("Đã lưu trạng thái trận đấu thành công!");
                return true;
            }
            catch (InvalidMoveException ex)
            {
                Debug.LogWarning($"[BattleController] Save rejected: {ex.Message}");
                _audioController?.PlayErrorCue();
                _hudView?.ShowNotification("Chỉ có thể lưu trận đấu trong lượt của Người chơi.", isError: true);
                return false;
            }
            catch (SaveCorruptedException ex)
            {
                Debug.LogError($"[BattleController] Save failed: {ex.Message}");
                _audioController?.PlayErrorCue();
                _hudView?.ShowNotification($"Lỗi lưu tệp trận đấu: {ex.Message}", isError: true);
                return false;
            }
        }

        public void RequestEndTurn()
        {
            if (!_isInitialized || _isPaused)
            {
                return;
            }

            EnqueueOrExecute(BattleCommand.CreateEndTurn());
        }

        public void RequestWaitSelectedUnit()
        {
            if (!_isInitialized || _isPaused || string.IsNullOrEmpty(_selectedUnitId))
            {
                return;
            }

            EnqueueOrExecute(BattleCommand.CreateWait(_selectedUnitId));
        }

        public void RequestSkillSlot(int slotIndex)
        {
            if (!_isInitialized || _isPaused || string.IsNullOrEmpty(_selectedUnitId))
            {
                return;
            }

            Unit unit = _turnManager.Session.GetUnitById(_selectedUnitId);
            if (unit == null || !unit.IsAlive || unit.HasActed)
            {
                return;
            }

            if (slotIndex < 0 || slotIndex >= unit.Skills.Count)
            {
                return;
            }

            ISkill skill = unit.Skills[slotIndex];
            if (!skill.IsReady)
            {
                _audioController?.PlayErrorCue();
                _hudView?.ShowNotification(
                    $"Kỹ năng {skill.SkillId} đang hồi chiêu ({skill.CurrentCooldown} lượt).",
                    isError: true);
                return;
            }

            _activeSkillId = string.Equals(_activeSkillId, skill.SkillId, StringComparison.Ordinal)
                ? null
                : skill.SkillId;
            _audioController?.PlayUiClick();
            RefreshSelectionHighlights();
        }

        public void CycleNextReadyPlayerUnit()
        {
            if (!_isInitialized || _isPaused)
            {
                return;
            }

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
                        _turnManager.ExecutePlayerMove(cmd.ActorUnitId, cmd.TargetCoord.Value);
                        _activeSkillId = null;
                        RefreshSelectionHighlights();
                        break;

                    case BattleCommandType.Attack:
                        _turnManager.ExecutePlayerAttack(cmd.ActorUnitId, cmd.TargetUnitId);
                        ClearSelection();
                        break;

                    case BattleCommandType.UseSkill:
                        _turnManager.ExecutePlayerSkill(cmd.ActorUnitId, cmd.SkillId, cmd.TargetCoord.Value);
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
                _hudView?.ShowNotification(ex.Message, isError: true);
            }
            catch (GameException ex)
            {
                Debug.LogError($"[BattleController] Domain error: {ex.Message}");
                _audioController?.PlayErrorCue();
                _hudView?.ShowNotification($"Lỗi hệ thống: {ex.Message}", isError: true);
            }
        }

        private void HandleHexClicked(HexCoord clickedCoord)
        {
            if (!_isInitialized || _isPaused)
            {
                return;
            }

            BattleSession session = _turnManager.Session;
            if (session.CurrentPhase != TurnPhase.PlayerPhase || !session.Grid.IsInBounds(clickedCoord))
            {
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
                    else if (occupant == null && !selected.HasMoved)
                    {
                        IReadOnlyDictionary<HexCoord, int> reachable = _pathfinder.GetReachableTiles(session.Grid, selected);
                        if (reachable.ContainsKey(clickedCoord))
                        {
                            EnqueueOrExecute(BattleCommand.CreateMove(selected.Id, clickedCoord));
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
            else
            {
                ClearSelection();
            }
        }

        private void HandleHexHovered(HexCoord? hoveredCoord)
        {
            if (!_isInitialized || _isPaused || !hoveredCoord.HasValue)
            {
                _hudView?.HideCombatPreview();
                return;
            }

            BattleSession session = _turnManager.Session;
            if (session.CurrentPhase != TurnPhase.PlayerPhase ||
                string.IsNullOrEmpty(_selectedUnitId) ||
                !session.Grid.IsInBounds(hoveredCoord.Value))
            {
                _hudView?.HideCombatPreview();
                return;
            }

            Unit selected = session.GetUnitById(_selectedUnitId);
            if (selected == null || !selected.IsAlive || selected.HasActed)
            {
                _hudView?.HideCombatPreview();
                return;
            }

            HexCoord coord = hoveredCoord.Value;
            if (!string.IsNullOrEmpty(_activeSkillId))
            {
                ISkill skill = selected.GetSkillById(_activeSkillId);
                if (skill != null && skill.CanExecute(session, selected, coord))
                {
                    SkillPreview skillPreview = skill.PreviewEffect(session, selected, selected.Position, coord);
                    _hudView?.ShowSkillPreview(skillPreview, skill.SkillId);
                    return;
                }

                _hudView?.HideCombatPreview();
                return;
            }

            Unit hoveredUnit = session.Grid.GetTile(coord).Occupant;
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
            }

            _hudView?.HideCombatPreview();
        }

        private void HandleCancelRequested()
        {
            if (!string.IsNullOrEmpty(_activeSkillId))
            {
                _activeSkillId = null;
                RefreshSelectionHighlights();
                return;
            }

            ClearSelection();
        }

        private void HandlePauseHotkey()
        {
            if (!string.IsNullOrEmpty(_activeSkillId))
            {
                _activeSkillId = null;
                RefreshSelectionHighlights();
                return;
            }

            TogglePause();
        }

        private void HandleQuickSaveHotkey()
        {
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
        }

        private void ClearSelection()
        {
            _selectedUnitId = null;
            _activeSkillId = null;
            _battleView?.ClearHighlights();
            _hudView?.HideCombatPreview();
            _hudView?.ShowSelectedUnit(null, TerrainType.Plain);
        }

        private void RefreshSelectionHighlights()
        {
            if (_battleView == null)
            {
                return;
            }

            _battleView.ClearHighlights();
            if (string.IsNullOrEmpty(_selectedUnitId))
            {
                return;
            }

            BattleSession session = _turnManager.Session;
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

            if (!selected.HasMoved)
            {
                IReadOnlyDictionary<HexCoord, int> reachable = _pathfinder.GetReachableTiles(session.Grid, selected);
                foreach (KeyValuePair<HexCoord, int> pair in reachable)
                {
                    _battleView.SetTileHighlight(pair.Key, TileHighlightKind.Move);
                }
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
