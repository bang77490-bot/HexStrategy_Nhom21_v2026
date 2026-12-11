using System.Collections.Generic;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Interfaces;
using HexStrategy.Core.Patterns;
using HexStrategy.Core.Rules;
using HexStrategy.Tests.EditMode.Fakes;
using NUnit.Framework;

namespace HexStrategy.Tests.EditMode.UnitTests
{
    [TestFixture]
    public sealed class SkillTests
    {
        private BalanceConfig _balance;
        private RuleEngine _ruleEngine;
        private UnitFactory _factory;

        [SetUp]
        public void SetUp()
        {
            _balance = TestDataBuilder.CreateStandardBalance();
            _ruleEngine = new RuleEngine(_balance);
            _factory = new UnitFactory(_balance, _ruleEngine);
        }

        [TestCase(UnitClass.Sword)]
        [TestCase(UnitClass.Axe)]
        [TestCase(UnitClass.Lance)]
        [TestCase(UnitClass.Archer)]
        [TestCase(UnitClass.Shield)]
        [TestCase(UnitClass.Boss)]
        public void Skill1_HealSkill_AvailableToAll6Roles_AndStrictlyLimitedToOncePerBattle(UnitClass unitClass)
        {
            // Arrange
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance);
            Faction faction = unitClass == UnitClass.Boss ? Faction.Enemy : Faction.Player;
            AIType? ai = unitClass == UnitClass.Boss ? (AIType?)AIType.Boss : null;
            Unit unit = _factory.CreateUnit("U1", faction, unitClass, new HexCoord(2, 2), ai);
            session.RegisterUnit(unit);

            ISkill skill1 = unit.Skills[0];
            unit.TakeDamage(40);
            int hpBeforeHeal = unit.CurrentHp;

            // Act — First heal succeeds (+25 HP, clamped to MaxHp)
            SkillExecutionResult firstResult = skill1.Execute(session, unit, unit.Position);
            int hpAfterFirstHeal = unit.CurrentHp;

            // Advance several turns and wound unit again -> Skill 1 MUST remain exhausted!
            unit.TickTurnStart();
            unit.TickTurnStart();
            unit.TickTurnStart();
            unit.TakeDamage(20);
            bool canUseSecondTime = skill1.CanExecute(session, unit, unit.Position);

            // Assert
            Assert.AreEqual("HealSkill", skill1.SkillId);
            Assert.AreEqual(2, unit.Skills.Count);
            Assert.AreEqual(25, firstResult.HealAmount);
            Assert.AreEqual(hpBeforeHeal + 25, hpAfterFirstHeal);
            Assert.AreEqual(1, skill1.MaxUsesPerBattle);
            Assert.AreEqual(1, skill1.UsesUsed);
            Assert.AreEqual(0, skill1.RemainingUses);
            Assert.IsTrue(skill1.IsExhausted);
            Assert.IsFalse(skill1.IsReady);
            Assert.IsFalse(canUseSecondTime);
            Assert.Throws<InvalidMoveException>(() => skill1.Execute(session, unit, unit.Position));
        }

