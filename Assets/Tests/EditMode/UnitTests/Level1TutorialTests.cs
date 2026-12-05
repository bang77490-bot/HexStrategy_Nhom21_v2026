using System;
using System.Collections.Generic;
using HexStrategy.App.View;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Interfaces;
using HexStrategy.Core.Patterns;
using HexStrategy.Core.Rules;
using HexStrategy.Data;
using HexStrategy.Tests.EditMode.Fakes;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HexStrategy.Tests.EditMode.UnitTests
{
    [TestFixture]
    public sealed class Level1TutorialTests
    {
        [Test]
        public void ShouldActivateForLevel_OnlyTrueForLevel1SquadPrep()
        {
            // Arrange & Act
            bool level1Prep = Level1TutorialView.ShouldActivateForLevel(1, TurnPhase.SquadPrep);
            bool level1PlayerPhase = Level1TutorialView.ShouldActivateForLevel(1, TurnPhase.PlayerPhase);
            bool level2Prep = Level1TutorialView.ShouldActivateForLevel(2, TurnPhase.SquadPrep);
            bool level3Prep = Level1TutorialView.ShouldActivateForLevel(3, TurnPhase.SquadPrep);
            bool level7Prep = Level1TutorialView.ShouldActivateForLevel(7, TurnPhase.SquadPrep);

            // Assert
            Assert.That(level1Prep, Is.True, "Level 1 SquadPrep must activate the interactive tutorial.");
            Assert.That(level1PlayerPhase, Is.False, "Mid-battle resume should not re-trigger the fresh deployment tutorial.");
            Assert.That(level2Prep, Is.False, "Level 2 must never activate the Level 1 tutorial.");
            Assert.That(level3Prep, Is.False, "Level 3 must never activate the Level 1 tutorial.");
            Assert.That(level7Prep, Is.False, "Level 7 must never activate the Level 1 tutorial.");
        }

        [Test]
        public void BuildStepsForSession_Level1ContainsAllEightRequiredTopicsIncludingFirstMoveAndMpBadgeAndZeroForbiddenTerms()
        {
            // Arrange
            string streamingRoot = Application.streamingAssetsPath;
            BalanceConfig balance = new JsonBalanceLoader(streamingRoot).LoadBalanceConfig();
            LevelDefinition level1 = new JsonLevelLoader(streamingRoot).LoadLevel("level_01");
            var ruleEngine = new RuleEngine(balance);
            var unitFactory = new UnitFactory(balance, ruleEngine);
            var session = new BattleSession(level1, balance, unitFactory.CreatePlayerTacticalSkills(), TurnPhase.SquadPrep);
            session.RegisterUnit(unitFactory.CreateUnit("P01", Faction.Player, UnitClass.Sword, level1.PlayerSpawnTiles[0]));
            session.RegisterUnit(unitFactory.CreateUnit("P02", Faction.Player, UnitClass.Archer, level1.PlayerSpawnTiles[1]));

            // Act
            List<TutorialStepSpec> steps = Level1TutorialView.BuildStepsForSession(session, balance);
            HudView.HelpSectionSpec[] helpCards = HudView.GetHelpSectionSpecs();

            // Assert — 8 steps (deployment -> first_move -> mp_attack_mechanic pointing to SelectedUnitMpBadge -> terrains -> skills)
            Assert.That(steps.Count, Is.EqualTo(8));
            Assert.That(steps[0].StepId, Is.EqualTo("deployment"));
            Assert.That(steps[0].TargetKind, Is.EqualTo(TutorialTargetKind.PlayerUnit));
            Assert.That(steps[0].WaitForDeploymentConfirm, Is.True);

            Assert.That(steps[1].StepId, Is.EqualTo("first_move"));
            Assert.That(steps[1].TargetKind, Is.EqualTo(TutorialTargetKind.PlayerUnit));
            Assert.That(steps[1].WaitForFirstMove, Is.True);
            Assert.That(Level1TutorialView.ShouldBlockManualAdvanceOnStep(steps[1]), Is.True);

            Assert.That(steps[2].StepId, Is.EqualTo("mp_attack_mechanic"));
            Assert.That(steps[2].TargetKind, Is.EqualTo(TutorialTargetKind.SelectedUnitMpBadge));
            Assert.That(steps[2].Title, Does.Contain("MP"));
            Assert.That(steps[2].BodyRichText, Does.Contain("MP").And.Contain("+8% ATK"));

            Assert.That(steps[3].TargetKind, Is.EqualTo(TutorialTargetKind.TerrainHex));
            Assert.That(steps[3].TerrainType, Is.EqualTo(TerrainType.Hill));
            Assert.That(steps[3].TargetHex.HasValue, Is.True);
            Assert.That(session.Grid.GetTile(steps[3].TargetHex.Value).TerrainType, Is.EqualTo(TerrainType.Hill));
            Assert.That(steps[3].BodyRichText, Does.Contain("Cung thủ").And.Contain("+1 tầm bắn"));

            Assert.That(steps[4].TerrainType, Is.EqualTo(TerrainType.Forest));
            Assert.That(steps[4].TargetHex.HasValue, Is.True);
            Assert.That(session.Grid.GetTile(steps[4].TargetHex.Value).TerrainType, Is.EqualTo(TerrainType.Forest));
            Assert.That(steps[4].BodyRichText, Does.Contain("+3 DEF"));

            Assert.That(steps[5].TerrainType, Is.EqualTo(TerrainType.Obstacle));
            Assert.That(steps[5].TargetHex.HasValue, Is.True);
            Assert.That(session.Grid.GetTile(steps[5].TargetHex.Value).TerrainType, Is.EqualTo(TerrainType.Obstacle));
            Assert.That(steps[5].BodyRichText, Does.Contain("không thể đi qua"));

            Assert.That(steps[6].TargetKind, Is.EqualTo(TutorialTargetKind.UnitSkillButtons));
            Assert.That(
                steps[6].BodyRichText,
                Does.Contain("+25 HP")
                    .And.Contain("1 lần/trận")
                    .And.Contain("chuột phải")
                    .And.Contain("Skill 2"));
            Assert.That(steps[6].BodyRichText, Does.Not.Contain("Chém 6 ô"));
            Assert.That(steps[6].BodyRichText, Does.Not.Contain("Đâm 2 ô"));

            Assert.That(steps[7].TargetKind, Is.EqualTo(TutorialTargetKind.PlayerTacticalSkillButtons));
            Assert.That(steps[7].BodyRichText, Does.Contain("Pháo Bắn Đá").And.Contain("Mưa Tên Lửa"));

            for (int i = 0; i < steps.Count; i++)
            {
                string combined = $"{steps[i].Title} {steps[i].BodyRichText}";
                Assert.That(combined, Does.Not.Contain("Berserker").IgnoreCase);
                Assert.That(combined, Does.Not.Contain("tiền tệ").IgnoreCase);
            }

            Assert.That(helpCards.Length, Is.EqualTo(4));
            Assert.That(helpCards[0].BodyRichText, Does.Contain("+8%").And.Contain("Thành trì Thủ thành"));
            Assert.That(helpCards[1].BodyRichText, Does.Contain("+2 HP").And.Contain("-1 MP"));
            Assert.That(helpCards[2].BodyRichText, Does.Contain("Dễ / Trung bình / Khó"));
            for (int i = 0; i < helpCards.Length; i++)
            {
                string combined = $"{helpCards[i].Title} {helpCards[i].BodyRichText}";
                Assert.That(combined, Does.Not.Contain("Berserker").IgnoreCase);
                Assert.That(combined, Does.Not.Contain("tiền tệ").IgnoreCase);
            }
        }

        [Test]
        public void BuildStepsForSession_Level2ReturnsEmptyList()
        {
            // Arrange
            string streamingRoot = Application.streamingAssetsPath;
            BalanceConfig balance = new JsonBalanceLoader(streamingRoot).LoadBalanceConfig();
            LevelDefinition level2 = new JsonLevelLoader(streamingRoot).LoadLevel("level_02");
            var ruleEngine = new RuleEngine(balance);
            var unitFactory = new UnitFactory(balance, ruleEngine);
            var session = new BattleSession(level2, balance, unitFactory.CreatePlayerTacticalSkills(), TurnPhase.SquadPrep);

            // Act
            List<TutorialStepSpec> steps = Level1TutorialView.BuildStepsForSession(session);

            // Assert
            Assert.That(steps.Count, Is.EqualTo(0));
        }

        [Test]
        public void ResolveBestCardRect_AvoidsTargetHandAndHudRectsAcrossAllRegions()
        {
            // Arrange (1920x1080 canvas space centered at 0,0; safe area excludes TopBar=104 and BottomBar=148)
            var safeArea = Rect.MinMaxRect(-936f, -392f, 936f, 436f);
            var cardSize = new Vector2(568f, 260f);
            var notifRect = Rect.MinMaxRect(-492f, 360f, 492f, 444f);
            var extras = new List<Rect> { notifRect };

            (Rect target, Rect hand, bool preferAbove)[] scenarios =
            {
                // Left-side deployment unit
                (new Rect(-680f, -80f, 150f, 150f), new Rect(-530f, 40f, 96f, 96f), false),
                // Center terrain hex
                (new Rect(-75f, -75f, 150f, 150f), new Rect(75f, 40f, 96f, 96f), false),
                // Bottom-right skill button pair
                (new Rect(180f, -520f, 370f, 110f), new Rect(317f, -400f, 96f, 96f), true),
                // Top-left hex
                (new Rect(-700f, 220f, 150f, 150f), new Rect(-550f, 120f, 96f, 96f), false)
            };

            // Act & Assert
            for (int i = 0; i < scenarios.Length; i++)
            {
                Rect result = Level1TutorialView.ResolveBestCardRect(
                    safeArea,
                    cardSize,
                    scenarios[i].target,
                    scenarios[i].hand,
                    extras,
                    scenarios[i].preferAbove);

                Assert.That(result.xMin, Is.GreaterThanOrEqualTo(safeArea.xMin - 0.5f), $"Scenario {i}: card left inside safeArea");
                Assert.That(result.xMax, Is.LessThanOrEqualTo(safeArea.xMax + 0.5f), $"Scenario {i}: card right inside safeArea");
                Assert.That(result.yMin, Is.GreaterThanOrEqualTo(safeArea.yMin - 0.5f), $"Scenario {i}: card bottom inside safeArea");
                Assert.That(result.yMax, Is.LessThanOrEqualTo(safeArea.yMax + 0.5f), $"Scenario {i}: card top inside safeArea");
                Assert.That(result.Overlaps(scenarios[i].target), Is.False, $"Scenario {i}: card must not overlap target.");
                Assert.That(result.Overlaps(scenarios[i].hand), Is.False, $"Scenario {i}: card must not overlap hand pointer.");
            }
        }

        [Test]
        public void GenerateHandPointerPixels_ProducesCrispOpaquePointingHandWithTransparentCorners()
        {
            // Arrange
            const int size = 128;

            // Act
            Color[] pixels = Level1TutorialView.GenerateHandPointerPixels(size);

            // Assert
            Assert.That(pixels.Length, Is.EqualTo(size * size));

            // Corners must be fully transparent
            Assert.That(pixels[0].a, Is.EqualTo(0f).Within(0.01f));
            Assert.That(pixels[size - 1].a, Is.EqualTo(0f).Within(0.01f));
            Assert.That(pixels[(size - 1) * size].a, Is.EqualTo(0f).Within(0.01f));

            // Pointing index fingertip near (nx=0, ny=0.72) -> x=64, y=110 must be opaque warm ivory
            Color fingertip = pixels[110 * size + 64];
            Assert.That(fingertip.a, Is.EqualTo(1f).Within(0.01f));
            Assert.That(fingertip.r, Is.GreaterThan(0.80f));

            // Medieval bronze cuff near (nx=0.06, ny=-0.62) -> x=68, y=24 must be opaque
            Color cuff = pixels[24 * size + 68];
            Assert.That(cuff.a, Is.EqualTo(1f).Within(0.01f));
        }

        [Test]
        public void ShouldActivateForSquadPrep_OnlyTrueForLevel1()
        {
            // Arrange
            string streamingRoot = Application.streamingAssetsPath;
            LevelDefinition level2 = new JsonLevelLoader(streamingRoot).LoadLevel("level_02");

            // Act
            bool level0 = Level1TutorialView.ShouldActivateForSquadPrep(0);
            bool level1 = Level1TutorialView.ShouldActivateForSquadPrep(1);
            bool level2Flag = Level1TutorialView.ShouldActivateForSquadPrep(2);
            bool level3 = Level1TutorialView.ShouldActivateForSquadPrep(3);
            bool level7 = Level1TutorialView.ShouldActivateForSquadPrep(7);
            List<TutorialStepSpec> level2Steps = Level1TutorialView.BuildSquadPrepStepsForLevel(level2);

            // Assert
            Assert.That(level0, Is.False);
            Assert.That(level1, Is.True, "Level 1 SquadPrep must activate its tutorial.");
            Assert.That(level2Flag, Is.False, "Level 2 SquadPrep must never activate the Level 1 tutorial.");
            Assert.That(level3, Is.False);
            Assert.That(level7, Is.False);
            Assert.That(level2Steps.Count, Is.EqualTo(0));
        }

        [Test]
        public void BuildSquadPrepStepsForLevel_Level1ContainsAllFourRequiredTopicsAndZeroForbiddenTerms()
        {
            // Arrange
            string streamingRoot = Application.streamingAssetsPath;
            BalanceConfig balance = new JsonBalanceLoader(streamingRoot).LoadBalanceConfig();
            LevelDefinition level1 = new JsonLevelLoader(streamingRoot).LoadLevel("level_01");

            // Act
            List<TutorialStepSpec> steps = Level1TutorialView.BuildSquadPrepStepsForLevel(level1, balance);

            // Assert
            Assert.That(steps.Count, Is.EqualTo(4));

            Assert.That(steps[0].StepId, Is.EqualTo("squad_add"));
            Assert.That(steps[0].TargetKind, Is.EqualTo(TutorialTargetKind.SquadPrepAddButton));
            Assert.That(steps[0].BodyRichText, Does.Contain("+ Thêm").And.Contain("4 đơn vị"));

            Assert.That(steps[1].StepId, Is.EqualTo("squad_remove"));
            Assert.That(steps[1].TargetKind, Is.EqualTo(TutorialTargetKind.SquadPrepRemoveOrQueue));
            Assert.That(
                steps[1].BodyRichText,
                Does.Contain("- Bỏ")
                    .And.Contain("logo quân")
                    .And.Contain("Xóa slot cuối")
                    .And.Contain("Xóa tất cả slot"));

            Assert.That(steps[2].StepId, Is.EqualTo("squad_counter"));
            Assert.That(steps[2].TargetKind, Is.EqualTo(TutorialTargetKind.SquadPrepEnemyPreview));
            Assert.That(
                steps[2].BodyRichText,
                Does.Contain("Kiếm > Rìu > Thương > Kiếm")
                    .And.Contain("Cung thủ")
                    .And.Contain("không bị cận chiến phản công")
                    .And.Contain("Đồi")
                    .And.Contain("Hiệp sĩ Khiên")
                    .And.Contain("quanh 1 ô")
                    .And.Contain("đỡ 1 đòn"));

            Assert.That(steps[3].StepId, Is.EqualTo("squad_start"));
            Assert.That(steps[3].TargetKind, Is.EqualTo(TutorialTargetKind.SquadPrepStartBattleButton));
            Assert.That(steps[3].BodyRichText, Does.Contain("BẮT ĐẦU TRẬN ĐẤU"));

            for (int i = 0; i < steps.Count; i++)
            {
                string combined = $"{steps[i].Title} {steps[i].BodyRichText}";
                Assert.That(combined, Does.Not.Contain("Berserker").IgnoreCase);
                Assert.That(combined, Does.Not.Contain("tiền tệ").IgnoreCase);
            }
        }

        [Test]
        public void ResolveBestCardRect_SquadPrepScenariosAvoidTargetHandClassCardsQueueAndFooter()
        {
            // Arrange (1920x1080 canvas centered at 0,0 matching SquadPrepCard 1580x1000 layout)
            var safeArea = Rect.MinMaxRect(-936f, -522f, 936f, 522f);
            var classPickerRow = Rect.MinMaxRect(-758f, -312f, 758f, 32f);
            var squadQueueBox = Rect.MinMaxRect(-758f, 76f, 758f, 176f);
            var enemyPreviewBox = Rect.MinMaxRect(54f, 186f, 758f, 326f);
            var squadFooterRow = Rect.MinMaxRect(-758f, -478f, 758f, -416f);

            (Rect target, Rect hand, float cardHeight, bool includeEnemyBox)[] scenarios =
            {
                // Step 1: + Thêm Sword button inside ClassPickerRow (hand pointing down from above button)
                (Rect.MinMaxRect(-744f, -248f, -480f, -206f), new Rect(-658f, -196f, 92f, 92f), 236f, true),
                // Step 2: Queue logo / SquadQueueBox (hand pointing up from below queue)
                (Rect.MinMaxRect(-742f, 84f, -662f, 144f), new Rect(-748f, -18f, 92f, 92f), 274f, true),
                // Step 3: EnemyPreviewBox (hand pointing down from above preview box)
                (enemyPreviewBox, new Rect(360f, 336f, 92f, 92f), 300f, false),
                // Step 4: Start Battle button in bottom-right footer (hand pointing down from above button)
                (Rect.MinMaxRect(380f, -478f, 758f, -416f), new Rect(523f, -404f, 92f, 92f), 236f, true)
            };

            // Act & Assert
            for (int i = 0; i < scenarios.Length; i++)
            {
                var extras = new List<Rect> { classPickerRow, squadQueueBox, squadFooterRow };
                if (scenarios[i].includeEnemyBox)
                {
                    extras.Add(enemyPreviewBox);
                }

                Rect result = Level1TutorialView.ResolveBestCardRect(
                    safeArea,
                    new Vector2(568f, scenarios[i].cardHeight),
                    scenarios[i].target,
                    scenarios[i].hand,
                    extras,
                    preferAboveTarget: false);

                Assert.That(result.xMin, Is.GreaterThanOrEqualTo(safeArea.xMin - 0.5f), $"SquadPrep scenario {i}: inside left");
                Assert.That(result.xMax, Is.LessThanOrEqualTo(safeArea.xMax + 0.5f), $"SquadPrep scenario {i}: inside right");
                Assert.That(result.yMin, Is.GreaterThanOrEqualTo(safeArea.yMin - 0.5f), $"SquadPrep scenario {i}: inside bottom");
                Assert.That(result.yMax, Is.LessThanOrEqualTo(safeArea.yMax + 0.5f), $"SquadPrep scenario {i}: inside top");
                Assert.That(result.Overlaps(scenarios[i].target), Is.False, $"SquadPrep scenario {i}: must not overlap target.");
                Assert.That(result.Overlaps(scenarios[i].hand), Is.False, $"SquadPrep scenario {i}: must not overlap hand pointer.");
                Assert.That(result.Overlaps(classPickerRow), Is.False, $"SquadPrep scenario {i}: must not overlap class cards.");
                Assert.That(result.Overlaps(squadQueueBox), Is.False, $"SquadPrep scenario {i}: must not overlap squad queue.");
                Assert.That(result.Overlaps(squadFooterRow), Is.False, $"SquadPrep scenario {i}: must not overlap footer buttons.");
                Assert.That(result.Overlaps(enemyPreviewBox), Is.False, $"SquadPrep scenario {i}: must not overlap enemy preview.");
            }
        }

        [Test]
        public void BattleSteps_DeploymentWaitsForStart_FirstMoveWaitsForMove_AndShowsMpDeductionHighlight()
        {
            // Arrange
            string streamingRoot = Application.streamingAssetsPath;
            BalanceConfig balance = new JsonBalanceLoader(streamingRoot).LoadBalanceConfig();
            LevelDefinition level1 = new JsonLevelLoader(streamingRoot).LoadLevel("level_01");
            var ruleEngine = new RuleEngine(balance);
            var unitFactory = new UnitFactory(balance, ruleEngine);
            var session = new BattleSession(level1, balance, unitFactory.CreatePlayerTacticalSkills(), TurnPhase.SquadPrep);
            session.RegisterUnit(unitFactory.CreateUnit("P01", Faction.Player, UnitClass.Sword, level1.PlayerSpawnTiles[0]));

            var hostGo = new GameObject("TestLevel1TutorialView");
            TutorialMode completedMode = TutorialMode.None;
            try
            {
                var tutorialView = hostGo.AddComponent<Level1TutorialView>();
                tutorialView.OnTutorialCompleted += mode => completedMode = mode;
                tutorialView.StartForLevel1(session, battleView: null, hudView: null, battleCamera: null);

                // Act & Assert 1: Step 1 (Deployment) locks manual click until Start Battle
                Assert.That(tutorialView.IsActive, Is.True);
                Assert.That(tutorialView.ActiveMode, Is.EqualTo(TutorialMode.Battle));
                Assert.That(tutorialView.CurrentStepIndex, Is.EqualTo(0));
                Assert.That(tutorialView.IsCurrentStepWaitingForDeploymentConfirm(), Is.True);
                Assert.That(tutorialView.TryAdvanceFromUserInteraction(), Is.False);

                // Act & Assert 2: Confirming deployment advances automatically to Step 2 (First Move)
                tutorialView.NotifyPhaseChanged(TurnPhase.PlayerPhase);
                Assert.That(tutorialView.CurrentStepIndex, Is.EqualTo(1));
                Assert.That(tutorialView.IsCurrentStepWaitingForDeploymentConfirm(), Is.False);
                Assert.That(tutorialView.IsCurrentStepWaitingForFirstMove(), Is.True);
                Assert.That(tutorialView.TryAdvanceFromUserInteraction(), Is.False);

                // Act & Assert 3: Completing first player move transitions directly to Step 3 (MP deduction highlight)
                tutorialView.NotifyFirstPlayerUnitMoved("P01", mpSpent: 1, remainingMp: 2, maxMp: 3);
                Assert.That(tutorialView.CurrentStepIndex, Is.EqualTo(2));
                Assert.That(tutorialView.IsCurrentStepWaitingForFirstMove(), Is.False);

                // Verify advancing manually now succeeds cleanly through remaining steps and fires OnTutorialCompleted
                bool step3Advance = tutorialView.TryAdvanceFromUserInteraction();
                Assert.That(step3Advance, Is.True);
                Assert.That(tutorialView.CurrentStepIndex, Is.EqualTo(3));

                while (tutorialView.IsActive)
                {
                    tutorialView.TryAdvanceFromUserInteraction();
                }

                Assert.That(completedMode, Is.EqualTo(TutorialMode.Battle));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(hostGo);
            }
        }

        [Test]
        public void BattleStep1_HidesHandAndFocusRingImmediatelyOnFirstFriendlyUnitClick_AndBuildsOpaqueTopOverlay()
        {
            // Arrange
            string streamingRoot = Application.streamingAssetsPath;
            BalanceConfig balance = new JsonBalanceLoader(streamingRoot).LoadBalanceConfig();
            LevelDefinition level1 = new JsonLevelLoader(streamingRoot).LoadLevel("level_01");
            var ruleEngine = new RuleEngine(balance);
            var unitFactory = new UnitFactory(balance, ruleEngine);
            var session = new BattleSession(level1, balance, unitFactory.CreatePlayerTacticalSkills(), TurnPhase.SquadPrep);
            session.RegisterUnit(unitFactory.CreateUnit("P01", Faction.Player, UnitClass.Sword, level1.PlayerSpawnTiles[0]));

            var canvasGo = new GameObject("TestTutorialCanvas", typeof(RectTransform), typeof(Canvas));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var camGo = new GameObject("TestTutorialCamera", typeof(Camera));
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7f;
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            canvas.worldCamera = cam;
            canvasGo.GetComponent<RectTransform>().sizeDelta = new Vector2(1920f, 1080f);

            var battleViewGo = new GameObject("TestBattleView", typeof(BattleView));
            var battleView = battleViewGo.GetComponent<BattleView>();
            battleView.BindSession(session);

            var hostGo = new GameObject("TestLevel1TutorialView", typeof(Level1TutorialView));
            try
            {
                var tutorialView = hostGo.GetComponent<Level1TutorialView>();

                // Act 1: Activate Step 1 on Level 1 SquadPrep
                tutorialView.StartForLevel1(session, battleView, hudView: null, battleCamera: cam);

                Transform overlayTf = canvasGo.transform.Find("Level1TutorialOverlay");
                Assert.That(overlayTf, Is.Not.Null);
                Canvas overlayCanvas = overlayTf.GetComponent<Canvas>();
                Transform scrimTf = overlayTf.Find("TutorialDimScrim");
                Transform opaqueBackingTf = overlayTf.Find("TutorialCard/CardOpaqueBacking");
                Transform bodyTf = overlayTf.Find("TutorialCard/BodyText");
                Transform handTf = overlayTf.Find("HandPointer");
                Transform ringTf = overlayTf.Find("TargetFocusRing");

                // Assert 1: Nested sorting Canvas, DimScrim, OpaqueCardBacking, Truncate wrapping & hand pointer visible
                Assert.That(overlayCanvas, Is.Not.Null);
                Assert.That(overlayCanvas.overrideSorting, Is.True);
                Assert.That(overlayCanvas.sortingOrder, Is.GreaterThanOrEqualTo(50));
                Assert.That(scrimTf, Is.Not.Null);
                Assert.That(scrimTf.GetComponent<UnityEngine.UI.Image>().raycastTarget, Is.False);
                Assert.That(opaqueBackingTf, Is.Not.Null);
                Assert.That(opaqueBackingTf.GetComponent<UnityEngine.UI.Image>().color.a, Is.EqualTo(1f).Within(0.001f));
                Assert.That(bodyTf.GetComponent<UnityEngine.UI.Text>().verticalOverflow, Is.EqualTo(VerticalWrapMode.Truncate));

                Assert.That(tutorialView.IsActive, Is.True);
                Assert.That(tutorialView.CurrentStepIndex, Is.EqualTo(0));
                Assert.That(tutorialView.IsDeploymentPointerDismissed, Is.False);
                Assert.That(tutorialView.ShouldShowCurrentStepTargetPointer(), Is.True);
                Assert.That(handTf.gameObject.activeSelf, Is.True);
                Assert.That(ringTf.gameObject.activeSelf, Is.True);

                // Act 2: Player clicks a friendly unit for the first time
                tutorialView.NotifyDeploymentUnitSelected();

                // Assert 2: Hand pointer & focus ring hide immediately, while Step 1 card remains until Start Battle
                Assert.That(tutorialView.IsDeploymentPointerDismissed, Is.True);
                Assert.That(tutorialView.ShouldShowCurrentStepTargetPointer(), Is.False);
                Assert.That(handTf.gameObject.activeSelf, Is.False);
                Assert.That(ringTf.gameObject.activeSelf, Is.False);
                Assert.That(tutorialView.IsActive, Is.True);
                Assert.That(tutorialView.CurrentStepIndex, Is.EqualTo(0));
                Assert.That(tutorialView.IsCurrentStepWaitingForDeploymentConfirm(), Is.True);
                Assert.That(tutorialView.TryAdvanceFromUserInteraction(), Is.False);

                // Act 3: Player clicks BẮT ĐẦU TRẬN [Enter] -> PlayerPhase starts -> Step 2 (First Move)
                tutorialView.NotifyPhaseChanged(TurnPhase.PlayerPhase);
                Assert.That(tutorialView.CurrentStepIndex, Is.EqualTo(1));
                Assert.That(tutorialView.IsCurrentStepWaitingForFirstMove(), Is.True);
                Assert.That(handTf.gameObject.activeSelf, Is.True);
                Assert.That(ringTf.gameObject.activeSelf, Is.True);

                // Act 4: First move triggers Step 3 (MP deduction highlight showing exact MP deducted)
                tutorialView.NotifyFirstPlayerUnitMoved("P01", 1, 2, 3);
                Assert.That(tutorialView.CurrentStepIndex, Is.EqualTo(2));
                Assert.That(bodyTf.GetComponent<UnityEngine.UI.Text>().text, Does.Contain("tốn 1 MP").And.Contain("2/3 MP"));
            }
            finally
            {
                battleView.ClearBoard();
                UnityEngine.Object.DestroyImmediate(hostGo);
                UnityEngine.Object.DestroyImmediate(battleViewGo);
                UnityEngine.Object.DestroyImmediate(camGo);
                UnityEngine.Object.DestroyImmediate(canvasGo);
            }
        }

        [Test]
        public void ResolveCornerDockedCardRect_InteractiveBoardStepsDockCompactlyAtRightCornerWithoutCoveringPlayerUnitsOrForwardHexes()
        {
            // Arrange (1920x1080 canvas centered at 0,0; left player units & forward reachable hexes + Top-Right CombatPreviewPanel)
            string streamingRoot = Application.streamingAssetsPath;
            BalanceConfig balance = new JsonBalanceLoader(streamingRoot).LoadBalanceConfig();
            LevelDefinition level1 = new JsonLevelLoader(streamingRoot).LoadLevel("level_01");
            var unitFactory = new UnitFactory(balance, new RuleEngine(balance));
            var session = new BattleSession(level1, balance, unitFactory.CreatePlayerTacticalSkills(), TurnPhase.SquadPrep);
            session.RegisterUnit(unitFactory.CreateUnit("P01", Faction.Player, UnitClass.Sword, level1.PlayerSpawnTiles[0]));
            List<TutorialStepSpec> steps = Level1TutorialView.BuildStepsForSession(session);

            var safeArea = Rect.MinMaxRect(-936f, -392f, 936f, 436f);
            var playerUnitAvoid = new Rect(-680f, -90f, 160f, 160f);
            var leftHandAvoid = new Rect(-800f, -60f, 96f, 96f);
            var forwardHexAvoid = new Rect(-500f, -240f, 640f, 480f);
            var combatPreviewRect = Rect.MinMaxRect(426f, 262f, 936f, 436f);
            var extras = new List<Rect> { forwardHexAvoid, combatPreviewRect };

            TutorialStepSpec[] interactiveSteps = { steps[0], steps[1] };

            // Act & Assert
            for (int i = 0; i < interactiveSteps.Length; i++)
            {
                Vector2 compactSize = Level1TutorialView.GetCardSizeForStep(interactiveSteps[i]);
                Rect result = Level1TutorialView.ResolveCornerDockedCardRect(
                    safeArea,
                    compactSize,
                    playerUnitAvoid,
                    leftHandAvoid,
                    extras);

                Assert.That(Level1TutorialView.IsInteractiveBoardStep(interactiveSteps[i]), Is.True);
                Assert.That(compactSize.x, Is.LessThanOrEqualTo(440f));
                Assert.That(result.xMax, Is.EqualTo(safeArea.xMax).Within(0.5f));
                Assert.That(result.yMin, Is.EqualTo(safeArea.yMin).Within(0.5f));
                Assert.That(result.Overlaps(playerUnitAvoid), Is.False, $"Step {i} card must not cover player unit.");
                Assert.That(result.Overlaps(leftHandAvoid), Is.False, $"Step {i} card must not cover hand pointer.");
                Assert.That(result.Overlaps(forwardHexAvoid), Is.False, $"Step {i} card must not cover forward reachable hexes.");
                Assert.That(result.Overlaps(combatPreviewRect), Is.False, $"Step {i} card must not overlap CombatPreviewPanel.");
            }
        }

        [Test]
        public void InteractiveBoardSteps_DisableRaycastOnScrimAndCardBackground_KeepSkipClickable_AndAdvanceAfterFirstMove()
        {
            // Arrange
            string streamingRoot = Application.streamingAssetsPath;
            BalanceConfig balance = new JsonBalanceLoader(streamingRoot).LoadBalanceConfig();
            LevelDefinition level1 = new JsonLevelLoader(streamingRoot).LoadLevel("level_01");
            var unitFactory = new UnitFactory(balance, new RuleEngine(balance));
            var session = new BattleSession(level1, balance, unitFactory.CreatePlayerTacticalSkills(), TurnPhase.SquadPrep);
            session.RegisterUnit(unitFactory.CreateUnit("P01", Faction.Player, UnitClass.Sword, level1.PlayerSpawnTiles[0]));

            var canvasGo = new GameObject("TestInteractiveCanvas", typeof(RectTransform), typeof(Canvas));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvasGo.GetComponent<RectTransform>().sizeDelta = new Vector2(1920f, 1080f);
            var camGo = new GameObject("TestInteractiveCamera", typeof(Camera));
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7f;
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            canvas.worldCamera = cam;

            var battleViewGo = new GameObject("TestInteractiveBattleView", typeof(BattleView));
            var battleView = battleViewGo.GetComponent<BattleView>();
            battleView.BindSession(session);

            var hostGo = new GameObject("TestInteractiveTutorialHost", typeof(Level1TutorialView));
            try
            {
                var tutorialView = hostGo.GetComponent<Level1TutorialView>();

                // Act 1: Step 0 (Deployment)
                tutorialView.StartForLevel1(session, battleView, hudView: null, battleCamera: cam);
                Transform overlayTf = canvasGo.transform.Find("Level1TutorialOverlay");
                Transform cardTf = overlayTf.Find("TutorialCard");
                var scrimImg = overlayTf.Find("TutorialDimScrim").GetComponent<UnityEngine.UI.Image>();
                var cardBgImg = cardTf.GetComponent<UnityEngine.UI.Image>();
                var cardOpaqueImg = cardTf.Find("CardOpaqueBacking").GetComponent<UnityEngine.UI.Image>();
                var cardBorderImg = cardTf.Find("CardGoldBorder").GetComponent<UnityEngine.UI.Image>();
                var handImg = overlayTf.Find("HandPointer").GetComponent<UnityEngine.UI.Image>();
                var skipBtn = cardTf.Find("HeaderRow/BtnSkipTutorial").GetComponent<UnityEngine.UI.Button>();
                var nextBtnTf = cardTf.Find("FooterRow/BtnNextStep");
                RectTransform cardRt = cardTf.GetComponent<RectTransform>();

                // Assert 1: Step 0 compact + raycast-transparent except BtnSkipTutorial
                Assert.That(cardRt.sizeDelta.x, Is.EqualTo(436f).Within(0.5f));
                Assert.That(scrimImg.raycastTarget, Is.False);
                Assert.That(cardBgImg.raycastTarget, Is.False);
                Assert.That(cardOpaqueImg.raycastTarget, Is.False);
                Assert.That(cardBorderImg.raycastTarget, Is.False);
                Assert.That(handImg.raycastTarget, Is.False);
                Assert.That(skipBtn.targetGraphic.raycastTarget, Is.True);
                Assert.That(nextBtnTf.gameObject.activeSelf, Is.False);

                // Act 2: Enter PlayerPhase -> Step 1 (First Move) -> select unit -> execute move
                tutorialView.NotifyPhaseChanged(TurnPhase.PlayerPhase);
                Assert.That(tutorialView.CurrentStepIndex, Is.EqualTo(1));
                Assert.That(tutorialView.IsCurrentStepWaitingForFirstMove(), Is.True);
                Assert.That(cardRt.sizeDelta.x, Is.EqualTo(436f).Within(0.5f));
                Assert.That(scrimImg.raycastTarget, Is.False);
                Assert.That(cardBgImg.raycastTarget, Is.False);
                Assert.That(skipBtn.targetGraphic.raycastTarget, Is.True);

                tutorialView.NotifyFirstMoveUnitSelected();
                Assert.That(tutorialView.IsFirstMovePointerDismissed, Is.True);
                Assert.That(overlayTf.Find("HandPointer").gameObject.activeSelf, Is.False);
                Assert.That(overlayTf.Find("TargetFocusRing").gameObject.activeSelf, Is.False);

                // Complete move -> automatically reveals Step 2 (MP deduction info card with tap-to-continue enabled)
                tutorialView.NotifyFirstPlayerUnitMoved("P01", 1, 2, 3);
                Assert.That(tutorialView.CurrentStepIndex, Is.EqualTo(2));
                Assert.That(cardRt.sizeDelta.x, Is.EqualTo(590f).Within(0.5f));
                Assert.That(cardBgImg.raycastTarget, Is.True);
                Assert.That(nextBtnTf.gameObject.activeSelf, Is.True);
            }
            finally
            {
                battleView.ClearBoard();
                UnityEngine.Object.DestroyImmediate(hostGo);
                UnityEngine.Object.DestroyImmediate(battleViewGo);
                UnityEngine.Object.DestroyImmediate(camGo);
                UnityEngine.Object.DestroyImmediate(canvasGo);
            }
        }

        [Test]
        public void Skill1HealSubtitle_ReadsDynamicallyFromBalanceConfig_IncludingCustomOverride()
        {
            // Arrange
            BalanceConfig stdBalance = TestDataBuilder.CreateStandardBalance();
            var customSkills = new Dictionary<string, SkillConfig>(stdBalance.Skills, StringComparer.Ordinal)
            {
                ["HealSkill"] = new SkillConfig(
                    "HealSkill",
                    SkillType.Heal,
                    minRange: 0,
                    maxRange: 1,
                    cooldownTurns: 0,
                    maxUsesPerBattle: 1,
                    healAmount: 42)
            };
            var customBalance = new BalanceConfig(
                stdBalance.SchemaVersion,
                stdBalance.Combat,
                stdBalance.Scoring,
                stdBalance.Terrains,
                customSkills,
                stdBalance.Units,
                stdBalance.PlayerTacticalSkills);
            var customFactory = new UnitFactory(customBalance, new RuleEngine(customBalance));
            Unit customSword = customFactory.CreateUnit("P01", Faction.Player, UnitClass.Sword, new HexCoord(0, 0));

            // Act
            string defaultSubtitle = HudView.FormatHealSubtitle(stdBalance);
            string customSubtitle = HudView.FormatHealSubtitle(customBalance, customSword.Skills[0]);
            int nullConfigAmount = HudView.ResolveHealAmount(null);

            // Assert
            Assert.That(defaultSubtitle, Is.EqualTo("Hồi +25 HP"));
            Assert.That(customSubtitle, Is.EqualTo("Hồi +42 HP"));
            Assert.That(nullConfigAmount, Is.EqualTo(0));
        }

        [Test]
        public void SkillDetailTooltipModel_FormatsAllFivePlayerClassesAndTacticalSkillsDynamicallyFromConfig_AndReflectsCooldownState()
        {
            // Arrange
            BalanceConfig stdBalance = TestDataBuilder.CreateStandardBalance();
            BattleSession stdSession = TestDataBuilder.CreateEmptySession(stdBalance);
            var stdFactory = new UnitFactory(stdBalance, new RuleEngine(stdBalance));

            Unit sword = stdFactory.CreateUnit("P01", Faction.Player, UnitClass.Sword, new HexCoord(0, 0));
            Unit axe = stdFactory.CreateUnit("P02", Faction.Player, UnitClass.Axe, new HexCoord(0, 1));
            Unit lance = stdFactory.CreateUnit("P03", Faction.Player, UnitClass.Lance, new HexCoord(0, 2));
            Unit shield = stdFactory.CreateUnit("P04", Faction.Player, UnitClass.Shield, new HexCoord(1, 0));
            Unit archer = stdFactory.CreateUnit("P05", Faction.Player, UnitClass.Archer, new HexCoord(1, 1));
            lance.Skills[1].RestoreState(cooldown: 3, usesUsed: 0);

            var customSkills = new Dictionary<string, SkillConfig>(stdBalance.Skills, StringComparer.Ordinal)
            {
                ["BladeFocusSkill"] = new SkillConfig("BladeFocusSkill", SkillType.AttackBuff, 0, 0, 2, 0, attackBonusMultiplier: 0.50f, durationRounds: 1),
                ["WhirlwindSkill"] = new SkillConfig("WhirlwindSkill", SkillType.Whirlwind, 0, 0, 4, 0, damageMultiplier: 0.85f, triggersCounter: false, healPerTargetHit: 5),
                ["PiercingThrustSkill"] = new SkillConfig("PiercingThrustSkill", SkillType.PiercingThrust, 1, 2, 4, 0, damageMultiplier: 0.90f, lineLength: 2, triggersCounter: false, durationRounds: 1, movePointsPenalty: 2),
                ["GuardSkill"] = new SkillConfig("GuardSkill", SkillType.Guard, 0, 0, 5, 0, aoeRadius: 1, damageReduction: 1.00f, durationRounds: 0, blockHits: 2),
                ["RetreatShotSkill"] = new SkillConfig("RetreatShotSkill", SkillType.RetreatShot, 1, 2, 4, 0, damageMultiplier: 0.96f, retreatDistance: 3, triggersCounter: false)
            };
            var customBalance = new BalanceConfig(
                stdBalance.SchemaVersion,
                stdBalance.Combat,
                stdBalance.Scoring,
                stdBalance.Terrains,
                customSkills,
                stdBalance.Units,
                stdBalance.PlayerTacticalSkills);
            var customFactory = new UnitFactory(customBalance, new RuleEngine(customBalance));
            Unit customSword = customFactory.CreateUnit("C01", Faction.Player, UnitClass.Sword, new HexCoord(2, 0));
            Unit customAxe = customFactory.CreateUnit("C02", Faction.Player, UnitClass.Axe, new HexCoord(2, 1));
            Unit customLance = customFactory.CreateUnit("C03", Faction.Player, UnitClass.Lance, new HexCoord(2, 2));
            Unit customShield = customFactory.CreateUnit("C04", Faction.Player, UnitClass.Shield, new HexCoord(3, 0));
            Unit customArcher = customFactory.CreateUnit("C05", Faction.Player, UnitClass.Archer, new HexCoord(3, 1));

            // Act
            SkillDetailTooltipModel swordModel = HudView.BuildSkillDetailTooltipModel(sword.Skills[1], sword, stdBalance);
            SkillDetailTooltipModel axeModel = HudView.BuildSkillDetailTooltipModel(axe.Skills[1], axe, stdBalance);
            SkillDetailTooltipModel lanceModel = HudView.BuildSkillDetailTooltipModel(lance.Skills[1], lance, stdBalance);
            SkillDetailTooltipModel shieldModel = HudView.BuildSkillDetailTooltipModel(shield.Skills[1], shield, stdBalance);
            SkillDetailTooltipModel archerModel = HudView.BuildSkillDetailTooltipModel(archer.Skills[1], archer, stdBalance);
            SkillDetailTooltipModel stoneModel = HudView.BuildSkillDetailTooltipModel(stdSession.PlayerTacticalSkills[0], null, stdBalance);
            SkillDetailTooltipModel fireModel = HudView.BuildSkillDetailTooltipModel(stdSession.PlayerTacticalSkills[1], null, stdBalance);

            SkillDetailTooltipModel customSwordModel = HudView.BuildSkillDetailTooltipModel(customSword.Skills[1], customSword, customBalance);
            SkillDetailTooltipModel customAxeModel = HudView.BuildSkillDetailTooltipModel(customAxe.Skills[1], customAxe, customBalance);
            SkillDetailTooltipModel customLanceModel = HudView.BuildSkillDetailTooltipModel(customLance.Skills[1], customLance, customBalance);
            SkillDetailTooltipModel customShieldModel = HudView.BuildSkillDetailTooltipModel(customShield.Skills[1], customShield, customBalance);
            SkillDetailTooltipModel customArcherModel = HudView.BuildSkillDetailTooltipModel(customArcher.Skills[1], customArcher, customBalance);

            // Assert — Standard balance values (100% matching balance.json)
            Assert.That(swordModel.Title, Does.Contain("Kiếm sĩ"));
            Assert.That(swordModel.BodyRichText, Does.Contain("+35% ATK").And.Contain("3 lượt"));
            Assert.That(swordModel.StatusRichText, Does.Contain("Sẵn sàng"));

            Assert.That(axeModel.Title, Does.Contain("Rìu chiến"));
            Assert.That(axeModel.BodyRichText, Does.Contain("6 ô xung quanh").And.Contain("+2 HP").And.Contain("4 lượt"));
            Assert.That(axeModel.StatusRichText, Does.Contain("Sẵn sàng"));

            Assert.That(lanceModel.Title, Does.Contain("Thương binh"));
            Assert.That(lanceModel.BodyRichText, Does.Contain("2 ô liên tiếp").And.Contain("-1 MP").And.Contain("4 lượt"));
            Assert.That(lanceModel.StatusRichText, Does.Contain("Còn 3 lượt hồi"));

            Assert.That(shieldModel.Title, Does.Contain("Hiệp sĩ Khiên"));
            Assert.That(shieldModel.BodyRichText, Does.Contain("đỡ 1 đòn").And.Contain("quanh 1 ô").And.Contain("5 lượt"));
            Assert.That(shieldModel.StatusRichText, Does.Contain("Sẵn sàng"));

            Assert.That(archerModel.Title, Does.Contain("Cung thủ"));
            Assert.That(archerModel.BodyRichText, Does.Contain("nhảy lùi tối đa 2 ô").And.Contain("1–2 ô").And.Contain("1–3 ô trên Đồi").And.Contain("4 lượt"));
            Assert.That(archerModel.StatusRichText, Does.Contain("Sẵn sàng"));

            Assert.That(stoneModel.BodyRichText, Does.Contain("26").And.Contain("1–6 ô").And.Contain("5 lượt"));
            Assert.That(fireModel.BodyRichText, Does.Contain("21").And.Contain("1–7 ô").And.Contain("4 lượt"));

            // Assert — Custom config values reflect dynamically without hardcoded numbers
            Assert.That(customSwordModel.BodyRichText, Does.Contain("+50% ATK").And.Contain("2 lượt"));
            Assert.That(customAxeModel.BodyRichText, Does.Contain("+5 HP"));
            Assert.That(customLanceModel.BodyRichText, Does.Contain("-2 MP"));
            Assert.That(customShieldModel.BodyRichText, Does.Contain("đỡ 2 đòn"));
            Assert.That(customArcherModel.BodyRichText, Does.Contain("nhảy lùi tối đa 3 ô"));
        }

        [Test]
        public void SkillButtonRightClick_OpensTooltipWithoutTriggeringSkillOrClearingSelection_AndClosesOnRetoggleUnitSwitchTurnChangeOrCancel()
        {
            // Arrange
            BalanceConfig balance = TestDataBuilder.CreateStandardBalance();
            BattleSession session = TestDataBuilder.CreateEmptySession(balance);
            var factory = new UnitFactory(balance, new RuleEngine(balance));
            Unit sword = factory.CreateUnit("P01", Faction.Player, UnitClass.Sword, new HexCoord(0, 0));
            Unit axe = factory.CreateUnit("P02", Faction.Player, UnitClass.Axe, new HexCoord(0, 1));
            session.RegisterUnit(sword);
            session.RegisterUnit(axe);

            var canvasGo = new GameObject("TestSkillHudCanvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGo.GetComponent<RectTransform>().sizeDelta = new Vector2(1920f, 1080f);

            var battleHudGo = new GameObject("BattleHudPanel", typeof(RectTransform));
            battleHudGo.transform.SetParent(canvasGo.transform, worldPositionStays: false);
            RectTransform hudRt = battleHudGo.GetComponent<RectTransform>();
            hudRt.anchorMin = Vector2.zero;
            hudRt.anchorMax = Vector2.one;
            hudRt.offsetMin = Vector2.zero;
            hudRt.offsetMax = Vector2.zero;

            var bottomBarGo = new GameObject("BottomBar", typeof(RectTransform));
            bottomBarGo.transform.SetParent(battleHudGo.transform, worldPositionStays: false);
            RectTransform botRt = bottomBarGo.GetComponent<RectTransform>();
            botRt.anchorMin = new Vector2(0f, 0f);
            botRt.anchorMax = new Vector2(1f, 0f);
            botRt.pivot = new Vector2(0.5f, 0f);
            botRt.sizeDelta = new Vector2(0f, 132f);

            Button btnSkill1 = CreateTestSkillButton("BtnSkill1", bottomBarGo.transform, new Vector2(-100f, 66f));
            Button btnSkill2 = CreateTestSkillButton("BtnSkill2", bottomBarGo.transform, new Vector2(100f, 66f));

            var hudHostGo = new GameObject("TestHudViewHost");
            try
            {
                var hud = hudHostGo.AddComponent<HudView>();
                var so = new SerializedObject(hud);
                so.FindProperty("_battleHudPanel").objectReferenceValue = battleHudGo;
                so.FindProperty("_skill1Button").objectReferenceValue = btnSkill1;
                so.FindProperty("_skill2Button").objectReferenceValue = btnSkill2;
                so.ApplyModifiedPropertiesWithoutUndo();

                int skillActivationCount = 0;
                hud.OnSkillSlotClicked += _ => skillActivationCount++;
                hud.BindBalanceConfig(balance);
                hud.ShowBattleHud(session, "Màn 1");
                hud.ShowSelectedUnit(sword, TerrainType.Plain);

                Text healSubText = btnSkill1.transform.Find("SkillSubLabel")?.GetComponent<Text>();
                SkillButtonRightClickHandler rightClickHandler = btnSkill2.GetComponent<SkillButtonRightClickHandler>();
                Assert.That(healSubText, Is.Not.Null);
                Assert.That(healSubText.text, Is.EqualTo("Hồi +25 HP"));
                Assert.That(rightClickHandler, Is.Not.Null);

                // Act 1: Right-click Skill 2 -> opens Sword Skill 2 tooltip WITHOUT firing OnSkillSlotClicked
                rightClickHandler.OnPointerClick(new PointerEventData(null) { button = PointerEventData.InputButton.Right });

                // Assert 1
                Assert.That(skillActivationCount, Is.EqualTo(0));
                Assert.That(hud.IsSkillDetailTooltipOpen, Is.True);
                Assert.That(hud.ActiveSkillDetailTooltipBody, Does.Contain("+35% ATK"));
                Assert.That(hud.ActiveSkillDetailTooltipStatus, Does.Contain("Sẵn sàng"));

                // Act 2: Second right-click on Skill 2 toggles tooltip closed
                rightClickHandler.OnPointerClick(new PointerEventData(null) { button = PointerEventData.InputButton.Right });
                Assert.That(hud.IsSkillDetailTooltipOpen, Is.False);

                // Act 3: Reopen then dismiss via ConsumeSkillDetailTooltipOnCancel
                rightClickHandler.OnPointerClick(new PointerEventData(null) { button = PointerEventData.InputButton.Right });
                Assert.That(hud.IsSkillDetailTooltipOpen, Is.True);
                bool consumedCancel = hud.ConsumeSkillDetailTooltipOnCancel();
                Assert.That(consumedCancel, Is.True);
                Assert.That(hud.IsSkillDetailTooltipOpen, Is.False);

                // Act 4: Reopen then switch selected unit -> tooltip closes; right-clicking again shows Axe's Skill 2
                rightClickHandler.OnPointerClick(new PointerEventData(null) { button = PointerEventData.InputButton.Right });
                Assert.That(hud.IsSkillDetailTooltipOpen, Is.True);
                hud.ShowSelectedUnit(axe, TerrainType.Plain);
                Assert.That(hud.IsSkillDetailTooltipOpen, Is.False);

                rightClickHandler.OnPointerClick(new PointerEventData(null) { button = PointerEventData.InputButton.Right });
                Assert.That(hud.IsSkillDetailTooltipOpen, Is.True);
                Assert.That(hud.ActiveSkillDetailTooltipBody, Does.Contain("6 ô xung quanh").And.Contain("+2 HP"));

                // Act 5: Turn change closes tooltip
                hud.OnTurnChanged(2, TurnPhase.EnemyPhase);
                Assert.That(hud.IsSkillDetailTooltipOpen, Is.False);
                Assert.That(skillActivationCount, Is.EqualTo(0));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(hudHostGo);
                UnityEngine.Object.DestroyImmediate(canvasGo);
            }
        }

        [Test]
        public void ComputeSkillDetailTooltipAnchoredPosition_ClampsInsideViewportAboveButton()
        {
            // Arrange
            var containerBounds = Rect.MinMaxRect(-960f, -540f, 960f, 540f);
            var rightEdgeButton = Rect.MinMaxRect(780f, -526f, 958f, -422f);
            var normalButton = Rect.MinMaxRect(-80f, -526f, 98f, -422f);
            var tooltipSize = new Vector2(436f, 220f);

            // Hand calculation:
            // maxX = 960 - 16 - (436 / 2) = 726; rightEdgeButton.center.x = 869 -> clamped to 726.
            // y = -422 + 14 = -408; (-408 + 220 = -188) <= (540 - 104 = 436) -> stays -408.
            const float expectedClampedRightX = 726f;
            const float expectedNormalX = 9f;
            const float expectedY = -408f;

            // Act
            Vector2 clampedRightPos = HudView.ComputeSkillDetailTooltipAnchoredPosition(
                containerBounds,
                rightEdgeButton,
                tooltipSize,
                topBarSafeCut: 104f,
                edgePadding: 16f,
                gapAboveButton: 14f);
            Vector2 normalPos = HudView.ComputeSkillDetailTooltipAnchoredPosition(
                containerBounds,
                normalButton,
                tooltipSize,
                topBarSafeCut: 104f,
                edgePadding: 16f,
                gapAboveButton: 14f);

            // Assert
            Assert.That(clampedRightPos.x, Is.EqualTo(expectedClampedRightX).Within(0.01f));
            Assert.That(clampedRightPos.y, Is.EqualTo(expectedY).Within(0.01f));
            Assert.That(normalPos.x, Is.EqualTo(expectedNormalX).Within(0.01f));
            Assert.That(normalPos.y, Is.EqualTo(expectedY).Within(0.01f));
        }

        private static Button CreateTestSkillButton(string name, Transform parent, Vector2 anchoredPos)
        {
            var btnGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(parent, worldPositionStays: false);
            RectTransform rt = btnGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(178f, 104f);

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelGo.transform.SetParent(btnGo.transform, worldPositionStays: false);
            Text label = labelGo.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.text = name;

            return btnGo.GetComponent<Button>();
        }
    }
}
