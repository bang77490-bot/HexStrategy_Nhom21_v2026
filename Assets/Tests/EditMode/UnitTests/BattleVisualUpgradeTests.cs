using System;
using HexStrategy.App.View;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Patterns;
using HexStrategy.Core.Rules;
using HexStrategy.Tests.EditMode.Fakes;
using NUnit.Framework;
using UnityEngine;

namespace HexStrategy.Tests.EditMode.UnitTests
{
    [TestFixture]
    public sealed class BattleVisualUpgradeTests
    {
        [Test]
        public void GetWarriorSprite_GeneratesGroundedFactionColoredSilhouettesForAllClassesAndFactions()
        {
            // Arrange
            var factory = new ProceduralHexSpriteFactory();
            UnitClass[] classes = (UnitClass[])Enum.GetValues(typeof(UnitClass));
            Faction[] factions = { Faction.Player, Faction.Enemy };

            try
            {
                for (int c = 0; c < classes.Length; c++)
                {
                    UnitClass uc = classes[c];
                    for (int f = 0; f < factions.Length; f++)
                    {
                        Faction faction = factions[f];

                        // Act
                        Sprite sprite = factory.GetWarriorSprite(uc, faction);
                        Color[] pixels = ProceduralHexSpriteFactory.GenerateWarriorPixels(uc, faction, out int w, out int h);

                        // Assert
                        int expectedSize = uc == UnitClass.Boss ? 160 : 128;
                        Assert.That(sprite, Is.Not.Null);
                        Assert.That(w, Is.EqualTo(expectedSize));
                        Assert.That(h, Is.EqualTo(expectedSize));
                        Assert.That(sprite.pivot.x, Is.EqualTo(w * 0.5f).Within(0.01f), $"Pivot X should be centered for {uc}/{faction}.");
                        Assert.That(sprite.pivot.y, Is.EqualTo(0f).Within(0.01f), $"Pivot Y must lock to bottom ground for {uc}/{faction}.");
                        Assert.That(pixels[0].a, Is.EqualTo(0f).Within(0.01f), $"Bottom-left texture corner must remain clear for {uc}/{faction}.");

                        // Verify opaque grounded boot pixels exist near bottom baseline (y in [1..12])
                        int groundedOpaqueCount = 0;
                        for (int y = 1; y <= 12; y++)
                        {
                            for (int x = 0; x < w; x++)
                            {
                                if (pixels[y * w + x].a > 0.75f)
                                {
                                    groundedOpaqueCount++;
                                }
                            }
                        }

                        Assert.That(groundedOpaqueCount, Is.GreaterThan(10), $"Feet should touch ground baseline for {uc}/{faction}.");

                        // Verify distinct Royal Blue (Player) vs War Red (Enemy) heraldry on warrior classes
                        if (uc != UnitClass.Boss)
                        {
                            int royalBlueCount = 0;
                            int warCrimsonCount = 0;
                            for (int i = 0; i < pixels.Length; i++)
                            {
                                Color px = pixels[i];
                                if (px.a < 0.8f)
                                {
                                    continue;
                                }

                                if (px.b > px.r + 0.18f && px.b > 0.35f)
                                {
                                    royalBlueCount++;
                                }
                                else if (px.r > px.b + 0.25f && px.r > px.g + 0.20f && px.r > 0.35f)
                                {
                                    warCrimsonCount++;
                                }
                            }

                            if (faction == Faction.Player)
                            {
                                Assert.That(royalBlueCount, Is.GreaterThanOrEqualTo(1200), $"Player {uc} should display prominent royal blue heraldry.");
                                Assert.That(royalBlueCount, Is.GreaterThan(warCrimsonCount * 4), $"Player {uc} should clearly read as royal blue.");
                            }
                            else
                            {
                                Assert.That(warCrimsonCount, Is.GreaterThanOrEqualTo(1000), $"Enemy {uc} should display prominent war banner red.");
                                Assert.That(warCrimsonCount, Is.GreaterThan(royalBlueCount * 4), $"Enemy {uc} should clearly read as war banner red.");
                            }
                        }
                    }
                }
            }
            finally
            {
                factory.Dispose();
            }
        }

