using HexStrategy.Core.Entities;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Patterns;
using HexStrategy.Core.Rules;
using HexStrategy.Tests.EditMode.Fakes;
using NUnit.Framework;

namespace HexStrategy.Tests.EditMode.UnitTests
{
    [TestFixture]
    public sealed class CombatRuleTests
    {
        private BalanceConfig _balance;
        private RuleEngine _ruleEngine;
        private UnitFactory _factory;
        private MoveValidator _validator;

        [SetUp]
        public void SetUp()
        {
            _balance = TestDataBuilder.CreateStandardBalance();
            _ruleEngine = new RuleEngine(_balance);
            _factory = new UnitFactory(_balance, _ruleEngine);
            _validator = new MoveValidator(new Pathfinder());
        }

        [Test]
        public void WeaponTriangle_SwordBeatsAxe_AppliesAdvantagePrimaryAndDisadvantageCounter()
        {
            // Arrange
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance);
            Unit sword = _factory.CreateUnit("P1", Faction.Player, UnitClass.Sword, new HexCoord(1, 2));
            Unit axe = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Axe, new HexCoord(2, 2), AIType.Aggressive);
            session.RegisterUnit(sword);
            session.RegisterUnit(axe);

            // Hand calculation (Sword 105 HP, 23 ATK, 3 MP -> +24% active ATK; Axe 115 HP, 28 ATK, 6 DEF):
            // Primary: floor(23 * 1.25 * 1.24) - 6 = floor(35.65) - 6 = 35 - 6 = 29
            // Counter (no MP bonus): floor(28 * 0.80 * 0.75) - 8 = floor(16.8) - 8 = 16 - 8 = 8
            const int expectedPrimary = 29;
            const int expectedCounter = 8;

            // Act
            CombatPreview preview = _ruleEngine.CalculateAttackPreview(session, sword, sword.Position, axe);
            CombatResolution result = _ruleEngine.ResolveAttack(session, sword, axe);

