using System;
using System.Collections;
using System.Collections.Generic;
using HexStrategy.App.Audio;
using HexStrategy.App.Input;
using HexStrategy.App.View;
using HexStrategy.Core.AI;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Interfaces;
using HexStrategy.Core.Patterns;
using HexStrategy.Core.Rules;
using HexStrategy.Data;
using UnityEngine;

namespace HexStrategy.App.Bootstrap
{
    /// <summary>
    /// Composition Root for IronHex: Tactical Siege.
    /// Wires HexStrategy.Data -> HexStrategy.Core -> HexStrategy.App via Constructor Injection
    /// (zero global Singletons) and coordinates specialized App-layer coordinators for campaign progression,
    /// 5-slot persistence, settings/audio, Level 1 tutorial flow, and active battle sessions.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour, IGameObserver
    {
        private const string DefaultPlayerName = "Commander";

        [Header("Thin App Adapters")]
        [SerializeField] private BattleController _battleController;
        [SerializeField] private UnityInputAdapter _inputAdapter;
        [SerializeField] private BattleView _battleView;
        [SerializeField] private HudView _hudView;
        [SerializeField] private Level1TutorialView _level1TutorialView;
        [SerializeField] private AudioController _audioController;
        [SerializeField] private Camera _battleCamera;

        [Header("Battle Result Presentation")]
        [Tooltip("Thời gian dừng lại trên bản đồ (giây) sau khi thắng/thua trước khi hiện bảng Victory/Defeat.")]
        [SerializeField] private float _battleResultDelaySeconds = 2.0f;

        // Data layer adapters
        private IBalanceRepository _balanceRepository;
        private ILevelRepository _levelRepository;
        private ISaveSlotStorage _saveStorage;
        private ICampaignProfileStorage _profileStorage;

        // Core services (pure C# constructed via DI)
        private BalanceConfig _balanceConfig;
        private IReadOnlyList<LevelDefinition> _campaignLevels;
        private RuleEngine _ruleEngine;
        private IPathfinder _pathfinder;
        private MoveValidator _moveValidator;
        private SquadSetupValidator _squadSetupValidator;
        private VictoryEvaluator _victoryEvaluator;
        private ScoreCalculator _scoreCalculator;
        private IUnitFactory _unitFactory;
        private HighScoreService _highScoreService;
        private IReadOnlyDictionary<AIType, IAIStrategy> _aiStrategies;

        // SRP App coordinators
        private CampaignProgressionService _progressionService;
        private AppSettingsAndAudioCoordinator _settingsAndAudio;
        private SaveSlotCoordinator _saveSlotCoordinator;
        private TutorialFlowCoordinator _tutorialFlow;

        // Active battle session state
        private readonly CampaignProfile _fallbackProfile = new CampaignProfile();
        private TurnManager _activeTurnManager;
        private LevelDefinition _activeLevel;
        private List<SquadSlotSelection> _activeInitialSquad;
        private ScoreBreakdown _lastScoreBreakdown;
        private BattleOutcome _lastOutcome;
        private bool _isBootstrapped;
        private string _startupErrorMessage;
        private Coroutine _pendingBattleResultCoroutine;
        private Action<string> _errorLogger;

        // Bound event source tracking to keep BindHudEvents/UnbindHudEvents idempotent across test setups
        private HudView _boundHudView;
        private AudioController _boundAudioController;
        private Level1TutorialView _boundTutorialView;

        public bool IsBootstrapped => _isBootstrapped;
        public string StartupErrorMessage => _startupErrorMessage;
        public int UnlockedLevelIndex => _progressionService != null ? _progressionService.UnlockedLevelIndex : _fallbackProfile.UnlockedLevelIndex;
        public DifficultyLevel CurrentDifficulty => _progressionService != null ? _progressionService.CurrentDifficulty : _fallbackProfile.Difficulty;
        public CampaignProfile CampaignProfile => _progressionService != null ? _progressionService.Profile : _fallbackProfile;
        public string CurrentPlayerName => _progressionService != null ? _progressionService.PlayerName : _fallbackProfile.PlayerName;
        public int CampaignTotalScore => _progressionService != null ? _progressionService.CampaignTotalScore : 0;
        public IReadOnlyList<LevelDefinition> CampaignLevels => _campaignLevels;

        private void Awake()
        {
            EnsureAdapterComponents();
            _hudView?.BindVisualSource(_battleView);
            BootstrapDependencies(Application.streamingAssetsPath, Application.persistentDataPath);
            BindHudEvents();
        }

        private void Start()
        {
            if (_isBootstrapped)
            {
                if (_audioController != null)
                {
                    _hudView?.RefreshAudioButtonStates(_audioController.IsBgmMuted, _audioController.IsSfxMuted);
                }

                OpenMainMenu();
            }
            else
            {
                _hudView?.ShowStartupError(_startupErrorMessage);
            }
        }

        private void OnDestroy()
        {
            UnbindHudEvents();
            TeardownActiveBattle();
        }

        public void BootstrapDependencies(
            string streamingAssetsRoot,
            string persistentDataRoot,
            Action<string> errorLogger = null)
        {
            _errorLogger = errorLogger ?? (msg => Debug.LogError(msg));
            try
            {
                _balanceRepository = new JsonBalanceLoader(streamingAssetsRoot);
                _levelRepository = new JsonLevelLoader(streamingAssetsRoot);
                var jsonSaveStorage = new JsonSaveStorage(persistentDataRoot);
                _saveStorage = jsonSaveStorage;
                _profileStorage = jsonSaveStorage;

                _balanceConfig = _balanceRepository.LoadBalanceConfig();
                _campaignLevels = _levelRepository.LoadAllLevels();

                _ruleEngine = new RuleEngine(_balanceConfig);
                _pathfinder = new Pathfinder();
                _moveValidator = new MoveValidator(_pathfinder);
                _squadSetupValidator = new SquadSetupValidator();
                _victoryEvaluator = new VictoryEvaluator();
                _scoreCalculator = new ScoreCalculator(_balanceConfig);
                _unitFactory = new UnitFactory(_balanceConfig, _ruleEngine);
                _highScoreService = new HighScoreService(_saveStorage);

                _aiStrategies = new Dictionary<AIType, IAIStrategy>
                {
                    [AIType.Aggressive] = new AggressiveAI(_ruleEngine, _pathfinder),
                    [AIType.TriangleHunter] = new TriangleHunterAI(_ruleEngine, _pathfinder),
                    [AIType.Boss] = new BossAI(_ruleEngine, _pathfinder)
                };

                _progressionService = new CampaignProgressionService(_profileStorage, _campaignLevels, LogTechnicalError);
                _progressionService.LoadProfile();

                _settingsAndAudio = new AppSettingsAndAudioCoordinator(
                    _progressionService,
                    _balanceConfig,
                    () => _hudView,
                    () => _audioController);

                _tutorialFlow = new TutorialFlowCoordinator(
                    _progressionService,
                    _balanceConfig,
                    () => _level1TutorialView,
                    () => _hudView,
                    () => _battleView,
                    () => _audioController,
                    () => _battleCamera != null ? _battleCamera : Camera.main);

                _saveSlotCoordinator = new SaveSlotCoordinator(
                    _saveStorage,
                    _levelRepository,
                    _balanceConfig,
                    _unitFactory,
                    _progressionService,
                    () => _battleController,
                    () => _hudView,
                    () => _audioController,
                    () => _inputAdapter,
                    () => _activeLevel,
                    RestoreBoardInputAfterModalClosed,
                    HandleRestoredBattleSession,
                    LogTechnicalError);

                _isBootstrapped = true;
                _startupErrorMessage = null;
                _hudView?.BindBalanceConfig(_balanceConfig);
                _hudView?.SetPlayerName(_progressionService.PlayerName);
                _hudView?.SetSelectedDifficulty(_progressionService.CurrentDifficulty);
            }
            catch (InvalidLevelDataException ex)
            {
                _isBootstrapped = false;
                _startupErrorMessage = UserFacingErrorFormatter.FormatStartupConfigError(ex);
                LogTechnicalError($"[GameBootstrap] Failed to load balance/level configuration: {ex.Message}");
                _hudView?.ShowStartupError(_startupErrorMessage);
            }
            catch (SaveCorruptedException ex)
            {
                _isBootstrapped = false;
                _startupErrorMessage = UserFacingErrorFormatter.FormatStartupStorageError(ex);
                LogTechnicalError($"[GameBootstrap] Failed to initialize save storage: {ex.Message}");
                _hudView?.ShowStartupError(_startupErrorMessage);
            }
        }

        private void LogTechnicalError(string message)
        {
            if (_errorLogger != null)
            {
                _errorLogger(message);
            }
            else
            {
                Debug.LogError(message);
            }
        }

        public bool RetryBootstrap()
        {
            BootstrapDependencies(Application.streamingAssetsPath, Application.persistentDataPath);
            if (!_isBootstrapped)
            {
                _audioController?.PlayErrorCue();
                return false;
            }

            _hudView?.HideStartupError();
            if (_audioController != null)
            {
                _hudView?.RefreshAudioButtonStates(_audioController.IsBgmMuted, _audioController.IsSfxMuted);
            }

            OpenMainMenu();
            _hudView?.ShowNotification("Đã nạp lại dữ liệu trò chơi thành công!");
            return true;
        }

        public void OpenMainMenu()
        {
            TeardownActiveBattle();
            bool hasSave = _saveSlotCoordinator != null && _saveSlotCoordinator.HasSavedBattle();
            _hudView?.ShowMainMenu(hasSave);
            _hudView?.SetMainMenuContinueLevel(UnlockedLevelIndex);
            _hudView?.SetSelectedDifficulty(CurrentDifficulty);
            _audioController?.PlayMenuBgm();
        }

        public void ContinueFromHighestUnlockedLevel()
        {
            if (!_isBootstrapped)
            {
                return;
            }

            LevelDefinition targetLevel = _progressionService.ResolveContinueTargetLevel();
            if (targetLevel != null)
            {
                OpenSquadPrep(targetLevel.LevelId);
            }
        }

        public void OpenSquadPrep(string levelId)
        {
            OpenSquadPrep(levelId, initialSquadOverride: null);
        }

        public void OpenSquadPrep(string levelId, IReadOnlyList<SquadSlotSelection> initialSquadOverride)
        {
            if (!_isBootstrapped)
            {
                return;
            }

            TeardownActiveBattle();

            try
            {
                LevelDefinition level = _levelRepository.LoadLevel(levelId);
                if (!_progressionService.IsLevelUnlocked(level.LevelIndex))
                {
                    _audioController?.PlayErrorCue();
                    _hudView?.ShowNotification(
                        $"Màn {level.LevelIndex} đang bị khóa! Hãy chiến thắng Màn {level.LevelIndex - 1} trước (hoặc nhập mã mở khóa trong Cài đặt).",
                        isError: true);
                    return;
                }

                _activeLevel = level;
                _activeInitialSquad = CampaignProgressionService.NormalizeSquadSelectionsForLevel(level, initialSquadOverride);
                _hudView?.SetPlayerName(_progressionService.PlayerName);
                _hudView?.ShowSquadPrep(level, _progressionService.UnlockedLevelIndex, _activeInitialSquad);
                _audioController?.PlayMenuBgm();
                _tutorialFlow?.StartSquadPrepTutorialIfEligible(level);
            }
            catch (InvalidLevelDataException ex)
            {
                Debug.LogError($"[GameBootstrap] Invalid level '{levelId}': {ex.Message}");
                _audioController?.PlayErrorCue();
                _hudView?.ShowNotification(UserFacingErrorFormatter.FormatLevelLoadError(levelId), isError: true);
            }
        }

        public void ReturnToCurrentLevelSquadPrep()
        {
            if (!_isBootstrapped)
            {
                return;
            }

            string currentLevelId = _activeLevel != null
                ? _activeLevel.LevelId
                : _activeTurnManager?.Session?.LevelId;

            if (string.IsNullOrEmpty(currentLevelId))
            {
                OpenMainMenu();
                return;
            }

            List<SquadSlotSelection> preservedSquad = _activeInitialSquad != null && _activeInitialSquad.Count > 0
                ? new List<SquadSlotSelection>(_activeInitialSquad)
                : null;

            OpenSquadPrep(currentLevelId, preservedSquad);

            if (_activeLevel != null)
            {
                _hudView?.ShowNotification(
                    $"Đã quay lại chọn đội hình Màn {_activeLevel.LevelIndex} (xếp quân trong 2 hàng đầu).");
            }
        }

        /// <summary>
        /// Composition Root factory matching UML GameBootstrap.BuildBattleController(levelId, squad).
        /// Validates squad selection, builds a clean BattleSession and TurnManager, wires observers & input.
        /// </summary>
        public BattleController BuildBattleController(string levelId, IReadOnlyList<SquadSlotSelection> squad)
        {
            if (!_isBootstrapped)
            {
                throw new InvalidLevelDataException("GameBootstrap is not initialized.");
            }

            LevelDefinition level = _levelRepository.LoadLevel(levelId);
            if (!_progressionService.IsLevelUnlocked(level.LevelIndex))
            {
                throw new InvalidMoveException(
                    $"Level {level.LevelIndex} is locked. Clear level {level.LevelIndex - 1} first.");
            }

            _squadSetupValidator.ValidateSquad(level, squad);

            DifficultyConfig difficultyConfig = _balanceConfig.GetDifficultyConfig(_progressionService.CurrentDifficulty);
            IReadOnlyList<ISkill> tacticalSkills = _unitFactory.CreatePlayerTacticalSkills();
            var session = new BattleSession(
                level,
                _balanceConfig,
                tacticalSkills,
                initialPhase: TurnPhase.SquadPrep,
                difficulty: _progressionService.CurrentDifficulty);

            for (int i = 0; i < squad.Count; i++)
            {
                SquadSlotSelection slot = squad[i];
                string unitId = $"P{i + 1:D2}";
                Unit playerUnit = _unitFactory.CreateUnit(
                    unitId,
                    Faction.Player,
                    slot.UnitClass,
                    slot.SpawnCoord,
                    aiType: null,
                    statScale: 1.0f);
                session.RegisterUnit(playerUnit);
            }

            session.CaptureCurrentDeployment();

            for (int i = 0; i < level.Enemies.Count; i++)
            {
                EnemySpawnDefinition enemyDef = level.Enemies[i];
                Unit enemyUnit = _unitFactory.CreateUnit(
                    enemyDef.InstanceId,
                    Faction.Enemy,
                    enemyDef.UnitClass,
                    enemyDef.SpawnCoord,
                    enemyDef.AIType,
                    statScale: enemyDef.StatMultiplier * difficultyConfig.EnemyStatMultiplier);
                session.RegisterUnit(enemyUnit);
            }

            _activeLevel = level;
            _activeInitialSquad = new List<SquadSlotSelection>(squad);
            return ActivateSession(session, level);
        }

        public IReadOnlyList<SaveSlotInfo> GetSaveSlots() =>
            _saveSlotCoordinator != null ? _saveSlotCoordinator.GetSaveSlots() : Array.Empty<SaveSlotInfo>();

        public void OpenLoadSlotMenu()
        {
            if (!_isBootstrapped) return;
            _saveSlotCoordinator?.OpenLoadSlotMenu();
        }

        public void OpenSaveSlotMenu()
        {
            if (!_isBootstrapped) return;
            _saveSlotCoordinator?.OpenSaveSlotMenu();
        }

        public bool SavePendingBattleToEmptySlot(int slotIndex, string customSaveName) =>
            _isBootstrapped && _saveSlotCoordinator != null &&
            _saveSlotCoordinator.SavePendingBattleToEmptySlot(slotIndex, customSaveName);

        public bool ReplaceSaveSlotWithPendingBattle(int slotIndexToDelete, string customSaveName) =>
            _isBootstrapped && _saveSlotCoordinator != null &&
            _saveSlotCoordinator.ReplaceSaveSlotWithPendingBattle(slotIndexToDelete, customSaveName);

        public bool DeleteSaveSlot(int slotIndex) =>
            _isBootstrapped && _saveSlotCoordinator != null &&
            _saveSlotCoordinator.DeleteSaveSlot(slotIndex);

        public void CancelSaveLoadModal() => _saveSlotCoordinator?.CancelSaveLoadModal();

        public bool LoadSavedBattle() =>
            _isBootstrapped && _saveSlotCoordinator != null && _saveSlotCoordinator.LoadSavedBattle();

        public bool LoadSavedBattleFromSlot(int slotIndex) =>
            _isBootstrapped && _saveSlotCoordinator != null && _saveSlotCoordinator.LoadSavedBattleFromSlot(slotIndex);

        public void RestartCurrentBattle()
        {
            if (!_isBootstrapped || _activeLevel == null)
            {
                return;
            }

            IReadOnlyList<SquadSlotSelection> squadToUse = _activeInitialSquad != null && _activeInitialSquad.Count > 0
                ? _activeInitialSquad
                : CampaignProgressionService.BuildDefaultSquadSelections(_activeLevel);

            try
            {
                BuildBattleController(_activeLevel.LevelId, squadToUse);
                _hudView?.ShowNotification(
                    $"Đã khởi động lại Màn {_activeLevel.LevelIndex}! Ấn vào quân để sắp xếp đội hình (giới hạn 2 hàng đầu), sau đó nhấn BẮT ĐẦU TRẬN [Enter].",
                    isError: false,
                    durationOverride: 5.5f);
            }
            catch (GameException ex)
            {
                Debug.LogError($"[GameBootstrap] Restart failed: {ex.Message}");
                _audioController?.PlayErrorCue();
                _hudView?.ShowNotification(UserFacingErrorFormatter.FormatRestartError(ex), isError: true);
            }
        }

        public void ProceedToNextLevel()
        {
            if (!_isBootstrapped || _activeLevel == null || _campaignLevels == null)
            {
                OpenMainMenu();
                return;
            }

            LevelDefinition nextLevel = _progressionService.FindLevelByIndex(_activeLevel.LevelIndex + 1);
            if (nextLevel == null)
            {
                OpenHighScores();
                return;
            }

            OpenSquadPrep(nextLevel.LevelId);
        }

        public void OpenHighScores() => OpenHighScores(initialLevelIndex: null);

        public void OpenHighScores(int? initialLevelIndex)
        {
            if (!_isBootstrapped)
            {
                return;
            }

            _tutorialFlow?.ClearAndHide();
            int initialTab = initialLevelIndex ?? (_activeLevel != null ? _activeLevel.LevelIndex : 1);

            try
            {
                IReadOnlyDictionary<string, IReadOnlyList<HighScoreEntry>> byLevel = _highScoreService.GetTopScoresByLevel();
                _hudView?.ShowHighScoresByLevel(byLevel, initialTab);
            }
            catch (SaveCorruptedException ex)
            {
                Debug.LogError($"[GameBootstrap] HighScores file corrupted: {ex.Message}");
                _audioController?.PlayErrorCue();
                _hudView?.ShowHighScoresByLevel(new Dictionary<string, IReadOnlyList<HighScoreEntry>>(), initialTab);
                _hudView?.ShowNotification(
                    "Tệp Bảng Xếp hạng bị hỏng. Bạn có thể đặt lại BXH mới.",
                    isError: true);
            }
        }

        public void SubmitHighScore(string playerName)
        {
            if (!_isBootstrapped || _activeTurnManager == null || _lastOutcome != BattleOutcome.Victory)
            {
                return;
            }

            string cleanName = string.IsNullOrWhiteSpace(playerName) ? DefaultPlayerName : playerName.Trim();
            BattleSession session = _activeTurnManager.Session;
            var entry = new HighScoreEntry(
                cleanName,
                session.LevelId,
                _lastScoreBreakdown.TotalScore,
                session.CurrentRound,
                session.GetAliveUnits(Faction.Player).Count,
                DateTime.UtcNow,
                session.Difficulty);

            try
            {
                _highScoreService.SubmitScore(entry);
                _hudView?.ShowNotification($"Đã lưu kỷ lục {entry.Score} điểm vào BXH!");
            }
            catch (SaveCorruptedException ex)
            {
                Debug.LogWarning($"[GameBootstrap] Corrupted highscores recovered on submit: {ex.Message}");
                _highScoreService.ResetAndSubmitScore(entry);
                _hudView?.ShowNotification("BXH cũ bị hỏng đã được tạo mới kèm kỷ lục của bạn.");
            }
        }

        // --- IGameObserver (Lifecycle Hooks) ---
        public void OnUnitMoved(string unitId, IReadOnlyList<HexCoord> path) { }
        public void OnUnitDamaged(string attackerId, string targetId, int damage, bool isCounter, bool isFlanking) { }
        public void OnSkillUsed(string casterId, SkillType skillType, HexCoord targetCoord) { }
        public void OnUnitDefeated(string unitId) { }
        public void OnBossPhaseChanged(string bossId) { }

        public void OnTurnChanged(int round, TurnPhase phase)
        {
            _tutorialFlow?.NotifyPhaseChanged(phase);
            if (phase == TurnPhase.PlayerPhase &&
                _activeTurnManager != null &&
                _activeTurnManager.Session.RecentlyReadySkillKeys.Count > 0)
            {
                _audioController?.PlaySkillReadyChime();
                _hudView?.TriggerSkillReadyFlash();
            }
        }

        public void OnBattleEnded(BattleOutcome outcome, ScoreBreakdown breakdown)
        {
            _lastOutcome = outcome;
            _lastScoreBreakdown = breakdown;
            _tutorialFlow?.ClearAndHide();

            if (_inputAdapter != null)
            {
                _inputAdapter.SetBoardInputEnabled(false);
            }

            int levelIndex = _activeLevel != null ? _activeLevel.LevelIndex : 1;
            bool hasNextLevel = _progressionService.FindLevelByIndex(levelIndex + 1) != null;

            if (outcome == BattleOutcome.Victory)
            {
                if (_progressionService.RecordVictoryOutcome(levelIndex, breakdown.TotalScore))
                {
                    _hudView?.SetMainMenuContinueLevel(_progressionService.UnlockedLevelIndex);
                }

                SubmitHighScore(_progressionService.PlayerName);
            }

            CancelPendingBattleResultDelay();
            if (isActiveAndEnabled && _battleResultDelaySeconds > 0f)
            {
                _pendingBattleResultCoroutine = StartCoroutine(
                    ShowBattleResultAfterDelayCoroutine(outcome, breakdown, levelIndex, hasNextLevel));
            }
            else
            {
                _hudView?.ShowBattleResult(outcome, breakdown, levelIndex, hasNextLevel);
            }
        }

        public void OpenSettingsMenu()
        {
            if (!_isBootstrapped) return;
            _settingsAndAudio?.OpenSettingsMenu();
        }

        public void SetDifficulty(DifficultyLevel difficulty)
        {
            if (!_isBootstrapped) return;
            _settingsAndAudio?.SetDifficulty(difficulty);
        }

        public void CloseSettingsMenu() => _settingsAndAudio?.CloseSettingsMenu();

        public bool TryRedeemUnlockCode(string code, out string message)
        {
            if (!_isBootstrapped || _settingsAndAudio == null)
            {
                message = "Hệ thống chưa khởi tạo xong.";
                return false;
            }

            return _settingsAndAudio.TryRedeemUnlockCode(code, out message);
        }

        public bool ConfirmNewCampaignPlayerName(string rawPlayerName)
        {
            if (!_isBootstrapped)
            {
                return false;
            }

            if (!_progressionService.TrySetPlayerName(rawPlayerName, out string error))
            {
                _audioController?.PlayErrorCue();
                _hudView?.ShowPlayerNameError(error);
                return false;
            }

            _hudView?.SetPlayerName(_progressionService.PlayerName);
            _hudView?.HidePlayerNameModal();
            _audioController?.PlayUiClick();

            LevelDefinition firstLevel = _progressionService.FindLevelByIndex(1);
            if (firstLevel != null)
            {
                OpenSquadPrep(firstLevel.LevelId);
                _hudView?.ShowNotification($"Chào mừng Chỉ huy {_progressionService.PlayerName}! Hãy chuẩn bị đội hình cho Màn 1.");
            }

            return true;
        }

        public void CancelPlayerNameModal() => _hudView?.HidePlayerNameModal();

        private void HandleRestoredBattleSession(BattleSession restoredSession, LevelDefinition level, BattleSnapshot snapshot)
        {
            _activeLevel = level;
            _activeInitialSquad = snapshot.InitialSquadDeployment.Count > 0
                ? new List<SquadSlotSelection>(snapshot.InitialSquadDeployment)
                : CampaignProgressionService.BuildDefaultSquadSelections(level);
            ActivateSession(restoredSession, level);
        }

        private BattleController ActivateSession(BattleSession session, LevelDefinition level)
        {
            TeardownActiveBattle();

            _activeTurnManager = new TurnManager(
                session,
                _moveValidator,
                _ruleEngine,
                _pathfinder,
                _victoryEvaluator,
                _scoreCalculator,
                _aiStrategies);

            if (_hudView != null)
            {
                _hudView.BindBalanceConfig(_balanceConfig);
                _hudView.BindVisualSource(_battleView);
                _hudView.SetPlayerName(_progressionService.PlayerName);
                _hudView.ShowBattleHud(session, level.Title);
            }

            if (_audioController != null)
            {
                _audioController.BindWeaponLookup(unitId =>
                {
                    Unit unit = session.GetUnitById(unitId);
                    return unit != null ? (WeaponType?)unit.WeaponType : null;
                });
                _audioController.PlayBattleBgm(level.ObjectiveType == ObjectiveType.BossKill);
            }

            if (_battleView != null)
            {
                _battleView.BindSession(session);
                _battleView.SetDownstreamObservers(this, _hudView, _audioController);
                _battleView.SetEnemyActionStatusCallback(status => _hudView?.ShowAiActionBanner(status));
                _activeTurnManager.Subscribe(_battleView);
            }
            else
            {
                _activeTurnManager.Subscribe(this);
                if (_hudView != null) _activeTurnManager.Subscribe(_hudView);
                if (_audioController != null) _activeTurnManager.Subscribe(_audioController);
            }

            Camera cam = ConfigureBattleCamera(level);

            _battleController.Initialize(
                _inputAdapter,
                _activeTurnManager,
                _ruleEngine,
                _pathfinder,
                _saveStorage,
                _battleView,
                _hudView,
                _audioController,
                () => _progressionService.UnlockedLevelIndex,
                () => _progressionService.CampaignTotalScore,
                OpenLoadSlotMenu,
                _inputAdapter,
                OpenSaveSlotMenu,
                _moveValidator,
                () => _progressionService.PlayerName,
                _tutorialFlow);

            _activeTurnManager.StartBattle();
            _tutorialFlow?.StartBattleTutorialIfEligible(session, level, cam);

            return _battleController;
        }

        private Camera ConfigureBattleCamera(LevelDefinition level)
        {
            HexCoordinateMapper mapper = _battleView != null ? _battleView.Mapper : new HexCoordinateMapper();
            Bounds gridBounds = mapper.ComputeGridWorldBounds(level.GridWidth, level.GridHeight);
            Camera cam = _battleCamera != null ? _battleCamera : Camera.main;
            if (_battleView != null)
            {
                _battleView.BindCamera(cam);
            }

            if (cam != null)
            {
                Vector3 camPos = cam.transform.position;
                cam.transform.position = new Vector3(gridBounds.center.x, gridBounds.center.y, camPos.z);
                if (cam.orthographic)
                {
                    float aspect = cam.aspect > 0.1f ? cam.aspect : (16f / 9f);
                    float requiredHalfHeight = Mathf.Max(
                        gridBounds.extents.y + 1.8f,
                        (gridBounds.extents.x + 1.8f) / aspect);
                    cam.orthographicSize = Mathf.Clamp(requiredHalfHeight, 6.0f, 14.5f);
                }
            }

            if (_inputAdapter != null)
            {
                _inputAdapter.Configure(cam, mapper, gridBounds);
            }

            return cam;
        }

        private void TeardownActiveBattle()
        {
            CancelPendingBattleResultDelay();
            _saveSlotCoordinator?.ClearPendingState();
            _hudView?.HideSaveLoadModal();

            _battleController?.Detach();

            if (_activeTurnManager != null)
            {
                _activeTurnManager.Unsubscribe(this);
                if (_battleView != null) _activeTurnManager.Unsubscribe(_battleView);
                if (_hudView != null) _activeTurnManager.Unsubscribe(_hudView);
                if (_audioController != null)
                {
                    _activeTurnManager.Unsubscribe(_audioController);
                    _audioController.BindWeaponLookup(null);
                }

                _activeTurnManager = null;
            }

            _audioController?.SetPausedDucking(false);

            if (_battleView != null)
            {
                _battleView.ClearDownstreamObservers();
                _battleView.SetEnemyActionStatusCallback(null);
                _battleView.ClearBoard();
            }

            _tutorialFlow?.ClearAndHide();
            _hudView?.ClearActiveBattleState();

            if (_inputAdapter != null)
            {
                _inputAdapter.ClearPendingCommands();
                _inputAdapter.SetBoardInputEnabled(false);
            }
        }

        private IEnumerator ShowBattleResultAfterDelayCoroutine(
            BattleOutcome outcome,
            ScoreBreakdown breakdown,
            int levelIndex,
            bool hasNextLevel)
        {
            yield return new WaitForSeconds(_battleResultDelaySeconds);
            _pendingBattleResultCoroutine = null;
            _hudView?.ShowBattleResult(outcome, breakdown, levelIndex, hasNextLevel);
        }

        private void CancelPendingBattleResultDelay()
        {
            if (_pendingBattleResultCoroutine != null)
            {
                StopCoroutine(_pendingBattleResultCoroutine);
                _pendingBattleResultCoroutine = null;
            }
        }

        private void EnsureAdapterComponents()
        {
            if (_battleController == null) _battleController = GetOrAddAdapterComponent<BattleController>();
            if (_inputAdapter == null) _inputAdapter = GetOrAddAdapterComponent<UnityInputAdapter>();
            if (_battleView == null) _battleView = GetOrAddAdapterComponent<BattleView>();
            if (_hudView == null) _hudView = GetOrAddAdapterComponent<HudView>();
            if (_level1TutorialView == null) _level1TutorialView = GetOrAddAdapterComponent<Level1TutorialView>();
            if (_audioController == null) _audioController = GetOrAddAdapterComponent<AudioController>();
        }

        private T GetOrAddAdapterComponent<T>() where T : Component
        {
            T existing = GetComponent<T>();
            return existing != null ? existing : gameObject.AddComponent<T>();
        }

        private void BindHudEvents()
        {
            UnbindHudEvents();

            if (_audioController != null)
            {
                _audioController.OnAudioStateChanged += HandleAudioStateChanged;
                _boundAudioController = _audioController;
            }

            if (_level1TutorialView != null)
            {
                _level1TutorialView.OnTutorialStepAdvanced += HandleUiFeedbackClicked;
                _level1TutorialView.OnTutorialDismissed += HandleUiFeedbackClicked;
                _level1TutorialView.OnTutorialCompleted += HandleLevel1TutorialCompleted;
                _boundTutorialView = _level1TutorialView;
            }

            if (_hudView == null)
            {
                return;
            }

            _boundHudView = _hudView;
            _hudView.OnNewCampaignClicked += HandleNewCampaignClicked;
            _hudView.OnContinueCampaignClicked += HandleContinueCampaignClicked;
            _hudView.OnContinueClicked += HandleContinueClicked;
            _hudView.OnHighScoresClicked += HandleHighScoresClicked;
            _hudView.OnExitGameClicked += HandleExitGameClicked;
            _hudView.OnLevelSelected += HandleLevelSelected;
            _hudView.OnStartBattleClicked += HandleStartBattleClicked;
            _hudView.OnBackToMenuClicked += HandleBackToMenuClicked;
            _hudView.OnReturnToSquadPrepClicked += HandleReturnToSquadPrepClicked;
            _hudView.OnPauseClicked += HandlePauseClicked;
            _hudView.OnResumeClicked += HandleResumeClicked;
            _hudView.OnSaveClicked += HandleSaveClicked;
            _hudView.OnLoadClicked += HandleContinueClicked;
            _hudView.OnRestartClicked += HandleRestartClicked;
            _hudView.OnNextLevelClicked += HandleNextLevelClicked;
            _hudView.OnEndTurnClicked += HandleEndTurnClicked;
            _hudView.OnWaitClicked += HandleWaitClicked;
            _hudView.OnCycleUnitClicked += HandleCycleUnitClicked;
            _hudView.OnSkillSlotClicked += HandleSkillSlotClicked;
            _hudView.OnTacticalSkillSlotClicked += HandleTacticalSkillSlotClicked;
            _hudView.OnRetryBootstrapClicked += HandleRetryBootstrapClicked;
            _hudView.OnResetHighScoresClicked += HandleResetHighScoresClicked;
            _hudView.OnResetHighScoresForLevelClicked += HandleResetHighScoresForLevelClicked;
            _hudView.OnBgmVolumeChanged += HandleBgmVolumeChanged;
            _hudView.OnSfxVolumeChanged += HandleSfxVolumeChanged;
            _hudView.OnToggleBgmMuteClicked += HandleToggleBgmMuteClicked;
            _hudView.OnToggleSfxMuteClicked += HandleToggleSfxMuteClicked;
            _hudView.OnToggleAllAudioMuteClicked += HandleToggleAllAudioMuteClicked;
            _hudView.OnDifficultyChanged += HandleDifficultyChanged;
            _hudView.OnReplaySquadTutorialClicked += HandleReplaySquadTutorialClicked;
            _hudView.OnReplayBattleTutorialClicked += HandleReplayBattleTutorialClicked;
            _hudView.OnUiFeedbackClicked += HandleUiFeedbackClicked;
            _hudView.OnSaveToEmptySlotConfirmed += HandleSaveToEmptySlotConfirmed;
            _hudView.OnSaveReplaceSlotConfirmed += HandleSaveReplaceSlotConfirmed;
            _hudView.OnLoadSlotSelected += HandleLoadSlotSelected;
            _hudView.OnDeleteSaveSlotRequested += HandleDeleteSaveSlotRequested;
            _hudView.OnSaveLoadModalCancelled += HandleSaveLoadModalCancelled;
            _hudView.OnOpenSettingsClicked += HandleOpenSettingsClicked;
            _hudView.OnCloseSettingsClicked += HandleCloseSettingsClicked;
            _hudView.OnUnlockCodeSubmitted += HandleUnlockCodeSubmitted;
            _hudView.OnPlayerNameConfirmed += HandlePlayerNameConfirmed;
            _hudView.OnPlayerNameCancelled += HandlePlayerNameCancelled;

            if (_audioController != null)
            {
                _hudView.RefreshAudioButtonStates(_audioController.IsBgmMuted, _audioController.IsSfxMuted);
            }
        }

        private void UnbindHudEvents()
        {
            if (_boundAudioController != null)
            {
                _boundAudioController.OnAudioStateChanged -= HandleAudioStateChanged;
                _boundAudioController = null;
            }

            if (_boundTutorialView != null)
            {
                _boundTutorialView.OnTutorialStepAdvanced -= HandleUiFeedbackClicked;
                _boundTutorialView.OnTutorialDismissed -= HandleUiFeedbackClicked;
                _boundTutorialView.OnTutorialCompleted -= HandleLevel1TutorialCompleted;
                _boundTutorialView = null;
            }

            if (_boundHudView == null)
            {
                return;
            }

            _boundHudView.OnNewCampaignClicked -= HandleNewCampaignClicked;
            _boundHudView.OnContinueCampaignClicked -= HandleContinueCampaignClicked;
            _boundHudView.OnContinueClicked -= HandleContinueClicked;
            _boundHudView.OnHighScoresClicked -= HandleHighScoresClicked;
            _boundHudView.OnExitGameClicked -= HandleExitGameClicked;
            _boundHudView.OnLevelSelected -= HandleLevelSelected;
            _boundHudView.OnStartBattleClicked -= HandleStartBattleClicked;
            _boundHudView.OnBackToMenuClicked -= HandleBackToMenuClicked;
            _boundHudView.OnReturnToSquadPrepClicked -= HandleReturnToSquadPrepClicked;
            _boundHudView.OnPauseClicked -= HandlePauseClicked;
            _boundHudView.OnResumeClicked -= HandleResumeClicked;
            _boundHudView.OnSaveClicked -= HandleSaveClicked;
            _boundHudView.OnLoadClicked -= HandleContinueClicked;
            _boundHudView.OnRestartClicked -= HandleRestartClicked;
            _boundHudView.OnNextLevelClicked -= HandleNextLevelClicked;
            _boundHudView.OnEndTurnClicked -= HandleEndTurnClicked;
            _boundHudView.OnWaitClicked -= HandleWaitClicked;
            _boundHudView.OnCycleUnitClicked -= HandleCycleUnitClicked;
            _boundHudView.OnSkillSlotClicked -= HandleSkillSlotClicked;
            _boundHudView.OnTacticalSkillSlotClicked -= HandleTacticalSkillSlotClicked;
            _boundHudView.OnRetryBootstrapClicked -= HandleRetryBootstrapClicked;
            _boundHudView.OnResetHighScoresClicked -= HandleResetHighScoresClicked;
            _boundHudView.OnResetHighScoresForLevelClicked -= HandleResetHighScoresForLevelClicked;
            _boundHudView.OnBgmVolumeChanged -= HandleBgmVolumeChanged;
            _boundHudView.OnSfxVolumeChanged -= HandleSfxVolumeChanged;
            _boundHudView.OnToggleBgmMuteClicked -= HandleToggleBgmMuteClicked;
            _boundHudView.OnToggleSfxMuteClicked -= HandleToggleSfxMuteClicked;
            _boundHudView.OnToggleAllAudioMuteClicked -= HandleToggleAllAudioMuteClicked;
            _boundHudView.OnDifficultyChanged -= HandleDifficultyChanged;
            _boundHudView.OnReplaySquadTutorialClicked -= HandleReplaySquadTutorialClicked;
            _boundHudView.OnReplayBattleTutorialClicked -= HandleReplayBattleTutorialClicked;
            _boundHudView.OnUiFeedbackClicked -= HandleUiFeedbackClicked;
            _boundHudView.OnSaveToEmptySlotConfirmed -= HandleSaveToEmptySlotConfirmed;
            _boundHudView.OnSaveReplaceSlotConfirmed -= HandleSaveReplaceSlotConfirmed;
            _boundHudView.OnLoadSlotSelected -= HandleLoadSlotSelected;
            _boundHudView.OnDeleteSaveSlotRequested -= HandleDeleteSaveSlotRequested;
            _boundHudView.OnSaveLoadModalCancelled -= HandleSaveLoadModalCancelled;
            _boundHudView.OnOpenSettingsClicked -= HandleOpenSettingsClicked;
            _boundHudView.OnCloseSettingsClicked -= HandleCloseSettingsClicked;
            _boundHudView.OnUnlockCodeSubmitted -= HandleUnlockCodeSubmitted;
            _boundHudView.OnPlayerNameConfirmed -= HandlePlayerNameConfirmed;
            _boundHudView.OnPlayerNameCancelled -= HandlePlayerNameCancelled;
            _boundHudView = null;
        }

        private void HandleAudioStateChanged(bool isBgmMuted, bool isSfxMuted) =>
            _settingsAndAudio?.HandleAudioStateChanged(isBgmMuted, isSfxMuted);

        private void HandleUiFeedbackClicked() => _audioController?.PlayUiClick();
        private void HandleLevel1TutorialCompleted(TutorialMode completedMode) => _tutorialFlow?.HandleTutorialCompleted(completedMode);
        private void HandleReplaySquadTutorialClicked() => _tutorialFlow?.ReplaySquadPrepTutorial(_activeLevel);
        private void HandleReplayBattleTutorialClicked() => _tutorialFlow?.ReplayBattleTutorial(_activeTurnManager);

        private void HandleNewCampaignClicked()
        {
            _audioController?.PlayUiClick();
            if (_hudView != null)
            {
                _hudView.ShowPlayerNameModal(CurrentPlayerName);
                return;
            }

            LevelDefinition firstLevel = _progressionService?.FindLevelByIndex(1);
            if (firstLevel != null)
            {
                OpenSquadPrep(firstLevel.LevelId);
            }
        }

        private void HandleOpenSettingsClicked() { _audioController?.PlayUiClick(); OpenSettingsMenu(); }
        private void HandleCloseSettingsClicked() { _audioController?.PlayUiClick(); CloseSettingsMenu(); }
        private void HandleUnlockCodeSubmitted(string code) => TryRedeemUnlockCode(code, out _);
        private void HandlePlayerNameConfirmed(string normalizedName) => ConfirmNewCampaignPlayerName(normalizedName);
        private void HandlePlayerNameCancelled() { _audioController?.PlayUiClick(); CancelPlayerNameModal(); }
        private void HandleContinueCampaignClicked() { _audioController?.PlayUiClick(); ContinueFromHighestUnlockedLevel(); }
        private void HandleDifficultyChanged(DifficultyLevel difficulty) => SetDifficulty(difficulty);
        private void HandleContinueClicked() { _audioController?.PlayUiClick(); OpenLoadSlotMenu(); }
        private void HandleHighScoresClicked() { _audioController?.PlayUiClick(); OpenHighScores(); }
        private void HandleLevelSelected(string levelId) { _audioController?.PlayUiClick(); OpenSquadPrep(levelId); }
        private void HandleBackToMenuClicked() { _audioController?.PlayUiClick(); OpenMainMenu(); }
        private void HandleReturnToSquadPrepClicked() { _audioController?.PlayUiClick(); ReturnToCurrentLevelSquadPrep(); }
        private void HandleRestartClicked() { _audioController?.PlayUiClick(); RestartCurrentBattle(); }
        private void HandleNextLevelClicked() { _audioController?.PlayUiClick(); ProceedToNextLevel(); }
        private void HandleRetryBootstrapClicked() { _audioController?.PlayUiClick(); RetryBootstrap(); }

        private void HandleStartBattleClicked(IReadOnlyList<SquadSlotSelection> selections)
        {
            if (_activeLevel == null)
            {
                return;
            }

            if (selections == null || selections.Count == 0)
            {
                _audioController?.PlayErrorCue();
                _hudView?.ShowNotification(
                    "Hãy chọn ít nhất 1 binh chủng vào hàng chờ đội hình trước khi bắt đầu trận!",
                    isError: true);
                return;
            }

            try
            {
                _audioController?.PlayUiClick();
                BuildBattleController(_activeLevel.LevelId, selections);
            }
            catch (InvalidMoveException ex)
            {
                Debug.LogWarning($"[GameBootstrap] Squad setup rejected: {ex.Message}");
                _audioController?.PlayErrorCue();
                _hudView?.ShowNotification(UserFacingErrorFormatter.FormatSquadSetupError(ex), isError: true);
            }
            catch (InvalidLevelDataException ex)
            {
                Debug.LogError($"[GameBootstrap] Level start failed: {ex.Message}");
                _audioController?.PlayErrorCue();
                _hudView?.ShowNotification(UserFacingErrorFormatter.FormatSquadSetupError(ex), isError: true);
            }
        }

        private void HandlePauseClicked() { _audioController?.PlayUiClick(); _battleController?.TogglePause(); }
        private void HandleResumeClicked() { _audioController?.PlayUiClick(); _battleController?.SetPaused(false); }
        private void HandleSaveClicked() { _audioController?.PlayUiClick(); OpenSaveSlotMenu(); }
        private void HandleSaveToEmptySlotConfirmed(int slotIndex, string customSaveName) => SavePendingBattleToEmptySlot(slotIndex, customSaveName);
        private void HandleSaveReplaceSlotConfirmed(int slotIndexToDelete, string customSaveName) => ReplaceSaveSlotWithPendingBattle(slotIndexToDelete, customSaveName);
        private void HandleLoadSlotSelected(int slotIndex) { _audioController?.PlayUiClick(); LoadSavedBattleFromSlot(slotIndex); }
        private void HandleDeleteSaveSlotRequested(int slotIndex) => DeleteSaveSlot(slotIndex);
        private void HandleSaveLoadModalCancelled() { _audioController?.PlayUiClick(); CancelSaveLoadModal(); }

        private void RestoreBoardInputAfterModalClosed()
        {
            if (_inputAdapter == null)
            {
                return;
            }

            bool shouldEnableBoard =
                _activeTurnManager != null &&
                _battleController != null &&
                !_battleController.IsPaused &&
                (_hudView == null || _hudView.CurrentScreen == AppScreenState.Battle);
            _inputAdapter.SetBoardInputEnabled(shouldEnableBoard);
        }

        private void HandleEndTurnClicked() => _battleController?.RequestEndTurn();
        private void HandleWaitClicked() { _audioController?.PlayUiClick(); _battleController?.RequestWaitSelectedUnit(); }
        private void HandleCycleUnitClicked() { _audioController?.PlayUiClick(); _battleController?.CycleNextReadyPlayerUnit(); }
        private void HandleSkillSlotClicked(int slotIndex) => _battleController?.RequestSkillSlot(slotIndex);
        private void HandleTacticalSkillSlotClicked(int slotIndex) => _battleController?.RequestTacticalSkillSlot(slotIndex);

        private void HandleResetHighScoresClicked()
        {
            if (_saveStorage == null || _highScoreService == null)
            {
                return;
            }

            try
            {
                _highScoreService.ResetAllScores();
                _audioController?.PlayUiClick();
                _hudView?.ShowHighScoresByLevel(
                    _highScoreService.GetTopScoresByLevel(),
                    _hudView.ActiveHighScoreTabLevelIndex);
                _hudView?.ShowNotification("Đã đặt lại toàn bộ Bảng Xếp hạng sạch.");
            }
            catch (SaveCorruptedException ex)
            {
                Debug.LogError($"[GameBootstrap] Failed to reset highscores: {ex.Message}");
                _audioController?.PlayErrorCue();
                _hudView?.ShowNotification(UserFacingErrorFormatter.FormatHighScoreResetError(ex), isError: true);
            }
        }

        private void HandleResetHighScoresForLevelClicked(string levelId)
        {
            if (_saveStorage == null || _highScoreService == null || string.IsNullOrWhiteSpace(levelId))
            {
                return;
            }

            try
            {
                _highScoreService.ResetScoresForLevel(levelId);
                _audioController?.PlayUiClick();
                int lvlNum = JsonSaveStorage.ExtractLevelNumber(levelId);
                _hudView?.ShowHighScoresByLevel(_highScoreService.GetTopScoresByLevel(), lvlNum);
                _hudView?.ShowNotification($"Đã đặt lại Bảng Xếp hạng Màn {lvlNum}.");
            }
            catch (SaveCorruptedException ex)
            {
                Debug.LogError($"[GameBootstrap] Failed to reset highscores for {levelId}: {ex.Message}");
                _audioController?.PlayErrorCue();
                _hudView?.ShowNotification(UserFacingErrorFormatter.FormatHighScoreResetError(ex), isError: true);
            }
        }

        private void HandleBgmVolumeChanged(float volume) => _settingsAndAudio?.HandleBgmVolumeChanged(volume);
        private void HandleSfxVolumeChanged(float volume) => _settingsAndAudio?.HandleSfxVolumeChanged(volume);
        private void HandleToggleBgmMuteClicked() => _settingsAndAudio?.HandleToggleBgmMute();
        private void HandleToggleSfxMuteClicked() => _settingsAndAudio?.HandleToggleSfxMute();
        private void HandleToggleAllAudioMuteClicked() => _settingsAndAudio?.HandleToggleAllAudioMute();

        private void HandleExitGameClicked()
        {
            TeardownActiveBattle();
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}
