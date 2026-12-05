using System;
using System.Collections.Generic;
using HexStrategy.App.Input;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Interfaces;
using UnityEngine;

namespace HexStrategy.App.View
{
    public enum TileHighlightKind
    {
        Selected = 0,
        Move = 1,
        Attack = 2,
        Skill = 3,
        Flanking = 4,
        Deployment = 5,
        EnemyActor = 6,
        EnemyTarget = 7,
        MovePath = 8,
        MoveBlocked = 9,
        SkillAreaPreview = 10
    }

    /// <summary>
    /// Thin 2D Battlefield View Adapter implementing IGameObserver.
    /// Renders layered HexGrid tiles (base + biome border + multi-variant terrain feature + defense flag),
    /// grounded medieval warrior silhouettes sized cleanly inside their hex cells with heavy armored idle breathing,
    /// weighted marching steps, row-ordered sorting, tactical highlights, and medieval combat/skill VFX.
    /// Contains ZERO game rules, damage formulas, or pathfinding logic.
    /// </summary>
    public sealed partial class BattleView : MonoBehaviour, IGameObserver
    {
        private static readonly float Sqrt3 = Mathf.Sqrt(3f);
        private const float HexHeightUnit = 2.0f;

        private const int SortTileBase = 0;
        private const int SortTileBorder = 10;
        private const int SortTerrainFeatureBase = 20;
        private const int SortDefenseFlag = 45;
        private const int SortTileHighlight = 50;
        private const int SortTileCostLabel = 55;
        private const int SortTileVfxFlash = 60;
        private const int SortGroundVfx = 28500;
        private const int SortCombatVfx = 29200;
        private const int SortFloatingText = 30500;

        [Header("Layout & Sizing")]
        [SerializeField] private float _hexSize = 1.0f;
        [Tooltip("Tỉ lệ kích thước quân thường (Sword, Axe, Lance, Archer, Shield) so với ô lục giác (~0.75 để nằm gọn và thấy rõ địa hình).")]
        [Range(0.50f, 0.90f)]
        [SerializeField] private float _normalUnitHexRatio = 0.75f;
        [Tooltip("Tỉ lệ kích thước Boss so với ô lục giác (~0.98 để nổi bật nhưng vẫn gọn trong ô).")]
        [Range(0.85f, 1.15f)]
        [SerializeField] private float _bossHexRatio = 0.98f;
        [Tooltip("Tỉ lệ ảnh địa hình tùy chỉnh bên trong ô lục giác.")]
        [Range(0.65f, 1.00f)]
        [SerializeField] private float _terrainFeatureHexRatio = 0.94f;
        [Tooltip("Hiện nhãn mã quân (SWD/AXE/...) dưới chân nhân vật.")]
        [SerializeField] private bool _showClassLabelOnCustomSprite = false;

        [Header("Armored Idle Breathing (Ground-Locked)")]
        [Tooltip("Hệ số nhịp thở giáp sắt tổng thể (1.0 = chuẩn 1.15–1.75 giây/nhịp, mượt liên tục).")]
        [Range(0.5f, 1.5f)]
        [SerializeField] private float _idleBreathSpeedScale = 1.0f;
        [Tooltip("Hệ số biên độ nhấp nhô nhịp thở (1.0 = chuẩn 2.4%–3.8% theo độ nặng binh chủng).")]
        [Range(0.5f, 1.5f)]
        [SerializeField] private float _idleBreathAmplitudeScale = 1.0f;

        [Header("Camera Micro-Shake")]
        [SerializeField] private Camera _battleCamera;
        [SerializeField] private bool _enableCameraShake = true;

        [Header("Animation & VFX Timing")]
        [SerializeField] private float _moveStepDuration = 0.14f;
        [SerializeField] private float _floatingTextLifetime = 0.85f;
        [Tooltip("Thời gian dừng ngắn sau khi một quân AI di chuyển xong (giây).")]
        [SerializeField] private float _enemyMoveBeatDelay = 0.18f;
        [Tooltip("Thời gian dừng ngắn sau khi một quân AI tấn công hoặc dùng kỹ năng (giây).")]
        [SerializeField] private float _enemyActionBeatDelay = 0.54f;
        [Tooltip("Thời gian dừng ngắn sau đòn phản công trong lượt AI (giây).")]
        [SerializeField] private float _enemyCounterBeatDelay = 0.36f;
        [Tooltip("Thời gian chuyển tiếp giữa hai quân AI kế tiếp nhau (giây).")]
        [SerializeField] private float _enemyUnitSwitchDelay = 0.24f;

        [Header("Optional Terrain Sprites")]
        [Tooltip("Ảnh địa hình Đồng bằng (Plain). Để trống sẽ dùng sprite lục giác thủ tục.")]
        [SerializeField] private Sprite _plainTileSprite;
        [Tooltip("Ảnh địa hình Rừng (Forest, ví dụ hình cái cây). Nền xanh rừng và viền ô vẫn được giữ để thấy rõ khi quân đứng lên.")]
        [SerializeField] private Sprite _forestTileSprite;
        [Tooltip("Ảnh địa hình Đồi (Hill).")]
        [SerializeField] private Sprite _hillTileSprite;
        [Tooltip("Ảnh địa hình Vật cản (Obstacle).")]
        [SerializeField] private Sprite _obstacleTileSprite;
        [Tooltip("Ảnh cờ Điểm Phòng thủ (Defense Point).")]
        [SerializeField] private Sprite _defenseFlagSprite;
        [Tooltip("Ảnh công trình Thành trì / Cổng thành ở các màn Thủ thành (mục tiêu cần bảo vệ).")]
        [SerializeField] private Sprite _defenseStructureSprite;

