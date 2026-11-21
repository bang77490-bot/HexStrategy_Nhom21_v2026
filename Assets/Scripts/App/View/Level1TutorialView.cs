using System;
using System.Collections.Generic;
using HexStrategy.Core.Entities;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HexStrategy.App.View
{
    public enum TutorialTargetKind
    {
        PlayerUnit = 0,
        TerrainHex = 1,
        UnitSkillButtons = 2,
        PlayerTacticalSkillButtons = 3
    }

    public readonly struct TutorialStepSpec
    {
        public readonly string StepId;
        public readonly TutorialTargetKind TargetKind;
        public readonly TerrainType TerrainType;
        public readonly HexCoord? TargetHex;
        public readonly string Title;
        public readonly string BodyRichText;
        public readonly float CardHeight;

        public TutorialStepSpec(
            string stepId,
            TutorialTargetKind targetKind,
            TerrainType terrainType,
            HexCoord? targetHex,
            string title,
            string bodyRichText,
            float cardHeight)
        {
            StepId = stepId;
            TargetKind = targetKind;
            TerrainType = terrainType;
            TargetHex = targetHex;
            Title = title;
            BodyRichText = bodyRichText;
            CardHeight = cardHeight;
        }
    }

    /// <summary>
    /// Interactive step-by-step guided tutorial strictly for Level 1 (Màn 1) in IronHex: Tactical Siege.
    /// Pure presentation adapter in HexStrategy.App — contains zero combat/movement/win rules.
    /// Renders a medieval-themed guidance card, pulsing target focus highlight, and procedural pointing hand
    /// with automatic non-overlapping positioning so units, terrains, and HUD buttons remain unobstructed.
    /// </summary>
    public sealed class Level1TutorialView : MonoBehaviour
    {
        private const float AdvanceDebounceSeconds = 0.18f;
        private const float CardWidth = 568f;
        private const float HandSize = 76f;
        private const float HandBobAmplitude = 8f;
        private const float HandBobSpeed = 5.2f;
        private const float SafeEdgePadding = 24f;
        private const float DefaultTopBarHeight = 96f;
        private const float DefaultBottomBarHeight = 140f;

        private static readonly Color ColCardBg = new Color(0.24f, 0.18f, 0.13f, 0.97f);
        private static readonly Color ColGoldAccent = new Color(0.96f, 0.80f, 0.36f, 1.0f);
        private static readonly Color ColBadgeText = new Color(0.92f, 0.74f, 0.38f, 1.0f);
        private static readonly Color ColBodyText = new Color(0.97f, 0.94f, 0.87f, 1.0f);
        private static readonly Color ColHintText = new Color(0.82f, 0.75f, 0.63f, 1.0f);
        private static readonly Color ColDivider = new Color(0.88f, 0.70f, 0.36f, 0.80f);
        private static readonly Color ColBtnPrimary = new Color(0.25f, 0.56f, 0.34f, 1.0f);
        private static readonly Color ColBtnSkip = new Color(0.42f, 0.34f, 0.27f, 1.0f);

        [Header("Scene UI Bindings (Wired by IronHexSceneUiBuilder; auto-created if empty)")]
        [SerializeField] private GameObject _overlayRoot;
        [SerializeField] private RectTransform _tutorialCardRect;
        [SerializeField] private Button _tutorialCardButton;
        [SerializeField] private Text _stepBadgeText;
        [SerializeField] private Text _titleText;
        [SerializeField] private Text _bodyText;
        [SerializeField] private Text _hintText;
        [SerializeField] private Button _nextStepButton;
        [SerializeField] private Text _nextStepButtonText;
        [SerializeField] private Button _skipButton;
        [SerializeField] private RectTransform _handPointerRect;
        [SerializeField] private Image _handPointerImage;
        [SerializeField] private RectTransform _targetFocusRingRect;
        [SerializeField] private Image _targetFocusRingImage;
        [SerializeField] private RectTransform _targetFocusBoxRect;
        [SerializeField] private Image _targetFocusBoxImage;

        private readonly List<TutorialStepSpec> _steps = new List<TutorialStepSpec>();
        private readonly List<Rect> _scratchExtraAvoidRects = new List<Rect>(8);
        private readonly Vector3[] _worldCornersBuffer = new Vector3[4];

        private BattleSession _boundSession;
        private BattleView _battleView;
        private HudView _hudView;
        private Camera _battleCamera;
        private ProceduralHexSpriteFactory _fallbackHexSprites;
        private ProceduralUiSpriteFactory _fallbackUiSprites;

        private bool _isActive;
        private bool _isTemporarilyHidden;
        private bool _uiListenersBound;
        private int _currentStepIndex;
        private int _openedFrame = -1;
        private int _clickHandledFrame = -1;
        private float _lastAdvanceUnscaledTime = -10f;

        public event Action OnTutorialStepAdvanced;
        public event Action OnTutorialDismissed;

        public bool IsActive => _isActive;
        public int CurrentStepIndex => _currentStepIndex;
        public int TotalSteps => _steps.Count;

        public static bool ShouldActivateForLevel(int levelIndex, TurnPhase currentPhase)
        {
            return levelIndex == 1 && currentPhase == TurnPhase.SquadPrep;
        }

        public static Color[] GenerateHandPointerPixels(int size = 128)
        {
            return ProceduralHexSpriteFactory.GenerateTutorialHandPointerPixels(size);
        }

        public static List<TutorialStepSpec> BuildStepsForSession(BattleSession session)
        {
            var steps = new List<TutorialStepSpec>(6);
            if (session == null || session.LevelIndex != 1)
            {
                return steps;
            }

            // Step 1: Pre-battle Deployment (Xếp quân)
            steps.Add(new TutorialStepSpec(
                stepId: "deployment",
                targetKind: TutorialTargetKind.PlayerUnit,
                terrainType: TerrainType.Plain,
                targetHex: null,
                title: "XẾP ĐỘI HÌNH ĐẦU TRẬN",
                bodyRichText:
                    "Bấm vào quân cờ phe ta để chọn và sắp xếp vị trí trong <b>2 hàng đầu</b> (ô sáng xanh ngọc).\n" +
                    "Khi đã sẵn sàng đội hình, nhấn <b>BẮT ĐẦU TRẬN [Enter]</b> để khai chiến.",
                cardHeight: 236f));

            HexCoord playerAnchor = ComputePlayerUnitAnchor(session);
            HexCoord mapCenterAnchor = HexCoord.FromOddR(
                Mathf.Max(0, session.Grid.Width / 2 - 1),
                Mathf.Max(0, session.Grid.Height / 2));

            // Step 2: Hill Terrain (Đồi — đặc biệt nhấn mạnh Cung thủ tăng tầm bắn)
            HexCoord? hillCoord = PickRepresentativeTerrainCoord(session.Grid, TerrainType.Hill, playerAnchor);
            if (hillCoord.HasValue)
            {
                steps.Add(new TutorialStepSpec(
                    stepId: "terrain_hill",
                    targetKind: TutorialTargetKind.TerrainHex,
                    terrainType: TerrainType.Hill,
                    targetHex: hillCoord.Value,
                    title: "ĐỊA HÌNH ĐỒI (HILL)",
                    bodyRichText:
                        "Đứng trên Đồi giúp tăng <b>+2 DEF</b> và <b>+10% ATK</b> (tốn 2 MP để leo lên).\n" +
                        "Đặc biệt, <b>Cung thủ (Archer)</b> khi đứng trên Đồi được <b>+1 tầm bắn (2–3 ô)</b> và không bị cận chiến phản công.",
                    cardHeight: 248f));
            }

            // Step 3: Forest Terrain (Rừng — che chắn / giảm sát thương)
            HexCoord? forestCoord = PickRepresentativeTerrainCoord(session.Grid, TerrainType.Forest, mapCenterAnchor);
            if (forestCoord.HasValue)
            {
                steps.Add(new TutorialStepSpec(
                    stepId: "terrain_forest",
                    targetKind: TutorialTargetKind.TerrainHex,
                    terrainType: TerrainType.Forest,
                    targetHex: forestCoord.Value,
                    title: "ĐỊA HÌNH RỪNG (FOREST)",
                    bodyRichText:
                        "Rừng rậm có tác dụng che chắn, tăng <b>+3 DEF</b> giúp giảm mạnh sát thương nhận vào (tốn 2 MP để tiến vào).\n" +
                        "Hãy bố trí quân tuyến trước vào Rừng để giữ trận địa vững chắc.",
                    cardHeight: 236f));
            }

            // Step 4: Obstacle Terrain (Đá — chướng ngại không thể đi qua)
            HexCoord? obstacleCoord = PickRepresentativeTerrainCoord(session.Grid, TerrainType.Obstacle, mapCenterAnchor);
            if (obstacleCoord.HasValue)
            {
                steps.Add(new TutorialStepSpec(
                    stepId: "terrain_obstacle",
                    targetKind: TutorialTargetKind.TerrainHex,
                    terrainType: TerrainType.Obstacle,
                    targetHex: obstacleCoord.Value,
                    title: "ĐÁ & CHƯỚNG NGẠI (OBSTACLE)",
                    bodyRichText:
                        "Khối đá lớn chắn hoàn toàn lối đi — các đơn vị <b>không thể đi qua</b> hay đâm xuyên.\n" +
                        "Hãy chọn đường di chuyển vòng tránh quanh đá (Cung thủ vẫn có thể bắn tên vượt qua đá).",
                    cardHeight: 236f));
            }

            // Step 5: Unit Skills (Skill 1 hồi máu tối đa 1 lần/trận & Skill 2 theo lớp quân)
            steps.Add(new TutorialStepSpec(
                stepId: "unit_skills",
                targetKind: TutorialTargetKind.UnitSkillButtons,
                terrainType: TerrainType.Plain,
                targetHex: null,
                title: "KỸ NĂNG CỦA QUÂN LÍNH [1] & [2]",
                bodyRichText:
                    "Chọn quân phe ta rồi bấm ô kỹ năng (hoặc phím <b>1 / 2</b>):\n" +
                    "• <b>Skill 1 [1] Hồi máu (+25 HP):</b> dùng tối đa <b>1 lần/trận</b> cho bản thân hoặc đồng minh kề cận.\n" +
                    "• <b>Skill 2 [2] theo lớp:</b> Kiếm (+35% ATK đánh ngay), Rìu (Chém quay 6 ô), Thương (Đâm xuyên 2 ô), Khiên (Khiên đỡ 1 đòn), Cung (Bắn & nhảy lùi 2 ô).",
                cardHeight: 282f));

            // Step 6: Player Tactical Skills (Skill chiến thuật của người chơi [3] & [4])
            steps.Add(new TutorialStepSpec(
                stepId: "player_tactical_skills",
                targetKind: TutorialTargetKind.PlayerTacticalSkillButtons,
                terrainType: TerrainType.Plain,
                targetHex: null,
                title: "KỸ NĂNG CỦA NGƯỜI CHƠI [3] & [4]",
                bodyRichText:
                    "Kỹ năng chiến thuật thi triển trong Lượt Người chơi (nhấp nút hoặc phím <b>3 / 4</b> rồi chọn ô sáng tím):\n" +
                    "• <b>[3] Pháo Bắn Đá</b> (tầm 6, CD 5): oanh tạc sát thương mạnh diện rộng.\n" +
                    "• <b>[4] Mưa Tên Lửa</b> (tầm 7, CD 4): mưa tên tầm xa lên cụm quân địch.",
                cardHeight: 266f));

            return steps;
        }

        public static HexCoord? PickRepresentativeTerrainCoord(
            HexGrid grid,
            TerrainType terrainType,
            HexCoord preferredAnchor)
        {
            if (grid == null)
            {
                return null;
            }

            HexCoord? bestCoord = null;
            float bestScore = float.PositiveInfinity;
            float midRow = (grid.Height - 1) * 0.5f;

            foreach (KeyValuePair<HexCoord, HexTile> entry in grid.Tiles)
            {
                HexTile tile = entry.Value;
                if (tile.TerrainType != terrainType)
                {
                    continue;
                }

                HexCoord coord = entry.Key;
                int dist = coord.DistanceTo(preferredAnchor);
                float edgePenalty = (coord.R == 0 || coord.R == grid.Height - 1) ? 3.5f : 0f;
                float occupantPenalty = tile.Occupant != null ? 10.0f : 0f;
                float centerBias = Mathf.Abs(coord.R - midRow) * 0.25f;
                float score = dist + edgePenalty + occupantPenalty + centerBias;

                if (score < bestScore)
                {
                    bestScore = score;
                    bestCoord = coord;
                }
            }

            return bestCoord;
        }

        /// <summary>
        /// Pure geometric layout solver that picks a non-overlapping position for the Tutorial Card
        /// inside safePlayArea while avoiding the pointed target, the pointing hand, and any extra HUD rects.
        /// </summary>
        public static Rect ResolveBestCardRect(
            Rect safePlayArea,
            Vector2 cardSize,
            Rect targetAvoidRect,
            Rect handAvoidRect,
            IReadOnlyList<Rect> extraAvoidRects,
            bool preferAboveTarget)
        {
            float w = Mathf.Min(cardSize.x, safePlayArea.width);
            float h = Mathf.Min(cardSize.y, safePlayArea.height);
            Vector2 targetCenter = targetAvoidRect.center;
            const float gap = 22f;

            float unionMinX = Mathf.Min(targetAvoidRect.xMin, handAvoidRect.xMin);
            float unionMaxX = Mathf.Max(targetAvoidRect.xMax, handAvoidRect.xMax);
            float unionMinY = Mathf.Min(targetAvoidRect.yMin, handAvoidRect.yMin);
            float unionMaxY = Mathf.Max(targetAvoidRect.yMax, handAvoidRect.yMax);

            var candidates = new Vector2[]
            {
                // Directly above target+hand (ideal for bottom-bar skill buttons)
                new Vector2(targetCenter.x - w * 0.5f, unionMaxY + gap),
                // Directly to the right of target+hand
                new Vector2(unionMaxX + gap, targetCenter.y - h * 0.5f),
                // Directly to the left of target+hand
                new Vector2(unionMinX - gap - w, targetCenter.y - h * 0.5f),
                // Directly below target+hand
                new Vector2(targetCenter.x - w * 0.5f, unionMinY - gap - h),
                // Upper-right & upper-left of target+hand
                new Vector2(unionMaxX + gap, unionMaxY + gap * 0.5f),
                new Vector2(unionMinX - gap - w, unionMaxY + gap * 0.5f),
                // Lower-right & lower-left of target+hand
                new Vector2(unionMaxX + gap, unionMinY - gap * 0.5f - h),
                new Vector2(unionMinX - gap - w, unionMinY - gap * 0.5f - h),
                // Guaranteed safe viewport corners (Top-Right, Top-Left, Bottom-Right, Bottom-Left)
                new Vector2(safePlayArea.xMax - w, safePlayArea.yMax - h),
                new Vector2(safePlayArea.xMin, safePlayArea.yMax - h),
                new Vector2(safePlayArea.xMax - w, safePlayArea.yMin),
                new Vector2(safePlayArea.xMin, safePlayArea.yMin),
                // Mid-right & mid-left anchors
                new Vector2(safePlayArea.xMax - w, safePlayArea.center.y - h * 0.5f),
                new Vector2(safePlayArea.xMin, safePlayArea.center.y - h * 0.5f)
            };

            Rect bestRect = ClampRectInside(new Rect(candidates[0].x, candidates[0].y, w, h), safePlayArea);
            float bestScore = float.NegativeInfinity;

            for (int i = 0; i < candidates.Length; i++)
            {
                Rect cand = ClampRectInside(new Rect(candidates[i].x, candidates[i].y, w, h), safePlayArea);
                float score = 0f;

                float targetOverlap = ComputeOverlapArea(cand, targetAvoidRect);
                if (targetOverlap > 0.01f)
                {
                    score -= 60000f + targetOverlap * 100f;
                }

                float handOverlap = ComputeOverlapArea(cand, handAvoidRect);
                if (handOverlap > 0.01f)
                {
                    score -= 40000f + handOverlap * 80f;
                }

                if (extraAvoidRects != null)
                {
                    for (int e = 0; e < extraAvoidRects.Count; e++)
                    {
                        float extraOverlap = ComputeOverlapArea(cand, extraAvoidRects[e]);
                        if (extraOverlap > 0.01f)
                        {
                            score -= 12000f + extraOverlap * 25f;
                        }
                    }
                }

                float dist = Vector2.Distance(cand.center, targetCenter);
                score -= dist * 0.22f;

                if (preferAboveTarget && cand.yMin >= unionMaxY - 4f)
                {
                    score += 180f;
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    bestRect = cand;
                }
            }

            return bestRect;
        }

        private void Awake()
        {
            if (_overlayRoot != null)
            {
                _overlayRoot.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            UnbindUiButtons();
            if (_fallbackHexSprites != null)
            {
                _fallbackHexSprites.Dispose();
                _fallbackHexSprites = null;
            }

            if (_fallbackUiSprites != null)
            {
                _fallbackUiSprites.Dispose();
                _fallbackUiSprites = null;
            }
        }

        public void StartForLevel1(
            BattleSession session,
            BattleView battleView,
            HudView hudView,
            Camera battleCamera)
        {
            if (session == null || session.LevelIndex != 1)
            {
                ClearAndHide();
                return;
            }

            _boundSession = session;
            _battleView = battleView;
            _hudView = hudView;
            _battleCamera = battleCamera != null ? battleCamera : Camera.main;

            EnsureUiConstructedAndBound();
            ApplyProceduralSprites();

            _steps.Clear();
            _steps.AddRange(BuildStepsForSession(session));
            if (_steps.Count == 0)
            {
                ClearAndHide();
                return;
            }

            _currentStepIndex = 0;
            _isActive = true;
            _isTemporarilyHidden = false;
            _openedFrame = Time.frameCount;
            _clickHandledFrame = Time.frameCount;
            _lastAdvanceUnscaledTime = Time.unscaledTime;

            if (_overlayRoot != null)
            {
                _overlayRoot.SetActive(true);
            }

            RefreshCurrentStepContent();
            UpdateVisualPlacement();
        }

        public void NotifyPhaseChanged(TurnPhase phase)
        {
            if (!_isActive)
            {
                return;
            }

            if (phase == TurnPhase.Victory || phase == TurnPhase.Defeat)
            {
                ClearAndHide();
                return;
            }

            // If player started battle while still reading Step 1 (Deployment), automatically advance to Step 2
            if (phase == TurnPhase.PlayerPhase &&
                _currentStepIndex >= 0 &&
                _currentStepIndex < _steps.Count &&
                _steps[_currentStepIndex].TargetKind == TutorialTargetKind.PlayerUnit)
            {
                AdvanceStep(playFeedbackSound: false);
            }
        }

        public void AdvanceStep()
        {
            AdvanceStep(playFeedbackSound: true);
        }

        public void ClearAndHide()
        {
            _isActive = false;
            _isTemporarilyHidden = false;
            _boundSession = null;
            _steps.Clear();
            _currentStepIndex = 0;

            if (_overlayRoot != null)
            {
                _overlayRoot.SetActive(false);
            }
        }

        private void LateUpdate()
        {
            if (!_isActive)
            {
                return;
            }

            if (_boundSession == null ||
                _boundSession.LevelIndex != 1 ||
                _boundSession.CurrentPhase == TurnPhase.Victory ||
                _boundSession.CurrentPhase == TurnPhase.Defeat)
            {
                ClearAndHide();
                return;
            }

            bool shouldBeVisible =
                (_hudView == null || (_hudView.CurrentScreen == AppScreenState.Battle && !_hudView.IsHelpVisible)) &&
                (_battleView == null || !_battleView.IsPlayingEnemyTurn);

            if (!shouldBeVisible)
            {
                if (!_isTemporarilyHidden)
                {
                    _isTemporarilyHidden = true;
                    if (_overlayRoot != null)
                    {
                        _overlayRoot.SetActive(false);
                    }
                }

                return;
            }

            if (_isTemporarilyHidden)
            {
                _isTemporarilyHidden = false;
                _openedFrame = Time.frameCount;
                if (_overlayRoot != null)
                {
                    _overlayRoot.SetActive(true);
                }
            }

            UpdateVisualPlacement();
            PollScreenClickToAdvance();
        }

        private void PollScreenClickToAdvance()
        {
            if (Time.frameCount == _openedFrame || Time.frameCount == _clickHandledFrame)
            {
                return;
            }

            if (Time.unscaledTime - _lastAdvanceUnscaledTime < AdvanceDebounceSeconds)
            {
                return;
            }

            if (!WasLeftMousePressedThisFrame())
            {
                return;
            }

            // Ignore clicks inside TopBar (Pause, Help, Mute, Save, Load, Đổi đội hình)
            if (TryGetPointerScreenPosition(out Vector2 screenPos) && IsPointInsideTopBar(screenPos))
            {
                return;
            }

            AdvanceStep(playFeedbackSound: true);
        }

        private void AdvanceStep(bool playFeedbackSound)
        {
            if (!_isActive)
            {
                return;
            }

            _clickHandledFrame = Time.frameCount;
            _lastAdvanceUnscaledTime = Time.unscaledTime;
            _currentStepIndex++;

            if (_currentStepIndex >= _steps.Count)
            {
                ClearAndHide();
                if (playFeedbackSound)
                {
                    OnTutorialDismissed?.Invoke();
                }

                return;
            }

            RefreshCurrentStepContent();
            UpdateVisualPlacement();

            if (playFeedbackSound)
            {
                OnTutorialStepAdvanced?.Invoke();
            }
        }

        private void HandleCardOrNextClicked()
        {
            if (!_isActive || Time.frameCount == _openedFrame)
            {
                return;
            }

            if (Time.unscaledTime - _lastAdvanceUnscaledTime < AdvanceDebounceSeconds)
            {
                _clickHandledFrame = Time.frameCount;
                return;
            }

            AdvanceStep(playFeedbackSound: true);
        }

        private void HandleSkipClicked()
        {
            _clickHandledFrame = Time.frameCount;
            ClearAndHide();
            OnTutorialDismissed?.Invoke();
        }

        private void RefreshCurrentStepContent()
        {
            if (_currentStepIndex < 0 || _currentStepIndex >= _steps.Count)
            {
                return;
            }

            TutorialStepSpec step = _steps[_currentStepIndex];
            bool isLastStep = _currentStepIndex == _steps.Count - 1;

            if (_stepBadgeText != null)
            {
                _stepBadgeText.text = $"HƯỚNG DẪN MÀN 1  •  BƯỚC {_currentStepIndex + 1}/{_steps.Count}";
            }

            if (_titleText != null)
            {
                _titleText.text = step.Title;
            }

            if (_bodyText != null)
            {
                _bodyText.supportRichText = true;
                _bodyText.text = step.BodyRichText;
            }

            if (_hintText != null)
            {
                _hintText.text = isLastStep
                    ? "Nhấp màn hình để đóng hướng dẫn và chiến đấu! (Phím [H] xem lại)"
                    : "Nhấp màn hình hoặc khung này để sang bước tiếp theo";
            }

            if (_nextStepButtonText != null)
            {
                _nextStepButtonText.text = isLastStep ? "Chiến đấu ✓" : "Tiếp theo ▸";
            }

            if (_tutorialCardRect != null)
            {
                _tutorialCardRect.sizeDelta = new Vector2(CardWidth, step.CardHeight);
            }
        }

        private void UpdateVisualPlacement()
        {
            if (_overlayRoot == null || _tutorialCardRect == null || _currentStepIndex >= _steps.Count)
            {
                return;
            }

            var overlayRect = _overlayRoot.GetComponent<RectTransform>();
            if (overlayRect == null)
            {
                return;
            }

            Rect canvasBounds = overlayRect.rect;
            if (canvasBounds.width < 100f || canvasBounds.height < 100f)
            {
                return;
            }

            Rect safePlayArea = ComputeSafePlayArea(overlayRect, canvasBounds);
            TutorialStepSpec step = _steps[_currentStepIndex];
            Vector2 cardSize = new Vector2(CardWidth, step.CardHeight);

            _scratchExtraAvoidRects.Clear();
            AppendExtraHudAvoidRects(overlayRect, _scratchExtraAvoidRects);

            if (step.TargetKind == TutorialTargetKind.PlayerUnit || step.TargetKind == TutorialTargetKind.TerrainHex)
            {
                PositionForWorldTarget(overlayRect, safePlayArea, step, cardSize);
            }
            else
            {
                PositionForSkillButtonsTarget(overlayRect, safePlayArea, step, cardSize);
            }
        }

        private void PositionForWorldTarget(
            RectTransform overlayRect,
            Rect safePlayArea,
            TutorialStepSpec step,
            Vector2 cardSize)
        {
            if (!TryResolveWorldTarget(step, out Vector3 targetWorldPos))
            {
                SetVisualTargetActive(showRing: false, showBox: false, showHand: false);
                _tutorialCardRect.anchoredPosition = safePlayArea.center;
                return;
            }

            Camera cam = _battleCamera != null ? _battleCamera : Camera.main;
            if (cam == null)
            {
                SetVisualTargetActive(showRing: false, showBox: false, showHand: false);
                return;
            }

            Vector2 targetLocal = WorldToOverlayLocal(overlayRect, cam, targetWorldPos);
            float hexSize = _battleView != null ? _battleView.Mapper.HexSize : 1.0f;
            Vector2 edgeLocal = WorldToOverlayLocal(overlayRect, cam, targetWorldPos + new Vector3(hexSize, 0f, 0f));
            float hexRadiusCanvas = Mathf.Clamp(Vector2.Distance(targetLocal, edgeLocal), 44f, 108f);

            // Show pulsing golden focus ring centered on the unit / terrain hex
            SetVisualTargetActive(showRing: true, showBox: false, showHand: true);

            float pulse = 1.0f + 0.06f * Mathf.Sin(Time.unscaledTime * 4.2f);
            if (_targetFocusRingRect != null)
            {
                float ringDiameter = hexRadiusCanvas * 2.15f * pulse;
                _targetFocusRingRect.anchoredPosition = targetLocal;
                _targetFocusRingRect.sizeDelta = new Vector2(ringDiameter, ringDiameter);
            }

            // Pick approach direction from outside the hex toward its center (so hand NEVER covers unit/terrain)
            Vector2 pointDir = ChooseWorldApproachDirection(targetLocal, safePlayArea);
            float tipReachFromHandCenter = HandSize * 0.44f;
            float baseDistanceFromHexCenter = hexRadiusCanvas * 0.90f + tipReachFromHandCenter + 8f;
            float bob = Mathf.Sin(Time.unscaledTime * HandBobSpeed) * HandBobAmplitude;

            Vector2 handBaseCenter = targetLocal - pointDir * baseDistanceFromHexCenter;
            Vector2 handAnimatedCenter = targetLocal - pointDir * (baseDistanceFromHexCenter - bob);

            if (_handPointerRect != null)
            {
                _handPointerRect.anchoredPosition = handAnimatedCenter;
                _handPointerRect.sizeDelta = new Vector2(HandSize, HandSize);
                float angleDeg = Mathf.Atan2(pointDir.y, pointDir.x) * Mathf.Rad2Deg - 90f;
                _handPointerRect.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
            }

            // Build strict avoid rects around target hex, hand pointer, and (on Step 1) other friendly units
            float targetPad = hexRadiusCanvas * 1.28f;
            var targetAvoidRect = new Rect(
                targetLocal.x - targetPad,
                targetLocal.y - targetPad,
                targetPad * 2f,
                targetPad * 2f);

            float handPad = HandSize * 0.65f;
            var handAvoidRect = new Rect(
                handBaseCenter.x - handPad,
                handBaseCenter.y - handPad,
                handPad * 2f,
                handPad * 2f);

            if (step.TargetKind == TutorialTargetKind.PlayerUnit && _boundSession != null)
            {
                IReadOnlyList<Unit> allies = _boundSession.GetAliveUnits(Faction.Player);
                for (int i = 0; i < allies.Count; i++)
                {
                    Vector3 allyWorld = _battleView != null && _battleView.TryGetUnitWorldPosition(allies[i].Id, out Vector3 wPos)
                        ? wPos
                        : (_battleView != null ? _battleView.Mapper.HexToWorld(allies[i].Position, 0f) : Vector3.zero);
                    Vector2 allyLocal = WorldToOverlayLocal(overlayRect, cam, allyWorld);
                    float r = hexRadiusCanvas * 0.95f;
                    _scratchExtraAvoidRects.Add(new Rect(allyLocal.x - r, allyLocal.y - r, r * 2f, r * 2f));
                }
            }

            Rect cardRect = ResolveBestCardRect(
                safePlayArea,
                cardSize,
                targetAvoidRect,
                handAvoidRect,
                _scratchExtraAvoidRects,
                preferAboveTarget: false);

            _tutorialCardRect.anchoredPosition = cardRect.center;
        }

        private void PositionForSkillButtonsTarget(
            RectTransform overlayRect,
            Rect safePlayArea,
            TutorialStepSpec step,
            Vector2 cardSize)
        {
            RectTransform btnA = step.TargetKind == TutorialTargetKind.UnitSkillButtons
                ? _hudView?.Skill1ButtonRect
                : _hudView?.TacticalSkill1ButtonRect;
            RectTransform btnB = step.TargetKind == TutorialTargetKind.UnitSkillButtons
                ? _hudView?.Skill2ButtonRect
                : _hudView?.TacticalSkill2ButtonRect;

            if (!TryGetUnionLocalRect(overlayRect, btnA, btnB, out Rect buttonsRect))
            {
                SetVisualTargetActive(showRing: false, showBox: false, showHand: false);
                _tutorialCardRect.anchoredPosition = safePlayArea.center;
                return;
            }

            SetVisualTargetActive(showRing: false, showBox: true, showHand: true);

            // Pulsing golden selection frame wrapping the pair of skill buttons (non-blocking raycastTarget = false)
            float pad = 6f + 2f * Mathf.Sin(Time.unscaledTime * 4.2f);
            if (_targetFocusBoxRect != null)
            {
                _targetFocusBoxRect.anchoredPosition = buttonsRect.center;
                _targetFocusBoxRect.sizeDelta = new Vector2(buttonsRect.width + pad * 2f, buttonsRect.height + pad * 2f);
            }

            // Place hand pointer cleanly ABOVE the buttons, pointing straight DOWN (dir = (0, -1))
            float tipReach = HandSize * 0.44f;
            float baseY = buttonsRect.yMax + tipReach + 18f;
            float bob = Mathf.Sin(Time.unscaledTime * HandBobSpeed) * HandBobAmplitude;
            Vector2 handBaseCenter = new Vector2(buttonsRect.center.x, baseY);

            if (_handPointerRect != null)
            {
                _handPointerRect.anchoredPosition = new Vector2(buttonsRect.center.x, baseY - bob);
                _handPointerRect.sizeDelta = new Vector2(HandSize, HandSize);
                _handPointerRect.localRotation = Quaternion.Euler(0f, 0f, 180f);
            }

            var handAvoidRect = new Rect(
                handBaseCenter.x - HandSize * 0.65f,
                handBaseCenter.y - HandSize * 0.65f,
                HandSize * 1.30f,
                HandSize * 1.30f);

            Rect cardRect = ResolveBestCardRect(
                safePlayArea,
                cardSize,
                buttonsRect,
                handAvoidRect,
                _scratchExtraAvoidRects,
                preferAboveTarget: true);

            _tutorialCardRect.anchoredPosition = cardRect.center;
        }

        private bool TryResolveWorldTarget(TutorialStepSpec step, out Vector3 worldPos)
        {
            if (step.TargetKind == TutorialTargetKind.PlayerUnit && _boundSession != null)
            {
                IReadOnlyList<Unit> allies = _boundSession.GetAliveUnits(Faction.Player);
                if (allies.Count > 0)
                {
                    Unit focusUnit = allies[0];
                    if (_battleView != null && _battleView.TryGetUnitWorldPosition(focusUnit.Id, out worldPos))
                    {
                        return true;
                    }

                    if (_battleView != null)
                    {
                        worldPos = _battleView.Mapper.HexToWorld(focusUnit.Position, 0f);
                        return true;
                    }
                }
            }

            if (step.TargetHex.HasValue && _battleView != null)
            {
                worldPos = _battleView.Mapper.HexToWorld(step.TargetHex.Value, 0f);
                return true;
            }

            worldPos = Vector3.zero;
            return false;
        }

        private static Vector2 ChooseWorldApproachDirection(Vector2 targetLocal, Rect safePlayArea)
        {
            // Point diagonally inward toward the target from the side with the most open room
            float dx = targetLocal.x <= safePlayArea.center.x ? -0.74f : 0.74f;
            float dy = targetLocal.y <= safePlayArea.center.y ? -0.67f : 0.67f;
            return new Vector2(dx, dy).normalized;
        }

        private Rect ComputeSafePlayArea(RectTransform overlayRect, Rect canvasBounds)
        {
            float topCut = DefaultTopBarHeight;
            if (_hudView != null && _hudView.TopBarRect != null &&
                TryGetLocalRect(overlayRect, _hudView.TopBarRect, out Rect topBarRect))
            {
                topCut = Mathf.Max(topCut, canvasBounds.yMax - topBarRect.yMin + 14f);
            }

            float bottomCut = DefaultBottomBarHeight;
            if (_hudView != null && _hudView.BottomBarRect != null &&
                TryGetLocalRect(overlayRect, _hudView.BottomBarRect, out Rect bottomBarRect))
            {
                bottomCut = Mathf.Max(bottomCut, bottomBarRect.yMax - canvasBounds.yMin + 16f);
            }

            float minX = canvasBounds.xMin + SafeEdgePadding;
            float maxX = canvasBounds.xMax - SafeEdgePadding;
            float minY = canvasBounds.yMin + bottomCut;
            float maxY = canvasBounds.yMax - topCut;
            return Rect.MinMaxRect(minX, minY, Mathf.Max(minX + 320f, maxX), Mathf.Max(minY + 260f, maxY));
        }

        private void AppendExtraHudAvoidRects(RectTransform overlayRect, List<Rect> list)
        {
            if (_hudView == null)
            {
                return;
            }

            if (_hudView.NotificationPanelRect != null &&
                TryGetLocalRect(overlayRect, _hudView.NotificationPanelRect, out Rect notifRect))
            {
                list.Add(ExpandRect(notifRect, 12f));
            }

            if (_hudView.CombatPreviewPanelRect != null &&
                TryGetLocalRect(overlayRect, _hudView.CombatPreviewPanelRect, out Rect previewRect))
            {
                list.Add(ExpandRect(previewRect, 12f));
            }
        }

        private bool IsPointInsideTopBar(Vector2 screenPos)
        {
            if (_hudView != null && _hudView.TopBarRect != null)
            {
                Camera uiCam = ResolveUiCamera(_hudView.TopBarRect);
                return RectTransformUtility.RectangleContainsScreenPoint(_hudView.TopBarRect, screenPos, uiCam);
            }

            return screenPos.y >= Screen.height - 96f;
        }

        private void SetVisualTargetActive(bool showRing, bool showBox, bool showHand)
        {
            if (_targetFocusRingRect != null)
            {
                _targetFocusRingRect.gameObject.SetActive(showRing);
            }

            if (_targetFocusBoxRect != null)
            {
                _targetFocusBoxRect.gameObject.SetActive(showBox);
            }

            if (_handPointerRect != null)
            {
                _handPointerRect.gameObject.SetActive(showHand);
            }
        }

        private static Camera ResolveUiCamera(RectTransform rect)
        {
            Canvas canvas = rect != null ? rect.GetComponentInParent<Canvas>() : null;
            if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                return canvas.worldCamera;
            }

            return null;
        }

        private Vector2 WorldToOverlayLocal(RectTransform overlayRect, Camera cam, Vector3 worldPos)
        {
            Vector3 screenPos = cam.WorldToScreenPoint(worldPos);
            Camera uiCam = ResolveUiCamera(overlayRect);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(overlayRect, screenPos, uiCam, out Vector2 local);
            return local;
        }

        private bool TryGetLocalRect(RectTransform overlayRect, RectTransform target, out Rect result)
        {
            if (overlayRect == null || target == null)
            {
                result = default;
                return false;
            }

            Camera uiCam = ResolveUiCamera(overlayRect);
            target.GetWorldCorners(_worldCornersBuffer);
            float minX = float.PositiveInfinity;
            float minY = float.PositiveInfinity;
            float maxX = float.NegativeInfinity;
            float maxY = float.NegativeInfinity;

            for (int i = 0; i < 4; i++)
            {
                Vector2 screenPt = RectTransformUtility.WorldToScreenPoint(uiCam, _worldCornersBuffer[i]);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(overlayRect, screenPt, uiCam, out Vector2 localPt);
                if (localPt.x < minX) minX = localPt.x;
                if (localPt.y < minY) minY = localPt.y;
                if (localPt.x > maxX) maxX = localPt.x;
                if (localPt.y > maxY) maxY = localPt.y;
            }

            result = Rect.MinMaxRect(minX, minY, maxX, maxY);
            return result.width > 1f && result.height > 1f;
        }

        private bool TryGetUnionLocalRect(RectTransform overlayRect, RectTransform a, RectTransform b, out Rect union)
        {
            bool hasA = TryGetLocalRect(overlayRect, a, out Rect rectA);
            bool hasB = TryGetLocalRect(overlayRect, b, out Rect rectB);

            if (hasA && hasB)
            {
                union = Rect.MinMaxRect(
                    Mathf.Min(rectA.xMin, rectB.xMin),
                    Mathf.Min(rectA.yMin, rectB.yMin),
                    Mathf.Max(rectA.xMax, rectB.xMax),
                    Mathf.Max(rectA.yMax, rectB.yMax));
                return true;
            }

            if (hasA)
            {
                union = rectA;
                return true;
            }

            if (hasB)
            {
                union = rectB;
                return true;
            }

            union = default;
            return false;
        }

        private void ApplyProceduralSprites()
        {
            if (_handPointerImage != null && _handPointerImage.sprite == null)
            {
                _handPointerImage.sprite = ResolveHandPointerSprite();
                _handPointerImage.preserveAspect = true;
                _handPointerImage.color = Color.white;
            }

            if (_targetFocusRingImage != null && _targetFocusRingImage.sprite == null)
            {
                _targetFocusRingImage.sprite = ResolveFocusRingSprite();
                _targetFocusRingImage.preserveAspect = true;
                _targetFocusRingImage.color = ColGoldAccent;
            }

            if (_targetFocusBoxImage != null && _targetFocusBoxImage.sprite == null)
            {
                _targetFocusBoxImage.sprite = ResolveUiSprite(UiSpriteKind.SelectionFrame);
                _targetFocusBoxImage.type = Image.Type.Sliced;
                _targetFocusBoxImage.color = ColGoldAccent;
            }
        }

        private void EnsureUiConstructedAndBound()
        {
            if (_overlayRoot == null)
            {
                Transform canvasRoot = _hudView != null ? _hudView.BattleHudCanvasRoot : null;
                if (canvasRoot == null)
                {
                    Canvas canvas = FindFirstObjectByType<Canvas>();
                    canvasRoot = canvas != null ? canvas.transform : null;
                }

                if (canvasRoot != null)
                {
                    Transform existing = canvasRoot.Find("Level1TutorialOverlay");
                    if (existing != null)
                    {
                        BindFromExistingOverlay(existing.gameObject);
                    }
                    else
                    {
                        BuildRuntimeOverlay(canvasRoot);
                    }
                }
            }

            BindUiButtons();
        }

        private void BindFromExistingOverlay(GameObject root)
        {
            _overlayRoot = root;
            Transform card = root.transform.Find("TutorialCard");
            if (card != null)
            {
                _tutorialCardRect = card.GetComponent<RectTransform>();
                _tutorialCardButton = card.GetComponent<Button>();
                _stepBadgeText = FindText(card, "HeaderRow/StepBadgeText");
                _skipButton = FindButton(card, "HeaderRow/BtnSkipTutorial");
                _titleText = FindText(card, "TitleText");
                _bodyText = FindText(card, "BodyText");
                _hintText = FindText(card, "FooterRow/HintText");
                _nextStepButton = FindButton(card, "FooterRow/BtnNextStep");
                _nextStepButtonText = _nextStepButton != null ? _nextStepButton.GetComponentInChildren<Text>() : null;
            }

            Transform handTf = root.transform.Find("HandPointer");
            if (handTf != null)
            {
                _handPointerRect = handTf.GetComponent<RectTransform>();
                _handPointerImage = handTf.GetComponent<Image>();
            }

            Transform ringTf = root.transform.Find("TargetFocusRing");
            if (ringTf != null)
            {
                _targetFocusRingRect = ringTf.GetComponent<RectTransform>();
                _targetFocusRingImage = ringTf.GetComponent<Image>();
            }

            Transform boxTf = root.transform.Find("TargetFocusBox");
            if (boxTf != null)
            {
                _targetFocusBoxRect = boxTf.GetComponent<RectTransform>();
                _targetFocusBoxImage = boxTf.GetComponent<Image>();
            }
        }

        private void BuildRuntimeOverlay(Transform canvasRoot)
        {
            Font font = _hudView != null
                ? _hudView.ResolveSharedUiFont()
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Non-blocking full-screen container placed cleanly below Pause/Result/Help modals
            var root = new GameObject("Level1TutorialOverlay", typeof(RectTransform));
            root.transform.SetParent(canvasRoot, worldPositionStays: false);
            Transform pausePanel = canvasRoot.Find("PauseOverlayPanel");
            if (pausePanel != null)
            {
                root.transform.SetSiblingIndex(pausePanel.GetSiblingIndex());
            }

            RectTransform rootRt = root.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            _overlayRoot = root;

            // 1. World Hex Focus Ring (non-blocking)
            var ringGo = new GameObject("TargetFocusRing", typeof(RectTransform), typeof(Image));
            ringGo.transform.SetParent(root.transform, worldPositionStays: false);
            _targetFocusRingRect = ConfigureCenterAnchoredRect(ringGo, new Vector2(140f, 140f));
            _targetFocusRingImage = ringGo.GetComponent<Image>();
            _targetFocusRingImage.sprite = ResolveFocusRingSprite();
            _targetFocusRingImage.color = ColGoldAccent;
            _targetFocusRingImage.preserveAspect = true;
            _targetFocusRingImage.raycastTarget = false;

            // 2. UI Button Group Focus Box (non-blocking)
            var boxGo = new GameObject("TargetFocusBox", typeof(RectTransform), typeof(Image));
            boxGo.transform.SetParent(root.transform, worldPositionStays: false);
            _targetFocusBoxRect = ConfigureCenterAnchoredRect(boxGo, new Vector2(360f, 110f));
            _targetFocusBoxImage = boxGo.GetComponent<Image>();
            _targetFocusBoxImage.sprite = ResolveUiSprite(UiSpriteKind.SelectionFrame);
            _targetFocusBoxImage.type = Image.Type.Sliced;
            _targetFocusBoxImage.color = ColGoldAccent;
            _targetFocusBoxImage.raycastTarget = false;

            // 3. Medieval Tutorial Card (clickable to advance)
            var cardGo = new GameObject("TutorialCard", typeof(RectTransform), typeof(Image), typeof(Button), typeof(VerticalLayoutGroup));
            cardGo.transform.SetParent(root.transform, worldPositionStays: false);
            _tutorialCardRect = ConfigureCenterAnchoredRect(cardGo, new Vector2(CardWidth, 244f));

            Image cardBg = cardGo.GetComponent<Image>();
            cardBg.sprite = ResolveUiSprite(UiSpriteKind.PanelCard);
            cardBg.type = Image.Type.Sliced;
            cardBg.color = ColCardBg;

            _tutorialCardButton = cardGo.GetComponent<Button>();
            _tutorialCardButton.transition = Selectable.Transition.None;

            VerticalLayoutGroup cardVlg = cardGo.GetComponent<VerticalLayoutGroup>();
            cardVlg.spacing = 8f;
            cardVlg.padding = new RectOffset(24, 24, 16, 16);
            cardVlg.childAlignment = TextAnchor.UpperLeft;
            cardVlg.childControlWidth = true;
            cardVlg.childControlHeight = true;
            cardVlg.childForceExpandWidth = true;
            cardVlg.childForceExpandHeight = false;

            // Outer golden border overlay inside card
            var cardBorderGo = new GameObject("CardGoldBorder", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            cardBorderGo.transform.SetParent(cardGo.transform, worldPositionStays: false);
            cardBorderGo.GetComponent<LayoutElement>().ignoreLayout = true;
            RectTransform borderRt = cardBorderGo.GetComponent<RectTransform>();
            borderRt.anchorMin = Vector2.zero;
            borderRt.anchorMax = Vector2.one;
            borderRt.offsetMin = Vector2.zero;
            borderRt.offsetMax = Vector2.zero;
            Image borderImg = cardBorderGo.GetComponent<Image>();
            borderImg.sprite = ResolveUiSprite(UiSpriteKind.SelectionFrame);
            borderImg.type = Image.Type.Sliced;
            borderImg.color = ColGoldAccent;
            borderImg.raycastTarget = false;

            // Header Row (Badge + Skip)
            var headerRow = new GameObject("HeaderRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            headerRow.transform.SetParent(cardGo.transform, worldPositionStays: false);
            LayoutElement headerLe = headerRow.GetComponent<LayoutElement>();
            headerLe.preferredHeight = 28f;
            headerLe.minHeight = 28f;
            HorizontalLayoutGroup headerHlg = headerRow.GetComponent<HorizontalLayoutGroup>();
            headerHlg.spacing = 10f;
            headerHlg.childAlignment = TextAnchor.MiddleLeft;
            headerHlg.childControlWidth = true;
            headerHlg.childControlHeight = true;
            headerHlg.childForceExpandWidth = false;
            headerHlg.childForceExpandHeight = true;

            _stepBadgeText = CreateCardText("StepBadgeText", headerRow.transform, font, "HƯỚNG DẪN MÀN 1", 14, FontStyle.Bold, ColBadgeText, TextAnchor.MiddleLeft, 26f);
            _stepBadgeText.GetComponent<LayoutElement>().flexibleWidth = 1f;

            _skipButton = CreateCompactButton("BtnSkipTutorial", headerRow.transform, font, "Bỏ qua", ColBtnSkip, 14, 92f, 28f, isPrimary: false, out _);

            // Title + Divider + Body
            _titleText = CreateCardText("TitleText", cardGo.transform, font, string.Empty, 22, FontStyle.Bold, ColGoldAccent, TextAnchor.MiddleLeft, 30f);

            var dividerGo = new GameObject("HeaderDivider", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            dividerGo.transform.SetParent(cardGo.transform, worldPositionStays: false);
            Image divImg = dividerGo.GetComponent<Image>();
            divImg.sprite = ResolveUiSprite(UiSpriteKind.DividerLine);
            divImg.type = Image.Type.Sliced;
            divImg.color = ColDivider;
            divImg.raycastTarget = false;
            LayoutElement divLe = dividerGo.GetComponent<LayoutElement>();
            divLe.preferredHeight = 8f;
            divLe.minHeight = 8f;

            _bodyText = CreateCardText("BodyText", cardGo.transform, font, string.Empty, 16, FontStyle.Normal, ColBodyText, TextAnchor.UpperLeft, 92f);
            _bodyText.lineSpacing = 1.22f;
            _bodyText.supportRichText = true;
            _bodyText.GetComponent<LayoutElement>().flexibleHeight = 1f;

            // Footer Row (Click Hint + Next Button)
            var footerRow = new GameObject("FooterRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            footerRow.transform.SetParent(cardGo.transform, worldPositionStays: false);
            LayoutElement footerLe = footerRow.GetComponent<LayoutElement>();
            footerLe.preferredHeight = 36f;
            footerLe.minHeight = 36f;
            HorizontalLayoutGroup footerHlg = footerRow.GetComponent<HorizontalLayoutGroup>();
            footerHlg.spacing = 12f;
            footerHlg.childAlignment = TextAnchor.MiddleLeft;
            footerHlg.childControlWidth = true;
            footerHlg.childControlHeight = true;
            footerHlg.childForceExpandWidth = false;
            footerHlg.childForceExpandHeight = true;

            _hintText = CreateCardText("HintText", footerRow.transform, font, "Nhấp màn hình để tiếp tục", 14, FontStyle.Italic, ColHintText, TextAnchor.MiddleLeft, 34f);
            _hintText.GetComponent<LayoutElement>().flexibleWidth = 1f;

            _nextStepButton = CreateCompactButton("BtnNextStep", footerRow.transform, font, "Tiếp theo ▸", ColBtnPrimary, 16, 148f, 36f, isPrimary: true, out _nextStepButtonText);

            // 4. Procedural Medieval Pointing Hand (always on top of card/rings, non-blocking)
            var handGo = new GameObject("HandPointer", typeof(RectTransform), typeof(Image));
            handGo.transform.SetParent(root.transform, worldPositionStays: false);
            _handPointerRect = ConfigureCenterAnchoredRect(handGo, new Vector2(HandSize, HandSize));
            _handPointerImage = handGo.GetComponent<Image>();
            _handPointerImage.sprite = ResolveHandPointerSprite();
            _handPointerImage.preserveAspect = true;
            _handPointerImage.color = Color.white;
            _handPointerImage.raycastTarget = false;

            root.SetActive(false);
        }

        private void BindUiButtons()
        {
            if (_uiListenersBound)
            {
                return;
            }

            if (_tutorialCardButton != null)
            {
                _tutorialCardButton.onClick.AddListener(HandleCardOrNextClicked);
            }

            if (_nextStepButton != null)
            {
                _nextStepButton.onClick.AddListener(HandleCardOrNextClicked);
            }

            if (_skipButton != null)
            {
                _skipButton.onClick.AddListener(HandleSkipClicked);
            }

            _uiListenersBound = true;
        }

        private void UnbindUiButtons()
        {
            if (!_uiListenersBound)
            {
                return;
            }

            if (_tutorialCardButton != null)
            {
                _tutorialCardButton.onClick.RemoveListener(HandleCardOrNextClicked);
            }

            if (_nextStepButton != null)
            {
                _nextStepButton.onClick.RemoveListener(HandleCardOrNextClicked);
            }

            if (_skipButton != null)
            {
                _skipButton.onClick.RemoveListener(HandleSkipClicked);
            }

            _uiListenersBound = false;
        }

        private Sprite ResolveHandPointerSprite()
        {
            if (_battleView != null)
            {
                return _battleView.GetTutorialHandPointerSprite();
            }

            if (_fallbackHexSprites == null)
            {
                _fallbackHexSprites = new ProceduralHexSpriteFactory();
            }

            return _fallbackHexSprites.GetTutorialHandPointerSprite();
        }

        private Sprite ResolveFocusRingSprite()
        {
            if (_battleView != null)
            {
                return _battleView.GetTutorialFocusRingSprite();
            }

            if (_fallbackHexSprites == null)
            {
                _fallbackHexSprites = new ProceduralHexSpriteFactory();
            }

            return _fallbackHexSprites.GetRingSprite();
        }

        private Sprite ResolveUiSprite(UiSpriteKind kind)
        {
            if (_hudView != null)
            {
                return _hudView.ResolveSharedUiSprite(kind);
            }

            if (_fallbackUiSprites == null)
            {
                _fallbackUiSprites = new ProceduralUiSpriteFactory();
            }

            return _fallbackUiSprites.GetSprite(kind);
        }

        private static HexCoord ComputePlayerUnitAnchor(BattleSession session)
        {
            IReadOnlyList<Unit> allies = session.GetAliveUnits(Faction.Player);
            if (allies.Count == 0)
            {
                return new HexCoord(0, 3);
            }

            int sumQ = 0;
            int sumR = 0;
            for (int i = 0; i < allies.Count; i++)
            {
                sumQ += allies[i].Position.Q;
                sumR += allies[i].Position.R;
            }

            return new HexCoord(
                Mathf.RoundToInt((float)sumQ / allies.Count),
                Mathf.RoundToInt((float)sumR / allies.Count));
        }

        private static Rect ClampRectInside(Rect rect, Rect container)
        {
            float x = Mathf.Clamp(rect.x, container.xMin, Mathf.Max(container.xMin, container.xMax - rect.width));
            float y = Mathf.Clamp(rect.y, container.yMin, Mathf.Max(container.yMin, container.yMax - rect.height));
            return new Rect(x, y, rect.width, rect.height);
        }

        private static Rect ExpandRect(Rect rect, float padding)
        {
            return Rect.MinMaxRect(
                rect.xMin - padding,
                rect.yMin - padding,
                rect.xMax + padding,
                rect.yMax + padding);
        }

        private static float ComputeOverlapArea(Rect a, Rect b)
        {
            float overlapX = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            if (overlapX <= 0f)
            {
                return 0f;
            }

            float overlapY = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return overlapY > 0f ? overlapX * overlapY : 0f;
        }

        private static RectTransform ConfigureCenterAnchoredRect(GameObject go, Vector2 size)
        {
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
            return rt;
        }

        private static Text CreateCardText(
            string name,
            Transform parent,
            Font font,
            string content,
            int fontSize,
            FontStyle style,
            Color color,
            TextAnchor alignment,
            float preferredHeight)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            go.transform.SetParent(parent, worldPositionStays: false);

            Text txt = go.GetComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;

            LayoutElement le = go.GetComponent<LayoutElement>();
            le.preferredHeight = preferredHeight;
            le.minHeight = preferredHeight;
            return txt;
        }

        private Button CreateCompactButton(
            string name,
            Transform parent,
            Font font,
            string label,
            Color bgColor,
            int fontSize,
            float width,
            float height,
            bool isPrimary,
            out Text labelText)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, worldPositionStays: false);

            Image img = go.GetComponent<Image>();
            img.sprite = ResolveUiSprite(isPrimary ? UiSpriteKind.ButtonPrimary : UiSpriteKind.ButtonStandard);
            img.type = Image.Type.Sliced;
            img.color = bgColor;

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;

            LayoutElement le = go.GetComponent<LayoutElement>();
            le.preferredWidth = width;
            le.minWidth = width;
            le.preferredHeight = height;
            le.minHeight = height;

            var txtGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(go.transform, worldPositionStays: false);
            RectTransform trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(6f, 2f);
            trt.offsetMax = new Vector2(-6f, -2f);

            labelText = txtGo.GetComponent<Text>();
            labelText.font = font;
            labelText.text = label;
            labelText.fontSize = fontSize;
            labelText.fontStyle = FontStyle.Bold;
            labelText.color = ColBodyText;
            labelText.alignment = TextAnchor.MiddleCenter;
            labelText.raycastTarget = false;

            return btn;
        }

        private static Text FindText(Transform parent, string path)
        {
            Transform tf = parent != null ? parent.Find(path) : null;
            return tf != null ? tf.GetComponent<Text>() : null;
        }

        private static Button FindButton(Transform parent, string path)
        {
            Transform tf = parent != null ? parent.Find(path) : null;
            return tf != null ? tf.GetComponent<Button>() : null;
        }

        private static bool WasLeftMousePressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return UnityEngine.Input.GetMouseButtonDown(0);
#else
            return false;
#endif
        }

        private static bool TryGetPointerScreenPosition(out Vector2 screenPos)
        {
#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                screenPos = mouse.position.ReadValue();
                return true;
            }

            screenPos = Vector2.zero;
            return false;
#elif ENABLE_LEGACY_INPUT_MANAGER
            screenPos = UnityEngine.Input.mousePosition;
            return true;
#else
            screenPos = Vector2.zero;
            return false;
#endif
        }
    }
}
