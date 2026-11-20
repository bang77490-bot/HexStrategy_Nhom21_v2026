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

            // Hand calculation:
            // Primary (Sword Atk 26 * 1.25 = 32.5 -> 32; 32 - Axe Def 6 = 26)
            // Counter (Axe Atk 30 * 0.80 * 0.75 = 18.0 -> 18; 18 - Sword Def 8 = 10)
            const int expectedPrimary = 26;
            const int expectedCounter = 10;

            // Act
            CombatPreview preview = _ruleEngine.CalculateAttackPreview(session, sword, sword.Position, axe);
            CombatResolution result = _ruleEngine.ResolveAttack(session, sword, axe);

            // Assert
            Assert.AreEqual(TriangleRelation.Advantage, preview.TriangleRelation);
            Assert.AreEqual(expectedPrimary, preview.ExpectedDamage);
            Assert.AreEqual(expectedCounter, preview.ExpectedCounterDamage);
            Assert.AreEqual(expectedPrimary, result.PrimaryDamage);
            Assert.AreEqual(expectedCounter, result.CounterDamage);
            Assert.AreEqual(84, axe.CurrentHp);   // 110 - 26
            Assert.AreEqual(90, sword.CurrentHp); // 100 - 10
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

            // Hand calculation:
            // Primary: floor(30 * 1.25) - 9 = 37 - 9 = 28
            // Counter: floor(27 * 0.80 * 0.75) - 6 = floor(16.2) - 6 = 10
            const int expectedPrimary = 28;
            const int expectedCounter = 10;

            // Act
            CombatResolution result = _ruleEngine.ResolveAttack(session, axe, lance);

            // Assert
            Assert.AreEqual(expectedPrimary, result.PrimaryDamage);
            Assert.AreEqual(expectedCounter, result.CounterDamage);
            Assert.AreEqual(77, lance.CurrentHp); // 105 - 28
            Assert.AreEqual(100, axe.CurrentHp);  // 110 - 10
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

            // Hand calculation:
            // Primary: floor(27 * 1.25) - 8 = floor(33.75) - 8 = 25
            // Counter: floor(26 * 0.80 * 0.75) - 9 = floor(15.6) - 9 = 6
            const int expectedPrimary = 25;
            const int expectedCounter = 6;

            // Act
            CombatResolution result = _ruleEngine.ResolveAttack(session, lance, sword);

            // Assert
            Assert.AreEqual(expectedPrimary, result.PrimaryDamage);
            Assert.AreEqual(expectedCounter, result.CounterDamage);
            Assert.AreEqual(75, sword.CurrentHp); // 100 - 25
            Assert.AreEqual(99, lance.CurrentHp); // 105 - 6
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

            // Hand calculation: Archer Atk 25 - Sword Def 8 = 17; distance == 2 -> no melee counter (0)
            const int expectedPrimary = 17;

            // Act
            _validator.ValidateAttack(session, archer, sword);
            CombatPreview preview = _ruleEngine.CalculateAttackPreview(session, archer, archer.Position, sword);
            CombatResolution result = _ruleEngine.ResolveAttack(session, archer, sword);

            // Assert
            Assert.IsFalse(preview.WillTriggerCounter);
            Assert.AreEqual(0, preview.ExpectedCounterDamage);
            Assert.AreEqual(expectedPrimary, result.PrimaryDamage);
            Assert.AreEqual(0, result.CounterDamage);
            Assert.AreEqual(83, sword.CurrentHp);
            Assert.AreEqual(75, archer.CurrentHp);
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
            // Primary: floor(25 * 1.10) - 8 = floor(27.5) - 8 = 19; counter == 0
            const int expectedPrimary = 19;

            // Act
            int effectiveRange = archer.GetEffectiveMaxRange(TerrainType.Hill);
            _validator.ValidateAttack(session, archer, sword);
            CombatResolution result = _ruleEngine.ResolveAttack(session, archer, sword);

            // Assert
            Assert.AreEqual(3, effectiveRange);
            Assert.AreEqual(expectedPrimary, result.PrimaryDamage);
            Assert.AreEqual(0, result.CounterDamage);
            Assert.AreEqual(81, sword.CurrentHp);
            Assert.AreEqual(75, archer.CurrentHp);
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

            // Hand calculation: Sword Atk 26 - Archer Def 4 = 22; Archer CanMeleeCounter == false -> counter == 0
            const int expectedPrimary = 22;

            // Act
            CombatResolution result = _ruleEngine.ResolveAttack(session, sword, archer);

            // Assert
            Assert.IsFalse(archer.CanMeleeCounter);
            Assert.AreEqual(expectedPrimary, result.PrimaryDamage);
            Assert.AreEqual(0, result.CounterDamage);
            Assert.AreEqual(53, archer.CurrentHp);
            Assert.AreEqual(100, sword.CurrentHp);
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

            // Hand calculation:
            // Flank primary: floor(26 * 1.20) - 8 = floor(31.2) - 8 = 23
            // Non-flank primary: 26 - 8 = 18
            // Counter (never flanks): floor(26 * 0.75) - 8 = floor(19.5) - 8 = 11
            const int expectedFlankDamage = 23;
            const int expectedNormalDamage = 18;
            const int expectedCounterDamage = 11;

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

            // Hand calculation:
            // EffAtk = 30 * 1.25 (Axe > Lance) * 1.10 (Hill) = 41.25 -> floor = 41
            // EffDef = 9 (Lance Def) + 3 (Forest DefBonus) = 12
            // RawDmg = max(1, 41 - 12) = 29
            // FinalDmg = max(1, floor(29 * (1 - 0.40))) = floor(17.4) = 17
            const int expectedFinalDamage = 17;

            // Act
            CombatResolution result = _ruleEngine.ResolveAttack(session, axeOnHill, lanceInForest);

            // Assert
            Assert.AreEqual(expectedFinalDamage, result.PrimaryDamage);
            Assert.AreEqual(88, lanceInForest.CurrentHp); // 105 - 17
        }
    }
}
