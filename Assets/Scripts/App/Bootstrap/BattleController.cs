using System;
using HexStrategy.App.Audio;
using HexStrategy.App.Input;
using HexStrategy.App.View;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Interfaces;
using HexStrategy.Core.Rules;
using UnityEngine;

namespace HexStrategy.App.Bootstrap
{
    /// <summary>
    /// Thin Battle Adapter MonoBehaviour coordinating BattleCommandDispatcher, BattleInputRouter,
    /// TutorialFlowCoordinator, IInputProvider, TurnManager, Views, and ISaveStorage.
    /// Zero combat formulas, pathfinding logic, or win/loss rules exist here; every rule query and mutation
    /// delegates directly to HexStrategy.Core services injected by GameBootstrap.
    /// </summary>
    public sealed class BattleController : MonoBehaviour
    {
        private IInputProvider _inputProvider;
        private UnityInputAdapter _unityInputAdapter;
        private TurnManager _turnManager;
        private BattleView _battleView;
        private HudView _hudView;
        private AudioController _audioController;
        private BattleCommandDispatcher _commandDispatcher;
        private BattleInputRouter _inputRouter;
        private TutorialFlowCoordinator _tutorialFlow;

        private Action _onQuickLoadRequested;
        private Action _onQuickSaveRequested;

        private bool _isPaused;
        private bool _isInitialized;
        private bool _hasNotifiedFirstPlayerMove;

        public bool IsPaused => _isPaused;
        public string SelectedUnitId => _inputRouter != null ? _inputRouter.SelectedUnitId : null;
        public string ActiveSkillId => _inputRouter != null ? _inputRouter.ActiveSkillId : null;
        public string ActiveTacticalSkillId => _inputRouter != null ? _inputRouter.ActiveTacticalSkillId : null;
        public TurnManager TurnManager => _turnManager;

        public event Action<string> OnDeploymentUnitSelected;
        public event Action<string> OnPlayerUnitSelected;
        public event Action<string, int, int, int> OnPlayerFirstMoveCompleted;

        private bool IsEnemyTurnPlaying => _battleView != null && _battleView.IsPlayingEnemyTurn;
        private bool IsBattleConcluded =>
            _turnManager != null &&
            (_turnManager.Session.CurrentPhase == TurnPhase.Victory ||
             _turnManager.Session.CurrentPhase == TurnPhase.Defeat);
        private bool IsBoardInteractionBlocked => !_isInitialized || _isPaused || IsEnemyTurnPlaying;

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
            Func<string> getPlayerName = null,
            TutorialFlowCoordinator tutorialFlow = null)
        {
            DetachRouterAndInputEvents();

            _inputProvider = inputProvider ?? throw new ArgumentNullException(nameof(inputProvider));
            _turnManager = turnManager ?? throw new ArgumentNullException(nameof(turnManager));
            if (ruleEngine == null) throw new ArgumentNullException(nameof(ruleEngine));
            if (pathfinder == null) throw new ArgumentNullException(nameof(pathfinder));
            if (saveStorage == null) throw new ArgumentNullException(nameof(saveStorage));

            MoveValidator resolvedValidator = moveValidator ?? new MoveValidator(pathfinder);
            _battleView = battleView;
            _hudView = hudView;
            _audioController = audioController;
            _unityInputAdapter = unityInputAdapter;
            _onQuickLoadRequested = onQuickLoadRequested;
            _onQuickSaveRequested = onQuickSaveRequested;
            _tutorialFlow = tutorialFlow;

            _commandDispatcher = new BattleCommandDispatcher(
                _inputProvider,
                _turnManager,
                saveStorage,
                _hudView,
                _audioController,
                _unityInputAdapter,
                getUnlockedLevelIndex,
                getCampaignScore,
                getPlayerName);

            _inputRouter = new BattleInputRouter(
                _turnManager,
                ruleEngine,
                pathfinder,
                resolvedValidator,
                _battleView,
                _hudView,
                _audioController,
                EnqueueOrExecuteCommand,
                TogglePause);

            _isPaused = false;
            _isInitialized = true;
            _hasNotifiedFirstPlayerMove = false;
            _tutorialFlow?.ResetBattleMoveTracking();

            AttachRouterAndInputEvents();
            if (_unityInputAdapter != null)
            {
                _unityInputAdapter.SetBoardInputEnabled(true);
            }

            if (_turnManager.Session.CurrentPhase == TurnPhase.SquadPrep)
            {
                _inputRouter.RefreshSelectionHighlights();
            }
        }

