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
    public enum TutorialMode
    {
        None = 0,
        SquadPrep = 1,
        Battle = 2
    }

    public enum TutorialTargetKind
    {
        PlayerUnit = 0,
        TerrainHex = 1,
        UnitSkillButtons = 2,
        PlayerTacticalSkillButtons = 3,
        SquadPrepAddButton = 4,
        SquadPrepRemoveOrQueue = 5,
        SquadPrepEnemyPreview = 6,
        SquadPrepStartBattleButton = 7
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
        public readonly bool WaitForDeploymentConfirm;

        public TutorialStepSpec(
            string stepId,
            TutorialTargetKind targetKind,
            TerrainType terrainType,
            HexCoord? targetHex,
            string title,
            string bodyRichText,
            float cardHeight,
            bool waitForDeploymentConfirm = false)
        {
            StepId = stepId;
            TargetKind = targetKind;
            TerrainType = terrainType;
            TargetHex = targetHex;
            Title = title;
            BodyRichText = bodyRichText;
            CardHeight = cardHeight;
            WaitForDeploymentConfirm = waitForDeploymentConfirm;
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

        private static readonly Color ColCardBg = new Color(1.0f, 1.0f, 1.0f, 0.98f);
        private static readonly Color ColGoldAccent = new Color(0.96f, 0.80f, 0.36f, 1.0f);
        private static readonly Color ColBadgeText = new Color(0.92f, 0.74f, 0.38f, 1.0f);
        private static readonly Color ColBodyText = HudView.ColMedievalCreamText;
        private static readonly Color ColHintText = new Color(0.84f, 0.77f, 0.65f, 1.0f);
        private static readonly Color ColDivider = new Color(0.88f, 0.70f, 0.36f, 0.80f);
        private static readonly Color ColBtnPrimary = Color.white;
        private static readonly Color ColBtnSkip = Color.white;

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
        private LevelDefinition _boundSquadPrepLevel;
        private BattleView _battleView;
        private HudView _hudView;
        private Camera _battleCamera;
        private ProceduralHexSpriteFactory _fallbackHexSprites;
        private ProceduralUiSpriteFactory _fallbackUiSprites;

        private TutorialMode _activeMode = TutorialMode.None;
        private bool _isActive;
        private bool _isTemporarilyHidden;
        private bool _hasDismissedDeploymentPointer;
        private bool _uiListenersBound;
        private int _currentStepIndex;
        private int _openedFrame = -1;
        private int _clickHandledFrame = -1;
        private float _lastAdvanceUnscaledTime = -10f;

        public event Action OnTutorialStepAdvanced;
        public event Action OnTutorialDismissed;

        public TutorialMode ActiveMode => _activeMode;
        public bool IsActive => _isActive;
        public bool IsDeploymentPointerDismissed => _hasDismissedDeploymentPointer;
        public int CurrentStepIndex => _currentStepIndex;
        public int TotalSteps => _steps.Count;

        public static bool ShouldActivateForLevel(int levelIndex, TurnPhase currentPhase)
        {
            return levelIndex == 1 && currentPhase == TurnPhase.SquadPrep;
        }

        public static bool ShouldActivateForSquadPrep(int levelIndex)
        {
            return levelIndex == 1;
        }

        public static bool ShouldBlockManualAdvanceOnStep(TutorialStepSpec step)
        {
            return step.WaitForDeploymentConfirm;
        }

        public static List<TutorialStepSpec> BuildSquadPrepStepsForLevel(
            LevelDefinition level,
            BalanceConfig balanceConfig = null)
        {
            var steps = new List<TutorialStepSpec>(4);
            if (level == null || level.LevelIndex != 1)
            {
                return steps;
            }

            int maxSlots = level.MaxSquadSlots;
            int triAdvPct = balanceConfig != null
                ? Mathf.RoundToInt((balanceConfig.Combat.TriangleAdvantageMultiplier - 1.0f) * 100f)
                : 25;
            int triDisPct = balanceConfig != null
                ? Mathf.RoundToInt((1.0f - balanceConfig.Combat.TriangleDisadvantageMultiplier) * 100f)
                : 20;
            string enemySummary = FormatEnemyRosterSummary(level.Enemies);

            // Step 1: Adding units into the squad queue
            steps.Add(new TutorialStepSpec(
                stepId: "squad_add",
                targetKind: TutorialTargetKind.SquadPrepAddButton,
                terrainType: TerrainType.Plain,
                targetHex: null,
                title: "THÊM BINH CHỦNG VÀO ĐỘI HÌNH",
                bodyRichText:
                    $"Màn 1 cho phép chọn tối đa <b>{maxSlots} slot quân</b> vào đội hình xuất kích.\n" +
                    "Bấm nút <b>+ Thêm ...</b> trên từng thẻ binh chủng phía dưới để đưa quân vào hàng chờ.",
                cardHeight: 236f));

            // Step 2: All ways to remove/replace chosen units
            steps.Add(new TutorialStepSpec(
                stepId: "squad_remove",
                targetKind: TutorialTargetKind.SquadPrepRemoveOrQueue,
                terrainType: TerrainType.Plain,
                targetHex: null,
                title: "CÁCH XÓA / BỎ QUÂN ĐÃ CHỌN",
                bodyRichText:
                    "Bạn có thể bỏ hoặc thay đổi quân bất kỳ lúc nào bằng <b>3 cách</b>:\n" +
                    "• Bấm nút <b>- Bỏ ...</b> trên thẻ binh chủng tương ứng.\n" +
                    "• Bấm <b>trực tiếp vào logo quân</b> trong khung Hàng chờ đội hình.\n" +
                    "• Dùng nút <b>Xóa slot cuối</b> hoặc <b>Xóa tất cả slot</b> ở thanh dưới cùng.",
                cardHeight: 274f));

            // Step 3: Countering enemy formation & class roles
            steps.Add(new TutorialStepSpec(
                stepId: "squad_counter",
                targetKind: TutorialTargetKind.SquadPrepEnemyPreview,
                terrainType: TerrainType.Plain,
                targetHex: null,
                title: "XEM ĐỊCH & CHỌN QUÂN KHẮC CHẾ",
                bodyRichText:
                    $"Quan sát khung <b>ĐỘI HÌNH ĐỐI THỦ</b> ({enemySummary}) để phối quân khắc chế:\n" +
                    $"• <b>Tam giác Vũ khí:</b> <b>Kiếm (Sword) > Rìu (Axe) > Thương (Lance) > Kiếm</b> (+{triAdvPct}% / -{triDisPct}% ST).\n" +
                    "• <b>Cung thủ (Archer):</b> Đánh tầm xa <b>không bị cận chiến phản công</b>; đứng trên <b>Đồi</b> tăng tầm bắn.\n" +
                    "• <b>Hiệp sĩ Khiên (Shield):</b> DEF cao giữ tuyến; <b>Skill 2</b> giúp đồng minh quanh 1 ô <b>đỡ 1 lần sát thương</b>.",
                cardHeight: 300f));

            // Step 4: Start battle after filling squad
            steps.Add(new TutorialStepSpec(
                stepId: "squad_start",
                targetKind: TutorialTargetKind.SquadPrepStartBattleButton,
                terrainType: TerrainType.Plain,
                targetHex: null,
                title: "BẮT ĐẦU TRẬN ĐẤU",
                bodyRichText:
                    $"Khi đã chọn <b>1–{maxSlots} đơn vị</b> vào hàng chờ đội hình, nhấn nút <b>BẮT ĐẦU TRẬN ĐẤU</b> ở góc dưới bên phải để vào bản đồ và sắp xếp vị trí đứng!",
                cardHeight: 236f));

            return steps;
        }

        private static string FormatEnemyRosterSummary(IReadOnlyList<EnemySpawnDefinition> enemies)
        {
            if (enemies == null || enemies.Count == 0)
            {
                return "chưa có đơn vị";
            }

            var counts = new Dictionary<UnitClass, int>();
            for (int i = 0; i < enemies.Count; i++)
            {
                UnitClass unitClass = enemies[i].UnitClass;
                counts.TryGetValue(unitClass, out int count);
                counts[unitClass] = count + 1;
            }

            UnitClass[] order =
            {
                UnitClass.Sword,
                UnitClass.Axe,
                UnitClass.Lance,
                UnitClass.Archer,
                UnitClass.Shield,
                UnitClass.Boss
            };

            var parts = new List<string>(order.Length);
            for (int i = 0; i < order.Length; i++)
            {
                UnitClass c = order[i];
                if (counts.TryGetValue(c, out int qty) && qty > 0)
                {
                    parts.Add($"{qty} {GetShortVietnameseClassName(c)}");
                }
            }

            return string.Join(", ", parts);
        }

        private static string GetShortVietnameseClassName(UnitClass unitClass)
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

            // Step 1: Pre-battle Deployment (Xếp quân — giữ nguyên bước cho tới khi người chơi bấm BẮT ĐẦU TRẬN)
            steps.Add(new TutorialStepSpec(
                stepId: "deployment",
                targetKind: TutorialTargetKind.PlayerUnit,
                terrainType: TerrainType.Plain,
                targetHex: null,
                title: "XẾP ĐỘI HÌNH ĐẦU TRẬN",
                bodyRichText:
                    "Bấm vào quân cờ phe ta để chọn và sắp xếp vị trí trong <b>2 hàng đầu</b> (ô sáng xanh ngọc).\n" +
                    "Thoải mái đổi vị trí toàn đội hình — sau khi bạn nhấn <b>BẮT ĐẦU TRẬN [Enter]</b>, hướng dẫn sẽ tự động chuyển sang bước tiếp theo!",
                cardHeight: 250f,
                waitForDeploymentConfirm: true));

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
                    "• <b>Skill 2 [2]:</b> Kiếm (+35% ATK đánh ngay), <b>Rìu (Chém quay 6 ô, hồi +2 HP/địch trúng đòn)</b>, <b>Thương (Đâm xuyên 2 ô, trừ 1 MP địch lượt sau)</b>, Khiên (Đỡ 1 lần sát thương quanh 1 ô), Cung (Bắn & nhảy lùi 2 ô).",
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

        public void StartForLevel1SquadPrep(
            LevelDefinition level,
            HudView hudView,
            BalanceConfig balanceConfig = null)
        {
            if (level == null || !ShouldActivateForSquadPrep(level.LevelIndex))
            {
                ClearAndHide();
                return;
            }

            _activeMode = TutorialMode.SquadPrep;
            _boundSquadPrepLevel = level;
            _boundSession = null;
            _battleView = null;
            _hudView = hudView;
            _battleCamera = null;

            EnsureUiConstructedAndBound();
            ApplyProceduralSprites();

            _steps.Clear();
            _steps.AddRange(BuildSquadPrepStepsForLevel(level, balanceConfig));
            if (_steps.Count == 0)
            {
                ClearAndHide();
                return;
            }

            Canvas.ForceUpdateCanvases();
            ActivateTutorialSteps();
        }

        public void StartForLevel1(
            BattleSession session,
            BattleView battleView,
            HudView hudView,
            Camera battleCamera)
        {
            if (session == null || !ShouldActivateForLevel(session.LevelIndex, session.CurrentPhase))
            {
                ClearAndHide();
                return;
            }

            _activeMode = TutorialMode.Battle;
            _boundSquadPrepLevel = null;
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

            ActivateTutorialSteps();
        }

        private void ActivateTutorialSteps()
        {
            _currentStepIndex = 0;
            _isActive = true;
            _isTemporarilyHidden = false;
            _hasDismissedDeploymentPointer = false;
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

        public bool IsCurrentStepWaitingForDeploymentConfirm()
        {
            return _isActive &&
                   _activeMode == TutorialMode.Battle &&
                   _currentStepIndex >= 0 &&
                   _currentStepIndex < _steps.Count &&
                   ShouldBlockManualAdvanceOnStep(_steps[_currentStepIndex]);
        }

        public bool ShouldShowCurrentStepTargetPointer()
        {
            if (!_isActive || _currentStepIndex < 0 || _currentStepIndex >= _steps.Count)
            {
                return false;
            }

            if (_activeMode == TutorialMode.Battle &&
                _hasDismissedDeploymentPointer &&
                ShouldBlockManualAdvanceOnStep(_steps[_currentStepIndex]))
            {
                return false;
            }

            return true;
        }

        public void NotifyDeploymentUnitSelected()
        {
            if (!_isActive || _hasDismissedDeploymentPointer || !IsCurrentStepWaitingForDeploymentConfirm())
            {
                return;
            }

            _hasDismissedDeploymentPointer = true;
            SetVisualTargetActive(showRing: false, showBox: false, showHand: false);
            UpdateVisualPlacement();
        }

        public bool TryAdvanceFromUserInteraction()
        {
            if (!_isActive || IsCurrentStepWaitingForDeploymentConfirm())
            {
                return false;
            }

            AdvanceStep(playFeedbackSound: true);
            return true;
        }

        public void NotifyPhaseChanged(TurnPhase phase)
        {
            if (!_isActive || _activeMode != TutorialMode.Battle)
            {
                return;
            }

            if (phase == TurnPhase.Victory || phase == TurnPhase.Defeat)
            {
                ClearAndHide();
                return;
            }

            // Advance Step 1 (Deployment) only after the player explicitly confirms deployment (PlayerPhase starts)
            if (phase == TurnPhase.PlayerPhase && IsCurrentStepWaitingForDeploymentConfirm())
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
            _activeMode = TutorialMode.None;
            _isActive = false;
            _isTemporarilyHidden = false;
            _hasDismissedDeploymentPointer = false;
            _boundSession = null;
            _boundSquadPrepLevel = null;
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

            if (_activeMode == TutorialMode.SquadPrep)
            {
                if (_boundSquadPrepLevel == null ||
                    _boundSquadPrepLevel.LevelIndex != 1 ||
                    (_hudView != null && _hudView.CurrentScreen != AppScreenState.SquadPrep))
                {
                    ClearAndHide();
                    return;
                }

                bool showSquadPrep = _hudView == null || (!_hudView.IsHelpVisible && !_hudView.IsAnyOverlayModalOpen);
                ApplyVisibilityAndRefresh(showSquadPrep, allowScreenClickAdvance: false);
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
                (_hudView == null || (_hudView.CurrentScreen == AppScreenState.Battle && !_hudView.IsHelpVisible && !_hudView.IsAnyOverlayModalOpen)) &&
                (_battleView == null || !_battleView.IsPlayingEnemyTurn);

            bool allowClickAdvance = !IsCurrentStepWaitingForDeploymentConfirm();
            ApplyVisibilityAndRefresh(shouldBeVisible, allowClickAdvance);
        }

        private void ApplyVisibilityAndRefresh(bool shouldBeVisible, bool allowScreenClickAdvance)
        {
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
            if (allowScreenClickAdvance)
            {
                PollScreenClickToAdvance();
            }
        }

        private void PollScreenClickToAdvance()
        {
            if (IsCurrentStepWaitingForDeploymentConfirm() ||
                Time.frameCount == _openedFrame ||
                Time.frameCount == _clickHandledFrame)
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

            if (!TryAdvanceFromUserInteraction())
            {
                _clickHandledFrame = Time.frameCount;
            }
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
            bool waitConfirm = ShouldBlockManualAdvanceOnStep(step);

            if (_stepBadgeText != null)
            {
                _stepBadgeText.text = _activeMode == TutorialMode.SquadPrep
                    ? $"HƯỚNG DẪN CHỌN QUÂN (MÀN 1)  •  BƯỚC {_currentStepIndex + 1}/{_steps.Count}"
                    : $"HƯỚNG DẪN MÀN 1  •  BƯỚC {_currentStepIndex + 1}/{_steps.Count}";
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
                if (waitConfirm)
                {
                    _hintText.text = "Thoải mái xếp quân trên lưới. Nhấn BẮT ĐẦU TRẬN [Enter] để sang bước kế!";
                }
                else if (_activeMode == TutorialMode.SquadPrep)
                {
                    _hintText.text = isLastStep
                        ? "Nhấp 'Đã hiểu' hoặc bấm BẮT ĐẦU TRẬN ĐẤU để vào chiến trường!"
                        : "Thao tác thử ở dưới, hoặc bấm 'Tiếp theo' để sang bước kế";
                }
                else
                {
                    _hintText.text = isLastStep
                        ? "Nhấp màn hình để đóng hướng dẫn và chiến đấu! (Phím [H] xem lại)"
                        : "Nhấp màn hình hoặc khung này để sang bước tiếp theo";
                }
            }

            if (_nextStepButton != null)
            {
                _nextStepButton.gameObject.SetActive(!waitConfirm);
            }

            if (_tutorialCardButton != null)
            {
                _tutorialCardButton.interactable = !waitConfirm;
            }

            if (_nextStepButtonText != null)
            {
                if (_activeMode == TutorialMode.SquadPrep)
                {
                    _nextStepButtonText.text = isLastStep ? "Đã hiểu ✓" : "Tiếp theo ▸";
                }
                else
                {
                    _nextStepButtonText.text = isLastStep ? "Chiến đấu ✓" : "Tiếp theo ▸";
                }
            }

            if (_tutorialCardRect != null)
            {
                _tutorialCardRect.sizeDelta = new Vector2(CardWidth, step.CardHeight);
            }
        }
    }
}