        [Header("Optional Unit Sprites")]
        [Tooltip("Ảnh quân Kiếm (Sword). Tự căn gọn theo đáy bàn chân trong ô.")]
        [SerializeField] private Sprite _swordSprite;
        [Tooltip("Ảnh quân Rìu (Axe). Tự căn gọn theo đáy bàn chân trong ô.")]
        [SerializeField] private Sprite _axeSprite;
        [Tooltip("Ảnh quân Thương (Lance). Tự căn gọn theo đáy bàn chân trong ô.")]
        [SerializeField] private Sprite _lanceSprite;
        [Tooltip("Ảnh quân Cung (Archer). Tự căn gọn theo đáy bàn chân trong ô.")]
        [SerializeField] private Sprite _archerSprite;
        [Tooltip("Ảnh quân Khiên (Shield). Tự căn gọn theo đáy bàn chân trong ô.")]
        [SerializeField] private Sprite _shieldSprite;
        [Tooltip("Ảnh Boss. Tự căn gọn theo đáy bàn chân trong ô.")]
        [SerializeField] private Sprite _bossSprite;

        private readonly Dictionary<HexCoord, SpriteRenderer> _highlightRenderers = new Dictionary<HexCoord, SpriteRenderer>();
        private readonly Dictionary<HexCoord, SpriteRenderer> _vfxTileFlashRenderers = new Dictionary<HexCoord, SpriteRenderer>();
        private readonly Dictionary<HexCoord, TextMesh> _tileCostLabels = new Dictionary<HexCoord, TextMesh>();
        private readonly Dictionary<HexCoord, TileHighlightKind> _baseTileHighlights = new Dictionary<HexCoord, TileHighlightKind>();
        private readonly Dictionary<HexCoord, int> _reachableMoveCosts = new Dictionary<HexCoord, int>();
        private readonly List<HexCoord> _activeHoverPreviewCoords = new List<HexCoord>();
        private readonly Dictionary<HexCoord, TileFlashState> _activeTileFlashes = new Dictionary<HexCoord, TileFlashState>();
        private readonly List<HexCoord> _expiredTileFlashes = new List<HexCoord>();
        private readonly Dictionary<string, UnitVisualHandle> _unitVisuals = new Dictionary<string, UnitVisualHandle>();
        private readonly List<MoveAnimationState> _activeMoveAnimations = new List<MoveAnimationState>();
        private readonly List<TransientSpriteVfxState> _activeSpriteVfxs = new List<TransientSpriteVfxState>();
        private readonly List<UnitMotionVfxState> _activeUnitMotions = new List<UnitMotionVfxState>();
        private readonly List<FloatingTextState> _floatingTexts = new List<FloatingTextState>();
        private readonly Dictionary<HexCoord, int> _floatingTextFrameStack = new Dictionary<HexCoord, int>();
        private readonly List<IGameObserver> _downstreamObservers = new List<IGameObserver>();
        private readonly List<EnemyPlaybackStep> _enemyPlaybackQueue = new List<EnemyPlaybackStep>();
        private readonly Dictionary<string, PlaybackUnitState> _playbackUnitStates = new Dictionary<string, PlaybackUnitState>();

        private ProceduralHexSpriteFactory _spriteFactory;
        private HexCoordinateMapper _mapper;
        private BattleSession _boundSession;
        private Transform _boardRoot;
        private Transform _vfxRoot;
        private DefenseStructureVisualHandle _defenseStructureVisual;
        private int _defenseStructurePlaybackHp;
        private Action<string> _onEnemyActionStatusChanged;

        private int _lastFloatingTextFrame = -1;
        private int _lastSkillFrame = -1;
        private string _lastSkillCasterId;
        private SkillType _lastSkillType;

        private bool _isPlaybackPaused;
        private bool _isRecordingEnemyTurn;
        private bool _isPlayingEnemyTurn;
        private int _enemyPlaybackIndex;
        private float _enemyPlaybackWaitTimer;
        private string _currentEnemyActorId;
        private bool _hasPendingTurnChange;
        private int _pendingNextRound;
        private TurnPhase _pendingNextPhase;
        private bool _hasPendingBattleEnd;
        private BattleOutcome _pendingBattleOutcome;
        private ScoreBreakdown _pendingScoreBreakdown;

        private float _cameraShakeDelay;
        private float _cameraShakeRemaining;
        private float _cameraShakeDuration;
        private float _cameraShakeAmplitude;
        private Vector3 _appliedCameraShakeOffset;
        private float _cameraShakeSeed;

        public HexCoordinateMapper Mapper => _mapper ?? (_mapper = new HexCoordinateMapper(_hexSize));
        public float NormalUnitHexRatio => _normalUnitHexRatio;
        public float BossHexRatio => _bossHexRatio;
        public bool IsPlayingEnemyTurn => _isRecordingEnemyTurn || _isPlayingEnemyTurn;

        public void BindCamera(Camera battleCamera)
        {
            if (_battleCamera != battleCamera)
            {
                ResetCameraShake();
                _battleCamera = battleCamera;
            }
        }

        public Sprite GetUnitDisplaySprite(UnitClass unitClass)
        {
            Faction defaultFaction = unitClass == UnitClass.Boss ? Faction.Enemy : Faction.Player;
            return GetUnitDisplaySprite(unitClass, defaultFaction);
        }

