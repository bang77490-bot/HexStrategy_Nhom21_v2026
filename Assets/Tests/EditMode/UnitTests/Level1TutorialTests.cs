using System;
using System.Collections.Generic;
using HexStrategy.App.View;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Patterns;
using HexStrategy.Core.Rules;
using HexStrategy.Data;
using NUnit.Framework;
using UnityEngine;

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
        public void BuildStepsForSession_Level1ContainsAllSevenRequiredTopicsIncludingMpMechanicAndZeroForbiddenTerms()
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
            List<TutorialStepSpec> steps = Level1TutorialView.BuildStepsForSession(session);
            HudView.HelpSectionSpec[] helpCards = HudView.GetHelpSectionSpecs();

            // Assert — 7 steps (including dedicated MP-proportional ATK step + updated Axe/Lance Skill 2)
            Assert.That(steps.Count, Is.EqualTo(7));
            Assert.That(steps[0].StepId, Is.EqualTo("deployment"));
            Assert.That(steps[0].TargetKind, Is.EqualTo(TutorialTargetKind.PlayerUnit));

            Assert.That(steps[1].StepId, Is.EqualTo("mp_attack_mechanic"));
            Assert.That(steps[1].TargetKind, Is.EqualTo(TutorialTargetKind.PlayerUnit));
            Assert.That(steps[1].Title, Does.Contain("SỨC TẤN CÔNG"));
            Assert.That(steps[1].BodyRichText, Does.Contain("MP").And.Contain("+8% ATK").And.Contain("sát thương càng cao"));

            Assert.That(steps[2].TargetKind, Is.EqualTo(TutorialTargetKind.TerrainHex));
            Assert.That(steps[2].TerrainType, Is.EqualTo(TerrainType.Hill));
            Assert.That(steps[2].TargetHex.HasValue, Is.True);
            Assert.That(session.Grid.GetTile(steps[2].TargetHex.Value).TerrainType, Is.EqualTo(TerrainType.Hill));
            Assert.That(steps[2].BodyRichText, Does.Contain("Archer").And.Contain("+1 tầm bắn"));

            Assert.That(steps[3].TerrainType, Is.EqualTo(TerrainType.Forest));
            Assert.That(steps[3].TargetHex.HasValue, Is.True);
            Assert.That(session.Grid.GetTile(steps[3].TargetHex.Value).TerrainType, Is.EqualTo(TerrainType.Forest));
            Assert.That(steps[3].BodyRichText, Does.Contain("+3 DEF"));

            Assert.That(steps[4].TerrainType, Is.EqualTo(TerrainType.Obstacle));
            Assert.That(steps[4].TargetHex.HasValue, Is.True);
            Assert.That(session.Grid.GetTile(steps[4].TargetHex.Value).TerrainType, Is.EqualTo(TerrainType.Obstacle));
            Assert.That(steps[4].BodyRichText, Does.Contain("không thể đi qua"));

            Assert.That(steps[5].TargetKind, Is.EqualTo(TutorialTargetKind.UnitSkillButtons));
            Assert.That(steps[5].BodyRichText, Does.Contain("1 lần/trận").And.Contain("+2 HP").And.Contain("trừ 1 MP"));

            Assert.That(steps[6].TargetKind, Is.EqualTo(TutorialTargetKind.PlayerTacticalSkillButtons));
            Assert.That(steps[6].BodyRichText, Does.Contain("Pháo Bắn Đá").And.Contain("Mưa Tên Lửa"));

            for (int i = 0; i < steps.Count; i++)
            {
                string combined = $"{steps[i].Title} {steps[i].BodyRichText}";
                Assert.That(combined, Does.Not.Contain("Berserker").IgnoreCase);
                Assert.That(combined, Does.Not.Contain("tiền tệ").IgnoreCase);
            }

            Assert.That(helpCards.Length, Is.EqualTo(4));
            Assert.That(helpCards[0].BodyRichText, Does.Contain("+8%"));
            Assert.That(helpCards[1].BodyRichText, Does.Contain("+2 HP").And.Contain("-1 MP"));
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
    }
}
