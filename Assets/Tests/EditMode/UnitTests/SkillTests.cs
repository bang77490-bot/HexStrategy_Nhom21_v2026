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

            // Hand calculations (Whirlwind multiplier = 0.85, Axe Atk = 30):
            // vs Lance (Adv 1.25, Def 9): floor(30 * 0.85 * 1.25) - 9 = floor(31.875) - 9 = 31 - 9 = 22
            // vs Sword (Disadv 0.80, Def 8): floor(30 * 0.85 * 0.80) - 8 = floor(20.4) - 8 = 20 - 8 = 12
            // vs Archer (Neutral 1.00, Def 4): floor(30 * 0.85 * 1.00) - 4 = floor(25.5) - 4 = 25 - 4 = 21
            // Total = 22 + 12 + 21 = 55
            const int expectedLanceDmg = 22;
            const int expectedSwordDmg = 12;
            const int expectedArcherDmg = 21;
            const int expectedTotalDmg = 55;

            // Act
            SkillPreview preview = whirlwind.PreviewEffect(session, axe, axe.Position, axe.Position);
            SkillExecutionResult result = whirlwind.Execute(session, axe, axe.Position);

            // Assert
            Assert.IsTrue(whirlwind.EndsCasterTurn);
            Assert.AreEqual(3, preview.AffectedTargetsCount);
            Assert.AreEqual(expectedTotalDmg, preview.EstimatedDamage);
            Assert.AreEqual(3, result.Hits.Count);
            Assert.AreEqual(expectedTotalDmg, result.SkillDamage);
            Assert.AreEqual(105 - expectedLanceDmg, eLance.CurrentHp);
            Assert.AreEqual(100 - expectedSwordDmg, eSword.CurrentHp);
            Assert.AreEqual(75 - expectedArcherDmg, eArcher.CurrentHp);
            Assert.AreEqual(100, ally.CurrentHp);
            Assert.AreEqual(110, eFar.CurrentHp);
            Assert.AreEqual(110, axe.CurrentHp);
            Assert.AreEqual(4, whirlwind.CurrentCooldown);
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

            // Hand calculations (PiercingThrust multiplier = 0.90, Lance Atk = 27):
            // vs Sword (Adv 1.25, Def 8): floor(27 * 0.90 * 1.25) - 8 = floor(30.375) - 8 = 30 - 8 = 22
            // vs Archer (Neutral 1.00, Def 4): floor(27 * 0.90 * 1.00) - 4 = floor(24.3) - 4 = 24 - 4 = 20
            // Total = 42
            const int expectedSwordDmg = 22;
            const int expectedArcherDmg = 20;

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
            Assert.AreEqual(2, result.Hits.Count);
            Assert.AreEqual(100 - expectedSwordDmg, e1.CurrentHp);
            Assert.AreEqual(75 - expectedArcherDmg, e2.CurrentHp);
            Assert.AreEqual(100, eBehindWall.CurrentHp);
            Assert.AreEqual(105, lance.CurrentHp);
            Assert.AreEqual(4, pierce.CurrentCooldown);
        }

        [Test]
        public void SwordSkill2_BladeFocusSkill_DoesNotEndTurn_BoostsSameTurnAttackBy35Percent_AndConsumesOnAttack()
        {
            // Arrange — Sword (Atk 26) vs enemy Shield (Def 14, neutral)
            // Normal damage: 26 - 14 = 12
            // Same-turn Buffed (+35% ATK): floor(26 * 1.35) - 14 = floor(35.1) - 14 = 35 - 14 = 21
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance);
            Unit sword = _factory.CreateUnit("P1", Faction.Player, UnitClass.Sword, new HexCoord(2, 2));
            Unit enemyShield = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Shield, new HexCoord(3, 2), AIType.Aggressive);
            session.RegisterUnit(sword);
            session.RegisterUnit(enemyShield);

            ISkill focus = sword.GetSkillById("BladeFocusSkill");
            const int expectedNormalDmg = 12;
            const int expectedBuffedDmg = 21;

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
            Assert.AreEqual(140 - expectedBuffedDmg, enemyShield.CurrentHp);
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

            // Hand calculations:
            // Protected Shield & Adjacent Ally: Hit #1 is completely blocked (0 damage) and immediately consumes the 1-hit block.
            // Hit #2 on Adjacent Sword (Def 8) by Enemy Axe (Atk 30, Axe < Sword -> 0.80): floor(30 * 0.80) - 8 = 24 - 8 = 16
            // Unprotected Far Archer (Def 4) vs Enemy Axe (Atk 30, neutral): 30 - 4 = 26 damage on Hit #1
            // Hit #2 on Shield (Def 14) by Enemy Axe (Atk 30, neutral): 30 - 14 = 16 damage
            const int expectedFarAllyDamage = 26;
            const int expectedSecondHitAllyDamage = 16;
            const int expectedSecondHitShieldDamage = 16;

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
            Assert.AreEqual(100 - expectedSecondHitAllyDamage, adjacentAlly.CurrentHp);

            Assert.AreEqual(expectedFarAllyDamage, farAllyHit1.PrimaryDamage);
            Assert.AreEqual(75 - expectedFarAllyDamage, farAlly.CurrentHp);

            Assert.IsTrue(shieldStillHasBlockAfterTurnTick);
            Assert.AreEqual(0, shieldHit1.PrimaryDamage);
            Assert.IsFalse(shieldHasBlockAfterHit1);
            Assert.AreEqual(0, shield.GetRemainingDamageBlocks());
            Assert.AreEqual(expectedSecondHitShieldDamage, shieldHit2.PrimaryDamage);
            Assert.AreEqual(140 - expectedSecondHitShieldDamage, shield.CurrentHp);
            Assert.AreEqual(4, guard.CurrentCooldown); // CD 5 -> 4 after 1 turn
        }

        [Test]
        public void ShieldSkill2_GuardSkill_BlocksFirstOffensiveSkillAndMeleeCounter_ThenExpires()
        {
            // Arrange — Player Shield at (3,3) protects adjacent Player Sword at (4,3).
            // Enemy Axe at (4,2) casts WhirlwindSkill (Hit #1 -> blocked to 0 dmg, consumes Sword's block),
            // then attacks Sword (Hit #2 -> takes full 16 dmg).
            // Meanwhile, Shield (still holding 1 block) attacks Enemy Axe at (3,2) and absorbs Enemy Axe's melee counter (0 dmg, consumes block)!
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance);
            Unit shield = _factory.CreateUnit("P1", Faction.Player, UnitClass.Shield, new HexCoord(3, 3));
            Unit sword = _factory.CreateUnit("P2", Faction.Player, UnitClass.Sword, new HexCoord(4, 3));
            Unit enemyAxe = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Axe, new HexCoord(4, 2), AIType.Aggressive);
            session.RegisterUnit(shield);
            session.RegisterUnit(sword);
            session.RegisterUnit(enemyAxe);

            // Hand calculation:
            // Enemy Axe (Atk 30, Disadv 0.80 vs Sword Def 8) normal hit after Sword's block is spent: floor(30 * 0.80) - 8 = 16
            const int expectedSwordDamageAfterBlockSpent = 16;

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
            Assert.AreEqual(140, shield.CurrentHp);
            Assert.IsFalse(shield.HasDamageBlock());

            Assert.AreEqual(expectedSwordDamageAfterBlockSpent, followUpAttackOnSword.PrimaryDamage);
            Assert.AreEqual(100 - expectedSwordDamageAfterBlockSpent, sword.CurrentHp);

            Assert.IsTrue(swordAttackWithBlockedCounter.CounterTriggered);
            Assert.AreEqual(0, swordAttackWithBlockedCounter.CounterDamage);
            Assert.IsFalse(sword.HasDamageBlock());
            Assert.AreEqual(100 - expectedSwordDamageAfterBlockSpent, sword.CurrentHp);
        }

        [Test]
        public void ArcherSkill2_RetreatShotSkill_DamagesTargetAndJumpsBack2HexesAlongOppositeDirection()
        {
            // Arrange — Archer (Atk 25) at (4,2) shoots Enemy Sword (Def 8) at (6,2) [East dist 2].
            // Opposite direction is West (-1, 0) -> jumps 2 hexes: (4,2) -> (3,2) -> (2,2).
            // Hand calculation: floor(25 * 0.85) - 8 = floor(21.25) - 8 = 21 - 8 = 13 damage, no counterattack.
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance);
            Unit archer = _factory.CreateUnit("P1", Faction.Player, UnitClass.Archer, new HexCoord(4, 2));
            Unit enemySword = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Sword, new HexCoord(6, 2), AIType.Aggressive);
            session.RegisterUnit(archer);
            session.RegisterUnit(enemySword);

            ISkill retreatShot = archer.GetSkillById("RetreatShotSkill");
            const int expectedDamage = 13;

            // Act
            SkillPreview preview = retreatShot.PreviewEffect(session, archer, archer.Position, enemySword.Position);
            SkillExecutionResult result = retreatShot.Execute(session, archer, enemySword.Position);

            // Assert
            Assert.AreEqual(expectedDamage, preview.EstimatedDamage);
            Assert.AreEqual(2, preview.RetreatDistance);
            Assert.AreEqual(expectedDamage, result.SkillDamage);
            Assert.AreEqual(100 - expectedDamage, enemySword.CurrentHp);
            Assert.AreEqual(75, archer.CurrentHp);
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
            Assert.AreEqual(13, resOcc.SkillDamage);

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
            Assert.AreEqual(100 - expectedSwordDmg, eSword.CurrentHp);
            Assert.AreEqual(75 - expectedArcherDmg, eArcher.CurrentHp);
            Assert.AreEqual(110, eFar.CurrentHp);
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
            Assert.AreEqual(105 - expectedLanceDmg, eLance.CurrentHp);
            Assert.AreEqual(75 - expectedArcherDmg, eArcher.CurrentHp);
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

            // Hand calculations (SiegeQuake multiplier = 0.95, BossHeavy neutral, Atk = 36):
            // EffAtk = floor(36 * 0.95) = floor(34.2) = 34
            // vs Sword (Def 8): 34 - 8 = 26
            // vs Shield (Def 14): 34 - 14 = 20
            // Total = 46; Boss gains +4 DEF and -35% dmg reduction for 1 round
            const int expectedSwordDmg = 26;
            const int expectedShieldDmg = 20;

            // Act
            SkillExecutionResult result = quake.Execute(session, boss, boss.Position);

            // Assert
            Assert.AreEqual(2, result.Hits.Count);
            Assert.AreEqual(expectedSwordDmg + expectedShieldDmg, result.SkillDamage);
            Assert.AreEqual(100 - expectedSwordDmg, sword.CurrentHp);
            Assert.AreEqual(140 - expectedShieldDmg, shield.CurrentHp);
            Assert.AreEqual(4, boss.GetTotalDefenseBonus());
            Assert.AreEqual(0.35f, boss.GetTotalDamageReduction(), 1e-5f);
            Assert.AreEqual(3, quake.CurrentCooldown);
        }
    }
}
