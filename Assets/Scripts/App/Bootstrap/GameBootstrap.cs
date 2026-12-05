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
    /// (zero global Singletons) and coordinates the full game lifecycle:
    /// MainMenu -> SquadPrep -> Battle -> Pause -> Save/Load -> Victory/Defeat -> Clean Replay -> HighScore.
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

        // Data layer adapters (resolved via StreamingAssets / persistentDataPath — zero hardcoded paths)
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

        // Active campaign & session state
        private TurnManager _activeTurnManager;
        private LevelDefinition _activeLevel;
        private List<SquadSlotSelection> _activeInitialSquad;
        private CampaignProfile _campaignProfile = new CampaignProfile();
        private int _campaignTotalScore;
        private ScoreBreakdown _lastScoreBreakdown;
        private BattleOutcome _lastOutcome;
        private bool _isBootstrapped;
        private string _startupErrorMessage;
        private Coroutine _pendingBattleResultCoroutine;
        private BattleSnapshot _pendingSaveSnapshot;
        private string _pendingDefaultSaveName;
        private Action<string> _errorLogger;

        public bool IsBootstrapped => _isBootstrapped;
        public string StartupErrorMessage => _startupErrorMessage;
        public int UnlockedLevelIndex => _campaignProfile.UnlockedLevelIndex;
        public DifficultyLevel CurrentDifficulty => _campaignProfile.Difficulty;
        public CampaignProfile CampaignProfile => _campaignProfile;
        public string CurrentPlayerName => _campaignProfile.PlayerName;
        public int CampaignTotalScore => _campaignTotalScore;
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

                _campaignProfile = LoadOrCreateCampaignProfile();

                _isBootstrapped = true;
                _startupErrorMessage = null;
                _hudView?.BindBalanceConfig(_balanceConfig);
                _hudView?.SetPlayerName(_campaignProfile.PlayerName);
                _hudView?.SetSelectedDifficulty(_campaignProfile.Difficulty);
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
            bool hasSave = _saveStorage != null && _saveStorage.HasSavedBattle();
            _hudView?.ShowMainMenu(hasSave);
            _hudView?.SetMainMenuContinueLevel(_campaignProfile.UnlockedLevelIndex);
            _hudView?.SetSelectedDifficulty(_campaignProfile.Difficulty);
            _audioController?.PlayMenuBgm();
        }

        public void ContinueFromHighestUnlockedLevel()
        {
            if (!_isBootstrapped)
            {
                return;
            }

            LevelDefinition targetLevel = FindLevelByIndex(_campaignProfile.UnlockedLevelIndex) ?? FindLevelByIndex(1);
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
                if (!_campaignProfile.IsLevelUnlocked(level.LevelIndex))
                {
                    _audioController?.PlayErrorCue();
                    _hudView?.ShowNotification(
                        $"Màn {level.LevelIndex} đang bị khóa! Hãy chiến thắng Màn {level.LevelIndex - 1} trước (hoặc nhập mã mở khóa trong Cài đặt).",
                        isError: true);
                    return;
                }

                _activeLevel = level;
                _activeInitialSquad = NormalizeSquadSelectionsForLevel(level, initialSquadOverride);
                _hudView?.SetPlayerName(_campaignProfile.PlayerName);
                _hudView?.ShowSquadPrep(level, _campaignProfile.UnlockedLevelIndex, _activeInitialSquad);
                _audioController?.PlayMenuBgm();

                if (_level1TutorialView != null)
                {
                    if (Level1TutorialView.ShouldActivateForSquadPrep(level.LevelIndex) &&
                        !_campaignProfile.HasCompletedSquadPrepTutorial)
                    {
                        _level1TutorialView.StartForLevel1SquadPrep(level, _hudView, _balanceConfig);
                    }
                    else
                    {
                        _level1TutorialView.ClearAndHide();
                    }
                }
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
            if (!_campaignProfile.IsLevelUnlocked(level.LevelIndex))
            {
                throw new InvalidMoveException(
                    $"Level {level.LevelIndex} is locked. Clear level {level.LevelIndex - 1} first.");
            }

            _squadSetupValidator.ValidateSquad(level, squad);

            DifficultyConfig difficultyConfig = _balanceConfig.GetDifficultyConfig(_campaignProfile.Difficulty);
            IReadOnlyList<ISkill> tacticalSkills = _unitFactory.CreatePlayerTacticalSkills();
            var session = new BattleSession(
                level,
                _balanceConfig,
                tacticalSkills,
                initialPhase: TurnPhase.SquadPrep,
                difficulty: _campaignProfile.Difficulty);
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

        public IReadOnlyList<SaveSlotInfo> GetSaveSlots()
        {
            if (_saveStorage == null)
            {
                return Array.Empty<SaveSlotInfo>();
            }

            return _saveStorage.GetSaveSlots();
        }

        public void OpenLoadSlotMenu()
        {
            if (!_isBootstrapped || _saveStorage == null)
            {
                return;
            }

            _pendingSaveSnapshot = null;
            _pendingDefaultSaveName = null;
            _inputAdapter?.SetBoardInputEnabled(false);

            IReadOnlyList<SaveSlotInfo> slots = _saveStorage.GetSaveSlots();
            _hudView?.ShowLoadSlotsModal(slots);
        }

        public void OpenSaveSlotMenu()
        {
            if (!_isBootstrapped || _saveStorage == null || _battleController == null)
            {
                return;
            }

            if (!_battleController.TryCreatePendingSaveSnapshot(out BattleSnapshot snapshot, out string defaultSaveName))
            {
                return;
            }

            _pendingSaveSnapshot = snapshot;
            _pendingDefaultSaveName = defaultSaveName;
            _inputAdapter?.SetBoardInputEnabled(false);

            IReadOnlyList<SaveSlotInfo> slots = _saveStorage.GetSaveSlots();
            int levelIndex = _activeLevel != null
                ? _activeLevel.LevelIndex
                : JsonSaveStorage.ExtractLevelNumber(snapshot.LevelId);

            if (_saveStorage.AreAllSlotsFull())
            {
                _hudView?.ShowSaveFullDeleteModal(slots, defaultSaveName, levelIndex, snapshot.CurrentRound);
            }
            else
            {
                _hudView?.ShowSaveNewModal(slots, defaultSaveName, levelIndex, snapshot.CurrentRound);
            }
        }

        public bool SavePendingBattleToEmptySlot(int slotIndex, string customSaveName)
        {
            if (!_isBootstrapped || _saveStorage == null)
            {
                return false;
            }

            BattleSnapshot snapshot = _pendingSaveSnapshot;
            if (snapshot == null &&
                (_battleController == null || !_battleController.TryCreatePendingSaveSnapshot(out snapshot, out _)))
            {
                return false;
            }

            try
            {
                SaveSlotInfo targetInfo = _saveStorage.GetSaveSlotInfo(slotIndex);
                if (targetInfo.IsOccupied)
                {
                    if (_saveStorage.AreAllSlotsFull())
                    {
                        int lvlIdx = _activeLevel != null
                            ? _activeLevel.LevelIndex
                            : JsonSaveStorage.ExtractLevelNumber(snapshot.LevelId);
                        string fallbackName = string.IsNullOrWhiteSpace(customSaveName)
                            ? (_pendingDefaultSaveName ?? JsonSaveStorage.FormatDefaultSaveName(snapshot.LevelId, snapshot.CurrentRound))
                            : customSaveName;
                        _hudView?.ShowSaveFullDeleteModal(_saveStorage.GetSaveSlots(), fallbackName, lvlIdx, snapshot.CurrentRound);
                    }
                    else
                    {
                        _audioController?.PlayErrorCue();
                        _hudView?.ShowNotification($"Ô lưu {slotIndex} đã có dữ liệu. Hãy chọn một ô trống.", isError: true);
                    }

                    return false;
                }

                SaveSlotInfo saved = _saveStorage.SaveBattleToSlot(slotIndex, snapshot, customSaveName);
                _pendingSaveSnapshot = null;
                _pendingDefaultSaveName = null;
                _hudView?.HideSaveLoadModal();
                RestoreBoardInputAfterModalClosed();

                _audioController?.PlayUiClick();
                _hudView?.ShowNotification($"Đã lưu \"{saved.SaveName}\" vào Ô {saved.SlotIndex}/{_saveStorage.MaxSaveSlots}!");
                return true;
            }
            catch (SaveCorruptedException ex)
            {
                LogTechnicalError($"[GameBootstrap] Save to slot {slotIndex} failed: {ex.Message}");
                _audioController?.PlayErrorCue();
                _hudView?.ShowNotification(UserFacingErrorFormatter.FormatSaveError(ex), isError: true);
                return false;
            }
        }

        public bool ReplaceSaveSlotWithPendingBattle(int slotIndexToDelete, string customSaveName)
        {
            if (!_isBootstrapped || _saveStorage == null)
            {
                return false;
            }

            BattleSnapshot snapshot = _pendingSaveSnapshot;
            if (snapshot == null &&
                (_battleController == null || !_battleController.TryCreatePendingSaveSnapshot(out snapshot, out _)))
            {
                return false;
            }

            try
            {
                SaveSlotInfo oldSlot = _saveStorage.GetSaveSlotInfo(slotIndexToDelete);
                string oldLabel = oldSlot.Status == SaveSlotStatus.Valid
                    ? oldSlot.SaveName
                    : $"Ô {slotIndexToDelete}";

                SaveSlotInfo saved = _saveStorage.DeleteAndSaveBattleToSlot(slotIndexToDelete, snapshot, customSaveName);
                _pendingSaveSnapshot = null;
                _pendingDefaultSaveName = null;
                _hudView?.HideSaveLoadModal();
                RestoreBoardInputAfterModalClosed();

                _audioController?.PlayUiClick();
                _hudView?.ShowNotification(
                    $"Đã xóa vĩnh viễn \"{oldLabel}\" và lưu \"{saved.SaveName}\" vào Ô {saved.SlotIndex}/{_saveStorage.MaxSaveSlots}!");
                return true;
            }
            catch (SaveCorruptedException ex)
            {
                LogTechnicalError($"[GameBootstrap] Replace save slot {slotIndexToDelete} failed: {ex.Message}");
                _audioController?.PlayErrorCue();
                _hudView?.ShowNotification(UserFacingErrorFormatter.FormatSaveError(ex), isError: true);
                return false;
            }
        }

        public bool DeleteSaveSlot(int slotIndex)
        {
            if (!_isBootstrapped || _saveStorage == null)
            {
                return false;
            }

            try
            {
                SaveSlotInfo oldSlot = _saveStorage.GetSaveSlotInfo(slotIndex);
                string oldLabel = oldSlot.Status == SaveSlotStatus.Valid
                    ? oldSlot.SaveName
                    : $"Ô {slotIndex}";

                _saveStorage.DeleteSaveSlot(slotIndex);
                _audioController?.PlayUiClick();

                if (_hudView != null && _hudView.CurrentSaveLoadModalMode == SaveLoadModalMode.Load)
                {
                    _hudView.ShowLoadSlotsModal(_saveStorage.GetSaveSlots());
                }

                _hudView?.ShowNotification($"Đã xóa vĩnh viễn tệp lưu \"{oldLabel}\" ở Ô {slotIndex}.");
                return true;
            }
            catch (SaveCorruptedException ex)
            {
                LogTechnicalError($"[GameBootstrap] Delete save slot {slotIndex} failed: {ex.Message}");
                _audioController?.PlayErrorCue();
                _hudView?.ShowNotification(UserFacingErrorFormatter.FormatDeleteSaveError(ex), isError: true);
                return false;
            }
        }

        public void CancelSaveLoadModal()
        {
            _pendingSaveSnapshot = null;
            _pendingDefaultSaveName = null;
            _hudView?.HideSaveLoadModal();
            RestoreBoardInputAfterModalClosed();
        }

        public bool LoadSavedBattle()
        {
            if (!_isBootstrapped || _saveStorage == null)
            {
                return false;
            }

            IReadOnlyList<SaveSlotInfo> slots = _saveStorage.GetSaveSlots();
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].IsLoadable)
                {
                    return LoadSavedBattleFromSlot(slots[i].SlotIndex);
                }
            }

            return LoadSavedBattleFromSlot(1);
        }

        public bool LoadSavedBattleFromSlot(int slotIndex)
        {
            if (!_isBootstrapped || _saveStorage == null)
            {
                return false;
            }

            try
            {
                SaveSlotInfo slotInfo = _saveStorage.GetSaveSlotInfo(slotIndex);
                BattleSnapshot snapshot = _saveStorage.LoadBattleFromSlot(slotIndex);
                LevelDefinition level = _levelRepository.LoadLevel(snapshot.LevelId);
                BattleSession restoredSession = BattleSession.FromSnapshot(level, _balanceConfig, snapshot, _unitFactory);

                int prevUnlocked = _campaignProfile.UnlockedLevelIndex;
                _campaignProfile.EnsureUnlockedAtLeast(snapshot.UnlockedLevelIndex);
                bool profileChanged = _campaignProfile.UnlockedLevelIndex != prevUnlocked;
                if (CampaignProfile.TryValidatePlayerName(snapshot.PlayerName, out string loadedName, out _) &&
                    !string.Equals(_campaignProfile.PlayerName, loadedName, StringComparison.Ordinal))
                {
                    _campaignProfile.SetPlayerName(loadedName);
                    profileChanged = true;
                }

                if (profileChanged)
                {
                    PersistCampaignProfileSafe();
                }

                _campaignTotalScore = snapshot.CampaignTotalScore;
                _activeLevel = level;
                _activeInitialSquad = snapshot.InitialSquadDeployment.Count > 0
                    ? new List<SquadSlotSelection>(snapshot.InitialSquadDeployment)
                    : BuildDefaultSquadSelections(level);

                _pendingSaveSnapshot = null;
                _pendingDefaultSaveName = null;
                _hudView?.HideSaveLoadModal();
                _hudView?.SetPlayerName(_campaignProfile.PlayerName);

                ActivateSession(restoredSession, level);
                string displayName = !string.IsNullOrWhiteSpace(slotInfo.SaveName)
                    ? slotInfo.SaveName
                    : JsonSaveStorage.FormatDefaultSaveName(level.LevelId, restoredSession.CurrentRound);
                _hudView?.ShowNotification(
                    $"Đã nạp \"{displayName}\" (Màn {level.LevelIndex} — Lượt {restoredSession.CurrentRound}).");
                return true;
            }
            catch (SaveCorruptedException ex)
            {
                LogTechnicalError($"[GameBootstrap] Save slot {slotIndex} corrupted: {ex.Message}");
                _audioController?.PlayErrorCue();
                if (_hudView != null && _hudView.CurrentSaveLoadModalMode == SaveLoadModalMode.Load)
                {
                    _hudView.ShowLoadSlotsModal(_saveStorage.GetSaveSlots());
                }

                _hudView?.ShowNotification(UserFacingErrorFormatter.FormatLoadError(ex), isError: true);
                return false;
            }
            catch (InvalidLevelDataException ex)
            {
                LogTechnicalError($"[GameBootstrap] Level referenced by save slot {slotIndex} is invalid: {ex.Message}");
                _audioController?.PlayErrorCue();
                _hudView?.ShowNotification(UserFacingErrorFormatter.FormatLoadError(ex), isError: true);
                return false;
            }
        }

        public void RestartCurrentBattle()
        {
            if (!_isBootstrapped || _activeLevel == null)
            {
                return;
            }

            IReadOnlyList<SquadSlotSelection> squadToUse = _activeInitialSquad != null && _activeInitialSquad.Count > 0
                ? _activeInitialSquad
                : BuildDefaultSquadSelections(_activeLevel);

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

            LevelDefinition nextLevel = FindLevelByIndex(_activeLevel.LevelIndex + 1);
            if (nextLevel == null)
            {
                OpenHighScores();
                return;
            }

            OpenSquadPrep(nextLevel.LevelId);
        }

        public void OpenHighScores()
        {
            OpenHighScores(initialLevelIndex: null);
        }

        public void OpenHighScores(int? initialLevelIndex)
        {
            if (!_isBootstrapped)
            {
                return;
            }

            _level1TutorialView?.ClearAndHide();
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
            _level1TutorialView?.NotifyPhaseChanged(phase);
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
            _level1TutorialView?.ClearAndHide();

            if (_inputAdapter != null)
            {
                _inputAdapter.SetBoardInputEnabled(false);
            }

            int levelIndex = _activeLevel != null ? _activeLevel.LevelIndex : 1;
            bool hasNextLevel = FindLevelByIndex(levelIndex + 1) != null;

            if (outcome == BattleOutcome.Victory)
            {
                _campaignTotalScore += breakdown.TotalScore;
                if (_campaignProfile.UnlockNextLevelAfterVictory(levelIndex))
                {
                    PersistCampaignProfileSafe();
                    _hudView?.SetMainMenuContinueLevel(_campaignProfile.UnlockedLevelIndex);
                }

                SubmitHighScore(_campaignProfile.PlayerName);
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
                _hudView.SetPlayerName(_campaignProfile.PlayerName);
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
                if (_hudView != null)
                {
                    _activeTurnManager.Subscribe(_hudView);
                }

                if (_audioController != null)
                {
                    _activeTurnManager.Subscribe(_audioController);
                }
            }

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

            _battleController.Initialize(
                _inputAdapter,
                _activeTurnManager,
                _ruleEngine,
                _pathfinder,
                _saveStorage,
                _battleView,
                _hudView,
                _audioController,
                () => _campaignProfile.UnlockedLevelIndex,
                () => _campaignTotalScore,
                () => OpenLoadSlotMenu(),
                _inputAdapter,
                () => OpenSaveSlotMenu(),
                _moveValidator,
                () => _campaignProfile.PlayerName);

            _activeTurnManager.StartBattle();

            if (_level1TutorialView != null)
            {
                if (Level1TutorialView.ShouldActivateForLevel(level.LevelIndex, session.CurrentPhase) &&
                    !_campaignProfile.HasCompletedBattleTutorial)
                {
                    _level1TutorialView.StartForLevel1(session, _battleView, _hudView, cam);
                }
                else
                {
                    _level1TutorialView.ClearAndHide();
                }
            }

            return _battleController;
        }

        private void TeardownActiveBattle()
        {
            CancelPendingBattleResultDelay();
            _pendingSaveSnapshot = null;
            _pendingDefaultSaveName = null;
            _hudView?.HideSaveLoadModal();

            if (_battleController != null)
            {
                _battleController.Detach();
            }

            if (_activeTurnManager != null)
            {
                _activeTurnManager.Unsubscribe(this);
                if (_battleView != null)
                {
                    _activeTurnManager.Unsubscribe(_battleView);
                }

                if (_hudView != null)
                {
                    _activeTurnManager.Unsubscribe(_hudView);
                }

                if (_audioController != null)
                {
                    _activeTurnManager.Unsubscribe(_audioController);
                    _audioController.BindWeaponLookup(null);
                }

                _activeTurnManager = null;
            }

            if (_audioController != null)
            {
                _audioController.SetPausedDucking(false);
            }

            if (_battleView != null)
            {
                _battleView.ClearDownstreamObservers();
                _battleView.SetEnemyActionStatusCallback(null);
                _battleView.ClearBoard();
            }

            _level1TutorialView?.ClearAndHide();
            _hudView?.ClearActiveBattleState();

            if (_inputAdapter != null)
            {
                _inputAdapter.ClearPendingCommands();
                _inputAdapter.SetBoardInputEnabled(false);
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
            if (_audioController != null)
            {
                _audioController.OnAudioStateChanged += HandleAudioStateChanged;
            }

            if (_battleController != null)
            {
                _battleController.OnDeploymentUnitSelected += HandleDeploymentUnitSelected;
                _battleController.OnPlayerUnitSelected += HandlePlayerUnitSelected;
                _battleController.OnPlayerFirstMoveCompleted += HandlePlayerFirstMoveCompleted;
            }

            if (_level1TutorialView != null)
            {
                _level1TutorialView.OnTutorialStepAdvanced += HandleUiFeedbackClicked;
                _level1TutorialView.OnTutorialDismissed += HandleUiFeedbackClicked;
                _level1TutorialView.OnTutorialCompleted += HandleLevel1TutorialCompleted;
            }

            if (_hudView == null)
            {
                return;
            }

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
            if (_audioController != null)
            {
                _audioController.OnAudioStateChanged -= HandleAudioStateChanged;
            }

            if (_battleController != null)
            {
                _battleController.OnDeploymentUnitSelected -= HandleDeploymentUnitSelected;
                _battleController.OnPlayerUnitSelected -= HandlePlayerUnitSelected;
                _battleController.OnPlayerFirstMoveCompleted -= HandlePlayerFirstMoveCompleted;
            }

            if (_level1TutorialView != null)
            {
                _level1TutorialView.OnTutorialStepAdvanced -= HandleUiFeedbackClicked;
                _level1TutorialView.OnTutorialDismissed -= HandleUiFeedbackClicked;
                _level1TutorialView.OnTutorialCompleted -= HandleLevel1TutorialCompleted;
            }

            if (_hudView == null)
            {
                return;
            }

            _hudView.OnNewCampaignClicked -= HandleNewCampaignClicked;
            _hudView.OnContinueCampaignClicked -= HandleContinueCampaignClicked;
            _hudView.OnContinueClicked -= HandleContinueClicked;
            _hudView.OnHighScoresClicked -= HandleHighScoresClicked;
            _hudView.OnExitGameClicked -= HandleExitGameClicked;
            _hudView.OnLevelSelected -= HandleLevelSelected;
            _hudView.OnStartBattleClicked -= HandleStartBattleClicked;
            _hudView.OnBackToMenuClicked -= HandleBackToMenuClicked;
            _hudView.OnReturnToSquadPrepClicked -= HandleReturnToSquadPrepClicked;
            _hudView.OnPauseClicked -= HandlePauseClicked;
            _hudView.OnResumeClicked -= HandleResumeClicked;
            _hudView.OnSaveClicked -= HandleSaveClicked;
            _hudView.OnLoadClicked -= HandleContinueClicked;
            _hudView.OnRestartClicked -= HandleRestartClicked;
            _hudView.OnNextLevelClicked -= HandleNextLevelClicked;
            _hudView.OnEndTurnClicked -= HandleEndTurnClicked;
            _hudView.OnWaitClicked -= HandleWaitClicked;
            _hudView.OnCycleUnitClicked -= HandleCycleUnitClicked;
            _hudView.OnSkillSlotClicked -= HandleSkillSlotClicked;
            _hudView.OnTacticalSkillSlotClicked -= HandleTacticalSkillSlotClicked;
            _hudView.OnRetryBootstrapClicked -= HandleRetryBootstrapClicked;
            _hudView.OnResetHighScoresClicked -= HandleResetHighScoresClicked;
            _hudView.OnResetHighScoresForLevelClicked -= HandleResetHighScoresForLevelClicked;
            _hudView.OnBgmVolumeChanged -= HandleBgmVolumeChanged;
            _hudView.OnSfxVolumeChanged -= HandleSfxVolumeChanged;
            _hudView.OnToggleBgmMuteClicked -= HandleToggleBgmMuteClicked;
            _hudView.OnToggleSfxMuteClicked -= HandleToggleSfxMuteClicked;
            _hudView.OnToggleAllAudioMuteClicked -= HandleToggleAllAudioMuteClicked;
            _hudView.OnDifficultyChanged -= HandleDifficultyChanged;
            _hudView.OnReplaySquadTutorialClicked -= HandleReplaySquadTutorialClicked;
            _hudView.OnReplayBattleTutorialClicked -= HandleReplayBattleTutorialClicked;
            _hudView.OnUiFeedbackClicked -= HandleUiFeedbackClicked;
            _hudView.OnSaveToEmptySlotConfirmed -= HandleSaveToEmptySlotConfirmed;
            _hudView.OnSaveReplaceSlotConfirmed -= HandleSaveReplaceSlotConfirmed;
            _hudView.OnLoadSlotSelected -= HandleLoadSlotSelected;
            _hudView.OnDeleteSaveSlotRequested -= HandleDeleteSaveSlotRequested;
            _hudView.OnSaveLoadModalCancelled -= HandleSaveLoadModalCancelled;
            _hudView.OnOpenSettingsClicked -= HandleOpenSettingsClicked;
            _hudView.OnCloseSettingsClicked -= HandleCloseSettingsClicked;
            _hudView.OnUnlockCodeSubmitted -= HandleUnlockCodeSubmitted;
            _hudView.OnPlayerNameConfirmed -= HandlePlayerNameConfirmed;
            _hudView.OnPlayerNameCancelled -= HandlePlayerNameCancelled;
        }

        private void HandleAudioStateChanged(bool isBgmMuted, bool isSfxMuted)
        {
            _hudView?.RefreshAudioButtonStates(isBgmMuted, isSfxMuted);
        }

        private void HandleUiFeedbackClicked()
        {
            _audioController?.PlayUiClick();
        }

        private void HandleDeploymentUnitSelected(string unitId)
        {
            _level1TutorialView?.NotifyDeploymentUnitSelected();
        }

        private void HandlePlayerUnitSelected(string unitId)
        {
            _level1TutorialView?.NotifyFirstMoveUnitSelected();
        }

        private void HandlePlayerFirstMoveCompleted(string unitId, int mpSpent, int remainingMp, int maxMp)
        {
            _level1TutorialView?.NotifyFirstPlayerUnitMoved(unitId, mpSpent, remainingMp, maxMp);
        }

        private void HandleLevel1TutorialCompleted(TutorialMode completedMode)
        {
            if (_campaignProfile == null)
            {
                return;
            }

            if (completedMode == TutorialMode.SquadPrep && !_campaignProfile.HasCompletedSquadPrepTutorial)
            {
                _campaignProfile.MarkSquadPrepTutorialCompleted();
                PersistCampaignProfileSafe();
            }
            else if (completedMode == TutorialMode.Battle && !_campaignProfile.HasCompletedBattleTutorial)
            {
                _campaignProfile.MarkBattleTutorialCompleted();
                PersistCampaignProfileSafe();
            }
        }

        private void HandleReplaySquadTutorialClicked()
        {
            _audioController?.PlayUiClick();
            if (_activeLevel != null && _activeLevel.LevelIndex == 1 && _level1TutorialView != null)
            {
                _level1TutorialView.StartForLevel1SquadPrep(_activeLevel, _hudView, _balanceConfig, isManualReplay: true);
            }
        }

        private void HandleReplayBattleTutorialClicked()
        {
            _audioController?.PlayUiClick();
            if (_activeTurnManager != null && _activeTurnManager.Session.LevelIndex == 1 && _level1TutorialView != null)
            {
                Camera cam = _battleCamera != null ? _battleCamera : Camera.main;
                _level1TutorialView.StartForLevel1(
                    _activeTurnManager.Session,
                    _battleView,
                    _hudView,
                    cam,
                    isManualReplay: true);
            }
        }

        public void OpenSettingsMenu()
        {
            if (!_isBootstrapped)
            {
                return;
            }

            float bgmVolume = _audioController != null ? _audioController.BgmVolume : 0.55f;
            float sfxVolume = _audioController != null ? _audioController.SfxVolume : 0.80f;
            _hudView?.ShowSettingsModal(bgmVolume, sfxVolume, _campaignProfile.UnlockedLevelIndex, _campaignProfile.Difficulty);
        }

        public void SetDifficulty(DifficultyLevel difficulty)
        {
            if (!_isBootstrapped)
            {
                return;
            }

            _campaignProfile.SetDifficulty(difficulty);
            PersistCampaignProfileSafe();
            _hudView?.SetSelectedDifficulty(_campaignProfile.Difficulty);
            _audioController?.PlayUiClick();
            DifficultyConfig cfg = _balanceConfig?.GetDifficultyConfig(_campaignProfile.Difficulty);
            string displayName = cfg != null ? cfg.DisplayName : _campaignProfile.Difficulty.ToString();
            _hudView?.ShowNotification($"Đã chọn mức độ khó: {displayName}.");
        }

        public void CloseSettingsMenu()
        {
            _hudView?.HideSettingsModal();
        }

        public bool TryRedeemUnlockCode(string code, out string message)
        {
            if (!_isBootstrapped)
            {
                message = "Hệ thống chưa khởi tạo xong.";
                return false;
            }

            bool wasAlreadyUnlockedAll = _campaignProfile.AreAllLevelsUnlocked;
            if (_campaignProfile.TryUnlockAllLevelsWithCode(code))
            {
                PersistCampaignProfileSafe();
                _audioController?.PlayUiClick();
                message = !wasAlreadyUnlockedAll
                    ? "Mã hợp lệ! Đã mở khóa toàn bộ 7/7 màn chơi."
                    : "Mã hợp lệ! Toàn bộ 7/7 màn chơi đã được mở khóa sẵn.";
                _hudView?.SetMainMenuContinueLevel(_campaignProfile.UnlockedLevelIndex);
                _hudView?.ShowUnlockCodeResult(true, message, _campaignProfile.UnlockedLevelIndex);
                _hudView?.ShowNotification(message);
                return true;
            }

            _audioController?.PlayErrorCue();
            message = "Mã mở khóa không đúng. Vui lòng kiểm tra lại!";
            _hudView?.ShowUnlockCodeResult(false, message, _campaignProfile.UnlockedLevelIndex);
            return false;
        }

        public bool ConfirmNewCampaignPlayerName(string rawPlayerName)
        {
            if (!_isBootstrapped)
            {
                return false;
            }

            if (!CampaignProfile.TryValidatePlayerName(rawPlayerName, out string normalized, out string error))
            {
                _audioController?.PlayErrorCue();
                _hudView?.ShowPlayerNameError(error);
                return false;
            }

            _campaignProfile.SetPlayerName(normalized);
            _campaignTotalScore = 0;
            PersistCampaignProfileSafe();
            _hudView?.SetPlayerName(_campaignProfile.PlayerName);
            _hudView?.HidePlayerNameModal();
            _audioController?.PlayUiClick();

            LevelDefinition firstLevel = FindLevelByIndex(1);
            if (firstLevel != null)
            {
                OpenSquadPrep(firstLevel.LevelId);
                _hudView?.ShowNotification($"Chào mừng Chỉ huy {_campaignProfile.PlayerName}! Hãy chuẩn bị đội hình cho Màn 1.");
            }

            return true;
        }

        public void CancelPlayerNameModal()
        {
            _hudView?.HidePlayerNameModal();
        }

        private CampaignProfile LoadOrCreateCampaignProfile()
        {
            if (_profileStorage == null)
            {
                return new CampaignProfile();
            }

            try
            {
                return _profileStorage.LoadCampaignProfile() ?? new CampaignProfile();
            }
            catch (SaveCorruptedException ex)
            {
                LogTechnicalError($"[GameBootstrap] Campaign profile corrupted, resetting to default: {ex.Message}");
                return new CampaignProfile();
            }
        }

        private void PersistCampaignProfileSafe()
        {
            if (_profileStorage == null || _campaignProfile == null)
            {
                return;
            }

            try
            {
                _profileStorage.SaveCampaignProfile(_campaignProfile);
            }
            catch (SaveCorruptedException ex)
            {
                LogTechnicalError($"[GameBootstrap] Failed to persist campaign profile: {ex.Message}");
            }
        }

        private void HandleNewCampaignClicked()
        {
            _audioController?.PlayUiClick();
            if (_hudView != null)
            {
                _hudView.ShowPlayerNameModal(_campaignProfile.PlayerName);
                return;
            }

            LevelDefinition firstLevel = FindLevelByIndex(1);
            if (firstLevel != null)
            {
                OpenSquadPrep(firstLevel.LevelId);
            }
        }

        private void HandleOpenSettingsClicked()
        {
            _audioController?.PlayUiClick();
            OpenSettingsMenu();
        }

        private void HandleCloseSettingsClicked()
        {
            _audioController?.PlayUiClick();
            CloseSettingsMenu();
        }

        private void HandleUnlockCodeSubmitted(string code)
        {
            TryRedeemUnlockCode(code, out _);
        }

        private void HandlePlayerNameConfirmed(string normalizedName)
        {
            ConfirmNewCampaignPlayerName(normalizedName);
        }

        private void HandlePlayerNameCancelled()
        {
            _audioController?.PlayUiClick();
            CancelPlayerNameModal();
        }

        private void HandleContinueCampaignClicked()
        {
            _audioController?.PlayUiClick();
            ContinueFromHighestUnlockedLevel();
        }

        private void HandleDifficultyChanged(DifficultyLevel difficulty)
        {
            SetDifficulty(difficulty);
        }

        private void HandleContinueClicked()
        {
            _audioController?.PlayUiClick();
            OpenLoadSlotMenu();
        }

        private void HandleHighScoresClicked()
        {
            _audioController?.PlayUiClick();
            OpenHighScores();
        }

        private void HandleLevelSelected(string levelId)
        {
            _audioController?.PlayUiClick();
            OpenSquadPrep(levelId);
        }

        private void HandleBackToMenuClicked()
        {
            _audioController?.PlayUiClick();
            OpenMainMenu();
        }

        private void HandleReturnToSquadPrepClicked()
        {
            _audioController?.PlayUiClick();
            ReturnToCurrentLevelSquadPrep();
        }

        private void HandleRestartClicked()
        {
            _audioController?.PlayUiClick();
            RestartCurrentBattle();
        }

        private void HandleNextLevelClicked()
        {
            _audioController?.PlayUiClick();
            ProceedToNextLevel();
        }

        private void HandleRetryBootstrapClicked()
        {
            _audioController?.PlayUiClick();
            RetryBootstrap();
        }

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

        private void HandlePauseClicked()
        {
            _audioController?.PlayUiClick();
            _battleController?.TogglePause();
        }

        private void HandleResumeClicked()
        {
            _audioController?.PlayUiClick();
            _battleController?.SetPaused(false);
        }

        private void HandleSaveClicked()
        {
            _audioController?.PlayUiClick();
            OpenSaveSlotMenu();
        }

        private void HandleSaveToEmptySlotConfirmed(int slotIndex, string customSaveName)
        {
            SavePendingBattleToEmptySlot(slotIndex, customSaveName);
        }

        private void HandleSaveReplaceSlotConfirmed(int slotIndexToDelete, string customSaveName)
        {
            ReplaceSaveSlotWithPendingBattle(slotIndexToDelete, customSaveName);
        }

        private void HandleLoadSlotSelected(int slotIndex)
        {
            _audioController?.PlayUiClick();
            LoadSavedBattleFromSlot(slotIndex);
        }

        private void HandleDeleteSaveSlotRequested(int slotIndex)
        {
            DeleteSaveSlot(slotIndex);
        }

        private void HandleSaveLoadModalCancelled()
        {
            _audioController?.PlayUiClick();
            CancelSaveLoadModal();
        }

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

        private void HandleEndTurnClicked()
        {
            _battleController?.RequestEndTurn();
        }

        private void HandleWaitClicked()
        {
            _audioController?.PlayUiClick();
            _battleController?.RequestWaitSelectedUnit();
        }

        private void HandleCycleUnitClicked()
        {
            _audioController?.PlayUiClick();
            _battleController?.CycleNextReadyPlayerUnit();
        }

        private void HandleSkillSlotClicked(int slotIndex)
        {
            _battleController?.RequestSkillSlot(slotIndex);
        }

        private void HandleTacticalSkillSlotClicked(int slotIndex)
        {
            _battleController?.RequestTacticalSkillSlot(slotIndex);
        }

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

        private void HandleBgmVolumeChanged(float volume)
        {
            if (_audioController == null)
            {
                return;
            }

            if (volume > 0.001f && _audioController.IsBgmMuted)
            {
                _audioController.SetBgmMuted(false);
            }

            _audioController.SetBgmVolume(volume);
        }

        private void HandleSfxVolumeChanged(float volume)
        {
            if (_audioController == null)
            {
                return;
            }

            if (volume > 0.001f && _audioController.IsSfxMuted)
            {
                _audioController.SetSfxMuted(false);
            }

            _audioController.SetSfxVolume(volume);
        }

        private void HandleToggleBgmMuteClicked()
        {
            if (_audioController == null)
            {
                return;
            }

            _audioController.ToggleBgmMute();
            _audioController.PlayUiClick();
            _hudView?.ShowNotification(_audioController.IsBgmMuted ? "Đã tắt nhạc nền (BGM)." : "Đã bật nhạc nền (BGM).");
        }

        private void HandleToggleSfxMuteClicked()
        {
            if (_audioController == null)
            {
                return;
            }

            _audioController.ToggleSfxMute();
            if (!_audioController.IsSfxMuted)
            {
                _audioController.PlayUiClick();
            }

            _hudView?.ShowNotification(_audioController.IsSfxMuted ? "Đã tắt hiệu ứng âm thanh (SFX)." : "Đã bật hiệu ứng âm thanh (SFX).");
        }

        private void HandleToggleAllAudioMuteClicked()
        {
            if (_audioController == null)
            {
                return;
            }

            bool nextMuted = _audioController.ToggleAllMute();
            if (!nextMuted)
            {
                _audioController.PlayUiClick();
            }

            _hudView?.ShowNotification(nextMuted ? "Đã tắt toàn bộ âm thanh (BGM & SFX)." : "Đã bật lại âm thanh (BGM & SFX).");
        }

        private void HandleExitGameClicked()
        {
            TeardownActiveBattle();
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        private LevelDefinition FindLevelByIndex(int levelIndex)
        {
            if (_campaignLevels == null)
            {
                return null;
            }

            for (int i = 0; i < _campaignLevels.Count; i++)
            {
                if (_campaignLevels[i].LevelIndex == levelIndex)
                {
                    return _campaignLevels[i];
                }
            }

            return null;
        }

        private static List<SquadSlotSelection> NormalizeSquadSelectionsForLevel(
            LevelDefinition level,
            IReadOnlyList<SquadSlotSelection> sourceSelections)
        {
            if (sourceSelections == null || sourceSelections.Count == 0)
            {
                return new List<SquadSlotSelection>();
            }

            int maxAllowed = Math.Min(level.MaxSquadSlots, level.PlayerSpawnTiles.Count);
            var normalized = new List<SquadSlotSelection>(maxAllowed);
            for (int i = 0; i < sourceSelections.Count && normalized.Count < maxAllowed; i++)
            {
                UnitClass unitClass = sourceSelections[i].UnitClass;
                if (unitClass == UnitClass.Boss)
                {
                    continue;
                }

                // Always map onto the level's validated player spawn tiles (strictly within the first 2 rows)
                HexCoord spawnCoord = level.PlayerSpawnTiles[normalized.Count];
                normalized.Add(new SquadSlotSelection(unitClass, spawnCoord));
            }

            return normalized;
        }

        private static List<SquadSlotSelection> BuildDefaultSquadSelections(LevelDefinition level)
        {
            // Uses the 5 player unit classes (Sword, Axe, Lance, Archer, Shield)
            UnitClass[] defaultOrder =
            {
                UnitClass.Sword,
                UnitClass.Axe,
                UnitClass.Lance,
                UnitClass.Archer,
                UnitClass.Shield
            };

            var selections = new List<SquadSlotSelection>(level.PlayerSpawnTiles.Count);
            for (int i = 0; i < level.PlayerSpawnTiles.Count; i++)
            {
                selections.Add(new SquadSlotSelection(defaultOrder[i % defaultOrder.Length], level.PlayerSpawnTiles[i]));
            }

            return selections;
        }
    }
}