        public Sprite GetUnitDisplaySprite(UnitClass unitClass, Faction faction)
        {
            EnsureSpriteFactory();
            Sprite custom = GetUnitSprite(unitClass);
            return custom != null ? custom : _spriteFactory.GetWarriorSprite(unitClass, faction);
        }

        public bool HasCustomUnitSprite(UnitClass unitClass)
        {
            return GetUnitSprite(unitClass) != null;
        }

        public Sprite GetSkillIconSprite(SkillType skillType)
        {
            EnsureSpriteFactory();
            return _spriteFactory.GetSkillIconSprite(skillType);
        }

        public Sprite GetUiBorderFrameSprite()
        {
            EnsureSpriteFactory();
            return _spriteFactory.GetUiBorderFrameSprite();
        }

        public Sprite GetTutorialHandPointerSprite()
        {
            EnsureSpriteFactory();
            return _spriteFactory.GetTutorialHandPointerSprite();
        }

        public Sprite GetTutorialFocusRingSprite()
        {
            EnsureSpriteFactory();
            return _spriteFactory.GetRingSprite();
        }

        public Sprite GetGameLogoSprite()
        {
            EnsureSpriteFactory();
            return _spriteFactory.GetGameLogoSprite();
        }

        public Sprite GetDefenseStructureDisplaySprite()
        {
            EnsureSpriteFactory();
            return _defenseStructureSprite != null
                ? _defenseStructureSprite
                : _spriteFactory.GetDefenseStructureSprite();
        }

        public bool TryGetUnitWorldPosition(string unitId, out Vector3 worldPos)
        {
            if (!string.IsNullOrEmpty(unitId) &&
                _unitVisuals.TryGetValue(unitId, out UnitVisualHandle handle) &&
                handle.Root != null &&
                handle.Root.gameObject.activeInHierarchy)
            {
                worldPos = handle.Root.position;
                worldPos.z = 0f;
                return true;
            }

            if (!string.IsNullOrEmpty(unitId) && _boundSession != null)
            {
                Unit unit = _boundSession.GetUnitById(unitId);
                if (unit != null && unit.IsAlive)
                {
                    worldPos = Mapper.HexToWorld(unit.Position, 0f);
                    return true;
                }
            }

            worldPos = Vector3.zero;
            return false;
        }

        public void SetDownstreamObservers(params IGameObserver[] observers)
        {
            _downstreamObservers.Clear();
            if (observers == null)
            {
                return;
            }

            for (int i = 0; i < observers.Length; i++)
            {
                if (observers[i] != null && !ReferenceEquals(observers[i], this) && !_downstreamObservers.Contains(observers[i]))
                {
                    _downstreamObservers.Add(observers[i]);
                }
            }
        }

        public void ClearDownstreamObservers()
        {
            _downstreamObservers.Clear();
        }

        public void SetEnemyActionStatusCallback(Action<string> callback)
        {
            _onEnemyActionStatusChanged = callback;
        }

        public void SetPlaybackPaused(bool paused)
        {
            _isPlaybackPaused = paused;
            if (paused)
            {
                ResetCameraShake();
            }
        }

        private void EnsureSpriteFactory()
        {
            if (_spriteFactory == null)
            {
                _spriteFactory = new ProceduralHexSpriteFactory();
            }
        }

        private int ComputeUnitDepthSortBase(float worldY)
        {
            int yBucket = Mathf.Clamp(Mathf.RoundToInt((-worldY / Mathf.Max(0.1f, _hexSize)) * 8f), -400, 1400);
            return 5000 + yBucket * 10;
        }

        private int ComputeHpSortBase(float worldY)
        {
            int yBucket = Mathf.Clamp(Mathf.RoundToInt((-worldY / Mathf.Max(0.1f, _hexSize)) * 8f), -400, 1400);
            return 22000 + yBucket * 4;
        }

        private void Awake()
        {
            _spriteFactory = new ProceduralHexSpriteFactory();
            _mapper = new HexCoordinateMapper(_hexSize);
        }

        private void Update()
        {
            if (_isPlaybackPaused)
            {
                ResetCameraShake();
                return;
            }

            float dt = Time.deltaTime;
            UpdateMoveAnimations(dt);
            UpdateEnemyPlayback(dt);
            UpdateTileFlashes(dt);
            UpdateSpriteVfxs(dt);
            UpdateUnitMotions(dt);
            UpdateUnitHitFlashes(dt);
            UpdateUnitIdleBobbing();
            UpdateAmbientAuras();
            UpdateFloatingTexts(dt);
            UpdateCameraShake(dt);
        }

        private void OnDestroy()
        {
            ResetCameraShake();
            ClearBoard();
            if (_spriteFactory != null)
            {
                _spriteFactory.Dispose();
                _spriteFactory = null;
            }
        }

        public void BindSession(BattleSession session)
        {
            ClearBoard();
            _boundSession = session;
            if (session == null)
            {
                return;
            }

            if (_spriteFactory == null)
            {
                _spriteFactory = new ProceduralHexSpriteFactory();
            }

            _mapper = new HexCoordinateMapper(_hexSize);
            var rootObj = new GameObject("HexBoardRoot");
            rootObj.transform.SetParent(transform, worldPositionStays: false);
            _boardRoot = rootObj.transform;

            var vfxObj = new GameObject("CombatVfxRoot");
            vfxObj.transform.SetParent(_boardRoot, worldPositionStays: false);
            _vfxRoot = vfxObj.transform;

            BuildTiles(session.Grid);
            BuildUnits(session.Units);
            BuildDefenseStructure(session.DefenseStructure);
        }