            // Assert
            Assert.AreEqual(TriangleRelation.Advantage, preview.TriangleRelation);
            Assert.AreEqual(3, preview.AttackerRemainingMp);
            Assert.AreEqual(24, preview.MpAttackBonusPercent);
            Assert.AreEqual(expectedPrimary, preview.ExpectedDamage);
            Assert.AreEqual(expectedCounter, preview.ExpectedCounterDamage);
            Assert.AreEqual(expectedPrimary, result.PrimaryDamage);
            Assert.AreEqual(expectedCounter, result.CounterDamage);
            Assert.AreEqual(86, axe.CurrentHp);   // 115 - 29
            Assert.AreEqual(97, sword.CurrentHp); // 105 - 8
        }

        [Test]
        public void WeaponTriangle_AxeBeatsLance_AppliesExactHandCalculatedDamages()
        {
            // Arrange
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance);
            Unit axe = _factory.CreateUnit("P1", Faction.Player, UnitClass.Axe, new HexCoord(1, 2));
            Unit lance = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Lance, new HexCoord(2, 2), AIType.Aggressive);
            session.RegisterUnit(axe);
            session.RegisterUnit(lance);

            // Hand calculation (Axe 28 ATK, 2 MP -> +16%; Lance 110 HP, 24 ATK, 9 DEF):
            // Primary: floor(28 * 1.25 * 1.16) - 9 = floor(40.6) - 9 = 40 - 9 = 31
            // Counter: floor(24 * 0.80 * 0.75) - 6 = floor(14.4) - 6 = 14 - 6 = 8
            const int expectedPrimary = 31;
            const int expectedCounter = 8;

            // Act
            CombatResolution result = _ruleEngine.ResolveAttack(session, axe, lance);

            // Assert
            Assert.AreEqual(expectedPrimary, result.PrimaryDamage);
            Assert.AreEqual(expectedCounter, result.CounterDamage);
            Assert.AreEqual(79, lance.CurrentHp);  // 110 - 31
            Assert.AreEqual(107, axe.CurrentHp);   // 115 - 8
        }

        [Test]
        public void WeaponTriangle_LanceBeatsSword_AppliesExactHandCalculatedDamages()
        {
            // Arrange
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance);
            Unit lance = _factory.CreateUnit("P1", Faction.Player, UnitClass.Lance, new HexCoord(1, 2));
            Unit sword = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Sword, new HexCoord(2, 2), AIType.Aggressive);
            session.RegisterUnit(lance);
            session.RegisterUnit(sword);

            // Hand calculation (Lance 24 ATK, 3 MP -> +24%; Sword 105 HP, 23 ATK, 8 DEF):
            // Primary: floor(24 * 1.25 * 1.24) - 8 = floor(37.2) - 8 = 37 - 8 = 29
            // Counter: floor(23 * 0.80 * 0.75) - 9 = floor(13.8) - 9 = 13 - 9 = 4
            const int expectedPrimary = 29;
            const int expectedCounter = 4;

            // Act
            CombatResolution result = _ruleEngine.ResolveAttack(session, lance, sword);

            // Assert
            Assert.AreEqual(expectedPrimary, result.PrimaryDamage);
            Assert.AreEqual(expectedCounter, result.CounterDamage);
            Assert.AreEqual(76, sword.CurrentHp);  // 105 - 29
            Assert.AreEqual(106, lance.CurrentHp); // 110 - 4
        }

        [Test]
        public void ArcherAttack_AtDistance2_IsNotCounteredByMeleeDefender()
        {
            // Arrange
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance);
            Unit archer = _factory.CreateUnit("P1", Faction.Player, UnitClass.Archer, new HexCoord(1, 2));
            Unit sword = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Sword, new HexCoord(3, 2), AIType.Aggressive);
            session.RegisterUnit(archer);
            session.RegisterUnit(sword);

            // Hand calculation: Archer Atk 22 * 1.24 (3 MP) = 27.28 -> 27; 27 - Sword Def 8 = 19; no counter
            const int expectedPrimary = 19;

            // Act
            _validator.ValidateAttack(session, archer, sword);
            CombatPreview preview = _ruleEngine.CalculateAttackPreview(session, archer, archer.Position, sword);
            CombatResolution result = _ruleEngine.ResolveAttack(session, archer, sword);

            // Assert
            Assert.IsFalse(preview.WillTriggerCounter);
            Assert.AreEqual(0, preview.ExpectedCounterDamage);
            Assert.AreEqual(expectedPrimary, result.PrimaryDamage);
            Assert.AreEqual(0, result.CounterDamage);
            Assert.AreEqual(86, sword.CurrentHp); // 105 - 19
            Assert.AreEqual(80, archer.CurrentHp);
        }

        [Test]
        public void ArcherOnHill_GainsPlusOneMaxRangeAndHillAttackBonus_WithoutCounter()
        {
            // Arrange
            var specials = new[] { new SpecialTileDefinition(new HexCoord(1, 2), TerrainType.Hill) };
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance, specialTiles: specials);
            Unit archer = _factory.CreateUnit("P1", Faction.Player, UnitClass.Archer, new HexCoord(1, 2));
            Unit sword = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Sword, new HexCoord(4, 2), AIType.Aggressive);
            session.RegisterUnit(archer);
            session.RegisterUnit(sword);

            // Hand calculation: distance == 3 (allowed on Hill: 2 + 1 = 3)
            // Primary: floor(22 * 1.24 * 1.10) - 8 = floor(30.008) - 8 = 30 - 8 = 22; counter == 0
            const int expectedPrimary = 22;

            // Act
            int effectiveRange = archer.GetEffectiveMaxRange(TerrainType.Hill);
            _validator.ValidateAttack(session, archer, sword);
            CombatResolution result = _ruleEngine.ResolveAttack(session, archer, sword);

            // Assert
            Assert.AreEqual(3, effectiveRange);
            Assert.AreEqual(expectedPrimary, result.PrimaryDamage);
            Assert.AreEqual(0, result.CounterDamage);
            Assert.AreEqual(83, sword.CurrentHp); // 105 - 22
            Assert.AreEqual(80, archer.CurrentHp);
        }

        [Test]
        public void ArcherOnPlain_CannotAttackAtDistance3OrDistance1()
        {
            // Arrange
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance);
            Unit archer = _factory.CreateUnit("P1", Faction.Player, UnitClass.Archer, new HexCoord(1, 2));
            Unit tooFar = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Sword, new HexCoord(4, 2), AIType.Aggressive);
            Unit tooClose = _factory.CreateUnit("E2", Faction.Enemy, UnitClass.Sword, new HexCoord(2, 2), AIType.Aggressive);
            session.RegisterUnit(archer);
            session.RegisterUnit(tooFar);
            session.RegisterUnit(tooClose);

            // Act & Assert
            Assert.Throws<InvalidMoveException>(() => _validator.ValidateAttack(session, archer, tooFar));
            Assert.Throws<InvalidMoveException>(() => _validator.ValidateAttack(session, archer, tooClose));
        }

        [Test]
        public void MeleeAttackingArcher_DoesNotReceiveCounterattack()
        {
            // Arrange
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance);
            Unit sword = _factory.CreateUnit("P1", Faction.Player, UnitClass.Sword, new HexCoord(1, 2));
            Unit archer = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Archer, new HexCoord(2, 2), AIType.Aggressive);
            session.RegisterUnit(sword);
            session.RegisterUnit(archer);

            // Hand calculation: floor(23 * 1.24) - Archer Def 4 = 28 - 4 = 24; Archer CanMeleeCounter == false -> counter == 0
            const int expectedPrimary = 24;

            // Act
            CombatResolution result = _ruleEngine.ResolveAttack(session, sword, archer);

            // Assert
            Assert.IsFalse(archer.CanMeleeCounter);
            Assert.AreEqual(expectedPrimary, result.PrimaryDamage);
            Assert.AreEqual(0, result.CounterDamage);
            Assert.AreEqual(56, archer.CurrentHp); // 80 - 24
            Assert.AreEqual(105, sword.CurrentHp);
        }

        [Test]
        public void Flanking_Opposite180AndFlank120Apply20PercentBonus_WhileShoulder60DoesNot()
        {
            // Arrange — 180° opposite flanking: attacker(1,2), target(2,2), ally(3,2)
            BattleSession session180 = TestDataBuilder.CreateEmptySession(_balance);
            Unit attacker180 = _factory.CreateUnit("P1", Faction.Player, UnitClass.Sword, new HexCoord(1, 2));
            Unit ally180 = _factory.CreateUnit("P2", Faction.Player, UnitClass.Shield, new HexCoord(3, 2));
            Unit target180 = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Sword, new HexCoord(2, 2), AIType.Aggressive);
            session180.RegisterUnit(attacker180);
            session180.RegisterUnit(ally180);
            session180.RegisterUnit(target180);

            // Arrange — 120° flank: attacker(1,2), target(2,2), ally(2,3) -> Dist(ally,target)=1, Dist(ally,attacker)=2
            BattleSession session120 = TestDataBuilder.CreateEmptySession(_balance);
            Unit attacker120 = _factory.CreateUnit("P1", Faction.Player, UnitClass.Sword, new HexCoord(1, 2));
            Unit ally120 = _factory.CreateUnit("P2", Faction.Player, UnitClass.Shield, new HexCoord(2, 3));
            Unit target120 = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Sword, new HexCoord(2, 2), AIType.Aggressive);
            session120.RegisterUnit(attacker120);
            session120.RegisterUnit(ally120);
            session120.RegisterUnit(target120);

            // Arrange — 60° shoulder-to-shoulder: attacker(1,2), target(2,2), ally(1,3) -> Dist(ally,attacker)=1 (NOT 2)
            BattleSession session60 = TestDataBuilder.CreateEmptySession(_balance);
            Unit attacker60 = _factory.CreateUnit("P1", Faction.Player, UnitClass.Sword, new HexCoord(1, 2));
            Unit ally60 = _factory.CreateUnit("P2", Faction.Player, UnitClass.Shield, new HexCoord(1, 3));
            Unit target60 = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Sword, new HexCoord(2, 2), AIType.Aggressive);
            session60.RegisterUnit(attacker60);
            session60.RegisterUnit(ally60);
            session60.RegisterUnit(target60);

            // Hand calculation (Sword 23 ATK, 3 MP -> +24%):
            // Flank primary: floor(23 * 1.24 * 1.20) - 8 = floor(34.224) - 8 = 34 - 8 = 26
            // Non-flank primary: floor(23 * 1.24) - 8 = floor(28.52) - 8 = 28 - 8 = 20
            // Counter (never flanks, no MP bonus): floor(23 * 0.75) - 8 = floor(17.25) - 8 = 17 - 8 = 9
            const int expectedFlankDamage = 26;
            const int expectedNormalDamage = 20;
            const int expectedCounterDamage = 9;

            // Act
            CombatResolution res180 = _ruleEngine.ResolveAttack(session180, attacker180, target180);
            CombatResolution res120 = _ruleEngine.ResolveAttack(session120, attacker120, target120);
            CombatResolution res60 = _ruleEngine.ResolveAttack(session60, attacker60, target60);

            // Assert
            Assert.IsTrue(res180.IsFlanking);
            Assert.AreEqual(expectedFlankDamage, res180.PrimaryDamage);
            Assert.AreEqual(expectedCounterDamage, res180.CounterDamage);
            Assert.AreEqual(1, session180.Metrics.FlankCount);

            Assert.IsTrue(res120.IsFlanking);
            Assert.AreEqual(expectedFlankDamage, res120.PrimaryDamage);

            Assert.IsFalse(res60.IsFlanking);
            Assert.AreEqual(expectedNormalDamage, res60.PrimaryDamage);
            Assert.AreEqual(0, session60.Metrics.FlankCount);
        }

        [Test]
        public void CombinedModifiers_HillTriangleForestAndGuard_MatchesTwoStepFloorFormula()
        {
            // Arrange
            var specials = new[]
            {
                new SpecialTileDefinition(new HexCoord(1, 2), TerrainType.Hill),
                new SpecialTileDefinition(new HexCoord(2, 2), TerrainType.Forest)
            };
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance, specialTiles: specials);
            Unit axeOnHill = _factory.CreateUnit("P1", Faction.Player, UnitClass.Axe, new HexCoord(1, 2));
            Unit lanceInForest = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Lance, new HexCoord(2, 2), AIType.Aggressive);
            lanceInForest.ApplyBuff(new StatusBuff(BuffType.Guarding, 0.40f, 1));
            session.RegisterUnit(axeOnHill);
            session.RegisterUnit(lanceInForest);

            // Hand calculation (Axe 28 ATK, 2 MP -> +16%):
            // EffAtk = 28 * 1.25 (Axe > Lance) * 1.16 (2 MP) * 1.10 (Hill) = 44.66 -> floor = 44
            // EffDef = 9 (Lance Def) + 3 (Forest DefBonus) = 12
            // RawDmg = max(1, 44 - 12) = 32
            // FinalDmg = max(1, floor(32 * (1 - 0.40))) = floor(19.2) = 19
            const int expectedFinalDamage = 19;

            // Act
            CombatResolution result = _ruleEngine.ResolveAttack(session, axeOnHill, lanceInForest);

            // Assert
            Assert.AreEqual(expectedFinalDamage, result.PrimaryDamage);
            Assert.AreEqual(91, lanceInForest.CurrentHp); // 110 - 19
        }

        [Test]
        public void RemainingMpAttackScaling_StandingStillDealsHigherDamageThanMoving_AndCounterIgnoresMpBonus()
        {
            // Arrange — Sword (23 ATK, 3 MP, +8% ATK per remaining MP) vs Enemy Sword (8 DEF, neutral)
            // Hand calculations:
            // 3 MP (+24%): floor(23 * 1.24) - 8 = 28 - 8 = 20
            // 2 MP (+16%): floor(23 * 1.16) - 8 = 26 - 8 = 18
            // 1 MP (+8%):  floor(23 * 1.08) - 8 = 24 - 8 = 16
            // 0 MP (+0%):  23 - 8 = 15
            // Counterattack (IsCounter = true, never scales with MP): floor(23 * 0.75) - 8 = 17 - 8 = 9
            BattleSession session = TestDataBuilder.CreateEmptySession(_balance);
            Unit attacker = _factory.CreateUnit("P1", Faction.Player, UnitClass.Sword, new HexCoord(1, 2));
            Unit defender = _factory.CreateUnit("E1", Faction.Enemy, UnitClass.Sword, new HexCoord(2, 2), AIType.Aggressive);
            session.RegisterUnit(attacker);
            session.RegisterUnit(defender);

            // Act — Preview across 3, 2, 1, 0 remaining MP, then spend 3 MP and actually attack
            CombatPreview preview3Mp = _ruleEngine.CalculateAttackPreview(session, attacker, attacker.Position, defender, attackerRemainingMpOverride: 3);
            CombatPreview preview2Mp = _ruleEngine.CalculateAttackPreview(session, attacker, attacker.Position, defender, attackerRemainingMpOverride: 2);
            CombatPreview preview1Mp = _ruleEngine.CalculateAttackPreview(session, attacker, attacker.Position, defender, attackerRemainingMpOverride: 1);
            CombatPreview preview0Mp = _ruleEngine.CalculateAttackPreview(session, attacker, attacker.Position, defender, attackerRemainingMpOverride: 0);

            attacker.MoveTo(attacker.Position, 3); // 0 MP remaining
            CombatResolution exhaustedAttack = _ruleEngine.ResolveAttack(session, attacker, defender);

            // Assert — Strict monotonic damage scaling with remaining MP; counter unaffected
            Assert.AreEqual(20, preview3Mp.ExpectedDamage);
            Assert.AreEqual(24, preview3Mp.MpAttackBonusPercent);
            Assert.AreEqual(18, preview2Mp.ExpectedDamage);
            Assert.AreEqual(16, preview2Mp.MpAttackBonusPercent);
            Assert.AreEqual(16, preview1Mp.ExpectedDamage);
            Assert.AreEqual(8, preview1Mp.MpAttackBonusPercent);
            Assert.AreEqual(15, preview0Mp.ExpectedDamage);
            Assert.AreEqual(0, preview0Mp.MpAttackBonusPercent);
            Assert.Greater(preview3Mp.ExpectedDamage, preview0Mp.ExpectedDamage);

            Assert.AreEqual(15, exhaustedAttack.PrimaryDamage);
            Assert.AreEqual(9, exhaustedAttack.CounterDamage);
            Assert.AreEqual(9, preview3Mp.ExpectedCounterDamage);
            Assert.AreEqual(9, preview0Mp.ExpectedCounterDamage);
        }
    }
}
