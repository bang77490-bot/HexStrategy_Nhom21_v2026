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
        EnemyTarget = 7
    }

    /// <summary>
    /// Thin 2D Battlefield View Adapter implementing IGameObserver.
    /// Renders layered HexGrid tiles (base + biome border + terrain feature + defense flag),
    /// proportionally sized Unit tokens (~75% hex for normal units, ~98% hex for Boss),
    /// tactical highlights, status auras, and lightweight non-blocking combat/skill VFX.
    /// Contains ZERO game rules, damage formulas, or pathfinding logic.
    /// </summary>
    public sealed class BattleView : MonoBehaviour, IGameObserver
    {
        private static readonly float Sqrt3 = Mathf.Sqrt(3f);
        private const float HexHeightUnit = 2.0f;

        private const int SortTileBase = 0;
        private const int SortTileBorder = 1;
        private const int SortTerrainFeature = 2;
        private const int SortDefenseFlag = 3;
        private const int SortTileHighlight = 4;
        private const int SortTileVfxFlash = 5;
        private const int SortUnitAura = 6;
        private const int SortUnitPedestal = 7;
        private const int SortNormalUnitBody = 8;
        private const int SortBossUnitBody = 9;
        private const int SortHpBarBg = 10;
        private const int SortHpBarFill = 11;
        private const int SortUnitBadge = 12;
        private const int SortCombatVfx = 14;
        private const int SortFloatingText = 16;

        [Header("Layout & Sizing")]
        [SerializeField] private float _hexSize = 1.0f;
        [Tooltip("Tỉ lệ kích thước quân thường (Sword, Axe, Lance, Archer, Shield) so với ô lục giác (~0.75 để chừa viền nhìn rõ địa hình).")]
        [Range(0.50f, 0.90f)]
        [SerializeField] private float _normalUnitHexRatio = 0.75f;
        [Tooltip("Tỉ lệ kích thước Boss so với ô lục giác (~0.98 để lấp kín và nổi bật trên ô).")]
        [Range(0.85f, 1.15f)]
        [SerializeField] private float _bossHexRatio = 0.98f;
        [Tooltip("Tỉ lệ ảnh địa hình tùy chỉnh bên trong ô lục giác.")]
        [Range(0.65f, 1.00f)]
        [SerializeField] private float _terrainFeatureHexRatio = 0.94f;
        [Tooltip("Hiện nhãn mã quân (SWD/AXE/...) ngay cả khi đã gán Sprite quân tùy chỉnh.")]
        [SerializeField] private bool _showClassLabelOnCustomSprite = false;

        [Header("Animation & VFX Timing")]
        [SerializeField] private float _moveStepDuration = 0.12f;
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

        [Header("Optional Unit Sprites")]
        [Tooltip("Ảnh quân Kiếm (Sword). Tự căn theo tỉ lệ NormalUnitHexRatio (~75% ô).")]
        [SerializeField] private Sprite _swordSprite;
        [Tooltip("Ảnh quân Rìu (Axe). Tự căn theo tỉ lệ NormalUnitHexRatio (~75% ô).")]
        [SerializeField] private Sprite _axeSprite;
        [Tooltip("Ảnh quân Thương (Lance). Tự căn theo tỉ lệ NormalUnitHexRatio (~75% ô).")]
        [SerializeField] private Sprite _lanceSprite;
        [Tooltip("Ảnh quân Cung (Archer). Tự căn theo tỉ lệ NormalUnitHexRatio (~75% ô).")]
        [SerializeField] private Sprite _archerSprite;
        [Tooltip("Ảnh quân Khiên (Shield). Tự căn theo tỉ lệ NormalUnitHexRatio (~75% ô).")]
        [SerializeField] private Sprite _shieldSprite;
        [Tooltip("Ảnh Boss. Tự căn theo tỉ lệ BossHexRatio (~98% ô để lấp kín ô lục giác).")]
        [SerializeField] private Sprite _bossSprite;

        private readonly Dictionary<HexCoord, SpriteRenderer> _highlightRenderers = new Dictionary<HexCoord, SpriteRenderer>();
        private readonly Dictionary<HexCoord, SpriteRenderer> _vfxTileFlashRenderers = new Dictionary<HexCoord, SpriteRenderer>();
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

        public HexCoordinateMapper Mapper => _mapper ?? (_mapper = new HexCoordinateMapper(_hexSize));
        public float NormalUnitHexRatio => _normalUnitHexRatio;
        public float BossHexRatio => _bossHexRatio;
        public bool IsPlayingEnemyTurn => _isRecordingEnemyTurn || _isPlayingEnemyTurn;

        public Sprite GetUnitDisplaySprite(UnitClass unitClass)
        {
            EnsureSpriteFactory();
            Sprite custom = GetUnitSprite(unitClass);
            return custom != null ? custom : _spriteFactory.GetUnitClassEmblemSprite(unitClass);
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
        }

        private void EnsureSpriteFactory()
        {
            if (_spriteFactory == null)
            {
                _spriteFactory = new ProceduralHexSpriteFactory();
            }
        }

        private void Awake()
        {
            _spriteFactory = new ProceduralHexSpriteFactory();
            _mapper = new HexCoordinateMapper(_hexSize);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            UpdateMoveAnimations(dt);
            UpdateEnemyPlayback(dt);
            UpdateTileFlashes(dt);
            UpdateSpriteVfxs(dt);
            UpdateUnitMotions(dt);
            UpdateAmbientAuras();
            UpdateFloatingTexts(dt);
        }

        private void OnDestroy()
        {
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
        }

        public void ClearBoard()
        {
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
            _unitVisuals.Clear();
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
                Destroy(_boardRoot.gameObject);
                _boardRoot = null;
                _vfxRoot = null;
            }
        }

        public void ClearHighlights()
        {
            foreach (KeyValuePair<HexCoord, SpriteRenderer> pair in _highlightRenderers)
            {
                if (pair.Value != null)
                {
                    pair.Value.enabled = false;
                }
            }
        }

        public void SetTileHighlight(HexCoord coord, TileHighlightKind kind)
        {
            if (!_highlightRenderers.TryGetValue(coord, out SpriteRenderer renderer) || renderer == null)
            {
                return;
            }

            renderer.color = GetHighlightColor(kind);
            renderer.enabled = true;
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

        public void OnSkillUsed(string casterId, SkillType skillType, HexCoord targetCoord, int collisionDamage)
        {
            if (_isRecordingEnemyTurn)
            {
                _enemyPlaybackQueue.Add(EnemyPlaybackStep.CreateSkill(casterId, skillType, targetCoord, collisionDamage));
                return;
            }

            PlaySkillUsedVisual(casterId, skillType, targetCoord, isPlayback: false);
            ForwardSkillUsed(casterId, skillType, targetCoord, collisionDamage);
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
                        handle.Root.position = _mapper.HexToWorld(unit.Position, -0.2f);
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

            float stepDuration = isRetreatHop
                ? Mathf.Min(_moveStepDuration, 0.11f)
                : (isEnemyStep ? Mathf.Max(_moveStepDuration * 1.25f, 0.14f) : _moveStepDuration);
            _activeMoveAnimations.RemoveAll(anim => anim.UnitId == unitId);
            _activeMoveAnimations.Add(new MoveAnimationState(unitId, handle.Root, waypoints, stepDuration));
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

            Unit target = _boundSession.GetUnitById(targetId);
            if (target == null)
            {
                return;
            }

            Unit attacker = !string.IsNullOrEmpty(attackerId) ? _boundSession.GetUnitById(attackerId) : null;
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
                SpawnRingBurst(targetWorld, 0.45f, 1.50f, shieldColor, 0.48f);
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

            TriggerUnitHitShake(targetId, isFlanking ? 0.13f : 0.09f, 0.26f);

            if (isFlanking)
            {
                Color flankColor = new Color(1.0f, 0.58f, 0.12f, 1f);
                FlashTile(targetCoord, new Color(1.0f, 0.54f, 0.10f, 0.72f), 0.55f);
                SpawnRingBurst(targetWorld, 0.40f, 1.65f, flankColor, 0.48f);
                SpawnSlashArc(targetWorld, 45f, 1.40f, flankColor, 0.42f, 220f);
                SpawnSlashArc(targetWorld, -135f, 1.40f, new Color(1.0f, 0.90f, 0.35f, 1f), 0.42f, -220f);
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

            if (!isPlayback)
            {
                RefreshAllUnits();
            }

            PlaySkillVfx(caster, casterId, casterCoord, casterVisualPos, hasCasterPos, skillType, targetCoord, isPlayback);
        }

        private void PlayUnitDefeatedVisual(string unitId)
        {
            if (_unitVisuals.TryGetValue(unitId, out UnitVisualHandle handle))
            {
                _activeMoveAnimations.RemoveAll(anim => anim.UnitId == unitId);
                _activeUnitMotions.RemoveAll(motion => motion.UnitId == unitId);

                if (handle.Root != null)
                {
                    Vector3 deathPos = new Vector3(handle.Root.position.x, handle.Root.position.y, -0.25f);
                    SpawnRingBurst(deathPos, 0.35f, 1.55f, new Color(0.95f, 0.22f, 0.22f, 0.88f), 0.45f);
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
            SpawnRingBurst(bossWorld, 0.55f, 2.80f, enrageColor, 0.68f);
            SpawnRingBurst(bossWorld, 0.30f, 2.00f, new Color(1.0f, 0.65f, 0.15f, 0.95f), 0.52f);
            TriggerUnitThump(bossId, 1.18f, 0.40f);
            SpawnFloatingText(bossCoord, "PHASE 2: CUỒNG NỘ!", enrageColor, 0.92f, scaleMultiplier: 1.18f);
        }

        private void BuildTiles(HexGrid grid)
        {
            var tilesParent = new GameObject("Tiles").transform;
            tilesParent.SetParent(_boardRoot, worldPositionStays: false);

            var highlightsParent = new GameObject("Highlights").transform;
            highlightsParent.SetParent(_boardRoot, worldPositionStays: false);

            var flashesParent = new GameObject("VfxTileFlashes").transform;
            flashesParent.SetParent(_boardRoot, worldPositionStays: false);

            Sprite hexFillSprite = _spriteFactory.GetHexFillSprite();
            Sprite hexBorderSprite = _spriteFactory.GetHexBorderSprite();
            float featureRatio = Mathf.Clamp(_terrainFeatureHexRatio, 0.65f, 1.0f);

            foreach (KeyValuePair<HexCoord, HexTile> entry in grid.Tiles)
            {
                HexCoord coord = entry.Key;
                HexTile tile = entry.Value;
                Vector3 worldPos = _mapper.HexToWorld(coord, 0f);

                var tileGo = new GameObject($"Tile_{coord.Q}_{coord.R}_{tile.TerrainType}");
                tileGo.transform.SetParent(tilesParent, worldPositionStays: false);
                tileGo.transform.position = worldPos;
                tileGo.transform.localScale = Vector3.one * _hexSize;

                // Layer 0: Solid pointy-top hex base (guarantees visible terrain color & hex shape even under transparent custom sprites)
                SpriteRenderer baseSr = tileGo.AddComponent<SpriteRenderer>();
                baseSr.sprite = hexFillSprite;
                baseSr.color = GetTerrainBaseColor(tile.TerrainType);
                baseSr.sortingOrder = SortTileBase;

                // Layer 1: Crisp pointy-top hex outline ring (stays visible around 75% units)
                var borderGo = new GameObject("TileBorder");
                borderGo.transform.SetParent(tileGo.transform, worldPositionStays: false);
                borderGo.transform.localPosition = new Vector3(0f, 0f, -0.01f);
                SpriteRenderer borderSr = borderGo.AddComponent<SpriteRenderer>();
                borderSr.sprite = hexBorderSprite;
                borderSr.color = tile.IsDefensePoint
                    ? new Color(1.0f, 0.84f, 0.22f, 0.96f)
                    : GetTerrainBorderColor(tile.TerrainType);
                borderSr.sortingOrder = SortTileBorder;

                // Layer 2: Custom terrain sprite (if assigned) OR crisp procedural terrain art (trees/hills/boulders)
                var featureGo = new GameObject("TerrainFeature");
                featureGo.transform.SetParent(tileGo.transform, worldPositionStays: false);
                featureGo.transform.localPosition = new Vector3(0f, 0f, -0.02f);
                SpriteRenderer featureSr = featureGo.AddComponent<SpriteRenderer>();
                Sprite customTerrainSprite = GetTerrainSprite(tile.TerrainType);
                if (customTerrainSprite != null)
                {
                    featureSr.sprite = customTerrainSprite;
                    featureSr.color = Color.white;
                    float ratio = tile.TerrainType == TerrainType.Plain ? Mathf.Max(featureRatio, 0.98f) : featureRatio;
                    float fitScale = ComputeUniformFitScale(customTerrainSprite, Sqrt3 * ratio, HexHeightUnit * ratio);
                    featureGo.transform.localScale = Vector3.one * fitScale;
                }
                else
                {
                    featureSr.sprite = _spriteFactory.GetTerrainFeatureSprite(tile.TerrainType);
                    featureSr.color = Color.white;
                    featureGo.transform.localScale = Vector3.one;
                }

                featureSr.sortingOrder = SortTerrainFeature;

                // Layer 3: Defense Point banner placed near lower-right edge so it stays visible even when guarded by a unit
                if (tile.IsDefensePoint)
                {
                    var flagGo = new GameObject("DefensePointMarker");
                    flagGo.transform.SetParent(tileGo.transform, worldPositionStays: false);
                    flagGo.transform.localPosition = new Vector3(0.46f, -0.38f, -0.04f);
                    SpriteRenderer flagSr = flagGo.AddComponent<SpriteRenderer>();
                    Sprite flagSprite = _defenseFlagSprite != null ? _defenseFlagSprite : _spriteFactory.GetDefenseFlagSprite();
                    flagSr.sprite = flagSprite;
                    flagSr.color = Color.white;
                    float flagScale = ComputeUniformFitScale(flagSprite, 0.62f, 0.62f);
                    flagGo.transform.localScale = Vector3.one * flagScale;
                    flagSr.sortingOrder = SortDefenseFlag;
                }

                // Layer 4: Tactical selection / range highlight
                var hlGo = new GameObject($"HL_{coord.Q}_{coord.R}");
                hlGo.transform.SetParent(highlightsParent, worldPositionStays: false);
                hlGo.transform.position = new Vector3(worldPos.x, worldPos.y, -0.08f);
                hlGo.transform.localScale = Vector3.one * (_hexSize * 0.95f);
                SpriteRenderer hlSr = hlGo.AddComponent<SpriteRenderer>();
                hlSr.sprite = hexFillSprite;
                hlSr.sortingOrder = SortTileHighlight;
                hlSr.enabled = false;
                _highlightRenderers[coord] = hlSr;

                // Layer 5: Pooled per-tile VFX flash overlay (zero runtime allocation during combat/skills)
                var flashGo = new GameObject($"VfxFlash_{coord.Q}_{coord.R}");
                flashGo.transform.SetParent(flashesParent, worldPositionStays: false);
                flashGo.transform.position = new Vector3(worldPos.x, worldPos.y, -0.10f);
                flashGo.transform.localScale = Vector3.one * (_hexSize * 0.97f);
                SpriteRenderer flashSr = flashGo.AddComponent<SpriteRenderer>();
                flashSr.sprite = hexFillSprite;
                flashSr.sortingOrder = SortTileVfxFlash;
                flashSr.enabled = false;
                _vfxTileFlashRenderers[coord] = flashSr;
            }
        }

        private void BuildUnits(IReadOnlyList<Unit> units)
        {
            var unitsParent = new GameObject("Units").transform;
            unitsParent.SetParent(_boardRoot, worldPositionStays: false);

            Sprite discSprite = _spriteFactory.GetUnitDiscSprite();
            Sprite ringSprite = _spriteFactory.GetRingSprite();
            Sprite rectSprite = _spriteFactory.GetSolidRectSprite();

            float normalRatio = Mathf.Clamp(_normalUnitHexRatio, 0.50f, 0.90f);
            float bossRatio = Mathf.Clamp(_bossHexRatio, 0.85f, 1.15f);

            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                bool isBoss = unit.UnitClass == UnitClass.Boss;
                float hexRatio = isBoss ? bossRatio : normalRatio;
                float targetDiameter = Sqrt3 * hexRatio;

                var unitGo = new GameObject($"Unit_{unit.Id}_{unit.UnitClass}");
                unitGo.transform.SetParent(unitsParent, worldPositionStays: false);
                unitGo.transform.position = _mapper.HexToWorld(unit.Position, -0.2f);
                unitGo.transform.localScale = Vector3.one * _hexSize;

                // Separate child anchor for brief lunge / hit-shake / thump VFX so MoveAnimationState is never disturbed
                var visualAnchorGo = new GameObject("VisualAnchor");
                visualAnchorGo.transform.SetParent(unitGo.transform, worldPositionStays: false);
                Transform visualAnchor = visualAnchorGo.transform;

                // Boss enraged aura ring
                var enrageGo = new GameObject("EnrageAura");
                enrageGo.transform.SetParent(visualAnchor, worldPositionStays: false);
                enrageGo.transform.localPosition = new Vector3(0f, 0f, 0.03f);
                float enrageScale = targetDiameter * 1.12f;
                enrageGo.transform.localScale = Vector3.one * enrageScale;
                SpriteRenderer enrageSr = enrageGo.AddComponent<SpriteRenderer>();
                enrageSr.sprite = ringSprite;
                enrageSr.color = new Color(1.0f, 0.16f, 0.18f, 0.88f);
                enrageSr.sortingOrder = SortUnitAura;
                enrageSr.enabled = false;

                // Active buff aura ring (Shield immunity / Sword AttackBuff / Guarding)
                var statusAuraGo = new GameObject("StatusAura");
                statusAuraGo.transform.SetParent(visualAnchor, worldPositionStays: false);
                statusAuraGo.transform.localPosition = new Vector3(0f, 0f, 0.02f);
                float statusAuraScale = targetDiameter * 1.07f;
                statusAuraGo.transform.localScale = Vector3.one * statusAuraScale;
                SpriteRenderer statusAuraSr = statusAuraGo.AddComponent<SpriteRenderer>();
                statusAuraSr.sprite = ringSprite;
                statusAuraSr.color = new Color(0.32f, 0.96f, 1.0f, 0.90f);
                statusAuraSr.sortingOrder = SortUnitAura;
                statusAuraSr.enabled = false;

                Sprite customSprite = GetUnitSprite(unit.UnitClass);
                bool hasCustomSprite = customSprite != null;

                // Faction pedestal / ring beneath unit
                var pedestalGo = new GameObject("FactionPedestal");
                pedestalGo.transform.SetParent(visualAnchor, worldPositionStays: false);
                pedestalGo.transform.localPosition = new Vector3(0f, 0f, 0.01f);
                pedestalGo.transform.localScale = Vector3.one * (targetDiameter * (hasCustomSprite ? 1.02f : 0.98f));
                SpriteRenderer pedestalSr = pedestalGo.AddComponent<SpriteRenderer>();
                pedestalSr.sprite = hasCustomSprite ? ringSprite : discSprite;
                pedestalSr.sortingOrder = SortUnitPedestal;

                // Unit body sprite (custom sprite normalized cleanly to 75% normal / 98% Boss, or procedural emblem)
                var bodyGo = new GameObject("Body");
                bodyGo.transform.SetParent(visualAnchor, worldPositionStays: false);
                bodyGo.transform.localPosition = new Vector3(0f, hasCustomSprite ? 0f : 0.06f, 0f);
                SpriteRenderer bodySr = bodyGo.AddComponent<SpriteRenderer>();
                Sprite bodySprite = hasCustomSprite ? customSprite : _spriteFactory.GetUnitClassEmblemSprite(unit.UnitClass);
                bodySr.sprite = bodySprite;
                bodySr.sortingOrder = isBoss ? SortBossUnitBody : SortNormalUnitBody;

                float bodyScale;
                if (hasCustomSprite)
                {
                    float maxH = isBoss ? HexHeightUnit * hexRatio : targetDiameter;
                    bodyScale = ComputeUniformFitScale(bodySprite, targetDiameter, maxH);
                }
                else
                {
                    float emblemSpan = targetDiameter * (isBoss ? 0.78f : 0.68f);
                    bodyScale = ComputeUniformFitScale(bodySprite, emblemSpan, emblemSpan);
                }

                bodyGo.transform.localScale = Vector3.one * bodyScale;

                // HP bar (consistent size in hex-normalized space regardless of custom sprite resolution)
                float hpBarWidth = isBoss ? 1.24f : 0.94f;
                float hpBarHeight = isBoss ? 0.15f : 0.12f;
                float hpBarY = isBoss ? 0.88f : 0.72f;

                var hpBgGo = new GameObject("HpBarBg");
                hpBgGo.transform.SetParent(unitGo.transform, worldPositionStays: false);
                hpBgGo.transform.localPosition = new Vector3(0f, hpBarY, -0.02f);
                hpBgGo.transform.localScale = new Vector3(hpBarWidth, hpBarHeight, 1f);
                SpriteRenderer hpBgSr = hpBgGo.AddComponent<SpriteRenderer>();
                hpBgSr.sprite = rectSprite;
                hpBgSr.color = new Color(0.08f, 0.09f, 0.12f, 0.90f);
                hpBgSr.sortingOrder = SortHpBarBg;

                float hpFillFullWidth = hpBarWidth - 0.05f;
                float hpFillHeight = hpBarHeight - 0.04f;
                var hpFillGo = new GameObject("HpBarFill");
                hpFillGo.transform.SetParent(unitGo.transform, worldPositionStays: false);
                hpFillGo.transform.localPosition = new Vector3(0f, hpBarY, -0.03f);
                hpFillGo.transform.localScale = new Vector3(hpFillFullWidth, hpFillHeight, 1f);
                SpriteRenderer hpFillSr = hpFillGo.AddComponent<SpriteRenderer>();
                hpFillSr.sprite = rectSprite;
                hpFillSr.sortingOrder = SortHpBarFill;

                // Compact status badge in upper-right corner (shield / attack buff indicator)
                var guardGo = new GameObject("StatusBadge");
                guardGo.transform.SetParent(unitGo.transform, worldPositionStays: false);
                guardGo.transform.localPosition = new Vector3(targetDiameter * 0.38f, targetDiameter * 0.34f, -0.04f);
                guardGo.transform.localScale = Vector3.one * (isBoss ? 0.30f : 0.24f);
                SpriteRenderer guardSr = guardGo.AddComponent<SpriteRenderer>();
                guardSr.sprite = discSprite;
                guardSr.color = new Color(0.30f, 0.92f, 1.0f, 0.98f);
                guardSr.sortingOrder = SortUnitBadge;
                guardSr.enabled = false;

                // Compact class label near bottom of token (hidden on custom sprites unless enabled in Inspector)
                var labelGo = new GameObject("ClassLabel");
                labelGo.transform.SetParent(visualAnchor, worldPositionStays: false);
                labelGo.transform.localPosition = new Vector3(0f, -targetDiameter * 0.35f, -0.05f);
                TextMesh labelMesh = labelGo.AddComponent<TextMesh>();
                labelMesh.text = GetShortClassCode(unit.UnitClass);
                labelMesh.fontSize = 36;
                labelMesh.characterSize = isBoss ? 0.062f : 0.052f;
                labelMesh.anchor = TextAnchor.MiddleCenter;
                labelMesh.alignment = TextAlignment.Center;
                labelMesh.color = new Color(0.98f, 0.98f, 0.98f, 0.95f);
                MeshRenderer labelRenderer = labelGo.GetComponent<MeshRenderer>();
                if (labelRenderer != null)
                {
                    labelRenderer.sortingOrder = SortUnitBadge;
                    labelRenderer.enabled = !hasCustomSprite || _showClassLabelOnCustomSprite;
                }

                var handle = new UnitVisualHandle(
                    unitGo.transform,
                    visualAnchor,
                    pedestalSr,
                    bodySr,
                    hasCustomSprite,
                    hpFillGo.transform,
                    hpFillSr,
                    hpFillFullWidth,
                    hpFillHeight,
                    hpBarY,
                    guardSr,
                    statusAuraSr,
                    statusAuraScale,
                    enrageSr,
                    enrageScale);

                _unitVisuals[unit.Id] = handle;
                RefreshUnitVisual(unit);
            }
        }

        private void RefreshUnitVisual(Unit unit)
        {
            if (unit == null || !_unitVisuals.TryGetValue(unit.Id, out UnitVisualHandle handle) || handle.Root == null)
            {
                return;
            }

            if (!unit.IsAlive)
            {
                handle.Root.gameObject.SetActive(false);
                return;
            }

            handle.Root.gameObject.SetActive(true);

            bool hasActiveMove = false;
            for (int i = 0; i < _activeMoveAnimations.Count; i++)
            {
                if (_activeMoveAnimations[i].UnitId == unit.Id)
                {
                    hasActiveMove = true;
                    break;
                }
            }

            if (!hasActiveMove)
            {
                handle.Root.position = _mapper.HexToWorld(unit.Position, -0.2f);
            }

            Color factionColor = unit.Faction == Faction.Player
                ? new Color(0.20f, 0.54f, 0.96f, 1f)
                : (unit.UnitClass == UnitClass.Boss
                    ? new Color(0.64f, 0.10f, 0.24f, 1f)
                    : new Color(0.86f, 0.22f, 0.24f, 1f));

            if (unit.HasActed)
            {
                factionColor = Color.Lerp(factionColor, new Color(0.32f, 0.34f, 0.38f, 1f), 0.55f);
            }

            handle.PedestalRenderer.color = handle.HasCustomSprite
                ? new Color(factionColor.r, factionColor.g, factionColor.b, unit.HasActed ? 0.55f : 0.92f)
                : factionColor;

            if (handle.HasCustomSprite)
            {
                handle.BodyRenderer.color = unit.HasActed
                    ? new Color(0.56f, 0.58f, 0.62f, 1f)
                    : Color.white;
            }
            else
            {
                Color emblemColor = unit.UnitClass == UnitClass.Boss
                    ? new Color(1.0f, 0.90f, 0.48f, 1f)
                    : new Color(0.97f, 0.98f, 1.0f, 1f);
                handle.BodyRenderer.color = unit.HasActed
                    ? Color.Lerp(emblemColor, new Color(0.45f, 0.45f, 0.48f, 1f), 0.50f)
                    : emblemColor;
            }

            float hpRatio = Mathf.Clamp01((float)unit.CurrentHp / unit.MaxHp);
            handle.HpFillTransform.localScale = new Vector3(handle.HpFillFullWidth * hpRatio, handle.HpFillHeight, 1f);
            handle.HpFillTransform.localPosition = new Vector3(
                -handle.HpFillFullWidth * 0.5f * (1f - hpRatio),
                handle.HpBarY,
                -0.03f);
            handle.HpFillRenderer.color = hpRatio > 0.5f
                ? new Color(0.24f, 0.86f, 0.36f, 1f)
                : (hpRatio > 0.25f ? new Color(0.96f, 0.78f, 0.18f, 1f) : new Color(0.96f, 0.22f, 0.22f, 1f));

            bool isImmune = unit.IsDamageImmune();
            bool hasAttackBuff = unit.GetTotalAttackMultiplier() > 1.001f;
            bool hasGuardBuff = unit.GetTotalDamageReduction() > 0f || unit.GetTotalDefenseBonus() > 0;

            if (isImmune)
            {
                handle.StatusAuraRenderer.enabled = true;
                handle.StatusAuraRenderer.color = new Color(0.32f, 0.96f, 1.0f, 0.92f);
                handle.GuardBadgeRenderer.enabled = true;
                handle.GuardBadgeRenderer.color = new Color(1.0f, 0.92f, 0.30f, 0.98f);
            }
            else if (hasAttackBuff)
            {
                handle.StatusAuraRenderer.enabled = true;
                handle.StatusAuraRenderer.color = new Color(1.0f, 0.44f, 0.16f, 0.92f);
                handle.GuardBadgeRenderer.enabled = true;
                handle.GuardBadgeRenderer.color = new Color(1.0f, 0.42f, 0.16f, 0.98f);
            }
            else if (hasGuardBuff)
            {
                handle.StatusAuraRenderer.enabled = true;
                handle.StatusAuraRenderer.color = new Color(0.36f, 0.78f, 1.0f, 0.78f);
                handle.GuardBadgeRenderer.enabled = true;
                handle.GuardBadgeRenderer.color = new Color(0.34f, 0.84f, 1.0f, 0.95f);
            }
            else
            {
                handle.StatusAuraRenderer.enabled = false;
                handle.GuardBadgeRenderer.enabled = false;
            }

            handle.EnrageAuraRenderer.enabled = unit.IsEnragedPhase;
        }

        private void PlayDirectAttackVfx(
            Unit attacker,
            HexCoord attackerCoord,
            HexCoord targetCoord,
            bool isCounter,
            bool isFlanking)
        {
            Vector3 attackerWorld = _mapper.HexToWorld(attackerCoord, -0.25f);
            Vector3 targetWorld = _mapper.HexToWorld(targetCoord, -0.25f);
            Vector3 delta = targetWorld - attackerWorld;
            float angleDeg = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;

            TriggerUnitLunge(attacker.Id, delta, 0.22f);

            int hexDist = attackerCoord.DistanceTo(targetCoord);
            bool isRanged = attacker.UnitClass == UnitClass.Archer || hexDist > 1;
            Color accent = isCounter
                ? new Color(1.0f, 0.76f, 0.22f, 1f)
                : (isFlanking ? new Color(1.0f, 0.56f, 0.14f, 1f) : new Color(1.0f, 0.92f, 0.72f, 1f));

            if (isRanged)
            {
                SpawnProjectileStreak(attackerWorld, targetWorld, accent, width: 0.95f, height: 0.34f, duration: 0.32f);
            }
            else
            {
                Vector3 slashPos = Vector3.Lerp(attackerWorld, targetWorld, 0.78f);
                SpawnSlashArc(slashPos, angleDeg, 1.25f, accent, 0.34f, isCounter ? -240f : 240f);
            }

            if (!isCounter && !isFlanking)
            {
                FlashTile(targetCoord, new Color(1.0f, 0.24f, 0.22f, 0.55f), 0.40f);
            }
        }

        private void PlaySkillVfx(
            Unit caster,
            string casterId,
            HexCoord casterCoord,
            Vector3 casterVisualPos,
            bool hasCasterPos,
            SkillType skillType,
            HexCoord targetCoord,
            bool isPlayback)
        {
            Vector3 targetWorld = _mapper.HexToWorld(targetCoord, -0.25f);

            switch (skillType)
            {
                case SkillType.Heal:
                {
                    Color healColor = new Color(0.32f, 1.0f, 0.48f, 1f);
                    FlashTile(targetCoord, new Color(0.28f, 0.95f, 0.45f, 0.65f), 0.58f);
                    SpawnRingBurst(targetWorld, 0.40f, 1.65f, healColor, 0.58f);
                    SpawnRisingPlusParticles(targetWorld, healColor, count: 3, duration: 0.68f);
                    TriggerUnitThump(casterId, 1.10f, 0.28f);
                    SpawnFloatingText(targetCoord, "+HỒI MÁU", healColor, 0.85f);
                    break;
                }

                case SkillType.Whirlwind:
                {
                    Color spinColor = new Color(1.0f, 0.52f, 0.16f, 1f);
                    FlashRingAround(targetCoord, radius: 1, includeCenter: false, new Color(1.0f, 0.46f, 0.14f, 0.62f), 0.52f);
                    SpawnSlashArc(targetWorld, 0f, 2.75f, spinColor, 0.48f, 540f);
                    SpawnSlashArc(targetWorld, 180f, 2.55f, new Color(1.0f, 0.85f, 0.35f, 0.95f), 0.48f, 540f);
                    SpawnRingBurst(targetWorld, 0.80f, 2.95f, new Color(1.0f, 0.42f, 0.14f, 0.75f), 0.48f);
                    TriggerUnitThump(casterId, 1.14f, 0.30f);
                    SpawnFloatingText(targetCoord, "CHÉM QUAY!", spinColor, 0.82f);
                    break;
                }

                case SkillType.PiercingThrust:
                {
                    Color pierceColor = new Color(0.84f, 0.46f, 1.0f, 1f);
                    Vector3 originWorld = hasCasterPos ? casterVisualPos : targetWorld;
                    Vector3 rayEndWorld = targetWorld;

                    if (caster != null && casterCoord.TryGetRayDirection(targetCoord, 2, out HexCoord dir, out _))
                    {
                        originWorld = _mapper.HexToWorld(casterCoord, -0.25f);
                        HexCoord furthest = targetCoord;
                        for (int step = 1; step <= 2; step++)
                        {
                            HexCoord rayCoord = new HexCoord(casterCoord.Q + dir.Q * step, casterCoord.R + dir.R * step);
                            if (!_boundSession.Grid.IsInBounds(rayCoord) || !_boundSession.Grid.GetTile(rayCoord).IsPassable)
                            {
                                break;
                            }

                            FlashTile(rayCoord, new Color(0.76f, 0.36f, 1.0f, 0.68f), 0.52f);
                            furthest = rayCoord;
                        }

                        rayEndWorld = _mapper.HexToWorld(furthest, -0.25f);
                    }
                    else
                    {
                        FlashTile(targetCoord, new Color(0.76f, 0.36f, 1.0f, 0.68f), 0.52f);
                    }

                    Vector3 delta = rayEndWorld - originWorld;
                    TriggerUnitLunge(casterId, delta, 0.24f);
                    SpawnBeamLine(originWorld, rayEndWorld, pierceColor, thickness: 0.42f, duration: 0.46f);
                    SpawnProjectileStreak(originWorld, rayEndWorld, new Color(0.95f, 0.88f, 1.0f, 1f), width: 1.35f, height: 0.38f, duration: 0.38f);
                    SpawnFloatingText(targetCoord, "ĐÂM XUYÊN!", pierceColor, 0.82f);
                    break;
                }

                case SkillType.AttackBuff:
                {
                    Color buffColor = new Color(1.0f, 0.40f, 0.18f, 1f);
                    FlashTile(targetCoord, new Color(1.0f, 0.42f, 0.16f, 0.68f), 0.58f);
                    SpawnRingBurst(targetWorld, 0.45f, 1.85f, buffColor, 0.56f);
                    SpawnRingBurst(targetWorld, 0.30f, 1.30f, new Color(1.0f, 0.86f, 0.28f, 0.95f), 0.44f);
                    TriggerUnitThump(casterId, 1.15f, 0.32f);
                    SpawnFloatingText(targetCoord, "TĂNG CÔNG! (ĐÁNH NGAY)", buffColor, 0.88f);
                    break;
                }

                case SkillType.Guard:
                {
                    Color shieldColor = new Color(0.32f, 0.95f, 1.0f, 1f);
                    FlashRingAround(targetCoord, radius: 1, includeCenter: true, new Color(0.28f, 0.88f, 1.0f, 0.58f), 0.68f);
                    SpawnRingBurst(targetWorld, 0.65f, 3.15f, shieldColor, 0.64f);
                    SpawnRingBurst(targetWorld, 0.45f, 2.25f, new Color(1.0f, 0.92f, 0.38f, 0.90f), 0.52f);
                    TriggerUnitThump(casterId, 1.12f, 0.30f);

                    if (isPlayback)
                    {
                        foreach (KeyValuePair<string, PlaybackUnitState> kv in _playbackUnitStates)
                        {
                            PlaybackUnitState st = kv.Value;
                            if (st.IsAlive && st.IsImmune && st.Position.DistanceTo(targetCoord) <= 1)
                            {
                                SpawnRingBurst(_mapper.HexToWorld(st.Position, -0.25f), 0.45f, 1.40f, shieldColor, 0.52f);
                            }
                        }
                    }
                    else
                    {
                        IReadOnlyList<Unit> allUnits = _boundSession.Units;
                        for (int i = 0; i < allUnits.Count; i++)
                        {
                            Unit u = allUnits[i];
                            if (u.IsAlive && u.IsDamageImmune() && u.Position.DistanceTo(targetCoord) <= 1)
                            {
                                SpawnRingBurst(_mapper.HexToWorld(u.Position, -0.25f), 0.45f, 1.40f, shieldColor, 0.52f);
                            }
                        }
                    }

                    SpawnFloatingText(targetCoord, "KHIÊN ĐỠ 1 ĐÒN!", shieldColor, 0.88f);
                    break;
                }

                case SkillType.RetreatShot:
                {
                    Color retreatColor = new Color(0.38f, 0.96f, 0.86f, 1f);
                    Vector3 originWorld = hasCasterPos ? casterVisualPos : targetWorld;
                    SpawnProjectileStreak(originWorld, targetWorld, new Color(0.50f, 1.0f, 0.90f, 1f), width: 1.10f, height: 0.34f, duration: 0.36f);
                    SpawnRingBurst(originWorld, 0.35f, 1.25f, retreatColor, 0.42f);
                    FlashTile(targetCoord, new Color(0.38f, 0.96f, 0.86f, 0.62f), 0.46f);
                    SpawnRingBurst(targetWorld, 0.30f, 1.35f, new Color(1.0f, 0.86f, 0.34f, 0.95f), 0.40f);
                    SpawnFloatingText(targetCoord, "BẮN NHẢY LÙI!", retreatColor, 0.82f);
                    break;
                }

                case SkillType.SiegeQuake:
                {
                    Color quakeColor = new Color(1.0f, 0.22f, 0.32f, 1f);
                    FlashRingAround(targetCoord, radius: 1, includeCenter: true, new Color(0.98f, 0.20f, 0.28f, 0.66f), 0.65f);
                    SpawnRingBurst(targetWorld, 0.60f, 3.25f, quakeColor, 0.62f);
                    SpawnRingBurst(targetWorld, 0.45f, 2.35f, new Color(1.0f, 0.68f, 0.20f, 0.92f), 0.48f);
                    TriggerUnitThump(casterId, 1.16f, 0.35f);
                    SpawnFloatingText(targetCoord, "ĐỊA CHẤN!", quakeColor, 0.88f, scaleMultiplier: 1.12f);
                    break;
                }

                case SkillType.StoneBarrage:
                {
                    Color stoneColor = new Color(0.90f, 0.82f, 0.62f, 1f);
                    FlashRingAround(targetCoord, radius: 1, includeCenter: true, new Color(0.84f, 0.74f, 0.52f, 0.62f), 0.68f);
                    SpawnSkyBarrageVfx(targetCoord, stoneColor, new Color(0.55f, 0.48f, 0.40f, 0.95f), projectileCount: 4, isFireArrow: false);
                    SpawnRingBurst(targetWorld, 0.60f, 3.10f, stoneColor, 0.65f);
                    SpawnFloatingText(targetCoord, "PHÁO BẮN ĐÁ!", stoneColor, 0.88f, scaleMultiplier: 1.10f);
                    break;
                }

                case SkillType.FireArrowVolley:
                {
                    Color fireColor = new Color(1.0f, 0.44f, 0.12f, 1f);
                    FlashRingAround(targetCoord, radius: 1, includeCenter: true, new Color(1.0f, 0.40f, 0.10f, 0.65f), 0.68f);
                    SpawnSkyBarrageVfx(targetCoord, fireColor, new Color(1.0f, 0.84f, 0.25f, 1f), projectileCount: 6, isFireArrow: true);
                    SpawnRingBurst(targetWorld, 0.55f, 3.15f, fireColor, 0.64f);
                    SpawnFloatingText(targetCoord, "MƯA TÊN LỬA!", fireColor, 0.88f, scaleMultiplier: 1.10f);
                    break;
                }
            }
        }

        private void PlayRetreatHopTrailVfx(IReadOnlyList<HexCoord> retreatPath)
        {
            Color trailColor = new Color(0.38f, 0.96f, 0.86f, 0.72f);
            for (int i = 0; i < retreatPath.Count; i++)
            {
                HexCoord coord = retreatPath[i];
                FlashTile(coord, new Color(0.35f, 0.95f, 0.84f, 0.48f), 0.45f);
                if (i < retreatPath.Count - 1)
                {
                    Vector3 pos = _mapper.HexToWorld(coord, -0.22f);
                    SpawnRingBurst(pos, 0.35f, 1.15f, trailColor, 0.42f);
                }
            }
        }

        private void FlashTile(HexCoord coord, Color color, float duration)
        {
            if (!_vfxTileFlashRenderers.TryGetValue(coord, out SpriteRenderer sr) || sr == null)
            {
                return;
            }

            sr.color = color;
            sr.enabled = true;
            _activeTileFlashes[coord] = new TileFlashState(sr, color, Mathf.Max(0.12f, duration));
        }

        private void FlashRingAround(HexCoord center, int radius, bool includeCenter, Color color, float duration)
        {
            if (includeCenter)
            {
                FlashTile(center, color, duration);
            }

            if (radius < 1)
            {
                return;
            }

            foreach (KeyValuePair<HexCoord, SpriteRenderer> kv in _vfxTileFlashRenderers)
            {
                int dist = center.DistanceTo(kv.Key);
                if (dist >= 1 && dist <= radius)
                {
                    FlashTile(kv.Key, color, duration);
                }
            }
        }

        private void SpawnRingBurst(Vector3 worldPos, float startScale, float endScale, Color color, float duration)
        {
            if (_vfxRoot == null)
            {
                return;
            }

            var go = new GameObject("VfxRingBurst");
            go.transform.SetParent(_vfxRoot, worldPositionStays: false);
            go.transform.position = worldPos;
            go.transform.localScale = Vector3.one * (startScale * _hexSize);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _spriteFactory.GetRingSprite();
            sr.color = color;
            sr.sortingOrder = SortCombatVfx;

            _activeSpriteVfxs.Add(new TransientSpriteVfxState(
                go.transform,
                sr,
                worldPos,
                worldPos,
                Vector3.one * (startScale * _hexSize),
                Vector3.one * (endScale * _hexSize),
                rotationSpeedDeg: 0f,
                color,
                duration));
        }

        private void SpawnSlashArc(
            Vector3 worldPos,
            float initialAngleDeg,
            float diameterScale,
            Color color,
            float duration,
            float spinSpeedDeg)
        {
            if (_vfxRoot == null)
            {
                return;
            }

            var go = new GameObject("VfxSlashArc");
            go.transform.SetParent(_vfxRoot, worldPositionStays: false);
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.Euler(0f, 0f, initialAngleDeg);
            Vector3 startScale = Vector3.one * (diameterScale * 0.72f * _hexSize);
            Vector3 endScale = Vector3.one * (diameterScale * 1.12f * _hexSize);
            go.transform.localScale = startScale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _spriteFactory.GetSlashArcSprite();
            sr.color = color;
            sr.sortingOrder = SortCombatVfx;

            _activeSpriteVfxs.Add(new TransientSpriteVfxState(
                go.transform,
                sr,
                worldPos,
                worldPos,
                startScale,
                endScale,
                spinSpeedDeg,
                color,
                duration));
        }

        private void SpawnProjectileStreak(
            Vector3 fromWorld,
            Vector3 toWorld,
            Color color,
            float width,
            float height,
            float duration)
        {
            if (_vfxRoot == null)
            {
                return;
            }

            Vector3 delta = toWorld - fromWorld;
            float angleDeg = delta.sqrMagnitude > 0.0001f
                ? Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg
                : 0f;

            Sprite projectileSprite = _spriteFactory.GetProjectileSprite();
            Vector2 bounds = projectileSprite.bounds.size;
            float scaleX = (width * _hexSize) / Mathf.Max(0.001f, bounds.x);
            float scaleY = (height * _hexSize) / Mathf.Max(0.001f, bounds.y);

            var go = new GameObject("VfxProjectile");
            go.transform.SetParent(_vfxRoot, worldPositionStays: false);
            go.transform.position = fromWorld;
            go.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
            Vector3 scale = new Vector3(scaleX, scaleY, 1f);
            go.transform.localScale = scale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = projectileSprite;
            sr.color = color;
            sr.sortingOrder = SortCombatVfx;

            _activeSpriteVfxs.Add(new TransientSpriteVfxState(
                go.transform,
                sr,
                fromWorld,
                toWorld,
                scale,
                scale * 0.85f,
                rotationSpeedDeg: 0f,
                color,
                duration));
        }

        private void SpawnBeamLine(Vector3 fromWorld, Vector3 toWorld, Color color, float thickness, float duration)
        {
            if (_vfxRoot == null)
            {
                return;
            }

            Vector3 delta = toWorld - fromWorld;
            float length = Mathf.Max(0.4f * _hexSize, delta.magnitude);
            float angleDeg = delta.sqrMagnitude > 0.0001f
                ? Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg
                : 0f;

            Sprite beamSprite = _spriteFactory.GetProjectileSprite();
            Vector2 bounds = beamSprite.bounds.size;
            float baseScaleX = (length * 1.05f) / Mathf.Max(0.001f, bounds.x);
            float baseScaleY = (thickness * _hexSize) / Mathf.Max(0.001f, bounds.y);

            Vector3 mid = (fromWorld + toWorld) * 0.5f;
            var go = new GameObject("VfxPiercingBeam");
            go.transform.SetParent(_vfxRoot, worldPositionStays: false);
            go.transform.position = mid;
            go.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
            Vector3 startScale = new Vector3(baseScaleX, baseScaleY, 1f);
            Vector3 endScale = new Vector3(baseScaleX * 1.08f, baseScaleY * 0.22f, 1f);
            go.transform.localScale = startScale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = beamSprite;
            sr.color = color;
            sr.sortingOrder = SortCombatVfx;

            _activeSpriteVfxs.Add(new TransientSpriteVfxState(
                go.transform,
                sr,
                mid,
                mid,
                startScale,
                endScale,
                rotationSpeedDeg: 0f,
                color,
                duration));
        }

        private void SpawnRisingPlusParticles(Vector3 centerWorld, Color color, int count, float duration)
        {
            if (_vfxRoot == null)
            {
                return;
            }

            Vector3[] offsets =
            {
                new Vector3(0f, 0.12f, 0f),
                new Vector3(-0.36f, -0.05f, 0f),
                new Vector3(0.36f, -0.02f, 0f)
            };

            Sprite plusSprite = _spriteFactory.GetPlusSprite();
            int spawnCount = Mathf.Min(count, offsets.Length);
            for (int i = 0; i < spawnCount; i++)
            {
                Vector3 start = centerWorld + offsets[i] * _hexSize;
                Vector3 end = start + new Vector3(0f, (0.72f + i * 0.14f) * _hexSize, 0f);

                var go = new GameObject("VfxHealPlus");
                go.transform.SetParent(_vfxRoot, worldPositionStays: false);
                go.transform.position = start;
                Vector3 scale = Vector3.one * ((i == 0 ? 0.34f : 0.25f) * _hexSize);
                go.transform.localScale = scale;

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = plusSprite;
                sr.color = color;
                sr.sortingOrder = SortCombatVfx;

                _activeSpriteVfxs.Add(new TransientSpriteVfxState(
                    go.transform,
                    sr,
                    start,
                    end,
                    scale,
                    scale * 1.15f,
                    rotationSpeedDeg: 0f,
                    color,
                    duration));
            }
        }

        private void SpawnSkyBarrageVfx(
            HexCoord centerCoord,
            Color primaryColor,
            Color secondaryColor,
            int projectileCount,
            bool isFireArrow)
        {
            if (_vfxRoot == null)
            {
                return;
            }

            Vector3 centerWorld = _mapper.HexToWorld(centerCoord, -0.28f);
            Vector2[] impactOffsets =
            {
                new Vector2(0.00f, 0.00f),
                new Vector2(-0.95f, 0.45f),
                new Vector2(0.95f, 0.40f),
                new Vector2(-0.85f, -0.50f),
                new Vector2(0.85f, -0.45f),
                new Vector2(0.05f, 0.90f)
            };

            int count = Mathf.Min(projectileCount, impactOffsets.Length);
            for (int i = 0; i < count; i++)
            {
                Vector3 impact = centerWorld + new Vector3(impactOffsets[i].x, impactOffsets[i].y, 0f) * _hexSize;
                Vector3 skyOrigin = impact + new Vector3(isFireArrow ? -1.45f : -0.45f, 2.35f + (i % 3) * 0.35f, 0f) * _hexSize;
                Color col = (i % 2 == 0) ? primaryColor : secondaryColor;

                if (isFireArrow)
                {
                    SpawnProjectileStreak(skyOrigin, impact, col, width: 1.05f, height: 0.30f, duration: 0.44f + i * 0.04f);
                }
                else
                {
                    // Falling heavy boulder
                    var go = new GameObject("VfxFallingStone");
                    go.transform.SetParent(_vfxRoot, worldPositionStays: false);
                    go.transform.position = skyOrigin;
                    Vector3 scale = Vector3.one * (0.48f * _hexSize);
                    go.transform.localScale = scale;

                    SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = _spriteFactory.GetUnitDiscSprite();
                    sr.color = col;
                    sr.sortingOrder = SortCombatVfx;

                    _activeSpriteVfxs.Add(new TransientSpriteVfxState(
                        go.transform,
                        sr,
                        skyOrigin,
                        impact,
                        scale * 1.15f,
                        scale * 0.85f,
                        rotationSpeedDeg: 220f,
                        col,
                        duration: 0.42f + i * 0.04f));
                }
            }
        }

        private void TriggerUnitLunge(string unitId, Vector3 worldDelta, float duration)
        {
            if (string.IsNullOrEmpty(unitId) || !_unitVisuals.TryGetValue(unitId, out UnitVisualHandle handle) || handle.VisualAnchor == null)
            {
                return;
            }

            Vector3 dir = worldDelta.sqrMagnitude > 0.0001f ? worldDelta.normalized : Vector3.right;
            ReplaceUnitMotion(unitId, handle, UnitMotionVfxState.CreateLunge(unitId, handle.VisualAnchor, dir * 0.24f, duration));
        }

        private void TriggerUnitHitShake(string unitId, float amplitude, float duration)
        {
            if (string.IsNullOrEmpty(unitId) || !_unitVisuals.TryGetValue(unitId, out UnitVisualHandle handle) || handle.VisualAnchor == null)
            {
                return;
            }

            ReplaceUnitMotion(unitId, handle, UnitMotionVfxState.CreateShake(unitId, handle.VisualAnchor, amplitude, duration));
        }

        private void TriggerUnitThump(string unitId, float peakScale, float duration)
        {
            if (string.IsNullOrEmpty(unitId) || !_unitVisuals.TryGetValue(unitId, out UnitVisualHandle handle) || handle.VisualAnchor == null)
            {
                return;
            }

            ReplaceUnitMotion(unitId, handle, UnitMotionVfxState.CreateThump(unitId, handle.VisualAnchor, peakScale, duration));
        }

        private void ReplaceUnitMotion(string unitId, UnitVisualHandle handle, UnitMotionVfxState nextMotion)
        {
            _activeUnitMotions.RemoveAll(m => m.UnitId == unitId);
            handle.VisualAnchor.localPosition = Vector3.zero;
            handle.VisualAnchor.localScale = Vector3.one;
            _activeUnitMotions.Add(nextMotion);
        }

        private void SpawnFloatingText(
            HexCoord coord,
            string message,
            Color color,
            float lifetime = -1f,
            float scaleMultiplier = 1.0f)
        {
            if (_boardRoot == null)
            {
                return;
            }

            if (_lastFloatingTextFrame != Time.frameCount)
            {
                _floatingTextFrameStack.Clear();
                _lastFloatingTextFrame = Time.frameCount;
            }

            _floatingTextFrameStack.TryGetValue(coord, out int stackIndex);
            _floatingTextFrameStack[coord] = stackIndex + 1;

            float verticalOffset = (0.48f + stackIndex * 0.34f) * _hexSize;
            var textGo = new GameObject("FloatingCombatText");
            textGo.transform.SetParent(_boardRoot, worldPositionStays: false);
            textGo.transform.position = _mapper.HexToWorld(coord, -0.35f) + new Vector3(0f, verticalOffset, 0f);
            textGo.transform.localScale = Vector3.one * scaleMultiplier;

            TextMesh tm = textGo.AddComponent<TextMesh>();
            tm.text = message;
            tm.fontSize = 36;
            tm.characterSize = 0.082f * _hexSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;

            MeshRenderer mr = textGo.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sortingOrder = SortFloatingText;
            }

            float finalLifetime = lifetime > 0f ? lifetime : _floatingTextLifetime;
            _floatingTexts.Add(new FloatingTextState(textGo.transform, tm, finalLifetime, scaleMultiplier));
        }

        private void UpdateMoveAnimations(float dt)
        {
            for (int i = _activeMoveAnimations.Count - 1; i >= 0; i--)
            {
                MoveAnimationState anim = _activeMoveAnimations[i];
                if (anim.TargetTransform == null)
                {
                    _activeMoveAnimations.RemoveAt(i);
                    continue;
                }

                anim.Elapsed += dt;
                float t = Mathf.Clamp01(anim.Elapsed / Mathf.Max(0.01f, anim.StepDuration));
                Vector3 from = anim.Waypoints[anim.SegmentIndex];
                Vector3 to = anim.Waypoints[anim.SegmentIndex + 1];
                anim.TargetTransform.position = Vector3.Lerp(from, to, t);

                if (t >= 1f)
                {
                    anim.SegmentIndex++;
                    anim.Elapsed = 0f;
                    if (anim.SegmentIndex >= anim.Waypoints.Count - 1)
                    {
                        anim.TargetTransform.position = anim.Waypoints[anim.Waypoints.Count - 1];
                        _activeMoveAnimations.RemoveAt(i);
                    }
                }
            }
        }

        private void UpdateTileFlashes(float dt)
        {
            if (_activeTileFlashes.Count == 0)
            {
                return;
            }

            _expiredTileFlashes.Clear();
            foreach (KeyValuePair<HexCoord, TileFlashState> kv in _activeTileFlashes)
            {
                TileFlashState state = kv.Value;
                if (state.Renderer == null)
                {
                    _expiredTileFlashes.Add(kv.Key);
                    continue;
                }

                state.Elapsed += dt;
                float norm = Mathf.Clamp01(state.Elapsed / state.Duration);
                float fade = 1f - norm * norm;
                Color c = state.BaseColor;
                c.a = state.BaseColor.a * fade;
                state.Renderer.color = c;

                if (norm >= 1f)
                {
                    state.Renderer.enabled = false;
                    _expiredTileFlashes.Add(kv.Key);
                }
            }

            for (int i = 0; i < _expiredTileFlashes.Count; i++)
            {
                _activeTileFlashes.Remove(_expiredTileFlashes[i]);
            }
        }

        private void UpdateSpriteVfxs(float dt)
        {
            for (int i = _activeSpriteVfxs.Count - 1; i >= 0; i--)
            {
                TransientSpriteVfxState vfx = _activeSpriteVfxs[i];
                if (vfx.Transform == null || vfx.Renderer == null)
                {
                    _activeSpriteVfxs.RemoveAt(i);
                    continue;
                }

                vfx.Elapsed += dt;
                float t = Mathf.Clamp01(vfx.Elapsed / vfx.Duration);
                float eased = 1f - (1f - t) * (1f - t);

                vfx.Transform.position = Vector3.Lerp(vfx.StartPos, vfx.EndPos, eased);
                vfx.Transform.localScale = Vector3.Lerp(vfx.StartScale, vfx.EndScale, eased);
                if (Mathf.Abs(vfx.RotationSpeedDeg) > 0.01f)
                {
                    vfx.Transform.Rotate(0f, 0f, vfx.RotationSpeedDeg * dt);
                }

                Color c = vfx.BaseColor;
                c.a = vfx.BaseColor.a * Mathf.Clamp01(1f - t * t);
                vfx.Renderer.color = c;

                if (t >= 1f)
                {
                    Destroy(vfx.Transform.gameObject);
                    _activeSpriteVfxs.RemoveAt(i);
                }
            }
        }

        private void UpdateUnitMotions(float dt)
        {
            for (int i = _activeUnitMotions.Count - 1; i >= 0; i--)
            {
                UnitMotionVfxState motion = _activeUnitMotions[i];
                if (motion.Anchor == null)
                {
                    _activeUnitMotions.RemoveAt(i);
                    continue;
                }

                motion.Elapsed += dt;
                float t = Mathf.Clamp01(motion.Elapsed / motion.Duration);

                switch (motion.Kind)
                {
                    case UnitMotionKind.Lunge:
                    {
                        float wave = Mathf.Sin(t * Mathf.PI);
                        motion.Anchor.localPosition = motion.Offset * wave;
                        break;
                    }
                    case UnitMotionKind.Shake:
                    {
                        float decay = 1f - t;
                        float x = Mathf.Sin(t * Mathf.PI * 6f) * motion.Amplitude * decay;
                        motion.Anchor.localPosition = new Vector3(x, 0f, 0f);
                        break;
                    }
                    case UnitMotionKind.Thump:
                    {
                        float pulse = Mathf.Sin(t * Mathf.PI);
                        float scale = Mathf.Lerp(1f, motion.Amplitude, pulse);
                        motion.Anchor.localScale = Vector3.one * scale;
                        break;
                    }
                }

                if (t >= 1f)
                {
                    motion.Anchor.localPosition = Vector3.zero;
                    motion.Anchor.localScale = Vector3.one;
                    _activeUnitMotions.RemoveAt(i);
                }
            }
        }

        private void UpdateAmbientAuras()
        {
            if (_unitVisuals.Count == 0)
            {
                return;
            }

            float pulse = 1f + 0.05f * Mathf.Sin(Time.time * 5.0f);
            foreach (KeyValuePair<string, UnitVisualHandle> kv in _unitVisuals)
            {
                UnitVisualHandle handle = kv.Value;
                if (handle.Root == null || !handle.Root.gameObject.activeSelf)
                {
                    continue;
                }

                if (handle.StatusAuraRenderer != null && handle.StatusAuraRenderer.enabled)
                {
                    handle.StatusAuraRenderer.transform.localScale = Vector3.one * (handle.StatusAuraBaseScale * pulse);
                }

                if (handle.EnrageAuraRenderer != null && handle.EnrageAuraRenderer.enabled)
                {
                    handle.EnrageAuraRenderer.transform.localScale = Vector3.one * (handle.EnrageAuraBaseScale * pulse);
                }
            }
        }

        private void UpdateFloatingTexts(float dt)
        {
            for (int i = _floatingTexts.Count - 1; i >= 0; i--)
            {
                FloatingTextState state = _floatingTexts[i];
                if (state.Transform == null)
                {
                    _floatingTexts.RemoveAt(i);
                    continue;
                }

                state.Elapsed += dt;
                float t = Mathf.Clamp01(state.Elapsed / Mathf.Max(0.1f, state.Lifetime));
                state.Transform.position += new Vector3(0f, 0.58f * _hexSize * dt, 0f);

                // Quick crisp pop-in then steady readable scale
                float pop = t < 0.16f ? Mathf.Lerp(0.75f, 1.08f, t / 0.16f) : 1.0f;
                state.Transform.localScale = Vector3.one * (state.BaseScale * pop);

                float alpha = t < 0.65f ? 1f : Mathf.Clamp01(1f - (t - 0.65f) / 0.35f);
                Color c = state.TextMesh.color;
                c.a = alpha;
                state.TextMesh.color = c;

                if (state.Elapsed >= state.Lifetime)
                {
                    Destroy(state.Transform.gameObject);
                    _floatingTexts.RemoveAt(i);
                }
            }
        }

        private Sprite GetTerrainSprite(TerrainType terrain)
        {
            switch (terrain)
            {
                case TerrainType.Plain: return _plainTileSprite;
                case TerrainType.Forest: return _forestTileSprite;
                case TerrainType.Hill: return _hillTileSprite;
                case TerrainType.Obstacle: return _obstacleTileSprite;
                default: return _plainTileSprite;
            }
        }

        private Sprite GetUnitSprite(UnitClass unitClass)
        {
            switch (unitClass)
            {
                case UnitClass.Sword: return _swordSprite;
                case UnitClass.Axe: return _axeSprite;
                case UnitClass.Lance: return _lanceSprite;
                case UnitClass.Archer: return _archerSprite;
                case UnitClass.Shield: return _shieldSprite;
                case UnitClass.Boss: return _bossSprite;
                default: return null;
            }
        }

        private static float ComputeUniformFitScale(Sprite sprite, float targetMaxWidth, float targetMaxHeight)
        {
            if (sprite == null)
            {
                return 1f;
            }

            Vector2 boundsSize = sprite.bounds.size;
            if (boundsSize.x <= 0.0001f || boundsSize.y <= 0.0001f)
            {
                return 1f;
            }

            return Mathf.Min(targetMaxWidth / boundsSize.x, targetMaxHeight / boundsSize.y);
        }

        private static Color GetTerrainBaseColor(TerrainType terrain)
        {
            switch (terrain)
            {
                case TerrainType.Plain: return new Color(0.64f, 0.78f, 0.50f, 1f);
                case TerrainType.Forest: return new Color(0.20f, 0.46f, 0.25f, 1f);
                case TerrainType.Hill: return new Color(0.84f, 0.67f, 0.36f, 1f);
                case TerrainType.Obstacle: return new Color(0.26f, 0.28f, 0.33f, 1f);
                default: return Color.white;
            }
        }

        private static Color GetTerrainBorderColor(TerrainType terrain)
        {
            switch (terrain)
            {
                case TerrainType.Plain: return new Color(0.42f, 0.56f, 0.34f, 0.85f);
                case TerrainType.Forest: return new Color(0.11f, 0.32f, 0.15f, 0.96f);
                case TerrainType.Hill: return new Color(0.56f, 0.35f, 0.13f, 0.98f);
                case TerrainType.Obstacle: return new Color(0.14f, 0.16f, 0.20f, 0.98f);
                default: return new Color(0.4f, 0.4f, 0.4f, 0.85f);
            }
        }

        private static Color GetHighlightColor(TileHighlightKind kind)
        {
            switch (kind)
            {
                case TileHighlightKind.Selected: return new Color(1.0f, 0.90f, 0.20f, 0.52f);
                case TileHighlightKind.Move: return new Color(0.20f, 0.58f, 1.0f, 0.40f);
                case TileHighlightKind.Attack: return new Color(0.95f, 0.22f, 0.22f, 0.48f);
                case TileHighlightKind.Skill: return new Color(0.68f, 0.28f, 0.95f, 0.48f);
                case TileHighlightKind.Flanking: return new Color(1.0f, 0.52f, 0.12f, 0.54f);
                case TileHighlightKind.Deployment: return new Color(0.14f, 0.86f, 0.70f, 0.44f);
                case TileHighlightKind.EnemyActor: return new Color(1.0f, 0.74f, 0.14f, 0.64f);
                case TileHighlightKind.EnemyTarget: return new Color(1.0f, 0.24f, 0.28f, 0.46f);
                default: return new Color(1f, 1f, 1f, 0.35f);
            }
        }

        private static string GetShortClassCode(UnitClass unitClass)
        {
            switch (unitClass)
            {
                case UnitClass.Sword: return "SWD";
                case UnitClass.Axe: return "AXE";
                case UnitClass.Lance: return "LNC";
                case UnitClass.Archer: return "ARC";
                case UnitClass.Shield: return "SHD";
                case UnitClass.Boss: return "BOSS";
                default: return "?";
            }
        }

        // =====================================================================
        // SEQUENTIAL ENEMY TURN PLAYBACK (PURE PRESENTATION IN APP LAYER)
        // =====================================================================
        private void SnapshotPlaybackStates()
        {
            _playbackUnitStates.Clear();
            if (_boundSession == null)
            {
                return;
            }

            IReadOnlyList<Unit> units = _boundSession.Units;
            for (int i = 0; i < units.Count; i++)
            {
                Unit u = units[i];
                _playbackUnitStates[u.Id] = new PlaybackUnitState(
                    u.Id,
                    u.Faction,
                    u.UnitClass,
                    u.Position,
                    u.CurrentHp,
                    u.MaxHp,
                    u.IsAlive,
                    u.IsEnragedPhase,
                    u.IsDamageImmune(),
                    u.GetRemainingDamageBlocks(),
                    u.GetTotalAttackMultiplier() > 1.001f,
                    u.GetTotalDamageReduction() > 0f || u.GetTotalDefenseBonus() > 0);
            }
        }

        private HexCoord ResolveVisualCoord(string unitId, HexCoord fallbackCoord, bool isPlayback)
        {
            if (isPlayback && !string.IsNullOrEmpty(unitId) &&
                _playbackUnitStates.TryGetValue(unitId, out PlaybackUnitState state))
            {
                return state.Position;
            }

            return fallbackCoord;
        }

        private void RefreshUnitVisualFromPlayback(PlaybackUnitState state)
        {
            if (state == null || !_unitVisuals.TryGetValue(state.UnitId, out UnitVisualHandle handle) || handle.Root == null)
            {
                return;
            }

            if (!state.IsAlive)
            {
                handle.Root.gameObject.SetActive(false);
                return;
            }

            handle.Root.gameObject.SetActive(true);

            float hpRatio = Mathf.Clamp01((float)state.Hp / Mathf.Max(1, state.MaxHp));
            handle.HpFillTransform.localScale = new Vector3(handle.HpFillFullWidth * hpRatio, handle.HpFillHeight, 1f);
            handle.HpFillTransform.localPosition = new Vector3(
                -handle.HpFillFullWidth * 0.5f * (1f - hpRatio),
                handle.HpBarY,
                -0.03f);
            handle.HpFillRenderer.color = hpRatio > 0.5f
                ? new Color(0.24f, 0.86f, 0.36f, 1f)
                : (hpRatio > 0.25f ? new Color(0.96f, 0.78f, 0.18f, 1f) : new Color(0.96f, 0.22f, 0.22f, 1f));

            if (state.IsImmune)
            {
                handle.StatusAuraRenderer.enabled = true;
                handle.StatusAuraRenderer.color = new Color(0.32f, 0.96f, 1.0f, 0.92f);
                handle.GuardBadgeRenderer.enabled = true;
                handle.GuardBadgeRenderer.color = new Color(1.0f, 0.92f, 0.30f, 0.98f);
            }
            else if (state.HasAttackBuff)
            {
                handle.StatusAuraRenderer.enabled = true;
                handle.StatusAuraRenderer.color = new Color(1.0f, 0.44f, 0.16f, 0.92f);
                handle.GuardBadgeRenderer.enabled = true;
                handle.GuardBadgeRenderer.color = new Color(1.0f, 0.42f, 0.16f, 0.98f);
            }
            else if (state.HasGuard)
            {
                handle.StatusAuraRenderer.enabled = true;
                handle.StatusAuraRenderer.color = new Color(0.36f, 0.78f, 1.0f, 0.78f);
                handle.GuardBadgeRenderer.enabled = true;
                handle.GuardBadgeRenderer.color = new Color(0.34f, 0.84f, 1.0f, 0.95f);
            }
            else
            {
                handle.StatusAuraRenderer.enabled = false;
                handle.GuardBadgeRenderer.enabled = false;
            }

            handle.EnrageAuraRenderer.enabled = state.IsEnraged;
        }

        private void StartEnemyTurnPlayback()
        {
            NormalizeRecordedEnemyQueue();
            _isPlayingEnemyTurn = true;
            _enemyPlaybackIndex = 0;
            _currentEnemyActorId = null;
            _enemyPlaybackWaitTimer = _enemyPlaybackQueue.Count > 0 ? 0.18f : 0.30f;
        }

        private void NormalizeRecordedEnemyQueue()
        {
            // Reorder Archer RetreatShot sequence [Skill(RetreatShot), Move(caster), Damage(caster->target), (Defeated/BossPhase)]
            // into [Skill(RetreatShot), Damage, (Defeated/BossPhase), Move(caster, IsRetreatHop=true)]
            // so the player clearly watches: Aim & Shoot -> Hit Target -> Jump Backward!
            for (int i = 0; i < _enemyPlaybackQueue.Count - 2; i++)
            {
                EnemyPlaybackStep s0 = _enemyPlaybackQueue[i];
                if (s0.Kind != EnemyStepKind.Skill || s0.SkillType != SkillType.RetreatShot)
                {
                    continue;
                }

                EnemyPlaybackStep s1 = _enemyPlaybackQueue[i + 1];
                if (s1.Kind != EnemyStepKind.Move || !string.Equals(s1.UnitId, s0.CasterId, StringComparison.Ordinal))
                {
                    continue;
                }

                s1.IsRetreatHop = true;

                int insertAfter = i + 1;
                int cursor = i + 2;
                while (cursor < _enemyPlaybackQueue.Count)
                {
                    EnemyPlaybackStep candidate = _enemyPlaybackQueue[cursor];
                    bool belongsToRetreatShotHit =
                        (candidate.Kind == EnemyStepKind.Damage && !candidate.IsCounter && string.Equals(candidate.AttackerId, s0.CasterId, StringComparison.Ordinal)) ||
                        candidate.Kind == EnemyStepKind.BossPhase ||
                        candidate.Kind == EnemyStepKind.Defeated;
                    if (!belongsToRetreatShotHit)
                    {
                        break;
                    }

                    insertAfter = cursor;
                    cursor++;
                }

                if (insertAfter > i + 1)
                {
                    _enemyPlaybackQueue.RemoveAt(i + 1);
                    _enemyPlaybackQueue.Insert(insertAfter, s1);
                }
            }
        }

        private void UpdateEnemyPlayback(float dt)
        {
            if (!_isPlayingEnemyTurn || _isPlaybackPaused)
            {
                return;
            }

            if (_activeMoveAnimations.Count > 0)
            {
                return;
            }

            if (_enemyPlaybackWaitTimer > 0f)
            {
                _enemyPlaybackWaitTimer -= dt;
                if (_enemyPlaybackWaitTimer > 0f)
                {
                    return;
                }
            }

            if (_enemyPlaybackIndex >= _enemyPlaybackQueue.Count)
            {
                FinishEnemyTurnPlayback();
                return;
            }

            EnemyPlaybackStep nextStep = _enemyPlaybackQueue[_enemyPlaybackIndex];
            string stepActorId = ResolveStepEnemyActorId(nextStep);
            if (!string.IsNullOrEmpty(stepActorId) &&
                !string.IsNullOrEmpty(_currentEnemyActorId) &&
                !string.Equals(stepActorId, _currentEnemyActorId, StringComparison.Ordinal))
            {
                // Distinct AI unit starting its turn: show brief focus highlight before acting
                _currentEnemyActorId = stepActorId;
                ClearHighlights();
                if (_playbackUnitStates.TryGetValue(stepActorId, out PlaybackUnitState actorState) && actorState.IsAlive)
                {
                    SetTileHighlight(actorState.Position, TileHighlightKind.EnemyActor);
                    _onEnemyActionStatusChanged?.Invoke($"Lượt AI — {FormatUnitDisplayName(stepActorId)} chuẩn bị hành động...");
                }

                _enemyPlaybackWaitTimer = Mathf.Max(0.10f, _enemyUnitSwitchDelay);
                return;
            }

            if (!string.IsNullOrEmpty(stepActorId))
            {
                _currentEnemyActorId = stepActorId;
            }

            _enemyPlaybackIndex++;
            ExecuteEnemyPlaybackStep(nextStep);
        }

        private void ExecuteEnemyPlaybackStep(EnemyPlaybackStep step)
        {
            switch (step.Kind)
            {
                case EnemyStepKind.Move:
                {
                    ClearHighlights();
                    if (step.Path != null && step.Path.Count > 0)
                    {
                        for (int i = 0; i < step.Path.Count - 1; i++)
                        {
                            SetTileHighlight(step.Path[i], TileHighlightKind.EnemyTarget);
                        }

                        HexCoord dest = step.Path[step.Path.Count - 1];
                        SetTileHighlight(dest, TileHighlightKind.EnemyActor);

                        if (step.IsRetreatHop)
                        {
                            _onEnemyActionStatusChanged?.Invoke($"Lượt AI — {FormatUnitDisplayName(step.UnitId)}: Nhảy lùi giữ khoảng cách!");
                            SpawnFloatingText(step.Path[0], "NHẢY LÙI", new Color(0.42f, 0.96f, 0.88f, 1f), 0.65f, 0.88f);
                        }
                        else
                        {
                            _onEnemyActionStatusChanged?.Invoke($"Lượt AI — {FormatUnitDisplayName(step.UnitId)}: Di chuyển");
                            SpawnFloatingText(step.Path[0], "DI CHUYỂN", new Color(1.0f, 0.84f, 0.34f, 1f), 0.62f, 0.85f);
                        }

                        if (_playbackUnitStates.TryGetValue(step.UnitId, out PlaybackUnitState movedState))
                        {
                            movedState.Position = dest;
                        }
                    }

                    PlayUnitMovedVisual(step.UnitId, step.Path, isRetreatHopOverride: step.IsRetreatHop, isEnemyStep: true);
                    ForwardUnitMoved(step.UnitId, step.Path);
                    _enemyPlaybackWaitTimer = step.IsRetreatHop
                        ? Mathf.Max(0.18f, _enemyMoveBeatDelay + 0.14f)
                        : Mathf.Max(0.12f, _enemyMoveBeatDelay);
                    break;
                }

                case EnemyStepKind.Skill:
                {
                    ClearHighlights();
                    if (!string.IsNullOrEmpty(step.CasterId) &&
                        _playbackUnitStates.TryGetValue(step.CasterId, out PlaybackUnitState casterState))
                    {
                        SetTileHighlight(casterState.Position, TileHighlightKind.EnemyActor);
                        ApplySkillPlaybackStateMutation(step, casterState);
                    }

                    SetTileHighlight(step.TargetCoord, TileHighlightKind.EnemyTarget);
                    _onEnemyActionStatusChanged?.Invoke(
                        $"Lượt AI — {FormatUnitDisplayName(step.CasterId)}: {FormatSkillActionDescription(step.SkillType)}");

                    PlaySkillUsedVisual(step.CasterId, step.SkillType, step.TargetCoord, isPlayback: true);
                    ForwardSkillUsed(step.CasterId, step.SkillType, step.TargetCoord, step.CollisionDamage);

                    // Co-play immediate skill-triggered hit records in the same visual beat so damage numbers align with skill VFX
                    while (_enemyPlaybackIndex < _enemyPlaybackQueue.Count)
                    {
                        EnemyPlaybackStep follow = _enemyPlaybackQueue[_enemyPlaybackIndex];
                        bool isSkillImpact =
                            (follow.Kind == EnemyStepKind.Damage && !follow.IsCounter &&
                             string.Equals(follow.AttackerId, step.CasterId, StringComparison.Ordinal)) ||
                            follow.Kind == EnemyStepKind.BossPhase ||
                            follow.Kind == EnemyStepKind.Defeated;

                        if (!isSkillImpact)
                        {
                            break;
                        }

                        _enemyPlaybackIndex++;
                        ExecuteImmediateFollowUpStep(follow);
                    }

                    _enemyPlaybackWaitTimer = Mathf.Max(0.28f, _enemyActionBeatDelay);
                    break;
                }

                case EnemyStepKind.Damage:
                {
                    ClearHighlights();
                    if (!string.IsNullOrEmpty(step.AttackerId) &&
                        _playbackUnitStates.TryGetValue(step.AttackerId, out PlaybackUnitState atkState))
                    {
                        SetTileHighlight(atkState.Position, step.IsCounter ? TileHighlightKind.Selected : TileHighlightKind.EnemyActor);
                    }

                    if (!string.IsNullOrEmpty(step.TargetId) &&
                        _playbackUnitStates.TryGetValue(step.TargetId, out PlaybackUnitState tgtState))
                    {
                        SetTileHighlight(tgtState.Position, TileHighlightKind.EnemyTarget);
                    }

                    string attackerName = FormatUnitDisplayName(step.AttackerId);
                    string targetName = FormatUnitDisplayName(step.TargetId);
                    if (step.IsCounter)
                    {
                        _onEnemyActionStatusChanged?.Invoke($"Phản đòn — {attackerName} đáp trả {targetName} (-{step.Damage} HP)");
                    }
                    else if (step.Damage == 0)
                    {
                        _onEnemyActionStatusChanged?.Invoke($"Lượt AI — {attackerName} tấn công {targetName} (BỊ KHIÊN ĐỠ 0 ST!)");
                    }
                    else if (step.IsFlanking)
                    {
                        _onEnemyActionStatusChanged?.Invoke($"Lượt AI — {attackerName} đánh kẹp đôi {targetName} (-{step.Damage} HP!)");
                    }
                    else
                    {
                        _onEnemyActionStatusChanged?.Invoke($"Lượt AI — {attackerName} tấn công {targetName} (-{step.Damage} HP)");
                    }

                    PlayUnitDamagedVisual(step.AttackerId, step.TargetId, step.Damage, step.IsCounter, step.IsFlanking, isPlayback: true);
                    ForwardUnitDamaged(step.AttackerId, step.TargetId, step.Damage, step.IsCounter, step.IsFlanking);

                    while (_enemyPlaybackIndex < _enemyPlaybackQueue.Count)
                    {
                        EnemyPlaybackStep follow = _enemyPlaybackQueue[_enemyPlaybackIndex];
                        if (follow.Kind != EnemyStepKind.BossPhase && follow.Kind != EnemyStepKind.Defeated)
                        {
                            break;
                        }

                        _enemyPlaybackIndex++;
                        ExecuteImmediateFollowUpStep(follow);
                    }

                    _enemyPlaybackWaitTimer = step.IsCounter
                        ? Mathf.Max(0.20f, _enemyCounterBeatDelay)
                        : Mathf.Max(0.28f, _enemyActionBeatDelay);
                    break;
                }

                case EnemyStepKind.BossPhase:
                case EnemyStepKind.Defeated:
                {
                    ExecuteImmediateFollowUpStep(step);
                    _enemyPlaybackWaitTimer = 0.28f;
                    break;
                }
            }
        }

        private void ExecuteImmediateFollowUpStep(EnemyPlaybackStep step)
        {
            switch (step.Kind)
            {
                case EnemyStepKind.Damage:
                    PlayUnitDamagedVisual(step.AttackerId, step.TargetId, step.Damage, step.IsCounter, step.IsFlanking, isPlayback: true);
                    ForwardUnitDamaged(step.AttackerId, step.TargetId, step.Damage, step.IsCounter, step.IsFlanking);
                    break;
                case EnemyStepKind.BossPhase:
                    PlayBossPhaseChangedVisual(step.UnitId, isPlayback: true);
                    ForwardBossPhaseChanged(step.UnitId);
                    break;
                case EnemyStepKind.Defeated:
                    if (_playbackUnitStates.TryGetValue(step.UnitId, out PlaybackUnitState defeatedState))
                    {
                        defeatedState.IsAlive = false;
                    }

                    PlayUnitDefeatedVisual(step.UnitId);
                    ForwardUnitDefeated(step.UnitId);
                    break;
            }
        }

        private void ApplySkillPlaybackStateMutation(EnemyPlaybackStep step, PlaybackUnitState casterState)
        {
            switch (step.SkillType)
            {
                case SkillType.Heal:
                {
                    Unit actual = _boundSession != null ? _boundSession.GetUnitById(step.CasterId) : null;
                    if (actual != null)
                    {
                        int futureDamage = 0;
                        for (int i = _enemyPlaybackIndex; i < _enemyPlaybackQueue.Count; i++)
                        {
                            EnemyPlaybackStep s = _enemyPlaybackQueue[i];
                            if (s.Kind == EnemyStepKind.Damage && string.Equals(s.TargetId, step.CasterId, StringComparison.Ordinal))
                            {
                                futureDamage += s.Damage;
                            }
                        }

                        casterState.Hp = Mathf.Clamp(actual.CurrentHp + futureDamage, casterState.Hp, actual.MaxHp);
                        RefreshUnitVisualFromPlayback(casterState);
                    }

                    break;
                }

                case SkillType.AttackBuff:
                    casterState.HasAttackBuff = true;
                    RefreshUnitVisualFromPlayback(casterState);
                    break;

                case SkillType.Guard:
                    foreach (KeyValuePair<string, PlaybackUnitState> kv in _playbackUnitStates)
                    {
                        PlaybackUnitState st = kv.Value;
                        if (st.IsAlive && st.Faction == casterState.Faction && st.Position.DistanceTo(casterState.Position) <= 1)
                        {
                            st.IsImmune = true;
                            st.RemainingDamageBlocks = 1;
                            RefreshUnitVisualFromPlayback(st);
                        }
                    }

                    break;

                case SkillType.SiegeQuake:
                    casterState.HasGuard = true;
                    RefreshUnitVisualFromPlayback(casterState);
                    break;
            }
        }

        private void FinishEnemyTurnPlayback()
        {
            _isPlayingEnemyTurn = false;
            _enemyPlaybackQueue.Clear();
            _playbackUnitStates.Clear();
            _currentEnemyActorId = null;

            ClearHighlights();
            RefreshAllUnits();
            _onEnemyActionStatusChanged?.Invoke(null);

            if (_hasPendingBattleEnd)
            {
                _hasPendingBattleEnd = false;
                ForwardBattleEnded(_pendingBattleOutcome, _pendingScoreBreakdown);
                return;
            }

            if (_hasPendingTurnChange)
            {
                _hasPendingTurnChange = false;
                ForwardTurnChanged(_pendingNextRound, _pendingNextPhase);
            }
        }

        private string ResolveStepEnemyActorId(EnemyPlaybackStep step)
        {
            switch (step.Kind)
            {
                case EnemyStepKind.Move:
                    return step.UnitId;
                case EnemyStepKind.Skill:
                    return step.CasterId;
                case EnemyStepKind.Damage:
                    return step.IsCounter ? null : step.AttackerId;
                default:
                    return null;
            }
        }

        private string FormatUnitDisplayName(string unitId)
        {
            if (string.IsNullOrEmpty(unitId))
            {
                return "Đơn vị";
            }

            Unit unit = _boundSession != null ? _boundSession.GetUnitById(unitId) : null;
            if (unit == null)
            {
                return unitId;
            }

            return $"{unit.Id} [{FormatVietnameseClassName(unit.UnitClass)}]";
        }

        private static string FormatVietnameseClassName(UnitClass unitClass)
        {
            switch (unitClass)
            {
                case UnitClass.Sword: return "Kiếm";
                case UnitClass.Axe: return "Rìu";
                case UnitClass.Lance: return "Thương";
                case UnitClass.Archer: return "Cung";
                case UnitClass.Shield: return "Khiên";
                case UnitClass.Boss: return "Boss";
                default: return unitClass.ToString();
            }
        }

        private static string FormatSkillActionDescription(SkillType skillType)
        {
            switch (skillType)
            {
                case SkillType.Heal: return "Hồi máu!";
                case SkillType.Whirlwind: return "Chém Quay 6 ô!";
                case SkillType.PiercingThrust: return "Đâm Xuyên 2 ô!";
                case SkillType.AttackBuff: return "Kích hoạt Tăng Công!";
                case SkillType.Guard: return "Bật Khiên Đỡ 1 Đòn cho đồng minh 1 ô kề!";
                case SkillType.RetreatShot: return "Bắn & Nhảy lùi!";
                case SkillType.SiegeQuake: return "Tung Địa Chấn Thiết Giáp!";
                case SkillType.StoneBarrage: return "Pháo Bắn Đá!";
                case SkillType.FireArrowVolley: return "Mưa Tên Lửa!";
                default: return skillType.ToString();
            }
        }

        private void ForwardUnitMoved(string unitId, IReadOnlyList<HexCoord> path)
        {
            for (int i = 0; i < _downstreamObservers.Count; i++)
            {
                _downstreamObservers[i]?.OnUnitMoved(unitId, path);
            }
        }

        private void ForwardUnitDamaged(string attackerId, string targetId, int damage, bool isCounter, bool isFlanking)
        {
            for (int i = 0; i < _downstreamObservers.Count; i++)
            {
                _downstreamObservers[i]?.OnUnitDamaged(attackerId, targetId, damage, isCounter, isFlanking);
            }
        }

        private void ForwardSkillUsed(string casterId, SkillType skillType, HexCoord targetCoord, int collisionDamage)
        {
            for (int i = 0; i < _downstreamObservers.Count; i++)
            {
                _downstreamObservers[i]?.OnSkillUsed(casterId, skillType, targetCoord, collisionDamage);
            }
        }

        private void ForwardUnitDefeated(string unitId)
        {
            for (int i = 0; i < _downstreamObservers.Count; i++)
            {
                _downstreamObservers[i]?.OnUnitDefeated(unitId);
            }
        }

        private void ForwardBossPhaseChanged(string bossId)
        {
            for (int i = 0; i < _downstreamObservers.Count; i++)
            {
                _downstreamObservers[i]?.OnBossPhaseChanged(bossId);
            }
        }

        private void ForwardTurnChanged(int round, TurnPhase phase)
        {
            for (int i = 0; i < _downstreamObservers.Count; i++)
            {
                _downstreamObservers[i]?.OnTurnChanged(round, phase);
            }
        }

        private void ForwardBattleEnded(BattleOutcome outcome, ScoreBreakdown breakdown)
        {
            for (int i = 0; i < _downstreamObservers.Count; i++)
            {
                _downstreamObservers[i]?.OnBattleEnded(outcome, breakdown);
            }
        }

        private enum EnemyStepKind
        {
            Move = 0,
            Skill = 1,
            Damage = 2,
            BossPhase = 3,
            Defeated = 4
        }

        private sealed class EnemyPlaybackStep
        {
            public readonly EnemyStepKind Kind;
            public readonly string UnitId;
            public readonly IReadOnlyList<HexCoord> Path;
            public readonly string CasterId;
            public readonly SkillType SkillType;
            public readonly HexCoord TargetCoord;
            public readonly int CollisionDamage;
            public readonly string AttackerId;
            public readonly string TargetId;
            public readonly int Damage;
            public readonly bool IsCounter;
            public readonly bool IsFlanking;
            public bool IsRetreatHop;

            private EnemyPlaybackStep(
                EnemyStepKind kind,
                string unitId = null,
                IReadOnlyList<HexCoord> path = null,
                string casterId = null,
                SkillType skillType = SkillType.Heal,
                HexCoord targetCoord = default,
                int collisionDamage = 0,
                string attackerId = null,
                string targetId = null,
                int damage = 0,
                bool isCounter = false,
                bool isFlanking = false)
            {
                Kind = kind;
                UnitId = unitId;
                Path = path;
                CasterId = casterId;
                SkillType = skillType;
                TargetCoord = targetCoord;
                CollisionDamage = collisionDamage;
                AttackerId = attackerId;
                TargetId = targetId;
                Damage = damage;
                IsCounter = isCounter;
                IsFlanking = isFlanking;
            }

            public static EnemyPlaybackStep CreateMove(string unitId, IReadOnlyList<HexCoord> path)
            {
                List<HexCoord> copy = path != null ? new List<HexCoord>(path) : new List<HexCoord>();
                return new EnemyPlaybackStep(EnemyStepKind.Move, unitId: unitId, path: copy);
            }

            public static EnemyPlaybackStep CreateSkill(string casterId, SkillType skillType, HexCoord targetCoord, int collisionDamage)
            {
                return new EnemyPlaybackStep(
                    EnemyStepKind.Skill,
                    casterId: casterId,
                    skillType: skillType,
                    targetCoord: targetCoord,
                    collisionDamage: collisionDamage);
            }

            public static EnemyPlaybackStep CreateDamage(string attackerId, string targetId, int damage, bool isCounter, bool isFlanking)
            {
                return new EnemyPlaybackStep(
                    EnemyStepKind.Damage,
                    attackerId: attackerId,
                    targetId: targetId,
                    damage: damage,
                    isCounter: isCounter,
                    isFlanking: isFlanking);
            }

            public static EnemyPlaybackStep CreateBossPhase(string bossId)
            {
                return new EnemyPlaybackStep(EnemyStepKind.BossPhase, unitId: bossId);
            }

            public static EnemyPlaybackStep CreateDefeated(string unitId)
            {
                return new EnemyPlaybackStep(EnemyStepKind.Defeated, unitId: unitId);
            }
        }

        private sealed class PlaybackUnitState
        {
            public readonly string UnitId;
            public readonly Faction Faction;
            public readonly UnitClass UnitClass;
            public HexCoord Position;
            public int Hp;
            public readonly int MaxHp;
            public bool IsAlive;
            public bool IsEnraged;
            public bool IsImmune;
            public int RemainingDamageBlocks;
            public bool HasAttackBuff;
            public bool HasGuard;

            public PlaybackUnitState(
                string unitId,
                Faction faction,
                UnitClass unitClass,
                HexCoord position,
                int hp,
                int maxHp,
                bool isAlive,
                bool isEnraged,
                bool isImmune,
                int remainingDamageBlocks,
                bool hasAttackBuff,
                bool hasGuard)
            {
                UnitId = unitId;
                Faction = faction;
                UnitClass = unitClass;
                Position = position;
                Hp = hp;
                MaxHp = maxHp;
                IsAlive = isAlive;
                IsEnraged = isEnraged;
                IsImmune = isImmune;
                RemainingDamageBlocks = remainingDamageBlocks;
                HasAttackBuff = hasAttackBuff;
                HasGuard = hasGuard;
            }
        }

        private sealed class UnitVisualHandle
        {
            public readonly Transform Root;
            public readonly Transform VisualAnchor;
            public readonly SpriteRenderer PedestalRenderer;
            public readonly SpriteRenderer BodyRenderer;
            public readonly bool HasCustomSprite;
            public readonly Transform HpFillTransform;
            public readonly SpriteRenderer HpFillRenderer;
            public readonly float HpFillFullWidth;
            public readonly float HpFillHeight;
            public readonly float HpBarY;
            public readonly SpriteRenderer GuardBadgeRenderer;
            public readonly SpriteRenderer StatusAuraRenderer;
            public readonly float StatusAuraBaseScale;
            public readonly SpriteRenderer EnrageAuraRenderer;
            public readonly float EnrageAuraBaseScale;

            public UnitVisualHandle(
                Transform root,
                Transform visualAnchor,
                SpriteRenderer pedestalRenderer,
                SpriteRenderer bodyRenderer,
                bool hasCustomSprite,
                Transform hpFillTransform,
                SpriteRenderer hpFillRenderer,
                float hpFillFullWidth,
                float hpFillHeight,
                float hpBarY,
                SpriteRenderer guardBadgeRenderer,
                SpriteRenderer statusAuraRenderer,
                float statusAuraBaseScale,
                SpriteRenderer enrageAuraRenderer,
                float enrageAuraBaseScale)
            {
                Root = root;
                VisualAnchor = visualAnchor;
                PedestalRenderer = pedestalRenderer;
                BodyRenderer = bodyRenderer;
                HasCustomSprite = hasCustomSprite;
                HpFillTransform = hpFillTransform;
                HpFillRenderer = hpFillRenderer;
                HpFillFullWidth = hpFillFullWidth;
                HpFillHeight = hpFillHeight;
                HpBarY = hpBarY;
                GuardBadgeRenderer = guardBadgeRenderer;
                StatusAuraRenderer = statusAuraRenderer;
                StatusAuraBaseScale = statusAuraBaseScale;
                EnrageAuraRenderer = enrageAuraRenderer;
                EnrageAuraBaseScale = enrageAuraBaseScale;
            }
        }

        private sealed class MoveAnimationState
        {
            public readonly string UnitId;
            public readonly Transform TargetTransform;
            public readonly List<Vector3> Waypoints;
            public readonly float StepDuration;
            public int SegmentIndex;
            public float Elapsed;

            public MoveAnimationState(string unitId, Transform targetTransform, List<Vector3> waypoints, float stepDuration)
            {
                UnitId = unitId;
                TargetTransform = targetTransform;
                Waypoints = waypoints;
                StepDuration = stepDuration;
            }
        }

        private sealed class TileFlashState
        {
            public readonly SpriteRenderer Renderer;
            public readonly Color BaseColor;
            public readonly float Duration;
            public float Elapsed;

            public TileFlashState(SpriteRenderer renderer, Color baseColor, float duration)
            {
                Renderer = renderer;
                BaseColor = baseColor;
                Duration = duration;
            }
        }

        private sealed class TransientSpriteVfxState
        {
            public readonly Transform Transform;
            public readonly SpriteRenderer Renderer;
            public readonly Vector3 StartPos;
            public readonly Vector3 EndPos;
            public readonly Vector3 StartScale;
            public readonly Vector3 EndScale;
            public readonly float RotationSpeedDeg;
            public readonly Color BaseColor;
            public readonly float Duration;
            public float Elapsed;

            public TransientSpriteVfxState(
                Transform transform,
                SpriteRenderer renderer,
                Vector3 startPos,
                Vector3 endPos,
                Vector3 startScale,
                Vector3 endScale,
                float rotationSpeedDeg,
                Color baseColor,
                float duration)
            {
                Transform = transform;
                Renderer = renderer;
                StartPos = startPos;
                EndPos = endPos;
                StartScale = startScale;
                EndScale = endScale;
                RotationSpeedDeg = rotationSpeedDeg;
                BaseColor = baseColor;
                Duration = Mathf.Max(0.08f, duration);
            }
        }

        private enum UnitMotionKind
        {
            Lunge = 0,
            Shake = 1,
            Thump = 2
        }

        private sealed class UnitMotionVfxState
        {
            public readonly string UnitId;
            public readonly Transform Anchor;
            public readonly UnitMotionKind Kind;
            public readonly Vector3 Offset;
            public readonly float Amplitude;
            public readonly float Duration;
            public float Elapsed;

            private UnitMotionVfxState(
                string unitId,
                Transform anchor,
                UnitMotionKind kind,
                Vector3 offset,
                float amplitude,
                float duration)
            {
                UnitId = unitId;
                Anchor = anchor;
                Kind = kind;
                Offset = offset;
                Amplitude = amplitude;
                Duration = Mathf.Max(0.08f, duration);
            }

            public static UnitMotionVfxState CreateLunge(string unitId, Transform anchor, Vector3 offset, float duration)
            {
                return new UnitMotionVfxState(unitId, anchor, UnitMotionKind.Lunge, offset, 0f, duration);
            }

            public static UnitMotionVfxState CreateShake(string unitId, Transform anchor, float amplitude, float duration)
            {
                return new UnitMotionVfxState(unitId, anchor, UnitMotionKind.Shake, Vector3.zero, amplitude, duration);
            }

            public static UnitMotionVfxState CreateThump(string unitId, Transform anchor, float peakScale, float duration)
            {
                return new UnitMotionVfxState(unitId, anchor, UnitMotionKind.Thump, Vector3.zero, peakScale, duration);
            }
        }

        private sealed class FloatingTextState
        {
            public readonly Transform Transform;
            public readonly TextMesh TextMesh;
            public readonly float Lifetime;
            public readonly float BaseScale;
            public float Elapsed;

            public FloatingTextState(Transform transform, TextMesh textMesh, float lifetime, float baseScale)
            {
                Transform = transform;
                TextMesh = textMesh;
                Lifetime = lifetime;
                BaseScale = baseScale;
            }
        }
    }
}