        [Test]
        public void GetTerrainAndCombatVfxSprites_GenerateCleanlyAndDisposeWithoutErrors()
        {
            // Arrange
            var factory = new ProceduralHexSpriteFactory();

            try
            {
                // Act & Assert: Tile & multi-variant terrain sprites
                Assert.That(factory.GetHexFillSprite(), Is.Not.Null);
                Assert.That(factory.GetHexBorderSprite(), Is.Not.Null);
                Assert.That(factory.GetHexHighlightSprite(), Is.Not.Null);
                Assert.That(factory.GetDefenseFlagSprite(), Is.Not.Null);

                TerrainType[] terrains = (TerrainType[])Enum.GetValues(typeof(TerrainType));
                for (int t = 0; t < terrains.Length; t++)
                {
                    for (int v = 0; v < ProceduralHexSpriteFactory.TerrainVariantCount; v++)
                    {
                        Sprite terrainSprite = factory.GetTerrainFeatureSprite(terrains[t], v);
                        Assert.That(terrainSprite, Is.Not.Null, $"Missing terrain sprite {terrains[t]} variant {v}");
                    }
                }

                // Act & Assert: All upgraded combat & skill VFX sprites
                Assert.That(factory.GetUnitShadowSprite(), Is.Not.Null);
                Assert.That(factory.GetFootRingSprite(), Is.Not.Null);
                Assert.That(factory.GetDustPuffSprite(), Is.Not.Null);
                Assert.That(factory.GetSparkSprite(), Is.Not.Null);
                Assert.That(factory.GetArrowSprite(), Is.Not.Null);
                Assert.That(factory.GetFireArrowSprite(), Is.Not.Null);
                Assert.That(factory.GetSiegeBoulderSprite(), Is.Not.Null);
                Assert.That(factory.GetLanceThrustSprite(), Is.Not.Null);
                Assert.That(factory.GetShieldCrestSprite(), Is.Not.Null);
                Assert.That(factory.GetShockwaveCrackSprite(), Is.Not.Null);
                Assert.That(factory.GetSlowShackleRingSprite(), Is.Not.Null);
                Assert.That(factory.GetFlamePlumeSprite(), Is.Not.Null);
            }
            finally
            {
                factory.Dispose();
            }
        }

        [Test]
        public void BattleView_BindSession_AnchorsGroundLockedUnitsInHexBoundsAndOrdersSortingByRow()
        {
            // Arrange
            BalanceConfig balance = TestDataBuilder.CreateStandardBalance();
            BattleSession session = TestDataBuilder.CreateEmptySession(balance, width: 9, height: 7);
            var unitFactory = new UnitFactory(balance, new RuleEngine(balance));
            Unit northUnit = unitFactory.CreateUnit("P_NORTH", Faction.Player, UnitClass.Sword, HexCoord.FromOddR(2, 1));
            Unit southUnit = unitFactory.CreateUnit("E_SOUTH", Faction.Enemy, UnitClass.Axe, HexCoord.FromOddR(2, 4), aiType: AIType.Aggressive);
            session.RegisterUnit(northUnit);
            session.RegisterUnit(southUnit);

            var camGo = new GameObject("TestCam", typeof(Camera));
            Camera cam = camGo.GetComponent<Camera>();
            camGo.transform.position = new Vector3(0f, 0f, -10f);

            var viewGo = new GameObject("TestBattleView", typeof(BattleView));
            BattleView view = viewGo.GetComponent<BattleView>();

            try
            {
                // Act
                view.BindCamera(cam);
                view.BindSession(session);

                Transform boardRoot = viewGo.transform.Find("HexBoardRoot");
                Assert.That(boardRoot, Is.Not.Null);

                Transform northTf = boardRoot.Find("Units/Unit_P_NORTH_Sword");
                Transform southTf = boardRoot.Find("Units/Unit_E_SOUTH_Axe");
                Assert.That(northTf, Is.Not.Null);
                Assert.That(southTf, Is.Not.Null);

                Transform northPivot = northTf.Find("VisualAnchor/BodyPivot");
                Transform northBody = northPivot != null ? northPivot.Find("Body") : null;
                Transform southBody = southTf.Find("VisualAnchor/BodyPivot/Body");
                Transform northShadow = northTf.Find("VisualAnchor/GroundShadow");
                Transform northPedestal = northTf.Find("VisualAnchor/FactionPedestal");
                Transform northHpBg = northTf.Find("HpBarBg");

                Assert.That(northPivot, Is.Not.Null);
                Assert.That(northBody, Is.Not.Null);
                Assert.That(southBody, Is.Not.Null);
                Assert.That(northShadow, Is.Not.Null);
                Assert.That(northPedestal, Is.Not.Null);
                Assert.That(northHpBg, Is.Not.Null);

                // Ground-locked feet below hex center & crisp hex-bounded dimensions
                Assert.That(northPivot.localPosition.y, Is.LessThan(0f));
                Assert.That(northHpBg.localScale.x, Is.LessThanOrEqualTo(1.0f));

                SpriteRenderer northBodySr = northBody.GetComponent<SpriteRenderer>();
                SpriteRenderer southBodySr = southBody.GetComponent<SpriteRenderer>();
                Assert.That(northBodySr.bounds.size.x, Is.LessThanOrEqualTo(1.74f));
                Assert.That(northBodySr.bounds.size.y, Is.LessThanOrEqualTo(1.65f));

                // Southern unit renders cleanly in front of northern unit
                Assert.That(southBodySr.sortingOrder, Is.GreaterThan(northBodySr.sortingOrder));

                // Clean board teardown leaves zero lingering board objects or camera drift
                view.ClearBoard();
                Assert.That(viewGo.transform.Find("HexBoardRoot"), Is.Null);
                Assert.That(camGo.transform.position, Is.EqualTo(new Vector3(0f, 0f, -10f)));
            }
            finally
            {
                view.ClearBoard();
                UnityEngine.Object.DestroyImmediate(viewGo);
                UnityEngine.Object.DestroyImmediate(camGo);
            }
        }