        public void ClearBoard()
        {
            ResetCameraShake();
            _activeMoveAnimations.Clear();
            _activeTileFlashes.Clear();
            _expiredTileFlashes.Clear();
            _activeSpriteVfxs.Clear();
            _activeUnitMotions.Clear();
            _floatingTexts.Clear();
            _floatingTextFrameStack.Clear();
            _enemyPlaybackQueue.Clear();
            _playbackUnitStates.Clear();
            _highlightRenderers.Clear();
            _vfxTileFlashRenderers.Clear();
            _tileCostLabels.Clear();
            _baseTileHighlights.Clear();
            _reachableMoveCosts.Clear();
            _activeHoverPreviewCoords.Clear();
            _unitVisuals.Clear();
            _defenseStructureVisual = null;
            _defenseStructurePlaybackHp = 0;
            _boundSession = null;
            _lastSkillFrame = -1;
            _lastSkillCasterId = null;
            _isRecordingEnemyTurn = false;
            _isPlayingEnemyTurn = false;
            _isPlaybackPaused = false;
            _enemyPlaybackIndex = 0;
            _enemyPlaybackWaitTimer = 0f;
            _currentEnemyActorId = null;
            _hasPendingTurnChange = false;
            _hasPendingBattleEnd = false;
            _onEnemyActionStatusChanged?.Invoke(null);

            if (_boardRoot != null)
            {
                DestroySafe(_boardRoot.gameObject);
                _boardRoot = null;
                _vfxRoot = null;
            }
        }

        private static void DestroySafe(UnityEngine.Object obj)
        {
            if (obj == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(obj);
            }
            else
            {
                DestroyImmediate(obj);
            }
        }

        public void ClearHighlights()
        {
            _baseTileHighlights.Clear();
            _reachableMoveCosts.Clear();
            _activeHoverPreviewCoords.Clear();

            foreach (KeyValuePair<HexCoord, SpriteRenderer> pair in _highlightRenderers)
            {
                if (pair.Value != null)
                {
                    pair.Value.enabled = false;
                }
            }

            foreach (KeyValuePair<HexCoord, TextMesh> pair in _tileCostLabels)
            {
                SetTileCostLabelVisible(pair.Value, visible: false, text: string.Empty, color: Color.white);
            }
        }

        public void SetTileHighlight(HexCoord coord, TileHighlightKind kind)
        {
            if (!_highlightRenderers.TryGetValue(coord, out SpriteRenderer renderer) || renderer == null)
            {
                return;
            }

            _baseTileHighlights[coord] = kind;
            renderer.color = GetHighlightColor(kind);
            renderer.enabled = true;
        }

        public void SetMoveReachableTiles(IReadOnlyDictionary<HexCoord, int> reachableCosts)
        {
            _reachableMoveCosts.Clear();
            if (reachableCosts == null)
            {
                return;
            }

            foreach (KeyValuePair<HexCoord, int> pair in reachableCosts)
            {
                _reachableMoveCosts[pair.Key] = pair.Value;
                SetTileHighlight(pair.Key, TileHighlightKind.Move);
                if (_tileCostLabels.TryGetValue(pair.Key, out TextMesh label))
                {
                    SetTileCostLabelVisible(
                        label,
                        visible: true,
                        text: $"{pair.Value}MP",
                        color: GetMoveCostLabelColor(pair.Value));
                }
            }
        }

        public void ShowHoverMovePath(IReadOnlyList<HexCoord> path, int totalMoveCost)
        {
            ClearHoverPathPreview();
            if (path == null || path.Count < 2)
            {
                return;
            }

            for (int i = 1; i < path.Count; i++)
            {
                HexCoord coord = path[i];
                _activeHoverPreviewCoords.Add(coord);
                if (_highlightRenderers.TryGetValue(coord, out SpriteRenderer sr) && sr != null)
                {
                    sr.color = GetHighlightColor(TileHighlightKind.MovePath);
                    sr.enabled = true;
                }
            }

            HexCoord destination = path[path.Count - 1];
            if (_tileCostLabels.TryGetValue(destination, out TextMesh destLabel))
            {
                SetTileCostLabelVisible(
                    destLabel,
                    visible: true,
                    text: $"-{totalMoveCost} MP",
                    color: new Color(1.0f, 0.94f, 0.42f, 1.0f));
            }
        }

        public void ShowHoverSkillArea(IReadOnlyList<HexCoord> affectedCoords, TileHighlightKind kind = TileHighlightKind.SkillAreaPreview)
        {
            ClearHoverPathPreview();
            if (affectedCoords == null || affectedCoords.Count == 0)
            {
                return;
            }

            Color previewColor = GetHighlightColor(kind);
            for (int i = 0; i < affectedCoords.Count; i++)
            {
                HexCoord coord = affectedCoords[i];
                if (!_activeHoverPreviewCoords.Contains(coord))
                {
                    _activeHoverPreviewCoords.Add(coord);
                }

                if (_highlightRenderers.TryGetValue(coord, out SpriteRenderer sr) && sr != null)
                {
                    sr.color = previewColor;
                    sr.enabled = true;
                }
            }
        }

        public void ShowHoverBlockedTile(HexCoord coord, string shortBadgeText = null)
        {
            ClearHoverPathPreview();
            _activeHoverPreviewCoords.Add(coord);

            if (_highlightRenderers.TryGetValue(coord, out SpriteRenderer sr) && sr != null)
            {
                sr.color = GetHighlightColor(TileHighlightKind.MoveBlocked);
                sr.enabled = true;
            }

            if (!string.IsNullOrEmpty(shortBadgeText) && _tileCostLabels.TryGetValue(coord, out TextMesh label))
            {
                SetTileCostLabelVisible(
                    label,
                    visible: true,
                    text: shortBadgeText,
                    color: new Color(1.0f, 0.56f, 0.46f, 1.0f));
            }
        }

