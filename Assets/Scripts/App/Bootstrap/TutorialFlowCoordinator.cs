using System;
using HexStrategy.App.Audio;
using HexStrategy.App.View;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Rules;
using UnityEngine;

namespace HexStrategy.App.Bootstrap
{
    /// <summary>
    /// Coordinates the interactive Level 1 tutorial sequence across SquadPrep (4 steps)
    /// and Battle (8 steps including first-move completion and MP badge highlight).
    /// </summary>
    public sealed class TutorialFlowCoordinator
    {
        private readonly CampaignProgressionService _progressionService;
        private readonly BalanceConfig _balanceConfig;
        private readonly Func<Level1TutorialView> _tutorialViewProvider;
        private readonly Func<HudView> _hudViewProvider;
        private readonly Func<BattleView> _battleViewProvider;
        private readonly Func<AudioController> _audioProvider;
        private readonly Func<Camera> _cameraProvider;

        private bool _hasNotifiedFirstPlayerMove;

        public TutorialFlowCoordinator(
            CampaignProgressionService progressionService,
            BalanceConfig balanceConfig,
            Func<Level1TutorialView> tutorialViewProvider,
            Func<HudView> hudViewProvider,
            Func<BattleView> battleViewProvider,
            Func<AudioController> audioProvider,
            Func<Camera> cameraProvider)
        {
            _progressionService = progressionService ?? throw new ArgumentNullException(nameof(progressionService));
            _balanceConfig = balanceConfig ?? throw new ArgumentNullException(nameof(balanceConfig));
            _tutorialViewProvider = tutorialViewProvider;
            _hudViewProvider = hudViewProvider;
            _battleViewProvider = battleViewProvider;
            _audioProvider = audioProvider;
            _cameraProvider = cameraProvider;
        }

        public void ResetBattleMoveTracking()
        {
            _hasNotifiedFirstPlayerMove = false;
        }

        public void ClearAndHide()
        {
            _tutorialViewProvider?.Invoke()?.ClearAndHide();
        }

        public void StartSquadPrepTutorialIfEligible(LevelDefinition level)
        {
            Level1TutorialView tutorialView = _tutorialViewProvider?.Invoke();
            if (tutorialView == null || level == null)
            {
                return;
            }

            if (Level1TutorialView.ShouldActivateForSquadPrep(level.LevelIndex) &&
                !_progressionService.HasCompletedSquadPrepTutorial)
            {
                tutorialView.StartForLevel1SquadPrep(level, _hudViewProvider?.Invoke(), _balanceConfig);
            }
            else
            {
                tutorialView.ClearAndHide();
            }
        }

        public void StartBattleTutorialIfEligible(BattleSession session, LevelDefinition level, Camera battleCamera)
        {
            Level1TutorialView tutorialView = _tutorialViewProvider?.Invoke();
            if (tutorialView == null || session == null || level == null)
            {
                return;
            }

            if (Level1TutorialView.ShouldActivateForLevel(level.LevelIndex, session.CurrentPhase) &&
                !_progressionService.HasCompletedBattleTutorial)
            {
                tutorialView.StartForLevel1(
                    session,
                    _battleViewProvider?.Invoke(),
                    _hudViewProvider?.Invoke(),
                    battleCamera);
            }
            else
            {
                tutorialView.ClearAndHide();
            }
        }

        public void ReplaySquadPrepTutorial(LevelDefinition activeLevel)
        {
            _audioProvider?.Invoke()?.PlayUiClick();
            Level1TutorialView tutorialView = _tutorialViewProvider?.Invoke();
            if (activeLevel != null && activeLevel.LevelIndex == 1 && tutorialView != null)
            {
                tutorialView.StartForLevel1SquadPrep(
                    activeLevel,
                    _hudViewProvider?.Invoke(),
                    _balanceConfig,
                    isManualReplay: true);
            }
        }

        public void ReplayBattleTutorial(TurnManager activeTurnManager)
        {
            _audioProvider?.Invoke()?.PlayUiClick();
            Level1TutorialView tutorialView = _tutorialViewProvider?.Invoke();
            if (activeTurnManager != null && activeTurnManager.Session.LevelIndex == 1 && tutorialView != null)
            {
                Camera cam = _cameraProvider != null ? _cameraProvider() : Camera.main;
                tutorialView.StartForLevel1(
                    activeTurnManager.Session,
                    _battleViewProvider?.Invoke(),
                    _hudViewProvider?.Invoke(),
                    cam,
                    isManualReplay: true);
            }
        }

        public void NotifyDeploymentUnitSelected()
        {
            _tutorialViewProvider?.Invoke()?.NotifyDeploymentUnitSelected();
        }

        public void NotifyPlayerUnitSelected()
        {
            _tutorialViewProvider?.Invoke()?.NotifyFirstMoveUnitSelected();
        }

        public void NotifyPlayerFirstMoveCompleted(string unitId, int mpSpent, int remainingMp, int maxMp)
        {
            if (_hasNotifiedFirstPlayerMove)
            {
                return;
            }

            _hasNotifiedFirstPlayerMove = true;
            _tutorialViewProvider?.Invoke()?.NotifyFirstPlayerUnitMoved(unitId, mpSpent, remainingMp, maxMp);
        }

        public void NotifyPhaseChanged(TurnPhase phase)
        {
            _tutorialViewProvider?.Invoke()?.NotifyPhaseChanged(phase);
        }

        public void HandleTutorialCompleted(TutorialMode completedMode)
        {
            _progressionService.MarkTutorialCompleted(completedMode);
        }
    }
}
