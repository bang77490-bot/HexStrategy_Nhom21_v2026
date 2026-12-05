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
        SquadPrepStartBattleButton = 7,
        SelectedUnitMpBadge = 8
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
        public readonly bool WaitForFirstMove;

        public TutorialStepSpec(
            string stepId,
            TutorialTargetKind targetKind,
            TerrainType terrainType,
            HexCoord? targetHex,
            string title,
            string bodyRichText,
            float cardHeight,
            bool waitForDeploymentConfirm = false,
            bool waitForFirstMove = false)
        {
            StepId = stepId;
            TargetKind = targetKind;
            TerrainType = terrainType;
            TargetHex = targetHex;
            Title = title;
            BodyRichText = bodyRichText;
            CardHeight = cardHeight;
            WaitForDeploymentConfirm = waitForDeploymentConfirm;
            WaitForFirstMove = waitForFirstMove;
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
        private const float CardWidth = 590f;
        private const float InteractiveBoardCardWidth = 436f;
        private const float InteractiveBoardCardHeightDeployment = 214f;
        private const float InteractiveBoardCardHeightFirstMove = 204f;
        private const float HandSize = 76f;
        private const float HandBobAmplitude = 8f;
        private const float HandBobSpeed = 5.2f;
        private const float SafeEdgePadding = 24f;
        private const float DefaultTopBarHeight = 96f;
        private const float DefaultBottomBarHeight = 140f;
        private const int TutorialOverlaySortOrder = 50;

        private static readonly Color ColCardBg = Color.white;
        private static readonly Color ColCardOpaqueBacking = new Color(0.11f, 0.08f, 0.06f, 1.0f);
        private static readonly Color ColDimScrimInteractive = new Color(0.05f, 0.04f, 0.03f, 0.22f);
        private static readonly Color ColDimScrimInfo = new Color(0.05f, 0.04f, 0.03f, 0.56f);
        private static readonly Color ColGoldAccent = new Color(0.96f, 0.80f, 0.36f, 1.0f);
        private static readonly Color ColBadgeText = new Color(0.92f, 0.74f, 0.38f, 1.0f);
        private static readonly Color ColBodyText = HudView.ColMedievalCreamText;
        private static readonly Color ColHintText = new Color(0.84f, 0.77f, 0.65f, 1.0f);
        private static readonly Color ColDivider = new Color(0.88f, 0.70f, 0.36f, 0.80f);
        private static readonly Color ColBtnPrimary = Color.white;
        private static readonly Color ColBtnSkip = Color.white;

        [Header("Scene UI Bindings (Wired by IronHexSceneUiBuilder; auto-created if empty)")]
        [SerializeField] private GameObject _overlayRoot;
        [SerializeField] private Image _dimScrimImage;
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
        private bool _hasDismissedFirstMovePointer;
        private bool _allowManualAdvanceOnFirstMoveReplay;
        private bool _hasCompletedFirstMoveHighlight;
        private string _firstMoveUnitId;
        private int _firstMoveMpSpent;
        private int _firstMoveRemainingMp;
        private int _firstMoveMaxMp;
        private bool _uiListenersBound;
        private int _currentStepIndex;
        private int _openedFrame = -1;
        private int _clickHandledFrame = -1;
        private float _lastAdvanceUnscaledTime = -10f;

        public event Action OnTutorialStepAdvanced;
        public event Action OnTutorialDismissed;
        public event Action<TutorialMode> OnTutorialCompleted;

        public TutorialMode ActiveMode => _activeMode;
        public bool IsActive => _isActive;
        public bool IsDeploymentPointerDismissed => _hasDismissedDeploymentPointer;
        public bool IsFirstMovePointerDismissed => _hasDismissedFirstMovePointer;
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
            return step.WaitForDeploymentConfirm || step.WaitForFirstMove;
        }

        public static bool IsInteractiveBoardStep(TutorialStepSpec step)
        {
            return step.WaitForDeploymentConfirm || step.WaitForFirstMove;
        }

        public static Vector2 GetCardSizeForStep(TutorialStepSpec step, bool hasCompletedFirstMoveHighlight = false)
        {
            if (IsInteractiveBoardStep(step))
            {
                float compactHeight = step.WaitForDeploymentConfirm
                    ? InteractiveBoardCardHeightDeployment
                    : InteractiveBoardCardHeightFirstMove;
                return new Vector2(InteractiveBoardCardWidth, Mathf.Min(step.CardHeight, compactHeight));
            }

            float cardHeight = step.CardHeight;
            if (string.Equals(step.StepId, "mp_attack_mechanic", StringComparison.Ordinal) && hasCompletedFirstMoveHighlight)
            {
                cardHeight = Mathf.Max(cardHeight, 322f);
            }

            return new Vector2(CardWidth, cardHeight);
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

            // Step 1: Adding units into the empty squad queue
            steps.Add(new TutorialStepSpec(
                stepId: "squad_add",
                targetKind: TutorialTargetKind.SquadPrepAddButton,
                terrainType: TerrainType.Plain,
                targetHex: null,
                title: "CHỌN QUÂN VÀO ĐỘI HÌNH",
                bodyRichText:
                    $"Màn 1 cho phép đưa tối đa <b>{maxSlots} đơn vị</b> vào đội hình xuất kích.\n" +
                    "Hãy bấm <b>+ Thêm ...</b> trên từng thẻ binh chủng phía dưới để đưa quân vào hàng chờ.",
                cardHeight: 244f));

            // Step 2: Clean ways to remove/replace chosen units
            steps.Add(new TutorialStepSpec(
                stepId: "squad_remove",
                targetKind: TutorialTargetKind.SquadPrepRemoveOrQueue,
                terrainType: TerrainType.Plain,
                targetHex: null,
                title: "THAY ĐỔI HOẶC BỎ QUÂN",
                bodyRichText:
                    "Bạn có thể bỏ hoặc thay đổi quân đã chọn bằng <b>3 cách</b>:\n" +
                    "• Bấm nút <b>- Bỏ ...</b> trên thẻ binh chủng tương ứng.\n" +
                    "• Nhấp trực tiếp vào <b>logo quân</b> trong Hàng chờ đội hình.\n" +
                    "• Dùng <b>Xóa slot cuối</b> hoặc <b>Xóa tất cả slot</b> ở góc dưới.",
                cardHeight: 282f));

            // Step 3: Countering enemy formation & class roles
            steps.Add(new TutorialStepSpec(
                stepId: "squad_counter",
                targetKind: TutorialTargetKind.SquadPrepEnemyPreview,
                terrainType: TerrainType.Plain,
                targetHex: null,
                title: "XEM ĐỊCH & CHỌN KHẮC CHẾ",
                bodyRichText:
                    $"Quan sát đội hình đối thủ ({enemySummary}) để phối hợp binh chủng khắc chế:\n" +
                    $"• <b>Tam giác Vũ khí:</b> <b>Kiếm > Rìu > Thương > Kiếm</b> (+{triAdvPct}% / -{triDisPct}% sát thương).\n" +
                    "• <b>Cung thủ:</b> Đánh tầm xa <b>không bị cận chiến phản công</b>; đứng trên Đồi được tăng tầm bắn.\n" +
                    "• <b>Hiệp sĩ Khiên:</b> Phòng thủ cao giữ tuyến; <b>Skill 2</b> giúp đồng minh quanh 1 ô <b>đỡ 1 đòn</b>.",
                cardHeight: 312f));

            // Step 4: Start battle after filling squad
            steps.Add(new TutorialStepSpec(
                stepId: "squad_start",
                targetKind: TutorialTargetKind.SquadPrepStartBattleButton,
                terrainType: TerrainType.Plain,
                targetHex: null,
                title: "VÀO CHIẾN TRƯỜNG",
                bodyRichText:
                    $"Khi đã chọn từ <b>1 đến {maxSlots} đơn vị</b> vào hàng chờ, nhấn nút <b>BẮT ĐẦU TRẬN ĐẤU</b> ở góc dưới bên phải để vào bản đồ!",
                cardHeight: 244f));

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

        public static List<TutorialStepSpec> BuildStepsForSession(BattleSession session, BalanceConfig balanceConfig = null)
        {
            var steps = new List<TutorialStepSpec>(8);
            if (session == null || session.LevelIndex != 1)
            {
                return steps;
            }

            // Step 1: Pre-battle Deployment
            steps.Add(new TutorialStepSpec(
                stepId: "deployment",
                targetKind: TutorialTargetKind.PlayerUnit,
                terrainType: TerrainType.Plain,
                targetHex: null,
                title: "XẾP ĐỘI HÌNH ĐẦU TRẬN",
                bodyRichText:
                    "Nhấp quân phe ta rồi chọn ô <b>xanh ngọc</b> (2 hàng đầu) để xếp vị trí.\n" +
                    "Xong bấm <b>BẮT ĐẦU TRẬN [Enter]</b>.",
                cardHeight: InteractiveBoardCardHeightDeployment,
                waitForDeploymentConfirm: true));

            // Step 2: First Move in Turn 1
            steps.Add(new TutorialStepSpec(
                stepId: "first_move",
                targetKind: TutorialTargetKind.PlayerUnit,
                terrainType: TerrainType.Plain,
                targetHex: null,
                title: "DI CHUYỂN LƯỢT ĐẦU TIÊN",
                bodyRichText:
                    "Chọn quân phe ta, rồi nhấp ô sáng <b>xanh lam</b> trước mặt để thực hiện bước di chuyển đầu tiên.",
                cardHeight: InteractiveBoardCardHeightFirstMove,
                waitForDeploymentConfirm: false,
                waitForFirstMove: true));

            // Step 3: MP Deduction Highlight & Attack Power Scaling
            steps.Add(new TutorialStepSpec(
                stepId: "mp_attack_mechanic",
                targetKind: TutorialTargetKind.SelectedUnitMpBadge,
                terrainType: TerrainType.Plain,
                targetHex: null,
                title: "CHỈ SỐ MP & SỨC TẤN CÔNG",
                bodyRichText:
                    "Đi qua Đồng bằng tốn <b>1 MP</b>, qua Rừng hoặc Đồi tốn <b>2 MP</b> (mỗi lượt Kiếm/Thương/Cung có <b>3 MP</b>, Rìu/Khiên có <b>2 MP</b>).\n" +
                    "<b>Quan trọng:</b> MP còn lại càng cao thì đòn đánh càng mạnh (<b>+8% ATK mỗi MP còn lại</b>) — đứng yên đánh sẽ đau hơn vừa chạy nhiều ô rồi mới đánh!",
                cardHeight: 304f));

            HexCoord playerAnchor = ComputePlayerUnitAnchor(session);
            HexCoord mapCenterAnchor = HexCoord.FromOddR(
                Mathf.Max(0, session.Grid.Width / 2 - 1),
                Mathf.Max(0, session.Grid.Height / 2));

            // Step 4: Hill Terrain
            HexCoord? hillCoord = PickRepresentativeTerrainCoord(session.Grid, TerrainType.Hill, playerAnchor);
            if (hillCoord.HasValue)
            {
                steps.Add(new TutorialStepSpec(
                    stepId: "terrain_hill",
                    targetKind: TutorialTargetKind.TerrainHex,
                    terrainType: TerrainType.Hill,
                    targetHex: hillCoord.Value,
                    title: "ĐỊA HÌNH ĐỒI",
                    bodyRichText:
                        "Đứng trên Đồi giúp tăng <b>+2 DEF</b> và <b>+10% ATK</b> (tốn <b>2 MP</b> để leo lên).\n" +
                        "Đặc biệt, <b>Cung thủ</b> khi đứng trên Đồi được <b>+1 tầm bắn (tối đa 3 ô)</b> và không bị cận chiến phản công.",
                    cardHeight: 252f));
            }

            // Step 5: Forest Terrain
            HexCoord? forestCoord = PickRepresentativeTerrainCoord(session.Grid, TerrainType.Forest, mapCenterAnchor);
            if (forestCoord.HasValue)
            {
                steps.Add(new TutorialStepSpec(
                    stepId: "terrain_forest",
                    targetKind: TutorialTargetKind.TerrainHex,
                    terrainType: TerrainType.Forest,
                    targetHex: forestCoord.Value,
                    title: "ĐỊA HÌNH RỪNG",
                    bodyRichText:
                        "Rừng rậm giúp che chắn tốt với <b>+3 DEF</b>, giảm mạnh sát thương nhận vào (tốn <b>2 MP</b> để tiến vào).\n" +
                        "Hãy đưa quân tuyến trước vào Rừng để giữ vững trận địa.",
                    cardHeight: 244f));
            }

            // Step 6: Obstacle Terrain
            HexCoord? obstacleCoord = PickRepresentativeTerrainCoord(session.Grid, TerrainType.Obstacle, mapCenterAnchor);
            if (obstacleCoord.HasValue)
            {
                steps.Add(new TutorialStepSpec(
                    stepId: "terrain_obstacle",
                    targetKind: TutorialTargetKind.TerrainHex,
                    terrainType: TerrainType.Obstacle,
                    targetHex: obstacleCoord.Value,
                    title: "ĐÁ & CHƯỚNG NGẠI",
                    bodyRichText:
                        "Khối đá chắn hoàn toàn lối đi — các đơn vị <b>không thể đi qua</b> hay đâm xuyên.\n" +
                        "Hãy chọn đường vòng tránh quanh đá (Cung thủ vẫn có thể bắn tên vượt qua đá).",
                    cardHeight: 244f));
            }

            int healAmount = HudView.ResolveHealAmount(balanceConfig);
            if (healAmount <= 0)
            {
                healAmount = 25;
            }

            // Step 7: Unit Skills [1] & [2]
            steps.Add(new TutorialStepSpec(
                stepId: "unit_skills",
                targetKind: TutorialTargetKind.UnitSkillButtons,
                terrainType: TerrainType.Plain,
                targetHex: null,
                title: "KỸ NĂNG ĐƠN VỊ [1] & [2]",
                bodyRichText:
                    "Chọn quân phe ta rồi bấm ô kỹ năng (hoặc phím <b>1 / 2</b>):\n" +
                    $"• <b>Skill 1 [1]:</b> Hồi <b>+{healAmount} HP</b> (<b>1 lần/trận</b> cho bản thân hoặc đồng minh đứng cạnh).\n" +
                    "• <b>Skill 2 [2]:</b> Kỹ năng riêng của từng binh chủng — <color=#FFE066><b>Bấm chuột phải vào ô Skill 2 bất cứ lúc nào trong trận để xem chi tiết thông số kỹ năng của quân đang chọn.</b></color>",
                cardHeight: 282f));

            // Step 8: Player Tactical Skills [3] & [4]
            steps.Add(new TutorialStepSpec(
                stepId: "player_tactical_skills",
                targetKind: TutorialTargetKind.PlayerTacticalSkillButtons,
                terrainType: TerrainType.Plain,
                targetHex: null,
                title: "KỸ NĂNG CHIẾN THUẬT [3] & [4]",
                bodyRichText:
                    "Chi viện toàn bản đồ trong lượt của bạn (bấm nút bên dưới hoặc phím <b>3 / 4</b> rồi chọn ô sáng tím):\n" +
                    "• <b>[3] Pháo Bắn Đá</b> (tầm 6, CD 5): oanh tạc sát thương mạnh theo cụm.\n" +
                    "• <b>[4] Mưa Tên Lửa</b> (tầm 7, CD 4): mưa tên tầm xa lên nhóm quân địch.",
                cardHeight: 276f));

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
            BalanceConfig balanceConfig = null,
            bool isManualReplay = false)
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
            _allowManualAdvanceOnFirstMoveReplay = false;
            _hasCompletedFirstMoveHighlight = false;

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
            ActivateTutorialSteps(startStepIndex: 0);
        }

        public void StartForLevel1(
            BattleSession session,
            BattleView battleView,
            HudView hudView,
            Camera battleCamera,
            bool isManualReplay = false)
        {
            bool canStart = session != null &&
                session.LevelIndex == 1 &&
                (ShouldActivateForLevel(session.LevelIndex, session.CurrentPhase) ||
                 (isManualReplay && (session.CurrentPhase == TurnPhase.SquadPrep || session.CurrentPhase == TurnPhase.PlayerPhase)));
            if (!canStart)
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
            _hasCompletedFirstMoveHighlight = false;

            EnsureUiConstructedAndBound();
            ApplyProceduralSprites();

            _steps.Clear();
            BalanceConfig balanceConfig = _hudView != null ? _hudView.BoundBalanceConfig : null;
            _steps.AddRange(BuildStepsForSession(session, balanceConfig));
            if (_steps.Count == 0)
            {
                ClearAndHide();
                return;
            }

            int startStepIndex = 0;
            _allowManualAdvanceOnFirstMoveReplay = isManualReplay && session.CurrentPhase == TurnPhase.PlayerPhase;
            if (_allowManualAdvanceOnFirstMoveReplay)
            {
                int firstMoveIndex = _steps.FindIndex(s => s.WaitForFirstMove);
                startStepIndex = firstMoveIndex >= 0 ? firstMoveIndex : 0;
            }

            ActivateTutorialSteps(startStepIndex);
        }

        private void ActivateTutorialSteps(int startStepIndex = 0)
        {
            _currentStepIndex = Mathf.Clamp(startStepIndex, 0, Math.Max(0, _steps.Count - 1));
            _isActive = true;
            _isTemporarilyHidden = false;
            _hasDismissedDeploymentPointer = false;
            _hasDismissedFirstMovePointer = false;
            _openedFrame = Time.frameCount;
            _clickHandledFrame = Time.frameCount;
            _lastAdvanceUnscaledTime = Time.unscaledTime;

            if (_overlayRoot != null)
            {
                _overlayRoot.SetActive(true);
                EnsureOverlayCanvasSorting(_overlayRoot);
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
                   _steps[_currentStepIndex].WaitForDeploymentConfirm;
        }

        public bool IsCurrentStepWaitingForFirstMove()
        {
            return _isActive &&
                   _activeMode == TutorialMode.Battle &&
                   _currentStepIndex >= 0 &&
                   _currentStepIndex < _steps.Count &&
                   _steps[_currentStepIndex].WaitForFirstMove;
        }

        public bool IsCurrentStepBlockedFromManualAdvance()
        {
            if (!_isActive || _activeMode != TutorialMode.Battle ||
                _currentStepIndex < 0 || _currentStepIndex >= _steps.Count)
            {
                return false;
            }

            TutorialStepSpec step = _steps[_currentStepIndex];
            if (step.WaitForDeploymentConfirm)
            {
                return true;
            }

            return step.WaitForFirstMove && !_allowManualAdvanceOnFirstMoveReplay;
        }

        public bool ShouldShowCurrentStepTargetPointer()
        {
            if (!_isActive || _currentStepIndex < 0 || _currentStepIndex >= _steps.Count)
            {
                return false;
            }

            TutorialStepSpec step = _steps[_currentStepIndex];
            if (_activeMode == TutorialMode.Battle &&
                ((_hasDismissedDeploymentPointer && step.WaitForDeploymentConfirm) ||
                 (_hasDismissedFirstMovePointer && step.WaitForFirstMove)))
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

        public void NotifyFirstMoveUnitSelected()
        {
            if (!_isActive || _hasDismissedFirstMovePointer || !IsCurrentStepWaitingForFirstMove())
            {
                return;
            }

            _hasDismissedFirstMovePointer = true;
            SetVisualTargetActive(showRing: false, showBox: false, showHand: false);
            UpdateVisualPlacement();
        }

        public void NotifyFirstPlayerUnitMoved(string unitId, int mpSpent, int remainingMp, int maxMp)
        {
            if (!_isActive || _activeMode != TutorialMode.Battle || !IsCurrentStepWaitingForFirstMove())
            {
                return;
            }

            _hasCompletedFirstMoveHighlight = true;
            _firstMoveUnitId = unitId;
            _firstMoveMpSpent = mpSpent;
            _firstMoveRemainingMp = remainingMp;
            _firstMoveMaxMp = maxMp;
            AdvanceStep(playFeedbackSound: false);
        }

        public bool TryAdvanceFromUserInteraction()
        {
            if (!_isActive || IsCurrentStepBlockedFromManualAdvance())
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
            _hasDismissedFirstMovePointer = false;
            _allowManualAdvanceOnFirstMoveReplay = false;
            _hasCompletedFirstMoveHighlight = false;
            _firstMoveUnitId = null;
            _firstMoveMpSpent = 0;
            _firstMoveRemainingMp = 0;
            _firstMoveMaxMp = 0;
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

            bool allowClickAdvance = !IsCurrentStepBlockedFromManualAdvance() && !IsCurrentStepWaitingForFirstMove();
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
                    EnsureOverlayCanvasSorting(_overlayRoot);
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
            if (IsCurrentStepBlockedFromManualAdvance() ||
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

            // Ignore clicks inside TopBar (Pause, Help, Mute, Save, Load, Đổi đội hình, HD)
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
            _hasDismissedFirstMovePointer = false;

            if (_currentStepIndex >= _steps.Count)
            {
                TutorialMode completedMode = _activeMode;
                ClearAndHide();
                if (playFeedbackSound)
                {
                    OnTutorialDismissed?.Invoke();
                }

                if (completedMode != TutorialMode.None)
                {
                    OnTutorialCompleted?.Invoke(completedMode);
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
            TutorialMode completedMode = _activeMode;
            ClearAndHide();
            OnTutorialDismissed?.Invoke();
            if (completedMode != TutorialMode.None)
            {
                OnTutorialCompleted?.Invoke(completedMode);
            }
        }

        private void RefreshCurrentStepContent()
        {
            if (_currentStepIndex < 0 || _currentStepIndex >= _steps.Count)
            {
                return;
            }

            TutorialStepSpec step = _steps[_currentStepIndex];
            bool isLastStep = _currentStepIndex == _steps.Count - 1;
            bool blockedAdvance = IsCurrentStepBlockedFromManualAdvance();
            bool isInteractiveBoardStep = _activeMode == TutorialMode.Battle && IsInteractiveBoardStep(step);

            if (_dimScrimImage != null)
            {
                bool useLightInteractiveScrim = _activeMode == TutorialMode.SquadPrep || isInteractiveBoardStep;
                _dimScrimImage.color = useLightInteractiveScrim ? ColDimScrimInteractive : ColDimScrimInfo;
            }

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
                if (string.Equals(step.StepId, "mp_attack_mechanic", StringComparison.Ordinal) && _hasCompletedFirstMoveHighlight)
                {
                    string unitLabel = string.IsNullOrEmpty(_firstMoveUnitId) ? "Quân vừa đi" : _firstMoveUnitId;
                    _bodyText.text =
                        $"<color=#6CE6D2><b>Vừa di chuyển ({unitLabel}): tốn {_firstMoveMpSpent} MP → còn {_firstMoveRemainingMp}/{_firstMoveMaxMp} MP (xem khung bên dưới).</b></color>\n" +
                        step.BodyRichText;
                }
                else
                {
                    _bodyText.text = step.BodyRichText;
                }
            }

            if (_hintText != null)
            {
                if (step.WaitForDeploymentConfirm)
                {
                    _hintText.text = "Xếp quân tự do trên lưới, rồi nhấn BẮT ĐẦU TRẬN [Enter]";
                }
                else if (step.WaitForFirstMove && !_allowManualAdvanceOnFirstMoveReplay)
                {
                    _hintText.text = "Bấm quân ta → bấm ô sáng xanh lam bất kỳ để tiến quân";
                }
                else if (step.WaitForFirstMove && _allowManualAdvanceOnFirstMoveReplay)
                {
                    _hintText.text = "Di chuyển thử hoặc bấm 'Tiếp theo'";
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
                        ? "Nhấp màn hình để đóng hướng dẫn và chiến đấu!"
                        : "Nhấp màn hình hoặc khung này để sang bước tiếp theo";
                }
            }

            if (_nextStepButton != null)
            {
                _nextStepButton.gameObject.SetActive(!blockedAdvance);
            }

            if (_tutorialCardButton != null)
            {
                _tutorialCardButton.interactable = !isInteractiveBoardStep && !blockedAdvance;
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

            ApplyCardCompactStyling(isInteractiveBoardStep);
            ApplyRaycastPassThroughForStep(isInteractiveBoardStep, blockedAdvance);

            if (_tutorialCardRect != null)
            {
                _tutorialCardRect.sizeDelta = GetCardSizeForStep(step, _hasCompletedFirstMoveHighlight);
            }
        }

        private void ApplyCardCompactStyling(bool isInteractiveBoardStep)
        {
            if (_tutorialCardRect == null)
            {
                return;
            }

            VerticalLayoutGroup vlg = _tutorialCardRect.GetComponent<VerticalLayoutGroup>();
            if (vlg != null)
            {
                vlg.spacing = isInteractiveBoardStep ? 6f : 8f;
                vlg.padding = isInteractiveBoardStep
                    ? new RectOffset(18, 18, 12, 12)
                    : new RectOffset(24, 24, 16, 16);
            }

            SetPreferredAndMinHeight(_tutorialCardRect.Find("HeaderRow"), isInteractiveBoardStep ? 24f : 28f);
            SetPreferredAndMinHeight(_tutorialCardRect.Find("HeaderDivider"), isInteractiveBoardStep ? 6f : 8f);
            SetPreferredAndMinHeight(_tutorialCardRect.Find("FooterRow"), isInteractiveBoardStep ? 30f : 36f);

            if (_stepBadgeText != null)
            {
                _stepBadgeText.fontSize = isInteractiveBoardStep ? 13 : 14;
                SetPreferredAndMinHeight(_stepBadgeText.transform, isInteractiveBoardStep ? 22f : 26f);
            }

            if (_titleText != null)
            {
                _titleText.fontSize = isInteractiveBoardStep ? 19 : 22;
                SetPreferredAndMinHeight(_titleText.transform, isInteractiveBoardStep ? 24f : 30f);
            }

            if (_bodyText != null)
            {
                _bodyText.fontSize = isInteractiveBoardStep ? 15 : 16;
                _bodyText.lineSpacing = isInteractiveBoardStep ? 1.15f : 1.22f;
                LayoutElement bodyLe = _bodyText.GetComponent<LayoutElement>();
                if (bodyLe != null)
                {
                    bodyLe.minHeight = isInteractiveBoardStep ? 44f : 56f;
                    bodyLe.preferredHeight = isInteractiveBoardStep ? 68f : 92f;
                    bodyLe.flexibleHeight = 1f;
                }
            }

            if (_hintText != null)
            {
                _hintText.fontSize = isInteractiveBoardStep ? 12 : 14;
                SetPreferredAndMinHeight(_hintText.transform, isInteractiveBoardStep ? 28f : 34f);
            }
        }

        private static void SetPreferredAndMinHeight(Transform tf, float height)
        {
            if (tf == null)
            {
                return;
            }

            LayoutElement le = tf.GetComponent<LayoutElement>();
            if (le != null)
            {
                le.preferredHeight = height;
                le.minHeight = height;
            }
        }

        private void ApplyRaycastPassThroughForStep(bool isInteractiveBoardStep, bool blockedAdvance)
        {
            if (_overlayRoot != null)
            {
                Graphic[] allGraphics = _overlayRoot.GetComponentsInChildren<Graphic>(includeInactive: true);
                for (int i = 0; i < allGraphics.Length; i++)
                {
                    allGraphics[i].raycastTarget = false;
                }
            }

            if (_dimScrimImage != null)
            {
                _dimScrimImage.raycastTarget = false;
            }

            if (_targetFocusRingImage != null)
            {
                _targetFocusRingImage.raycastTarget = false;
            }

            if (_targetFocusBoxImage != null)
            {
                _targetFocusBoxImage.raycastTarget = false;
            }

            if (_handPointerImage != null)
            {
                _handPointerImage.raycastTarget = false;
            }

            if (_tutorialCardRect != null)
            {
                Image cardBg = _tutorialCardRect.GetComponent<Image>();
                if (cardBg != null)
                {
                    cardBg.raycastTarget = !isInteractiveBoardStep && !blockedAdvance;
                }
            }

            if (_skipButton != null && _skipButton.targetGraphic != null)
            {
                _skipButton.targetGraphic.raycastTarget = true;
            }

            if (_nextStepButton != null && _nextStepButton.targetGraphic != null)
            {
                _nextStepButton.targetGraphic.raycastTarget = !blockedAdvance;
            }
        }
    }
}