        public void ClearHoverPathPreview()
        {
            if (_activeHoverPreviewCoords.Count == 0)
            {
                return;
            }

            for (int i = 0; i < _activeHoverPreviewCoords.Count; i++)
            {
                HexCoord coord = _activeHoverPreviewCoords[i];
                if (_highlightRenderers.TryGetValue(coord, out SpriteRenderer sr) && sr != null)
                {
                    if (_baseTileHighlights.TryGetValue(coord, out TileHighlightKind baseKind))
                    {
                        sr.color = GetHighlightColor(baseKind);
                        sr.enabled = true;
                    }
                    else
                    {
                        sr.enabled = false;
                    }
                }

                if (_tileCostLabels.TryGetValue(coord, out TextMesh label))
                {
                    if (_reachableMoveCosts.TryGetValue(coord, out int moveCost))
                    {
                        SetTileCostLabelVisible(
                            label,
                            visible: true,
                            text: $"{moveCost}MP",
                            color: GetMoveCostLabelColor(moveCost));
                    }
                    else
                    {
                        SetTileCostLabelVisible(label, visible: false, text: string.Empty, color: Color.white);
                    }
                }
            }

            _activeHoverPreviewCoords.Clear();
        }

        public void FlashRejectedMoveTile(HexCoord coord)
        {
            FlashTile(coord, new Color(0.98f, 0.28f, 0.24f, 0.62f), 0.36f);
        }

        private static void SetTileCostLabelVisible(TextMesh label, bool visible, string text, Color color)
        {
            if (label == null)
            {
                return;
            }

            label.text = text;
            label.color = color;
            MeshRenderer mr = label.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.enabled = visible;
            }
        }

        private static Color GetMoveCostLabelColor(int moveCost)
        {
            if (moveCost <= 1)
            {
                return new Color(0.84f, 0.98f, 1.0f, 0.98f);
            }

            if (moveCost == 2)
            {
                return new Color(1.0f, 0.90f, 0.48f, 0.98f);
            }

            return new Color(1.0f, 0.72f, 0.34f, 0.98f);
        }

        public void RefreshAllUnits()
        {
            if (_boundSession == null)
            {
                return;
            }

            IReadOnlyList<Unit> units = _boundSession.Units;
            for (int i = 0; i < units.Count; i++)
            {
                RefreshUnitVisual(units[i]);
            }

            RefreshDefenseStructureVisual();
        }

        public void OnUnitMoved(string unitId, IReadOnlyList<HexCoord> path)
        {
            if (_isRecordingEnemyTurn)
            {
                _enemyPlaybackQueue.Add(EnemyPlaybackStep.CreateMove(unitId, path));
                return;
            }

            PlayUnitMovedVisual(unitId, path, isRetreatHopOverride: false, isEnemyStep: false);
            ForwardUnitMoved(unitId, path);
        }

        public void OnUnitDamaged(string attackerId, string targetId, int damage, bool isCounter, bool isFlanking)
        {
            if (_isRecordingEnemyTurn)
            {
                _enemyPlaybackQueue.Add(EnemyPlaybackStep.CreateDamage(attackerId, targetId, damage, isCounter, isFlanking));
                return;
            }

            PlayUnitDamagedVisual(attackerId, targetId, damage, isCounter, isFlanking, isPlayback: false);
            ForwardUnitDamaged(attackerId, targetId, damage, isCounter, isFlanking);
        }

        public void OnSkillUsed(string casterId, SkillType skillType, HexCoord targetCoord)
        {
            if (_isRecordingEnemyTurn)
            {
                _enemyPlaybackQueue.Add(EnemyPlaybackStep.CreateSkill(casterId, skillType, targetCoord));
                return;
            }

            PlaySkillUsedVisual(casterId, skillType, targetCoord, isPlayback: false);
            ForwardSkillUsed(casterId, skillType, targetCoord);
        }

        public void OnUnitDefeated(string unitId)
        {
            if (_isRecordingEnemyTurn)
            {
                _enemyPlaybackQueue.Add(EnemyPlaybackStep.CreateDefeated(unitId));
                return;
            }

            PlayUnitDefeatedVisual(unitId);
            ForwardUnitDefeated(unitId);
        }

        public void OnBossPhaseChanged(string bossId)
        {
            if (_isRecordingEnemyTurn)
            {
                _enemyPlaybackQueue.Add(EnemyPlaybackStep.CreateBossPhase(bossId));
                return;
            }

            PlayBossPhaseChangedVisual(bossId, isPlayback: false);
            ForwardBossPhaseChanged(bossId);
        }

        public void OnTurnChanged(int round, TurnPhase phase)
        {
            if (phase == TurnPhase.EnemyPhase)
            {
                ClearHighlights();
                SnapshotPlaybackStates();
                _enemyPlaybackQueue.Clear();
                _hasPendingTurnChange = false;
                _hasPendingBattleEnd = false;
                _isRecordingEnemyTurn = true;
                _isPlayingEnemyTurn = false;
                _currentEnemyActorId = null;

                ForwardTurnChanged(round, phase);
                _onEnemyActionStatusChanged?.Invoke("Lượt Địch (AI) đang triển khai...");
                return;
            }

            if (_isRecordingEnemyTurn)
            {
                _isRecordingEnemyTurn = false;
                _hasPendingTurnChange = true;
                _pendingNextRound = round;
                _pendingNextPhase = phase;
                StartEnemyTurnPlayback();
                return;
            }

            ClearHighlights();
            RefreshAllUnits();
            if (phase == TurnPhase.PlayerPhase)
            {
                SpawnCooldownReadyPulses();
            }

            _onEnemyActionStatusChanged?.Invoke(null);
            ForwardTurnChanged(round, phase);
        }

