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
        Deployment = 5
    }

    /// <summary>
    /// Thin 2D Battlefield View Adapter implementing IGameObserver.
    /// Renders HexGrid tiles, Unit tokens (HP bars, Guarding badges, Boss Phase 2 aura),
    /// tactical highlights, and visual-only animations/popups. Contains ZERO game rules.
    /// </summary>
    public sealed class BattleView : MonoBehaviour, IGameObserver
    {
        [Header("Layout")]
        [SerializeField] private float _hexSize = 1.0f;
        [SerializeField] private float _moveStepDuration = 0.12f;
        [SerializeField] private float _floatingTextLifetime = 0.9f;

        [Header("Optional Terrain Sprites")]
        [SerializeField] private Sprite _plainTileSprite;
        [SerializeField] private Sprite _forestTileSprite;
        [SerializeField] private Sprite _hillTileSprite;
        [SerializeField] private Sprite _obstacleTileSprite;
        [SerializeField] private Sprite _defenseFlagSprite;

        [Header("Optional Unit Sprites")]
        [SerializeField] private Sprite _swordSprite;
        [SerializeField] private Sprite _axeSprite;
        [SerializeField] private Sprite _lanceSprite;
        [SerializeField] private Sprite _archerSprite;
        [SerializeField] private Sprite _shieldSprite;
        [SerializeField] private Sprite _bossSprite;

        private readonly Dictionary<HexCoord, SpriteRenderer> _highlightRenderers = new Dictionary<HexCoord, SpriteRenderer>();
        private readonly Dictionary<string, UnitVisualHandle> _unitVisuals = new Dictionary<string, UnitVisualHandle>();
        private readonly List<MoveAnimationState> _activeMoveAnimations = new List<MoveAnimationState>();
        private readonly List<FloatingTextState> _floatingTexts = new List<FloatingTextState>();

        private ProceduralHexSpriteFactory _spriteFactory;
        private HexCoordinateMapper _mapper;
        private BattleSession _boundSession;
        private Transform _boardRoot;

        public HexCoordinateMapper Mapper => _mapper ?? (_mapper = new HexCoordinateMapper(_hexSize));

        private void Awake()
        {
            _spriteFactory = new ProceduralHexSpriteFactory();
            _mapper = new HexCoordinateMapper(_hexSize);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            UpdateMoveAnimations(dt);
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

            BuildTiles(session.Grid);
            BuildUnits(session.Units);
        }

        public void ClearBoard()
        {
            _activeMoveAnimations.Clear();
            _floatingTexts.Clear();
            _highlightRenderers.Clear();
            _unitVisuals.Clear();
            _boundSession = null;

            if (_boardRoot != null)
            {
                Destroy(_boardRoot.gameObject);
                _boardRoot = null;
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

            var waypoints = new List<Vector3>(path.Count);
            for (int i = 0; i < path.Count; i++)
            {
                waypoints.Add(_mapper.HexToWorld(path[i], -0.2f));
            }

            _activeMoveAnimations.RemoveAll(anim => anim.UnitId == unitId);
            _activeMoveAnimations.Add(new MoveAnimationState(unitId, handle.Root, waypoints, _moveStepDuration));
        }

        public void OnUnitDamaged(string attackerId, string targetId, int damage, bool isCounter, bool isFlanking)
        {
            if (_boundSession == null)
            {
                return;
            }

            Unit target = _boundSession.GetUnitById(targetId);
            if (target != null)
            {
                RefreshUnitVisual(target);
                if (damage == 0)
                {
                    SpawnFloatingText(target.Position, "0 (MIỄN ST!)", new Color(0.30f, 0.95f, 1.0f, 1f));
                    return;
                }

                string tag = isCounter ? " COUNTER" : (isFlanking ? " FLANK!" : string.Empty);
                Color color = isCounter
                    ? new Color(1.0f, 0.72f, 0.25f, 1f)
                    : (isFlanking ? new Color(1.0f, 0.42f, 0.12f, 1f) : new Color(1.0f, 0.25f, 0.25f, 1f));
                SpawnFloatingText(target.Position, $"-{damage}{tag}", color);
            }
        }

        public void OnSkillUsed(string casterId, SkillType skillType, HexCoord targetCoord, int collisionDamage)
        {
            if (_boundSession == null)
            {
                return;
            }

            RefreshAllUnits();

            switch (skillType)
            {
                case SkillType.Heal:
                    SpawnFloatingText(targetCoord, "+HEAL", new Color(0.35f, 1.0f, 0.45f, 1f));
                    break;
                case SkillType.Whirlwind:
                    SpawnFloatingText(targetCoord, "WHIRLWIND!", new Color(1.0f, 0.55f, 0.18f, 1f));
                    break;
                case SkillType.PiercingThrust:
                    SpawnFloatingText(targetCoord, "PIERCE!", new Color(0.88f, 0.45f, 1.0f, 1f));
                    break;
                case SkillType.AttackBuff:
                    SpawnFloatingText(targetCoord, "ATK UP! (ĐÁNH NGAY)", new Color(1.0f, 0.35f, 0.25f, 1f));
                    break;
                case SkillType.Guard:
                    SpawnFloatingText(targetCoord, "MIỄN ST 1 LƯỢT!", new Color(0.35f, 0.95f, 1.0f, 1f));
                    break;
                case SkillType.RetreatShot:
                    SpawnFloatingText(targetCoord, "RETREAT SHOT!", new Color(0.45f, 0.95f, 0.85f, 1f));
                    break;
                case SkillType.SiegeQuake:
                    SpawnFloatingText(targetCoord, "SIEGE QUAKE!", new Color(1.0f, 0.22f, 0.40f, 1f));
                    break;
                case SkillType.StoneBarrage:
                    SpawnFloatingText(targetCoord, "PHÁO BẮN ĐÁ!", new Color(0.82f, 0.78f, 0.68f, 1f));
                    break;
                case SkillType.FireArrowVolley:
                    SpawnFloatingText(targetCoord, "MƯA TÊN LỬA!", new Color(1.0f, 0.42f, 0.12f, 1f));
                    break;
            }
        }

        public void OnUnitDefeated(string unitId)
        {
            if (_unitVisuals.TryGetValue(unitId, out UnitVisualHandle handle))
            {
                _activeMoveAnimations.RemoveAll(anim => anim.UnitId == unitId);
                if (handle.Root != null)
                {
                    handle.Root.gameObject.SetActive(false);
                }
            }
        }

        public void OnBossPhaseChanged(string bossId)
        {
            if (_boundSession == null)
            {
                return;
            }

            Unit boss = _boundSession.GetUnitById(bossId);
            if (boss != null)
            {
                RefreshUnitVisual(boss);
                SpawnFloatingText(boss.Position, "PHASE 2: ENRAGED!", new Color(1.0f, 0.15f, 0.15f, 1f));
            }
        }

        public void OnTurnChanged(int round, TurnPhase phase)
        {
            ClearHighlights();
            RefreshAllUnits();
        }

        public void OnBattleEnded(BattleOutcome outcome, ScoreBreakdown breakdown)
        {
            ClearHighlights();
            RefreshAllUnits();
        }

        private void BuildTiles(HexGrid grid)
        {
            var tilesParent = new GameObject("Tiles").transform;
            tilesParent.SetParent(_boardRoot, worldPositionStays: false);

            var highlightsParent = new GameObject("Highlights").transform;
            highlightsParent.SetParent(_boardRoot, worldPositionStays: false);

            Sprite fallbackHex = _spriteFactory.GetHexFillSprite();

            foreach (KeyValuePair<HexCoord, HexTile> entry in grid.Tiles)
            {
                HexCoord coord = entry.Key;
                HexTile tile = entry.Value;
                Vector3 worldPos = _mapper.HexToWorld(coord, 0f);

                var tileGo = new GameObject($"Tile_{coord.Q}_{coord.R}_{tile.TerrainType}");
                tileGo.transform.SetParent(tilesParent, worldPositionStays: false);
                tileGo.transform.position = worldPos;
                tileGo.transform.localScale = Vector3.one * _hexSize;

                SpriteRenderer tileSr = tileGo.AddComponent<SpriteRenderer>();
                Sprite customSprite = GetTerrainSprite(tile.TerrainType);
                tileSr.sprite = customSprite != null ? customSprite : fallbackHex;
                tileSr.color = customSprite != null ? Color.white : GetTerrainColor(tile.TerrainType);
                tileSr.sortingOrder = 0;

                if (tile.IsDefensePoint)
                {
                    var flagGo = new GameObject("DefensePointMarker");
                    flagGo.transform.SetParent(tileGo.transform, worldPositionStays: false);
                    flagGo.transform.localPosition = new Vector3(0f, 0f, -0.05f);
                    flagGo.transform.localScale = Vector3.one * 0.45f;
                    SpriteRenderer flagSr = flagGo.AddComponent<SpriteRenderer>();
                    flagSr.sprite = _defenseFlagSprite != null ? _defenseFlagSprite : _spriteFactory.GetUnitDiscSprite();
                    flagSr.color = new Color(1.0f, 0.85f, 0.15f, 0.9f);
                    flagSr.sortingOrder = 1;
                }

                var hlGo = new GameObject($"HL_{coord.Q}_{coord.R}");
                hlGo.transform.SetParent(highlightsParent, worldPositionStays: false);
                hlGo.transform.position = new Vector3(worldPos.x, worldPos.y, -0.08f);
                hlGo.transform.localScale = Vector3.one * (_hexSize * 0.94f);
                SpriteRenderer hlSr = hlGo.AddComponent<SpriteRenderer>();
                hlSr.sprite = fallbackHex;
                hlSr.sortingOrder = 2;
                hlSr.enabled = false;
                _highlightRenderers[coord] = hlSr;
            }
        }

        private void BuildUnits(IReadOnlyList<Unit> units)
        {
            var unitsParent = new GameObject("Units").transform;
            unitsParent.SetParent(_boardRoot, worldPositionStays: false);

            Sprite discSprite = _spriteFactory.GetUnitDiscSprite();
            Sprite rectSprite = _spriteFactory.GetSolidRectSprite();

            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                var unitGo = new GameObject($"Unit_{unit.Id}_{unit.UnitClass}");
                unitGo.transform.SetParent(unitsParent, worldPositionStays: false);
                unitGo.transform.position = _mapper.HexToWorld(unit.Position, -0.2f);

                SpriteRenderer bodySr = unitGo.AddComponent<SpriteRenderer>();
                Sprite customSprite = GetUnitSprite(unit.UnitClass);
                bodySr.sprite = customSprite != null ? customSprite : discSprite;
                bodySr.sortingOrder = 5;
                float unitScale = unit.UnitClass == UnitClass.Boss ? _hexSize * 1.05f : _hexSize * 0.82f;
                unitGo.transform.localScale = Vector3.one * unitScale;

                // HP bar background & fill
                var hpBgGo = new GameObject("HpBarBg");
                hpBgGo.transform.SetParent(unitGo.transform, worldPositionStays: false);
                hpBgGo.transform.localPosition = new Vector3(0f, 0.62f, -0.02f);
                hpBgGo.transform.localScale = new Vector3(0.9f, 0.13f, 1f);
                SpriteRenderer hpBgSr = hpBgGo.AddComponent<SpriteRenderer>();
                hpBgSr.sprite = rectSprite;
                hpBgSr.color = new Color(0.12f, 0.12f, 0.12f, 0.85f);
                hpBgSr.sortingOrder = 6;

                var hpFillGo = new GameObject("HpBarFill");
                hpFillGo.transform.SetParent(unitGo.transform, worldPositionStays: false);
                hpFillGo.transform.localPosition = new Vector3(0f, 0.62f, -0.03f);
                hpFillGo.transform.localScale = new Vector3(0.86f, 0.09f, 1f);
                SpriteRenderer hpFillSr = hpFillGo.AddComponent<SpriteRenderer>();
                hpFillSr.sprite = rectSprite;
                hpFillSr.sortingOrder = 7;

                // Guarding shield indicator
                var guardGo = new GameObject("GuardBadge");
                guardGo.transform.SetParent(unitGo.transform, worldPositionStays: false);
                guardGo.transform.localPosition = new Vector3(0.38f, 0.35f, -0.04f);
                guardGo.transform.localScale = Vector3.one * 0.28f;
                SpriteRenderer guardSr = guardGo.AddComponent<SpriteRenderer>();
                guardSr.sprite = discSprite;
                guardSr.color = new Color(0.3f, 0.85f, 1.0f, 0.95f);
                guardSr.sortingOrder = 8;

                // Boss enraged aura indicator
                var enrageGo = new GameObject("EnrageAura");
                enrageGo.transform.SetParent(unitGo.transform, worldPositionStays: false);
                enrageGo.transform.localPosition = new Vector3(0f, 0f, 0.02f);
                enrageGo.transform.localScale = Vector3.one * 1.24f;
                SpriteRenderer enrageSr = enrageGo.AddComponent<SpriteRenderer>();
                enrageSr.sprite = discSprite;
                enrageSr.color = new Color(1.0f, 0.15f, 0.15f, 0.45f);
                enrageSr.sortingOrder = 4;

                // Unit class label
                var labelGo = new GameObject("ClassLabel");
                labelGo.transform.SetParent(unitGo.transform, worldPositionStays: false);
                labelGo.transform.localPosition = new Vector3(0f, -0.04f, -0.05f);
                TextMesh labelMesh = labelGo.AddComponent<TextMesh>();
                labelMesh.text = GetShortClassCode(unit.UnitClass);
                labelMesh.fontSize = 36;
                labelMesh.characterSize = 0.08f;
                labelMesh.anchor = TextAnchor.MiddleCenter;
                labelMesh.alignment = TextAlignment.Center;
                labelMesh.color = Color.white;
                MeshRenderer labelRenderer = labelGo.GetComponent<MeshRenderer>();
                if (labelRenderer != null)
                {
                    labelRenderer.sortingOrder = 9;
                }

                var handle = new UnitVisualHandle(unitGo.transform, bodySr, hpFillGo.transform, hpFillSr, guardSr, enrageSr);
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

            Color baseColor = unit.Faction == Faction.Player
                ? new Color(0.22f, 0.56f, 0.96f, 1f)
                : (unit.UnitClass == UnitClass.Boss
                    ? new Color(0.62f, 0.10f, 0.25f, 1f)
                    : new Color(0.86f, 0.24f, 0.24f, 1f));

            if (unit.HasActed)
            {
                baseColor = Color.Lerp(baseColor, new Color(0.35f, 0.35f, 0.35f, 1f), 0.52f);
            }

            handle.BodyRenderer.color = baseColor;

            float hpRatio = Mathf.Clamp01((float)unit.CurrentHp / unit.MaxHp);
            handle.HpFillTransform.localScale = new Vector3(0.86f * hpRatio, 0.09f, 1f);
            handle.HpFillTransform.localPosition = new Vector3(-0.43f * (1f - hpRatio), 0.62f, -0.03f);
            handle.HpFillRenderer.color = hpRatio > 0.5f
                ? new Color(0.24f, 0.85f, 0.35f, 1f)
                : (hpRatio > 0.25f ? new Color(0.95f, 0.78f, 0.18f, 1f) : new Color(0.95f, 0.22f, 0.22f, 1f));

            bool isImmune = unit.IsDamageImmune();
            handle.GuardBadgeRenderer.enabled = isImmune || unit.GetTotalDamageReduction() > 0f || unit.GetTotalDefenseBonus() > 0;
            handle.GuardBadgeRenderer.color = isImmune
                ? new Color(1.0f, 0.92f, 0.30f, 0.98f)
                : new Color(0.3f, 0.85f, 1.0f, 0.95f);
            handle.EnrageAuraRenderer.enabled = unit.IsEnragedPhase;
        }

        private void SpawnFloatingText(HexCoord coord, string message, Color color)
        {
            if (_boardRoot == null)
            {
                return;
            }

            var textGo = new GameObject("FloatingCombatText");
            textGo.transform.SetParent(_boardRoot, worldPositionStays: false);
            textGo.transform.position = _mapper.HexToWorld(coord, -0.35f) + new Vector3(0f, 0.4f, 0f);

            TextMesh tm = textGo.AddComponent<TextMesh>();
            tm.text = message;
            tm.fontSize = 36;
            tm.characterSize = 0.08f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;

            MeshRenderer mr = textGo.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sortingOrder = 15;
            }

            _floatingTexts.Add(new FloatingTextState(textGo.transform, tm, _floatingTextLifetime));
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
                state.Transform.position += new Vector3(0f, 0.65f * dt, 0f);

                float alpha = Mathf.Clamp01(1f - state.Elapsed / Mathf.Max(0.1f, state.Lifetime));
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

        private static Color GetTerrainColor(TerrainType terrain)
        {
            switch (terrain)
            {
                case TerrainType.Plain: return new Color(0.68f, 0.80f, 0.56f, 1f);
                case TerrainType.Forest: return new Color(0.24f, 0.52f, 0.30f, 1f);
                case TerrainType.Hill: return new Color(0.76f, 0.66f, 0.44f, 1f);
                case TerrainType.Obstacle: return new Color(0.32f, 0.34f, 0.38f, 1f);
                default: return Color.white;
            }
        }

        private static Color GetHighlightColor(TileHighlightKind kind)
        {
            switch (kind)
            {
                case TileHighlightKind.Selected: return new Color(1.0f, 0.90f, 0.20f, 0.55f);
                case TileHighlightKind.Move: return new Color(0.20f, 0.58f, 1.0f, 0.42f);
                case TileHighlightKind.Attack: return new Color(0.95f, 0.22f, 0.22f, 0.50f);
                case TileHighlightKind.Skill: return new Color(0.68f, 0.28f, 0.95f, 0.50f);
                case TileHighlightKind.Flanking: return new Color(1.0f, 0.52f, 0.12f, 0.55f);
                case TileHighlightKind.Deployment: return new Color(0.14f, 0.86f, 0.70f, 0.46f);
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

        private sealed class UnitVisualHandle
        {
            public readonly Transform Root;
            public readonly SpriteRenderer BodyRenderer;
            public readonly Transform HpFillTransform;
            public readonly SpriteRenderer HpFillRenderer;
            public readonly SpriteRenderer GuardBadgeRenderer;
            public readonly SpriteRenderer EnrageAuraRenderer;

            public UnitVisualHandle(
                Transform root,
                SpriteRenderer bodyRenderer,
                Transform hpFillTransform,
                SpriteRenderer hpFillRenderer,
                SpriteRenderer guardBadgeRenderer,
                SpriteRenderer enrageAuraRenderer)
            {
                Root = root;
                BodyRenderer = bodyRenderer;
                HpFillTransform = hpFillTransform;
                HpFillRenderer = hpFillRenderer;
                GuardBadgeRenderer = guardBadgeRenderer;
                EnrageAuraRenderer = enrageAuraRenderer;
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

        private sealed class FloatingTextState
        {
            public readonly Transform Transform;
            public readonly TextMesh TextMesh;
            public readonly float Lifetime;
            public float Elapsed;

            public FloatingTextState(Transform transform, TextMesh textMesh, float lifetime)
            {
                Transform = transform;
                TextMesh = textMesh;
                Lifetime = lifetime;
            }
        }
    }
}