        [Test]
        public void BattleView_ArmoredMotionProfiles_EnforceHeavySlowBreathingAndWeightedMarchAndAttackCurves()
        {
            // Arrange
            BattleView.IdleBreathingProfile bossIdle = BattleView.GetIdleBreathingProfile(UnitClass.Boss);
            BattleView.IdleBreathingProfile shieldIdle = BattleView.GetIdleBreathingProfile(UnitClass.Shield);
            BattleView.IdleBreathingProfile swordIdle = BattleView.GetIdleBreathingProfile(UnitClass.Sword);
            BattleView.IdleBreathingProfile archerIdle = BattleView.GetIdleBreathingProfile(UnitClass.Archer);

            // Act — Sample heavy breath exhale rest/peak, weighted march stride/plant, and 3-phase attack curve
            float exhaleRest = BattleView.EvaluateArmoredBreathCurve(0.04f);
            float inhalePeak = BattleView.EvaluateArmoredBreathCurve(0.56f);

            BattleView.MarchStepSample shieldPeakLift = BattleView.EvaluateMarchStep(0.48f, UnitClass.Shield, isRetreatHop: false);
            BattleView.MarchStepSample shieldTouchdown = BattleView.EvaluateMarchStep(0.92f, UnitClass.Shield, isRetreatHop: false);
            float bossStepMult = BattleView.GetMoveStepDurationMultiplier(UnitClass.Boss);
            float shieldStepMult = BattleView.GetMoveStepDurationMultiplier(UnitClass.Shield);
            float swordStepMult = BattleView.GetMoveStepDurationMultiplier(UnitClass.Sword);
            float archerStepMult = BattleView.GetMoveStepDurationMultiplier(UnitClass.Archer);

            BattleView.WeightedAttackSample attackWindup = BattleView.EvaluateWeightedAttackCurve(0.18f);
            BattleView.WeightedAttackSample attackImpact = BattleView.EvaluateWeightedAttackCurve(0.54f);
            BattleView.WeightedAttackSample attackRecover = BattleView.EvaluateWeightedAttackCurve(1.00f);

            // Assert — Visible yet composed armored breathing cycles (1.15–1.75s) and restrained horizontal squash
            Assert.That(bossIdle.CycleSeconds, Is.InRange(1.55f, 1.85f));
            Assert.That(shieldIdle.CycleSeconds, Is.InRange(1.55f, 1.85f));
            Assert.That(swordIdle.CycleSeconds, Is.InRange(1.20f, 1.50f));
            Assert.That(archerIdle.CycleSeconds, Is.InRange(1.05f, 1.30f));
            Assert.Greater(bossIdle.CycleSeconds, swordIdle.CycleSeconds);
            Assert.Greater(shieldIdle.CycleSeconds, archerIdle.CycleSeconds);

            Assert.That(bossIdle.VerticalAmplitude, Is.LessThanOrEqualTo(0.040f));
            Assert.That(shieldIdle.VerticalAmplitude, Is.LessThanOrEqualTo(0.040f));
            Assert.That(swordIdle.VerticalAmplitude, Is.LessThanOrEqualTo(0.040f));
            Assert.That(archerIdle.VerticalAmplitude, Is.LessThanOrEqualTo(0.040f));
            Assert.That(archerIdle.HorizontalAmplitude, Is.LessThanOrEqualTo(0.010f));
            Assert.That(archerIdle.SwayDegrees, Is.LessThanOrEqualTo(1.2f));
            Assert.Greater(archerIdle.VerticalAmplitude, bossIdle.VerticalAmplitude);

            Assert.AreEqual(-1f, exhaleRest, 0.001f);
            Assert.AreEqual(1f, inhalePeak, 0.001f);

            // Assert — Weighted march stride: low lift, 2-4.2 deg lean, boot plant dust phase, heavier classes slower cadence
            Assert.Greater(bossStepMult, shieldStepMult);
            Assert.Greater(shieldStepMult, swordStepMult);
            Assert.Greater(swordStepMult, archerStepMult);
            Assert.That(shieldPeakLift.LiftHeight, Is.LessThanOrEqualTo(0.070f));
            Assert.That(shieldPeakLift.ForwardLeanDeg, Is.InRange(2.0f, 4.2f));
            Assert.IsFalse(shieldPeakLift.IsBootPlantPhase);
            Assert.AreEqual(0f, shieldTouchdown.LiftHeight, 0.001f);
            Assert.IsTrue(shieldTouchdown.IsBootPlantPhase);

            // Assert — Weighted 3-phase attack (wind-up pullback -> decisive impact -> clean recovery)
            Assert.Less(attackWindup.ForwardProgress, 0f);
            Assert.AreEqual(1f, attackImpact.ForwardProgress, 0.01f);
            Assert.AreEqual(0f, attackRecover.ForwardProgress, 0.001f);
            Assert.AreEqual(1f, attackRecover.ScaleX, 0.001f);
            Assert.AreEqual(1f, attackRecover.ScaleY, 0.001f);
        }
    }
}