        public void OnBattleEnded(BattleOutcome outcome, ScoreBreakdown breakdown)
        {
            if (_isRecordingEnemyTurn)
            {
                _isRecordingEnemyTurn = false;
                _hasPendingBattleEnd = true;
                _pendingBattleOutcome = outcome;
                _pendingScoreBreakdown = breakdown;
                StartEnemyTurnPlayback();
                return;
            }

            ClearHighlights();
            RefreshAllUnits();
            _onEnemyActionStatusChanged?.Invoke(null);
            ForwardBattleEnded(outcome, breakdown);
        }

        private void PlayUnitMovedVisual(
            string unitId,
            IReadOnlyList<HexCoord> path,
            bool isRetreatHopOverride,
            bool isEnemyStep)
        {
            if (!_unitVisuals.TryGetValue(unitId, out UnitVisualHandle handle) || handle.Root == null)
            {
                return;
            }

            if (path == null || path.Count <= 1)
            {
                if (_boundSession != null)
                {
                    Unit unit = _boundSession.GetUnitById(unitId);
                    if (unit != null)
                    {
                        Vector3 snapPos = _mapper.HexToWorld(unit.Position, -0.2f);
                        handle.Root.position = snapPos;
                        ApplyUnitDepthSorting(handle, snapPos.y);
                    }
                }

                return;
            }

            bool isRetreatHop = isRetreatHopOverride ||
                (_lastSkillFrame == Time.frameCount &&
                 _lastSkillType == SkillType.RetreatShot &&
                 string.Equals(_lastSkillCasterId, unitId, StringComparison.Ordinal));

            var waypoints = new List<Vector3>(path.Count);
            for (int i = 0; i < path.Count; i++)
            {
                waypoints.Add(_mapper.HexToWorld(path[i], -0.2f));
            }

            if (isRetreatHop)
            {
                PlayRetreatHopTrailVfx(path);
            }

            float stepDuration;
            if (isRetreatHop)
            {
                stepDuration = Mathf.Min(_moveStepDuration, 0.11f);
            }
            else
            {
                float baseStep = isEnemyStep
                    ? Mathf.Max(_moveStepDuration * 1.15f, 0.14f)
                    : Mathf.Max(_moveStepDuration, 0.12f);
                stepDuration = baseStep * GetMoveStepDurationMultiplier(handle.UnitClass);
            }

            _activeMoveAnimations.RemoveAll(anim => anim.UnitId == unitId);
            handle.IsMovingVisual = true;
            _activeMoveAnimations.Add(new MoveAnimationState(unitId, handle.Root, waypoints, stepDuration, handle.UnitClass, isRetreatHop));
        }