        [Test]
        public void AxeSkill2_WhirlwindSkill_DamagesAllAdjacentEnemiesIn6HexRingWithoutCounter()
        {
            // Arrange — Axe (Atk 30) at center (3,3), surrounded by 3 enemies on adjacent hexes,
            // 1 ally on an adjacent hex (must NOT be hit), and 1 enemy at distance 2 (must NOT be hit).
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance);
            Unit axe = _factory.CreateUnit("P1", Faction.Player, UnitClass.Axe, new HexCoord(3, 3));
            Unit ally = _factory.CreateUnit("P2", Faction.Player, UnitClass.Sword, new HexCoord(2, 3));
            Unit eLance = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Lance, new HexCoord(4, 3), AIType.Aggressive);
            Unit eSword = _factory.CreateUnit("E2", Faction.Enemy, UnitClass.Sword, new HexCoord(4, 2), AIType.Aggressive);
            Unit eArcher = _factory.CreateUnit("E3", Faction.Enemy, UnitClass.Archer, new HexCoord(3, 4), AIType.Aggressive);
            Unit eFar = _factory.CreateUnit("E4", Faction.Enemy, UnitClass.Axe, new HexCoord(5, 3), AIType.Aggressive);
            session.RegisterUnit(axe);
            session.RegisterUnit(ally);
            session.RegisterUnit(eLance);
            session.RegisterUnit(eSword);
            session.RegisterUnit(eArcher);
            session.RegisterUnit(eFar);

            ISkill whirlwind = axe.GetSkillById("WhirlwindSkill");

            // Hand calculations (Whirlwind multiplier = 0.85, Axe Atk = 28, 2 MP -> +16%):
            // Base = 28 * 0.85 = 23.8
            // vs Lance (Adv 1.25, Def 9): floor(23.8 * 1.25 * 1.16) - 9 = floor(34.51) - 9 = 34 - 9 = 25
            // vs Sword (Disadv 0.80, Def 8): floor(23.8 * 0.80 * 1.16) - 8 = floor(22.0864) - 8 = 22 - 8 = 14
            // vs Archer (Neutral 1.00, Def 4): floor(23.8 * 1.00 * 1.16) - 4 = floor(27.608) - 4 = 27 - 4 = 23
            // Total = 25 + 14 + 23 = 62
            const int expectedLanceDmg = 25;
            const int expectedSwordDmg = 14;
            const int expectedArcherDmg = 23;
            const int expectedTotalDmg = 62;

            // Act
            SkillPreview preview = whirlwind.PreviewEffect(session, axe, axe.Position, axe.Position);
            SkillExecutionResult result = whirlwind.Execute(session, axe, axe.Position);

            // Assert
            Assert.IsTrue(whirlwind.EndsCasterTurn);
            Assert.AreEqual(3, preview.AffectedTargetsCount);
            Assert.AreEqual(expectedTotalDmg, preview.EstimatedDamage);
            Assert.AreEqual(0, preview.EstimatedHeal); // Full HP (115/115) -> clamped to 0 actual heal
            Assert.AreEqual(3, result.Hits.Count);
            Assert.AreEqual(expectedTotalDmg, result.SkillDamage);
            Assert.AreEqual(110 - expectedLanceDmg, eLance.CurrentHp);
            Assert.AreEqual(105 - expectedSwordDmg, eSword.CurrentHp);
            Assert.AreEqual(80 - expectedArcherDmg, eArcher.CurrentHp);
            Assert.AreEqual(105, ally.CurrentHp);
            Assert.AreEqual(115, eFar.CurrentHp);
            Assert.AreEqual(115, axe.CurrentHp);
            Assert.AreEqual(4, whirlwind.CurrentCooldown);
        }

        [Test]
        public void AxeSkill2_WhirlwindSkill_Heals2HpPerEnemyHitAndClampsToMaxHp()
        {
            // Arrange Case A: Wounded Axe (-10 HP -> 105/115) hits 3 adjacent enemies -> heals +6 HP (111/115)
            BattleSession sessionA = TestDataBuilder.CreateEmptySession(_balance);
            Unit axeA = _factory.CreateUnit("P1", Faction.Player, UnitClass.Axe, new HexCoord(3, 3));
            axeA.TakeDamage(10); // 115 -> 105 HP
            sessionA.RegisterUnit(axeA);
            sessionA.RegisterUnit(_factory.CreateUnit("E1", Faction.Enemy, UnitClass.Lance, new HexCoord(4, 3), AIType.Aggressive));
            sessionA.RegisterUnit(_factory.CreateUnit("E2", Faction.Enemy, UnitClass.Sword, new HexCoord(4, 2), AIType.Aggressive));
            sessionA.RegisterUnit(_factory.CreateUnit("E3", Faction.Enemy, UnitClass.Archer, new HexCoord(3, 4), AIType.Aggressive));

            // Arrange Case B: Slightly wounded Axe (-3 HP -> 112/115) hits 3 adjacent enemies -> clamped at MaxHp 115 (+3 actual HP)
            BattleSession sessionB = TestDataBuilder.CreateEmptySession(_balance);
            Unit axeB = _factory.CreateUnit("P1", Faction.Player, UnitClass.Axe, new HexCoord(3, 3));
            axeB.TakeDamage(3); // 115 -> 112 HP
            sessionB.RegisterUnit(axeB);
            sessionB.RegisterUnit(_factory.CreateUnit("E1", Faction.Enemy, UnitClass.Lance, new HexCoord(4, 3), AIType.Aggressive));
            sessionB.RegisterUnit(_factory.CreateUnit("E2", Faction.Enemy, UnitClass.Sword, new HexCoord(4, 2), AIType.Aggressive));
            sessionB.RegisterUnit(_factory.CreateUnit("E3", Faction.Enemy, UnitClass.Archer, new HexCoord(3, 4), AIType.Aggressive));

            // Act
            ISkill whirlwindA = axeA.GetSkillById("WhirlwindSkill");
            ISkill whirlwindB = axeB.GetSkillById("WhirlwindSkill");
            SkillPreview previewA = whirlwindA.PreviewEffect(sessionA, axeA, axeA.Position, axeA.Position);
            SkillPreview previewB = whirlwindB.PreviewEffect(sessionB, axeB, axeB.Position, axeB.Position);
            SkillExecutionResult resA = whirlwindA.Execute(sessionA, axeA, axeA.Position);
            SkillExecutionResult resB = whirlwindB.Execute(sessionB, axeB, axeB.Position);

            // Assert
            Assert.AreEqual(6, previewA.EstimatedHeal);
            Assert.AreEqual(6, resA.HealAmount);
            Assert.AreEqual(111, axeA.CurrentHp);

            Assert.AreEqual(3, previewB.EstimatedHeal);
            Assert.AreEqual(3, resB.HealAmount);
            Assert.AreEqual(115, axeB.CurrentHp);
        }

        [Test]
        public void LanceSkill2_PiercingThrustSkill_Pierces2HexRayAndStopsAtObstacle()
        {
            // Arrange — Lance (Atk 27) at (2,3).
            // East ray: E1 (Sword) at (3,3) [step 1] and E2 (Archer) at (4,3) [step 2] -> BOTH hit!
            // West ray: Obstacle at (1,3) [step 1] and E3 (Sword) at (0,3) [step 2] -> BLOCKED by Obstacle!
            var specials = new[] { new SpecialTileDefinition(new HexCoord(1, 3), TerrainType.Obstacle) };
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance, specialTiles: specials);
            Unit lance = _factory.CreateUnit("P1", Faction.Player, UnitClass.Lance, new HexCoord(2, 3));
            Unit e1 = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Sword, new HexCoord(3, 3), AIType.Aggressive);
            Unit e2 = _factory.CreateUnit("E2", Faction.Enemy, UnitClass.Archer, new HexCoord(4, 3), AIType.Aggressive);
            Unit eBehindWall = _factory.CreateUnit("E3", Faction.Enemy, UnitClass.Sword, new HexCoord(0, 3), AIType.Aggressive);
            session.RegisterUnit(lance);
            session.RegisterUnit(e1);
            session.RegisterUnit(e2);
            session.RegisterUnit(eBehindWall);

            ISkill pierce = lance.GetSkillById("PiercingThrustSkill");

            // Hand calculations (PiercingThrust multiplier = 0.90, Lance Atk = 24, 3 MP -> +24%):
            // Base = 24 * 0.90 = 21.6
            // vs Sword (Adv 1.25, Def 8): floor(21.6 * 1.25 * 1.24) - 8 = floor(33.48) - 8 = 33 - 8 = 25
            // vs Archer (Neutral 1.00, Def 4): floor(21.6 * 1.00 * 1.24) - 4 = floor(26.784) - 4 = 26 - 4 = 22
            // Total = 47
            const int expectedSwordDmg = 25;
            const int expectedArcherDmg = 22;

            // Act
            bool canPierceThroughObstacle = pierce.CanExecute(session, lance, new HexCoord(0, 3));
            bool canTargetObstacleTile = pierce.CanExecute(session, lance, new HexCoord(1, 3));
            bool canTargetNonRay = pierce.CanExecute(session, lance, new HexCoord(3, 4));
            SkillPreview eastPreview = pierce.PreviewEffect(session, lance, lance.Position, new HexCoord(3, 3));
            SkillExecutionResult result = pierce.Execute(session, lance, new HexCoord(4, 3));

            // Assert
            Assert.IsFalse(canPierceThroughObstacle);
            Assert.IsFalse(canTargetObstacleTile);
            Assert.IsFalse(canTargetNonRay);
            Assert.AreEqual(2, eastPreview.AffectedTargetsCount);
            Assert.AreEqual(expectedSwordDmg + expectedArcherDmg, eastPreview.EstimatedDamage);
            Assert.AreEqual(1, eastPreview.AppliedMovePointsPenalty);
            Assert.AreEqual(2, result.Hits.Count);
            Assert.AreEqual(105 - expectedSwordDmg, e1.CurrentHp);
            Assert.AreEqual(80 - expectedArcherDmg, e2.CurrentHp);
            Assert.AreEqual(105, eBehindWall.CurrentHp);
            Assert.AreEqual(110, lance.CurrentHp);
            Assert.AreEqual(4, pierce.CurrentCooldown);

            // Both surviving hit targets receive pending -1 MP penalty for their next turn (blocked target does NOT); base MovePoints stays immutable
            Assert.AreEqual(1, e1.PendingMpPenalty);
            Assert.AreEqual(1, e2.PendingMpPenalty);
            Assert.AreEqual(0, eBehindWall.PendingMpPenalty);
            Assert.AreEqual(3, e1.MovePoints);
            Assert.AreEqual(3, e2.MovePoints);
        }

        [Test]
        public void LanceSkill2_PiercingThrustSkill_ReducesHitUnitMpBy1ForExactlyOneNextTurnAndPreservesBaseMaxMp()
        {
            // Arrange — Player Lance at (2,3) pierces Enemy Sword (3 MP) at (3,3) and Enemy Shield (2 MP) at (4,3)
            // PLUS Enemy Lance hits Player Sword (3 MP) to verify full 2-turn cycle via TurnManager
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance);
            Unit lance = _factory.CreateUnit("P1", Faction.Player, UnitClass.Lance, new HexCoord(2, 3));
            Unit enemySword = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Sword, new HexCoord(3, 3), AIType.Aggressive);
            Unit enemyShield = _factory.CreateUnit("E2", Faction.Enemy, UnitClass.Shield, new HexCoord(4, 3), AIType.Aggressive);
            session.RegisterUnit(lance);
            session.RegisterUnit(enemySword);
            session.RegisterUnit(enemyShield);

            // Act — Execute PiercingThrust, then tick enemy turns:
            // Turn 1 after hit -> RemainingMovePoints = MaxMP - 1, PendingMpPenalty reset to 0, MovePoints unchanged
            // Turn 2 after hit -> RemainingMovePoints = full MaxMP, MovePoints unchanged
            lance.GetSkillById("PiercingThrustSkill").Execute(session, lance, new HexCoord(3, 3));

            int swordMaxBeforeTick = enemySword.MovePoints;
            int swordRemainingBeforeTick = enemySword.RemainingMovePoints;
            int swordPendingBeforeTick = enemySword.PendingMpPenalty;

            // Enemy's NEXT turn starts -> penalty consumed (-1 MP) and immediately reset
            enemySword.TickTurnStart();
            enemyShield.TickTurnStart();
            int swordMaxNextTurn = enemySword.MovePoints;
            int swordMpNextTurn = enemySword.RemainingMovePoints;
            int swordPendingAfterFirstTick = enemySword.PendingMpPenalty;
            int shieldMaxNextTurn = enemyShield.MovePoints;
            int shieldMpNextTurn = enemyShield.RemainingMovePoints;

            // Enemy's turn AFTER that starts -> full base MovePoints restored
            enemySword.TickTurnStart();
            enemyShield.TickTurnStart();
            int swordMaxTurnAfter = enemySword.MovePoints;
            int swordMpTurnAfter = enemySword.RemainingMovePoints;
            int shieldMaxTurnAfter = enemyShield.MovePoints;
            int shieldMpTurnAfter = enemyShield.RemainingMovePoints;

            // Also verify Enemy Lance -> Player Sword across 2 full TurnManager rounds
            BattleSession tmSession = TestDataBuilder.CreateEmptySession(_balance);
            Unit playerSword = _factory.CreateUnit("P01", Faction.Player, UnitClass.Sword, new HexCoord(1, 2));
            Unit enemyLance = _factory.CreateUnit("E01", Faction.Enemy, UnitClass.Lance, new HexCoord(2, 2), AIType.Aggressive);
            tmSession.RegisterUnit(playerSword);
            tmSession.RegisterUnit(enemyLance);
            var passiveAI = new FakeAIStrategy();
            TurnManager tm = TestDataBuilder.CreateTurnManager(
                tmSession,
                _balance,
                _ruleEngine,
                aiOverride: new Dictionary<AIType, IAIStrategy>
                {
                    [AIType.Aggressive] = passiveAI,
                    [AIType.TriangleHunter] = passiveAI,
                    [AIType.Boss] = passiveAI
                });
            tm.StartBattle();
            enemyLance.GetSkillById("PiercingThrustSkill").Execute(tmSession, enemyLance, playerSword.Position);
            int pPendingBeforeEnd = playerSword.PendingMpPenalty;
            tm.EndPlayerTurn(); // Round 2 PlayerPhase starts -> consumes PendingMpPenalty (2/3 MP)
            int pMaxR2 = playerSword.MovePoints;
            int pRemR2 = playerSword.RemainingMovePoints;
            int pPendingR2 = playerSword.PendingMpPenalty;
            tm.EndPlayerTurn(); // Round 3 PlayerPhase starts -> full 3/3 MP restored
            int pMaxR3 = playerSword.MovePoints;
            int pRemR3 = playerSword.RemainingMovePoints;

            // Assert
            Assert.AreEqual(3, swordMaxBeforeTick);
            Assert.AreEqual(3, swordRemainingBeforeTick);
            Assert.AreEqual(1, swordPendingBeforeTick);

            Assert.AreEqual(3, swordMaxNextTurn);        // MaxMP NEVER altered
            Assert.AreEqual(2, swordMpNextTurn);         // 3 - 1 = 2 MP for this 1 turn
            Assert.AreEqual(0, swordPendingAfterFirstTick);
            Assert.AreEqual(2, shieldMaxNextTurn);
            Assert.AreEqual(1, shieldMpNextTurn);        // 2 - 1 = 1 MP for this 1 turn

            Assert.AreEqual(3, swordMaxTurnAfter);
            Assert.AreEqual(3, swordMpTurnAfter);        // Full 3 MP restored
            Assert.AreEqual(2, shieldMaxTurnAfter);
            Assert.AreEqual(2, shieldMpTurnAfter);       // Full 2 MP restored

            Assert.AreEqual(1, pPendingBeforeEnd);
            Assert.AreEqual(3, pMaxR2);
            Assert.AreEqual(2, pRemR2);
            Assert.AreEqual(0, pPendingR2);
            Assert.AreEqual(3, pMaxR3);
            Assert.AreEqual(3, pRemR3);
        }

        [Test]
        public void SwordSkill2_BladeFocusSkill_DoesNotEndTurn_BoostsSameTurnAttackBy35Percent_AndConsumesOnAttack()
        {
            // Arrange — Sword (Atk 23, 3 MP -> +24%) vs enemy Shield (135 HP, Def 14, neutral)
            // Normal damage: floor(23 * 1.24) - 14 = 28 - 14 = 14
            // Same-turn Buffed (+35% ATK): floor(23 * 1.24 * 1.35) - 14 = floor(38.502) - 14 = 38 - 14 = 24
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance);
            Unit sword = _factory.CreateUnit("P1", Faction.Player, UnitClass.Sword, new HexCoord(2, 2));
            Unit enemyShield = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Shield, new HexCoord(3, 2), AIType.Aggressive);
            session.RegisterUnit(sword);
            session.RegisterUnit(enemyShield);

            ISkill focus = sword.GetSkillById("BladeFocusSkill");
            const int expectedNormalDmg = 14;
            const int expectedBuffedDmg = 24;

            // Act — Preview before buff, activate BladeFocusSkill, immediately preview & attack in the SAME turn
            int dmgBefore = _ruleEngine.CalculateAttackPreview(session, sword, sword.Position, enemyShield).ExpectedDamage;
            focus.Execute(session, sword, sword.Position);
            bool hasActedAfterBuff = sword.HasActed;
            int dmgPreviewSameTurn = _ruleEngine.CalculateAttackPreview(session, sword, sword.Position, enemyShield).ExpectedDamage;
            CombatResolution sameTurnAttack = _ruleEngine.ResolveAttack(session, sword, enemyShield);
            int dmgAfterAttackConsumed = _ruleEngine.CalculateAttackPreview(session, sword, sword.Position, enemyShield).ExpectedDamage;

            // Assert — Sword did NOT lose its turn, dealt +35% boosted damage immediately, and buff was cleanly consumed!
            Assert.IsFalse(focus.EndsCasterTurn);
            Assert.IsFalse(hasActedAfterBuff);
            Assert.AreEqual(expectedNormalDmg, dmgBefore);
            Assert.AreEqual(expectedBuffedDmg, dmgPreviewSameTurn);
            Assert.AreEqual(expectedBuffedDmg, sameTurnAttack.PrimaryDamage);
            Assert.AreEqual(135 - expectedBuffedDmg, enemyShield.CurrentHp);
            Assert.AreEqual(0, sword.ActiveBuffs.Count);
            Assert.AreEqual(expectedNormalDmg, dmgAfterAttackConsumed);
            Assert.AreEqual(3, focus.CurrentCooldown);
        }

        [Test]
        public void ShieldSkill2_GuardSkill_GrantsOneHitBlockToSelfAndAdjacentAllies_ConsumedOnFirstHit()
        {
            // Arrange — Shield at (3,3), Ally1 (Sword) adjacent at (4,3) [dist 1], Ally2 (Archer) far at (1,3) [dist 2]
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance);
            Unit shield = _factory.CreateUnit("P1", Faction.Player, UnitClass.Shield, new HexCoord(3, 3));
            Unit adjacentAlly = _factory.CreateUnit("P2", Faction.Player, UnitClass.Sword, new HexCoord(4, 3));
            Unit farAlly = _factory.CreateUnit("P3", Faction.Player, UnitClass.Archer, new HexCoord(1, 3));
            Unit enemyAxe1 = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Axe, new HexCoord(3, 2), AIType.Aggressive);
            Unit enemyAxe2 = _factory.CreateUnit("E2", Faction.Enemy, UnitClass.Axe, new HexCoord(4, 2), AIType.Aggressive);
            Unit enemyAxe3 = _factory.CreateUnit("E3", Faction.Enemy, UnitClass.Axe, new HexCoord(1, 2), AIType.Aggressive);
            session.RegisterUnit(shield);
            session.RegisterUnit(adjacentAlly);
            session.RegisterUnit(farAlly);
            session.RegisterUnit(enemyAxe1);
            session.RegisterUnit(enemyAxe2);
            session.RegisterUnit(enemyAxe3);

            ISkill guard = shield.GetSkillById("GuardSkill");

            // Hand calculations (Enemy Axe 28 ATK, 2 MP -> +16%):
            // Protected Shield & Adjacent Ally: Hit #1 is completely blocked (0 damage) and immediately consumes the 1-hit block.
            // Hit #2 on Adjacent Sword (Def 8) by Enemy Axe (Disadv 0.80): floor(28 * 0.80 * 1.16) - 8 = floor(25.984) - 8 = 17
            // Unprotected Far Archer (Def 4) vs Enemy Axe (neutral): floor(28 * 1.16) - 4 = 32 - 4 = 28 damage on Hit #1
            // Hit #2 on Shield (Def 14) by Enemy Axe (neutral): floor(28 * 1.16) - 14 = 32 - 14 = 18 damage
            const int expectedFarAllyDamage = 28;
            const int expectedSecondHitAllyDamage = 17;
            const int expectedSecondHitShieldDamage = 18;

            // Act — Cast GuardSkill
            SkillPreview preview = guard.PreviewEffect(session, shield, shield.Position, shield.Position);
            guard.Execute(session, shield, shield.Position);

            // Hit #1 on adjacent ally -> blocked (0 dmg) & consumed immediately; Hit #2 in SAME turn -> full damage!
            CombatResolution allyHit1 = _ruleEngine.ResolveAttack(session, enemyAxe2, adjacentAlly);
            bool allyStillHasBlockAfterHit1 = adjacentAlly.HasDamageBlock();
            CombatResolution allyHit2 = _ruleEngine.ResolveAttack(session, enemyAxe2, adjacentAlly);

            // Far ally at dist 2 is outside the 6-adjacent-hex ring -> takes full damage on Hit #1
            CombatResolution farAllyHit1 = _ruleEngine.ResolveAttack(session, enemyAxe3, farAlly);

            // Unused 1-hit block on Shield persists across turn start until actually hit, while CD ticks 5 -> 4
            shield.TickTurnStart();
            bool shieldStillHasBlockAfterTurnTick = shield.HasDamageBlock();
            CombatResolution shieldHit1 = _ruleEngine.ResolveAttack(session, enemyAxe1, shield);
            bool shieldHasBlockAfterHit1 = shield.HasDamageBlock();
            CombatResolution shieldHit2 = _ruleEngine.ResolveAttack(session, enemyAxe1, shield);

            // Assert
            Assert.IsTrue(preview.GrantsDamageImmunity);
            Assert.AreEqual(1, preview.GrantedBlockHits);
            Assert.AreEqual(2, preview.AffectedTargetsCount);

            Assert.AreEqual(0, allyHit1.PrimaryDamage);
            Assert.IsFalse(allyStillHasBlockAfterHit1);
            Assert.AreEqual(expectedSecondHitAllyDamage, allyHit2.PrimaryDamage);
            Assert.AreEqual(105 - expectedSecondHitAllyDamage, adjacentAlly.CurrentHp);

            Assert.AreEqual(expectedFarAllyDamage, farAllyHit1.PrimaryDamage);
            Assert.AreEqual(80 - expectedFarAllyDamage, farAlly.CurrentHp);

            Assert.IsTrue(shieldStillHasBlockAfterTurnTick);
            Assert.AreEqual(0, shieldHit1.PrimaryDamage);
            Assert.IsFalse(shieldHasBlockAfterHit1);
            Assert.AreEqual(0, shield.GetRemainingDamageBlocks());
            Assert.AreEqual(expectedSecondHitShieldDamage, shieldHit2.PrimaryDamage);
            Assert.AreEqual(135 - expectedSecondHitShieldDamage, shield.CurrentHp);
            Assert.AreEqual(4, guard.CurrentCooldown); // CD 5 -> 4 after 1 turn
        }

        [Test]
        public void ShieldSkill2_GuardSkill_BlocksFirstOffensiveSkillAndMeleeCounter_ThenExpires()
        {
            // Arrange — Player Shield at (3,3) protects adjacent Player Sword at (4,3).
            // Enemy Axe at (4,2) casts WhirlwindSkill (Hit #1 -> blocked to 0 dmg, consumes Sword's block),
            // then attacks Sword (Hit #2 -> takes full 17 dmg).
            // Meanwhile, Shield (still holding 1 block) attacks Enemy Axe at (3,2) and absorbs Enemy Axe's melee counter (0 dmg, consumes block)!
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance);
            Unit shield = _factory.CreateUnit("P1", Faction.Player, UnitClass.Shield, new HexCoord(3, 3));
            Unit sword = _factory.CreateUnit("P2", Faction.Player, UnitClass.Sword, new HexCoord(4, 3));
            Unit enemyAxe = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Axe, new HexCoord(4, 2), AIType.Aggressive);
            session.RegisterUnit(shield);
            session.RegisterUnit(sword);
            session.RegisterUnit(enemyAxe);

            // Hand calculation:
            // Enemy Axe (Atk 28, 2 MP -> +16%, Disadv 0.80 vs Sword Def 8) normal hit after Sword's block is spent: floor(28 * 0.80 * 1.16) - 8 = 17
            const int expectedSwordDamageAfterBlockSpent = 17;

            // Act
            shield.GetSkillById("GuardSkill").Execute(session, shield, shield.Position);

            // 1. Whirlwind hits BOTH Shield and Sword (both adjacent to (4,2)): both block to 0 dmg and lose their 1-hit block!
            SkillExecutionResult whirlwindRes = enemyAxe.GetSkillById("WhirlwindSkill").Execute(session, enemyAxe, enemyAxe.Position);
            CombatResolution followUpAttackOnSword = _ruleEngine.ResolveAttack(session, enemyAxe, sword);

            // 2. Grant Sword a fresh 1-hit block and have Sword attack Enemy Axe -> counterattack is blocked (0 dmg) and consumed!
            sword.ApplyBuff(new StatusBuff(BuffType.DamageImmunity, 1.0f, 0, remainingBlocks: 1));
            CombatResolution swordAttackWithBlockedCounter = _ruleEngine.ResolveAttack(session, sword, enemyAxe);

            // Assert
            Assert.AreEqual(0, whirlwindRes.SkillDamage);
            Assert.AreEqual(135, shield.CurrentHp);
            Assert.IsFalse(shield.HasDamageBlock());

            Assert.AreEqual(expectedSwordDamageAfterBlockSpent, followUpAttackOnSword.PrimaryDamage);
            Assert.AreEqual(105 - expectedSwordDamageAfterBlockSpent, sword.CurrentHp);

            Assert.IsTrue(swordAttackWithBlockedCounter.CounterTriggered);
            Assert.AreEqual(0, swordAttackWithBlockedCounter.CounterDamage);
            Assert.IsFalse(sword.HasDamageBlock());
            Assert.AreEqual(105 - expectedSwordDamageAfterBlockSpent, sword.CurrentHp);
        }

        [Test]
        public void ArcherSkill2_RetreatShotSkill_DamagesTargetAndJumpsBack2HexesAlongOppositeDirection()
        {
            // Arrange — Archer (Atk 22, 3 MP -> +24%) at (4,2) shoots Enemy Sword (105 HP, Def 8) at (6,2) [East dist 2].
            // Opposite direction is West (-1, 0) -> jumps 2 hexes: (4,2) -> (3,2) -> (2,2).
            // Hand calculation: floor(22 * 0.96 * 1.24) - 8 = floor(26.1888) - 8 = 26 - 8 = 18 damage, no counterattack.
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance);
            Unit archer = _factory.CreateUnit("P1", Faction.Player, UnitClass.Archer, new HexCoord(4, 2));
            Unit enemySword = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Sword, new HexCoord(6, 2), AIType.Aggressive);
            session.RegisterUnit(archer);
            session.RegisterUnit(enemySword);

            ISkill retreatShot = archer.GetSkillById("RetreatShotSkill");
            const int expectedDamage = 18;

            // Act
            SkillPreview preview = retreatShot.PreviewEffect(session, archer, archer.Position, enemySword.Position);
            SkillExecutionResult result = retreatShot.Execute(session, archer, enemySword.Position);

            // Assert
            Assert.AreEqual(expectedDamage, preview.EstimatedDamage);
            Assert.AreEqual(2, preview.RetreatDistance);
            Assert.AreEqual(expectedDamage, result.SkillDamage);
            Assert.AreEqual(105 - expectedDamage, enemySword.CurrentHp);
            Assert.AreEqual(80, archer.CurrentHp);
            Assert.AreEqual(new HexCoord(2, 2), archer.Position);
            Assert.AreSame(archer, session.Grid.GetTile(new HexCoord(2, 2)).Occupant);
            Assert.IsNull(session.Grid.GetTile(new HexCoord(4, 2)).Occupant);
            Assert.AreEqual(3, result.CasterMovePath.Count);
            Assert.AreEqual(new HexCoord(3, 2), result.CasterMovePath[1]);
            Assert.AreEqual(new HexCoord(2, 2), result.CasterMovePath[2]);
            Assert.AreEqual(4, retreatShot.CurrentCooldown);
        }

        [Test]
        public void ArcherSkill2_RetreatShotSkill_StopsAtNearestValidTileBeforeObstacleOccupiedTileOrMapEdge()
        {
            // Arrange Case A: Obstacle at step 2 -> stops at step 1
            var obstacleSpecial = new[] { new SpecialTileDefinition(new HexCoord(1, 2), TerrainType.Obstacle) };
            BattleSession sessionObs = TestDataBuilder.CreateEmptySession(_balance, specialTiles: obstacleSpecial);
            Unit archerA = _factory.CreateUnit("P1", Faction.Player, UnitClass.Archer, new HexCoord(3, 2));
            Unit enemyA = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Sword, new HexCoord(5, 2), AIType.Aggressive);
            sessionObs.RegisterUnit(archerA);
            sessionObs.RegisterUnit(enemyA);

            // Arrange Case B: Ally blocking step 1 -> stays on origin (3,2)
            BattleSession sessionOcc = TestDataBuilder.CreateEmptySession(_balance);
            Unit archerB = _factory.CreateUnit("P1", Faction.Player, UnitClass.Archer, new HexCoord(3, 2));
            Unit allyBlocking = _factory.CreateUnit("P2", Faction.Player, UnitClass.Shield, new HexCoord(2, 2));
            Unit enemyB = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Sword, new HexCoord(5, 2), AIType.Aggressive);
            sessionOcc.RegisterUnit(archerB);
            sessionOcc.RegisterUnit(allyBlocking);
            sessionOcc.RegisterUnit(enemyB);

            // Arrange Case C: Map left boundary -> stops at (-1,2)
            BattleSession sessionEdge = TestDataBuilder.CreateEmptySession(_balance);
            Unit archerC = _factory.CreateUnit("P1", Faction.Player, UnitClass.Archer, new HexCoord(0, 2));
            Unit enemyC = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Sword, new HexCoord(2, 2), AIType.Aggressive);
            sessionEdge.RegisterUnit(archerC);
            sessionEdge.RegisterUnit(enemyC);

            // Act
            SkillExecutionResult resObs = archerA.GetSkillById("RetreatShotSkill").Execute(sessionObs, archerA, enemyA.Position);
            SkillExecutionResult resOcc = archerB.GetSkillById("RetreatShotSkill").Execute(sessionOcc, archerB, enemyB.Position);
            SkillExecutionResult resEdge = archerC.GetSkillById("RetreatShotSkill").Execute(sessionEdge, archerC, enemyC.Position);

            // Assert
            Assert.AreEqual(new HexCoord(2, 2), archerA.Position);
            Assert.AreEqual(2, resObs.CasterMovePath.Count);

            Assert.AreEqual(new HexCoord(3, 2), archerB.Position);
            Assert.AreEqual(1, resOcc.CasterMovePath.Count);
            Assert.AreEqual(18, resOcc.SkillDamage);

            Assert.AreEqual(new HexCoord(-1, 2), archerC.Position);
            Assert.AreEqual(2, resEdge.CasterMovePath.Count);
        }

        [Test]
        public void StoneBarrageSkill_DealsPureAoEDamageWithinRange6_AndNeverAltersTerrain()
        {
            // Arrange — Player at (1,2). Target center (5,2) [dist 4 <= maxRange 6].
            // E1 (Sword, Def 8) at (6,2) [ring neighbor], E2 (Archer, Def 4) at (5,3) [ring neighbor], E3 (Axe) at (8,2) [out of ring].
            // Hand calculation (baseDamage = 26):
            // vs Sword (Def 8): 26 - 8 = 18
            // vs Archer (Def 4): 26 - 4 = 22
            // Total = 40; center (5,2) MUST remain Plain (NO Obstacle conversion!).
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance);
            Unit player = _factory.CreateUnit("P1", Faction.Player, UnitClass.Sword, new HexCoord(1, 2));
            Unit eSword = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Sword, new HexCoord(6, 2), AIType.Aggressive);
            Unit eArcher = _factory.CreateUnit("E2", Faction.Enemy, UnitClass.Archer, new HexCoord(5, 3), AIType.Aggressive);
            Unit eFar = _factory.CreateUnit("E3", Faction.Enemy, UnitClass.Axe, new HexCoord(8, 2), AIType.Aggressive);
            session.RegisterUnit(player);
            session.RegisterUnit(eSword);
            session.RegisterUnit(eArcher);
            session.RegisterUnit(eFar);

            ISkill stoneBarrage = session.GetPlayerTacticalSkillById("StoneBarrageSkill");
            HexCoord center = new HexCoord(5, 2);
            HexCoord emptySpot = new HexCoord(2, 2);
            const int expectedSwordDmg = 18;
            const int expectedArcherDmg = 22;

            // Act
            bool canCastOnEmptyArea = stoneBarrage.CanExecute(session, null, emptySpot);
            SkillPreview preview = stoneBarrage.PreviewEffect(session, null, center, center);
            SkillExecutionResult result = stoneBarrage.Execute(session, null, center);

            // Assert — Deals pure AoE damage, rejects empty area, and preserves Plain terrain unchanged!
            Assert.IsFalse(canCastOnEmptyArea);
            Assert.AreEqual(2, preview.AffectedTargetsCount);
            Assert.AreEqual(expectedSwordDmg + expectedArcherDmg, preview.EstimatedDamage);

            Assert.AreEqual(2, result.Hits.Count);
            Assert.AreEqual(105 - expectedSwordDmg, eSword.CurrentHp);
            Assert.AreEqual(80 - expectedArcherDmg, eArcher.CurrentHp);
            Assert.AreEqual(115, eFar.CurrentHp);
            Assert.AreEqual(TerrainType.Plain, session.Grid.GetTile(center).TerrainType);
            Assert.IsTrue(session.Grid.GetTile(center).IsPassable);
            Assert.IsFalse(result.TargetDisplaced);
            Assert.AreEqual(5, stoneBarrage.CurrentCooldown);
        }

        [Test]
        public void FireArrowVolleySkill_DealsPureAoEDamageWithinRange7_AndNeverBurnsForestTerrain()
        {
            // Arrange — Player at (0,2). Target (6,2) [dist 6 <= maxRange 7, Forest] with adjacent (7,2) [Forest] and (6,3) [Hill].
            // Enemy Lance (Def 9 + Forest 3 = 12) at (7,2); Enemy Archer (Def 4 + Hill 2 = 6) at (6,3).
            // Hand calculation (baseDamage = 21, terrain stays intact!):
            // vs Lance (Def 9 + Forest 3 = 12): 21 - 12 = 9
            // vs Archer (Def 4 + Hill 2 = 6): 21 - 6 = 15
            // Total = 24; Forest tiles MUST remain Forest with +3 DEF and 2 MoveCost!
            var specials = new[]
            {
                new SpecialTileDefinition(new HexCoord(6, 2), TerrainType.Forest),
                new SpecialTileDefinition(new HexCoord(7, 2), TerrainType.Forest),
                new SpecialTileDefinition(new HexCoord(6, 3), TerrainType.Hill)
            };
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance, specialTiles: specials);
            Unit player = _factory.CreateUnit("P1", Faction.Player, UnitClass.Sword, new HexCoord(0, 2));
            Unit eLance = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Lance, new HexCoord(7, 2), AIType.Aggressive);
            Unit eArcher = _factory.CreateUnit("E2", Faction.Enemy, UnitClass.Archer, new HexCoord(6, 3), AIType.Aggressive);
            session.RegisterUnit(player);
            session.RegisterUnit(eLance);
            session.RegisterUnit(eArcher);

            ISkill fireVolley = session.GetPlayerTacticalSkillById("FireArrowVolleySkill");
            HexCoord center = new HexCoord(6, 2);
            const int expectedLanceDmg = 9;
            const int expectedArcherDmg = 15;

            // Act
            SkillPreview preview = fireVolley.PreviewEffect(session, null, center, center);
            SkillExecutionResult result = fireVolley.Execute(session, null, center);

            // Assert — Deals pure AoE damage and preserves ALL Forest & Hill terrain completely unchanged!
            Assert.AreEqual(2, preview.AffectedTargetsCount);
            Assert.AreEqual(expectedLanceDmg + expectedArcherDmg, preview.EstimatedDamage);

            Assert.AreEqual(2, result.Hits.Count);
            Assert.AreEqual(110 - expectedLanceDmg, eLance.CurrentHp);
            Assert.AreEqual(80 - expectedArcherDmg, eArcher.CurrentHp);
            Assert.AreEqual(TerrainType.Forest, session.Grid.GetTile(new HexCoord(6, 2)).TerrainType);
            Assert.AreEqual(3, session.Grid.GetTile(new HexCoord(6, 2)).DefenseBonus);
            Assert.AreEqual(2, session.Grid.GetTile(new HexCoord(6, 2)).MoveCost);
            Assert.AreEqual(TerrainType.Forest, session.Grid.GetTile(new HexCoord(7, 2)).TerrainType);
            Assert.AreEqual(TerrainType.Hill, session.Grid.GetTile(new HexCoord(6, 3)).TerrainType);
            Assert.AreEqual(4, fireVolley.CurrentCooldown);
        }

        [Test]
        public void BossSkill2_SiegeQuakeSkill_DamagesAllAdjacentPlayersAndGrantsDefensiveBuff()
        {
            // Arrange — Boss (Atk 36) at (4,3) adjacent to Sword (Def 8) at (3,3) and Shield (Def 14) at (5,3)
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance, objectiveType: ObjectiveType.BossKill);
            Unit boss = _factory.CreateUnit("B01", Faction.Enemy, UnitClass.Boss, new HexCoord(4, 3), AIType.Boss);
            Unit sword = _factory.CreateUnit("P1", Faction.Player, UnitClass.Sword, new HexCoord(3, 3));
            Unit shield = _factory.CreateUnit("P2", Faction.Player, UnitClass.Shield, new HexCoord(5, 3));
            session.RegisterUnit(boss);
            session.RegisterUnit(sword);
            session.RegisterUnit(shield);

            ISkill quake = boss.GetSkillById("SiegeQuakeSkill");

            // Hand calculations (SiegeQuake multiplier = 0.95, BossHeavy neutral, Atk = 33, 2 MP -> +16%):
            // EffAtk = floor(33 * 0.95 * 1.16) = floor(36.366) = 36
            // vs Sword (Def 8): 36 - 8 = 28
            // vs Shield (Def 14): 36 - 14 = 22
            // Total = 50; Boss gains +4 DEF and -35% dmg reduction for 1 round
            const int expectedSwordDmg = 28;
            const int expectedShieldDmg = 22;

            // Act
            SkillExecutionResult result = quake.Execute(session, boss, boss.Position);

            // Assert
            Assert.AreEqual(2, result.Hits.Count);
            Assert.AreEqual(expectedSwordDmg + expectedShieldDmg, result.SkillDamage);
            Assert.AreEqual(105 - expectedSwordDmg, sword.CurrentHp);
            Assert.AreEqual(135 - expectedShieldDmg, shield.CurrentHp);
            Assert.AreEqual(4, boss.GetTotalDefenseBonus());
            Assert.AreEqual(0.35f, boss.GetTotalDamageReduction(), 1e-5f);
            Assert.AreEqual(3, quake.CurrentCooldown);
        }
    }
}
