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
    public sealed partial class Level1TutorialView : MonoBehaviour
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
            var steps = new List<TutorialStepSpec>(7);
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

            // Step 2: MP Movement & Attack Scaling Mechanic (MP càng cao đánh càng đau)
            steps.Add(new TutorialStepSpec(
                stepId: "mp_attack_mechanic",
                targetKind: TutorialTargetKind.PlayerUnit,
                terrainType: TerrainType.Plain,
                targetHex: null,
                title: "ĐIỂM DI CHUYỂN (MP) & SỨC TẤN CÔNG",
                bodyRichText:
                    "Mỗi lượt, <b>Kiếm / Thương / Cung có 3 MP</b> và <b>Rìu / Khiên có 2 MP</b> để di chuyển qua địa hình (Đồng bằng <b>1 MP</b>, Rừng/Đồi <b>2 MP</b>).\n" +
                    "<b>Quan trọng:</b> Đơn vị còn càng nhiều MP khi đánh thì sát thương càng cao (<b>+8% ATK mỗi MP còn lại</b>) — đứng yên không tốn MP đánh mạnh hơn hẳn vừa chạy nhiều ô rồi mới đánh!",
                cardHeight: 268f));

            HexCoord playerAnchor = ComputePlayerUnitAnchor(session);
            HexCoord mapCenterAnchor = HexCoord.FromOddR(
                Mathf.Max(0, session.Grid.Width / 2 - 1),
                Mathf.Max(0, session.Grid.Height / 2));

            // Step 3: Hill Terrain (Đồi — đặc biệt nhấn mạnh Cung thủ tăng tầm bắn)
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
                        "Đứng trên Đồi giúp tăng <b>+2 DEF</b> và <b>+10% ATK</b> (tốn <b>2 MP</b> để leo lên).\n" +
                        "Đặc biệt, <b>Cung thủ (Archer)</b> khi đứng trên Đồi được <b>+1 tầm bắn (2–3 ô)</b> và không bị cận chiến phản công.",
                    cardHeight: 242f));
            }

            // Step 4: Forest Terrain (Rừng — che chắn / giảm sát thương)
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

            // Step 5: Obstacle Terrain (Đá — chướng ngại không thể đi qua)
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

            // Step 6: Unit Skills (Skill 1 hồi máu tối đa 1 lần/trận & Skill 2 theo lớp quân)
            steps.Add(new TutorialStepSpec(
                stepId: "unit_skills",
                targetKind: TutorialTargetKind.UnitSkillButtons,
                terrainType: TerrainType.Plain,
                targetHex: null,
                title: "KỸ NĂNG CỦA QUÂN LÍNH [1] & [2]",
                bodyRichText:
                    "Chọn quân phe ta rồi bấm ô kỹ năng (hoặc phím <b>1 / 2</b>):\n" +
                    "• <b>Skill 1 [1] Hồi máu (+25 HP):</b> tối đa <b>1 lần/trận</b> cho bản thân hoặc đồng minh kề.\n" +
                    "• <b>Skill 2 [2]:</b> Kiếm (+35% ATK đánh ngay), <b>Rìu (Chém quay 6 ô, hồi +2 HP/địch trúng đòn)</b>, <b>Thương (Đâm xuyên 2 ô, trừ 1 MP địch lượt sau)</b>, Khiên (Đỡ 1 đòn 6 ô kề), Cung (Bắn & nhảy lùi 2 ô).",
                cardHeight: 304f));

            // Step 7: Player Tactical Skills (Skill chiến thuật của người chơi [3] & [4])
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
                string.Equals(_steps[_currentStepIndex].StepId, "deployment", StringComparison.Ordinal))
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
    }
}