        private void PlayUnitDamagedVisual(
            string attackerId,
            string targetId,
            int damage,
            bool isCounter,
            bool isFlanking,
            bool isPlayback)
        {
            if (_boundSession == null)
            {
                return;
            }

            Unit attacker = !string.IsNullOrEmpty(attackerId) ? _boundSession.GetUnitById(attackerId) : null;
            if (_boundSession.DefenseStructure != null &&
                string.Equals(targetId, _boundSession.DefenseStructure.Id, StringComparison.Ordinal))
            {
                DefenseStructure structure = _boundSession.DefenseStructure;
                HexCoord structureCoord = structure.Position;
                if (isPlayback)
                {
                    _defenseStructurePlaybackHp = Mathf.Max(0, _defenseStructurePlaybackHp - damage);
                    RefreshDefenseStructureVisual(_defenseStructurePlaybackHp);
                }
                else
                {
                    RefreshDefenseStructureVisual();
                }

                if (attacker != null)
                {
                    HexCoord atkCoord = ResolveVisualCoord(attackerId, attacker.Position, isPlayback);
                    PlayDirectAttackVfx(attacker, atkCoord, structureCoord, isCounter: false, isFlanking: false);
                }
                else
                {
                    FlashTile(structureCoord, new Color(1.0f, 0.28f, 0.24f, 0.65f), 0.45f);
                }

                Vector3 structureWorld = _mapper.HexToWorld(structureCoord, -0.25f);
                SpawnHitSparks(structureWorld, new Color(1.0f, 0.68f, 0.26f, 1f), count: 7, radius: 0.56f);
                TriggerDefenseStructureHitShake(0.11f, 0.28f);
                TriggerCameraShake(0.08f, 0.16f);
                SpawnFloatingText(
                    structureCoord,
                    $"-{damage} THÀNH TRÌ!",
                    new Color(1.0f, 0.34f, 0.22f, 1f),
                    0.90f,
                    scaleMultiplier: 1.08f);
                return;
            }

            Unit target = _boundSession.GetUnitById(targetId);
            if (target == null)
            {
                return;
            }

            HexCoord targetCoord = ResolveVisualCoord(targetId, target.Position, isPlayback);
            HexCoord attackerCoord = attacker != null
                ? ResolveVisualCoord(attackerId, attacker.Position, isPlayback)
                : targetCoord;

            if (isPlayback)
            {
                if (_playbackUnitStates.TryGetValue(targetId, out PlaybackUnitState targetState))
                {
                    if (damage == 0 && targetState.RemainingDamageBlocks > 0)
                    {
                        targetState.RemainingDamageBlocks--;
                        targetState.IsImmune = targetState.RemainingDamageBlocks > 0;
                    }
                    else
                    {
                        targetState.Hp = Mathf.Max(0, targetState.Hp - damage);
                    }

                    RefreshUnitVisualFromPlayback(targetState);
                }

                if (!isCounter && !string.IsNullOrEmpty(attackerId) &&
                    _playbackUnitStates.TryGetValue(attackerId, out PlaybackUnitState attackerState) &&
                    attackerState.HasAttackBuff)
                {
                    attackerState.HasAttackBuff = false;
                    RefreshUnitVisualFromPlayback(attackerState);
                }
            }
            else
            {
                RefreshUnitVisual(target);
            }

            Vector3 targetWorld = _mapper.HexToWorld(targetCoord, -0.25f);
            bool isSkillTriggeredHit =
                !isCounter &&
                _lastSkillFrame == Time.frameCount &&
                string.Equals(_lastSkillCasterId, attackerId, StringComparison.Ordinal);

            if (damage == 0)
            {
                Color shieldColor = new Color(0.32f, 0.96f, 1.0f, 1f);
                FlashTile(targetCoord, new Color(0.32f, 0.96f, 1.0f, 0.65f), 0.48f);
                SpawnRingBurst(targetWorld, 0.45f, 1.42f, shieldColor, 0.46f);
                SpawnShieldBlockCrest(targetWorld + new Vector3(0f, 0.14f, 0f));
                SpawnHitSparks(targetWorld, new Color(0.74f, 0.98f, 1.0f, 1f), count: 5, radius: 0.44f);
                TriggerUnitThump(targetId, 1.08f, 0.22f);
                SpawnFloatingText(targetCoord, "0 (ĐỠ ĐÒN!)", shieldColor, 0.85f);
                return;
            }

            if (!isSkillTriggeredHit && attacker != null)
            {
                PlayDirectAttackVfx(attacker, attackerCoord, targetCoord, isCounter, isFlanking);
            }
            else
            {
                Color hitFlash = isFlanking
                    ? new Color(1.0f, 0.56f, 0.14f, 0.65f)
                    : new Color(1.0f, 0.28f, 0.24f, 0.60f);
                FlashTile(targetCoord, hitFlash, 0.40f);
                SpawnRingBurst(targetWorld, 0.30f, 1.15f, new Color(1.0f, 0.45f, 0.25f, 0.90f), 0.36f);
            }

            Color sparkColor = isFlanking
                ? new Color(1.0f, 0.82f, 0.24f, 1f)
                : (isCounter ? new Color(1.0f, 0.78f, 0.28f, 1f) : new Color(1.0f, 0.94f, 0.72f, 1f));
            float impactDelay = (!isSkillTriggeredHit && attacker != null) ? 0.065f : 0f;
            SpawnHitSparks(
                targetWorld + new Vector3(0f, 0.08f, 0f),
                sparkColor,
                isFlanking ? 8 : 5,
                isFlanking ? 0.62f : 0.46f,
                delay: impactDelay);
            TriggerUnitHitFlash(targetId, isFlanking ? new Color(1.0f, 0.56f, 0.22f, 1f) : new Color(1.0f, 0.32f, 0.28f, 1f), 0.19f);
            TriggerUnitHitShake(targetId, isFlanking ? 0.13f : 0.09f, 0.26f);

            if (isFlanking || (attacker != null && attacker.UnitClass == UnitClass.Boss))
            {
                TriggerCameraShake(attacker != null && attacker.UnitClass == UnitClass.Boss ? 0.09f : 0.06f, 0.16f);
            }

            if (isFlanking)
            {
                Color flankColor = new Color(1.0f, 0.58f, 0.12f, 1f);
                FlashTile(targetCoord, new Color(1.0f, 0.54f, 0.10f, 0.72f), 0.55f);
                SpawnRingBurst(targetWorld, 0.40f, 1.55f, flankColor, 0.46f);
                SpawnSlashArc(targetWorld, 45f, 1.32f, flankColor, 0.38f, 240f);
                SpawnSlashArc(targetWorld, -135f, 1.32f, new Color(1.0f, 0.90f, 0.35f, 1f), 0.38f, -240f);
                SpawnFloatingText(targetCoord, $"-{damage} FLANK!", flankColor, 0.90f, scaleMultiplier: 1.15f);
                return;
            }

            if (isCounter)
            {
                Color counterColor = new Color(1.0f, 0.76f, 0.24f, 1f);
                FlashTile(targetCoord, new Color(1.0f, 0.72f, 0.20f, 0.62f), 0.45f);
                SpawnFloatingText(targetCoord, $"-{damage} PHẢN ĐÒN", counterColor, 0.85f);
                return;
            }

            SpawnFloatingText(targetCoord, $"-{damage}", new Color(1.0f, 0.28f, 0.26f, 1f), 0.82f);
        }