        public void Detach()
        {
            DetachRouterAndInputEvents();
            _battleView?.ClearHighlights();
            _battleView?.SetPlaybackPaused(false);
            _audioController?.SetPausedDucking(false);
            _commandDispatcher = null;
            _inputRouter = null;
            _tutorialFlow = null;
            _turnManager = null;
            _isInitialized = false;
            _hasNotifiedFirstPlayerMove = false;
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

            _commandDispatcher?.PollAndDispatch(HandleCommandExecuted);
        }

        public void TogglePause()
        {
            if (!_isInitialized || IsBattleConcluded)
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
            if (!_isInitialized || _commandDispatcher == null)
            {
                snapshot = null;
                defaultSaveName = string.Empty;
                return false;
            }

            return _commandDispatcher.TryCreatePendingSaveSnapshot(IsEnemyTurnPlaying, out snapshot, out defaultSaveName);
        }

        public bool SaveCurrentBattle()
        {
            return _isInitialized && _commandDispatcher != null && _commandDispatcher.SaveCurrentBattle(IsEnemyTurnPlaying);
        }

        public void RequestEndTurn()
        {
            if (!_isInitialized || _isPaused || IsEnemyTurnPlaying || IsBattleConcluded)
            {
                return;
            }

            _hudView?.HideSkillDetailTooltip();
            BattleCommand cmd = _turnManager.Session.CurrentPhase == TurnPhase.SquadPrep
                ? BattleCommand.CreateConfirmDeployment()
                : BattleCommand.CreateEndTurn();
            EnqueueOrExecuteCommand(cmd);
        }

        public void RequestTacticalSkillSlot(int slotIndex)
        {
            if (!_isInitialized || _isPaused || IsEnemyTurnPlaying || IsBattleConcluded)
            {
                return;
            }

            _inputRouter?.RequestTacticalSkillSlot(slotIndex);
        }

        public void RequestWaitSelectedUnit()
        {
            if (!_isInitialized || _isPaused || IsEnemyTurnPlaying || IsBattleConcluded)
            {
                return;
            }

            _hudView?.HideSkillDetailTooltip();
            string selectedId = SelectedUnitId;
            if (string.IsNullOrEmpty(selectedId))
            {
                _hudView?.ShowNotification("Hãy chọn 1 đơn vị đồng minh trước khi dùng lệnh Chờ.");
                return;
            }

            EnqueueOrExecuteCommand(BattleCommand.CreateWait(selectedId));
        }

        public void RequestSkillSlot(int slotIndex)
        {
            if (!_isInitialized || _isPaused || IsEnemyTurnPlaying || IsBattleConcluded)
            {
                return;
            }

            _inputRouter?.RequestSkillSlot(slotIndex);
        }

        public void CycleNextReadyPlayerUnit()
        {
            if (!_isInitialized || _isPaused || IsEnemyTurnPlaying || IsBattleConcluded || _commandDispatcher == null)
            {
                return;
            }

            _hudView?.HideSkillDetailTooltip();
            Unit nextUnit = _commandDispatcher.FindNextReadyPlayerUnit(SelectedUnitId);
            if (nextUnit == null)
            {
                _inputRouter?.ClearSelection();
                return;
            }

            _inputRouter?.SelectUnit(nextUnit.Id);
        }

        private void EnqueueOrExecuteCommand(BattleCommand command)
        {
            _commandDispatcher?.EnqueueOrExecute(command, HandleCommandExecuted);
        }

        private void HandleCommandExecuted(CommandDispatchResult result)
        {
            if (!result.Executed)
            {
                return;
            }

            _inputRouter?.ApplyCommandResult(result);

            if (!_hasNotifiedFirstPlayerMove && result.HasPlayerMoved)
            {
                _hasNotifiedFirstPlayerMove = true;
                _tutorialFlow?.NotifyPlayerFirstMoveCompleted(
                    result.MovedPlayerUnitId,
                    result.MpSpent,
                    result.RemainingMp,
                    result.MaxMp);
                OnPlayerFirstMoveCompleted?.Invoke(
                    result.MovedPlayerUnitId,
                    result.MpSpent,
                    result.RemainingMp,
                    result.MaxMp);
            }
        }