        private void PlaySkillUsedVisual(string casterId, SkillType skillType, HexCoord targetCoord, bool isPlayback)
        {
            if (_boundSession == null)
            {
                return;
            }

            _lastSkillFrame = Time.frameCount;
            _lastSkillCasterId = casterId;
            _lastSkillType = skillType;

            Vector3 casterVisualPos = _mapper.HexToWorld(targetCoord, -0.25f);
            HexCoord casterCoord = targetCoord;
            bool hasCasterPos = false;
            Unit caster = !string.IsNullOrEmpty(casterId) ? _boundSession.GetUnitById(casterId) : null;

            if (isPlayback && !string.IsNullOrEmpty(casterId) &&
                _playbackUnitStates.TryGetValue(casterId, out PlaybackUnitState casterState))
            {
                casterCoord = casterState.Position;
                casterVisualPos = _mapper.HexToWorld(casterState.Position, -0.25f);
                hasCasterPos = true;
            }
            else if (!string.IsNullOrEmpty(casterId) &&
                _unitVisuals.TryGetValue(casterId, out UnitVisualHandle casterHandle) &&
                casterHandle.Root != null)
            {
                casterVisualPos = new Vector3(casterHandle.Root.position.x, casterHandle.Root.position.y, -0.25f);
                if (caster != null)
                {
                    casterCoord = caster.Position;
                }

                hasCasterPos = true;
            }
            else if (caster != null)
            {
                casterCoord = caster.Position;
                casterVisualPos = _mapper.HexToWorld(caster.Position, -0.25f);
                hasCasterPos = true;
            }

            int healDeltaHint = 0;
            if (!isPlayback && skillType == SkillType.Heal)
            {
                Unit healedTarget = ResolveUnitAtCoordForHealDelta(targetCoord);
                if (healedTarget != null && _unitVisuals.TryGetValue(healedTarget.Id, out UnitVisualHandle targetHandle))
                {
                    healDeltaHint = Mathf.Max(0, healedTarget.CurrentHp - targetHandle.LastDisplayedHp);
                }
            }

            if (!isPlayback)
            {
                RefreshAllUnits();
            }

            PlaySkillVfx(caster, casterId, casterCoord, casterVisualPos, hasCasterPos, skillType, targetCoord, isPlayback, healDeltaHint);
        }

        private Unit ResolveUnitAtCoordForHealDelta(HexCoord targetCoord)
        {
            if (_boundSession == null || !_boundSession.Grid.IsInBounds(targetCoord))
            {
                return null;
            }

            return _boundSession.Grid.GetTile(targetCoord).Occupant;
        }

        private void PlayUnitDefeatedVisual(string unitId)
        {
            if (_boundSession != null &&
                _boundSession.DefenseStructure != null &&
                string.Equals(unitId, _boundSession.DefenseStructure.Id, StringComparison.Ordinal) &&
                _defenseStructureVisual != null)
            {
                RefreshDefenseStructureVisual(0);
                if (_defenseStructureVisual.Root != null)
                {
                    Vector3 deathPos = new Vector3(
                        _defenseStructureVisual.Root.position.x,
                        _defenseStructureVisual.Root.position.y,
                        -0.25f);
                    SpawnRingBurst(deathPos, 0.45f, 1.95f, new Color(0.95f, 0.24f, 0.18f, 0.92f), 0.58f);
                    SpawnDustBurst(deathPos, 6, 0.55f);
                }

                return;
            }

            if (_unitVisuals.TryGetValue(unitId, out UnitVisualHandle handle))
            {
                _activeMoveAnimations.RemoveAll(anim => anim.UnitId == unitId);
                _activeUnitMotions.RemoveAll(motion => motion.UnitId == unitId);
                handle.IsMovingVisual = false;

                if (handle.Root != null)
                {
                    Vector3 deathPos = new Vector3(handle.Root.position.x, handle.Root.position.y, -0.25f);
                    SpawnRingBurst(deathPos, 0.35f, 1.45f, new Color(0.95f, 0.22f, 0.22f, 0.88f), 0.45f);
                    SpawnDustBurst(deathPos + new Vector3(0f, handle.FootGroundY, 0f), 4, 0.36f);
                    handle.Root.gameObject.SetActive(false);
                }
            }
        }

        private void PlayBossPhaseChangedVisual(string bossId, bool isPlayback)
        {
            if (_boundSession == null)
            {
                return;
            }

            Unit boss = _boundSession.GetUnitById(bossId);
            if (boss == null)
            {
                return;
            }

            HexCoord bossCoord = ResolveVisualCoord(bossId, boss.Position, isPlayback);
            if (isPlayback && _playbackUnitStates.TryGetValue(bossId, out PlaybackUnitState bossState))
            {
                bossState.IsEnraged = true;
                RefreshUnitVisualFromPlayback(bossState);
            }
            else
            {
                RefreshUnitVisual(boss);
            }

            Vector3 bossWorld = _mapper.HexToWorld(bossCoord, -0.25f);
            Color enrageColor = new Color(1.0f, 0.16f, 0.18f, 1f);
            FlashRingAround(bossCoord, radius: 1, includeCenter: true, new Color(1.0f, 0.14f, 0.18f, 0.65f), 0.68f);
            SpawnRingBurst(bossWorld, 0.55f, 2.70f, enrageColor, 0.64f);
            SpawnRingBurst(bossWorld, 0.30f, 1.95f, new Color(1.0f, 0.65f, 0.15f, 0.95f), 0.50f);
            SpawnFlameBurst(bossWorld + new Vector3(0f, -0.20f, 0f), 5);
            TriggerUnitThump(bossId, 1.18f, 0.40f);
            TriggerCameraShake(0.14f, 0.24f);
            SpawnFloatingText(bossCoord, "PHASE 2: CUỒNG NỘ!", enrageColor, 0.92f, scaleMultiplier: 1.18f);
        }
    }
}