        private void HandleHexClickedFromAdapter(HexCoord clickedCoord)
        {
            _inputRouter?.HandleHexClicked(clickedCoord, IsBoardInteractionBlocked);
        }

        private void HandleHexHoveredFromAdapter(HexCoord? hoveredCoord)
        {
            _inputRouter?.HandleHexHovered(hoveredCoord, IsBoardInteractionBlocked);
        }

        private void HandleCancelRequestedFromAdapter()
        {
            _inputRouter?.HandleCancelRequested();
        }

        private void HandlePauseHotkeyFromAdapter()
        {
            _inputRouter?.HandlePauseHotkey();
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

        private void HandleRouterDeploymentUnitSelected(string unitId)
        {
            _tutorialFlow?.NotifyDeploymentUnitSelected();
            OnDeploymentUnitSelected?.Invoke(unitId);
        }

        private void HandleRouterPlayerUnitSelected(string unitId)
        {
            _tutorialFlow?.NotifyPlayerUnitSelected();
            OnPlayerUnitSelected?.Invoke(unitId);
        }

        private void AttachRouterAndInputEvents()
        {
            if (_inputRouter != null)
            {
                _inputRouter.OnDeploymentUnitSelected += HandleRouterDeploymentUnitSelected;
                _inputRouter.OnPlayerUnitSelected += HandleRouterPlayerUnitSelected;
            }

            if (_unityInputAdapter == null)
            {
                return;
            }

            _unityInputAdapter.OnHexClicked += HandleHexClickedFromAdapter;
            _unityInputAdapter.OnHexHovered += HandleHexHoveredFromAdapter;
            _unityInputAdapter.OnCancelRequested += HandleCancelRequestedFromAdapter;
            _unityInputAdapter.OnSkillSlotHotkeyPressed += RequestSkillSlot;
            _unityInputAdapter.OnTacticalSkillHotkeyPressed += RequestTacticalSkillSlot;
            _unityInputAdapter.OnWaitHotkeyPressed += RequestWaitSelectedUnit;
            _unityInputAdapter.OnCycleUnitHotkeyPressed += CycleNextReadyPlayerUnit;
            _unityInputAdapter.OnEndTurnHotkeyPressed += RequestEndTurn;
            _unityInputAdapter.OnPauseHotkeyPressed += HandlePauseHotkeyFromAdapter;
            _unityInputAdapter.OnQuickSaveHotkeyPressed += HandleQuickSaveHotkey;
            _unityInputAdapter.OnQuickLoadHotkeyPressed += HandleQuickLoadHotkey;
            _unityInputAdapter.OnToggleHelpHotkeyPressed += HandleToggleHelpHotkey;
        }

        private void DetachRouterAndInputEvents()
        {
            if (_inputRouter != null)
            {
                _inputRouter.OnDeploymentUnitSelected -= HandleRouterDeploymentUnitSelected;
                _inputRouter.OnPlayerUnitSelected -= HandleRouterPlayerUnitSelected;
            }

            if (_unityInputAdapter == null)
            {
                return;
            }

            _unityInputAdapter.OnHexClicked -= HandleHexClickedFromAdapter;
            _unityInputAdapter.OnHexHovered -= HandleHexHoveredFromAdapter;
            _unityInputAdapter.OnCancelRequested -= HandleCancelRequestedFromAdapter;
            _unityInputAdapter.OnSkillSlotHotkeyPressed -= RequestSkillSlot;
            _unityInputAdapter.OnTacticalSkillHotkeyPressed -= RequestTacticalSkillSlot;
            _unityInputAdapter.OnWaitHotkeyPressed -= RequestWaitSelectedUnit;
            _unityInputAdapter.OnCycleUnitHotkeyPressed -= CycleNextReadyPlayerUnit;
            _unityInputAdapter.OnEndTurnHotkeyPressed -= RequestEndTurn;
            _unityInputAdapter.OnPauseHotkeyPressed -= HandlePauseHotkeyFromAdapter;
            _unityInputAdapter.OnQuickSaveHotkeyPressed -= HandleQuickSaveHotkey;
            _unityInputAdapter.OnQuickLoadHotkeyPressed -= HandleQuickLoadHotkey;
            _unityInputAdapter.OnToggleHelpHotkeyPressed -= HandleToggleHelpHotkey;
        }
    }
}
