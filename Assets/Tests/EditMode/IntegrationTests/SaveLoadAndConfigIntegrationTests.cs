using System;
using System.Collections.Generic;
using System.IO;
using HexStrategy.App.Bootstrap;
using HexStrategy.App.View;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Exceptions;
using HexStrategy.Core.Interfaces;
using HexStrategy.Core.Patterns;
using HexStrategy.Core.Rules;
using HexStrategy.Data;
using NUnit.Framework;
using UnityEngine;

namespace HexStrategy.Tests.EditMode.IntegrationTests
{
    [TestFixture]
    public sealed class SaveLoadAndConfigIntegrationTests
    {
        private string _tempPersistentDir;
        private string _streamingAssetsRoot;

        [SetUp]
        public void SetUp()
        {
            _streamingAssetsRoot = Path.Combine(Application.dataPath, "StreamingAssets");
            _tempPersistentDir = Path.Combine(Path.GetTempPath(), "IronHex_Tests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempPersistentDir);
        }

        [TearDown]
        public void TearDown()
        {
            if (!string.IsNullOrEmpty(_tempPersistentDir) && Directory.Exists(_tempPersistentDir))
            {
                Directory.Delete(_tempPersistentDir, recursive: true);
            }
        }

        [Test]
        public void RealStreamingAssets_LoadsRebalancedConfigAndAll7HarderExtendedLevelsWithFullConnectivity()
        {
            // Arrange
            var balanceLoader = new JsonBalanceLoader(_streamingAssetsRoot);
            var levelLoader = new JsonLevelLoader(_streamingAssetsRoot);

            // Act
            BalanceConfig balance = balanceLoader.LoadBalanceConfig();
            IReadOnlyList<LevelDefinition> levels = levelLoader.LoadAllLevels();

            // Assert — Verify rebalanced config: 6 classes, class-differentiated MP (Sword/Lance/Archer=3, Axe/Shield/Boss=2),
            // 2 skills each starting with 1-use HealSkill, Sword same-turn BladeFocus (+35%), Archer RetreatShot (2 hexes),
            // Shield 1-hit block Guard (CD 5), 2 tactical skills
            Assert.AreEqual("1.0", balance.SchemaVersion);
            Assert.AreEqual(6, balance.Units.Count);
            foreach (KeyValuePair<UnitClass, UnitClassConfig> entry in balance.Units)
            {
                int expectedMp = (entry.Key == UnitClass.Sword || entry.Key == UnitClass.Lance || entry.Key == UnitClass.Archer)
                    ? 3
                    : 2;
                Assert.AreEqual(expectedMp, entry.Value.MovePoints, $"Base MovePoints for {entry.Key} must be {expectedMp}.");
                Assert.AreEqual(2, entry.Value.Skills.Count, $"{entry.Key} must have Skill 1 + Skill 2.");
                Assert.AreEqual("HealSkill", entry.Value.Skills[0], $"{entry.Key} Skill 1 must be HealSkill.");
            }

            Assert.AreEqual(0.08f, balance.Combat.RemainingMpAttackBonusPerPoint, 1e-5f);
            Assert.AreEqual(1, balance.GetSkillConfig("HealSkill").MaxUsesPerBattle);
            Assert.AreEqual(25, balance.GetSkillConfig("HealSkill").HealAmount);
            Assert.AreEqual(2, balance.GetSkillConfig("WhirlwindSkill").HealPerTargetHit);
            Assert.AreEqual(1, balance.GetSkillConfig("PiercingThrustSkill").MovePointsPenalty);
            Assert.AreEqual(0.35f, balance.GetSkillConfig("BladeFocusSkill").AttackBonusMultiplier, 1e-5f);
            Assert.AreEqual(1, balance.GetSkillConfig("BladeFocusSkill").DurationRounds);
            Assert.AreEqual(3, balance.GetSkillConfig("BladeFocusSkill").CooldownTurns);
            Assert.AreEqual("RetreatShotSkill", balance.GetUnitClassConfig(UnitClass.Archer).Skills[1]);
            Assert.AreEqual(0.96f, balance.GetSkillConfig("RetreatShotSkill").DamageMultiplier, 1e-5f);
            Assert.AreEqual(2, balance.GetSkillConfig("RetreatShotSkill").RetreatDistance);
            Assert.AreEqual(4, balance.GetSkillConfig("RetreatShotSkill").CooldownTurns);
            Assert.AreEqual(1.0f, balance.GetSkillConfig("GuardSkill").DamageReduction, 1e-5f);
            Assert.AreEqual(1, balance.GetSkillConfig("GuardSkill").AoeRadius);
            Assert.AreEqual(1, balance.GetSkillConfig("GuardSkill").BlockHits);
            Assert.AreEqual(0, balance.GetSkillConfig("GuardSkill").DurationRounds);
            Assert.AreEqual(5, balance.GetSkillConfig("GuardSkill").CooldownTurns);
            Assert.AreEqual(135, balance.GetUnitClassConfig(UnitClass.Shield).MaxHp);
            Assert.AreEqual(280, balance.GetUnitClassConfig(UnitClass.Boss).MaxHp);
            Assert.AreEqual(33, balance.GetUnitClassConfig(UnitClass.Boss).Atk);
            Assert.AreEqual(2, balance.PlayerTacticalSkills.Count);
            Assert.AreEqual("StoneBarrageSkill", balance.PlayerTacticalSkills[0]);
            Assert.AreEqual("FireArrowVolleySkill", balance.PlayerTacticalSkills[1]);
            Assert.AreEqual(5, balance.GetSkillConfig("StoneBarrageSkill").CooldownTurns);
            Assert.AreEqual(4, balance.GetSkillConfig("FireArrowVolleySkill").CooldownTurns);

            // Assert — Verify 7 harder levels (no turn-limit defeat), Defense keeps, ParTurns, first-2-row spawns & 100% connectivity
            int[] expectedSlots = { 4, 4, 5, 5, 5, 6, 6 };
            int[] expectedParTurns = { 12, 14, 16, 18, 10, 12, 22 };
            int[] expectedMinEnemies = { 4, 5, 6, 7, 7, 9, 7 };

            Assert.AreEqual(7, levels.Count);
            Assert.AreEqual(11, levels[0].GridWidth);
            Assert.AreEqual(8, levels[0].GridHeight);
            Assert.AreEqual(15, levels[6].GridWidth);
            Assert.AreEqual(11, levels[6].GridHeight);

            // Defense levels (level_05 & level_06) use Keep destruction vs full enemy elimination
            Assert.AreEqual(ObjectiveType.Defense, levels[4].ObjectiveType);
            Assert.AreEqual(new HexCoord(0, 4), levels[4].DefensePoint);
            Assert.IsNotNull(levels[4].DefenseObjective);
            Assert.AreEqual("Cổng Thành Phía Bắc", levels[4].DefenseObjective.Name);
            Assert.AreEqual(260, levels[4].DefenseObjective.MaxHp);
            Assert.AreEqual(10, levels[4].DefenseObjective.Def);
            Assert.That(levels[4].ObjectiveDescription, Does.Contain("diệt hết địch"));

            Assert.AreEqual(ObjectiveType.Defense, levels[5].ObjectiveType);
            Assert.AreEqual(new HexCoord(1, 5), levels[5].DefensePoint);
            Assert.IsNotNull(levels[5].DefenseObjective);
            Assert.AreEqual("Pháo Đài Trung Tâm", levels[5].DefenseObjective.Name);
            Assert.AreEqual(320, levels[5].DefenseObjective.MaxHp);
            Assert.AreEqual(12, levels[5].DefenseObjective.Def);
            Assert.That(levels[5].ObjectiveDescription, Does.Contain("diệt hết địch"));

            int eliminationCount = 0;
            int defenseCount = 0;
            int bossKillCount = 0;
            int previousArea = 0;

            for (int i = 0; i < levels.Count; i++)
            {
                LevelDefinition lvl = levels[i];
                Assert.AreEqual(i + 1, lvl.LevelIndex);
                Assert.AreEqual(expectedSlots[i], lvl.MaxSquadSlots, $"Unexpected maxSquadSlots on {lvl.LevelId}.");
                Assert.AreEqual(expectedParTurns[i], lvl.ParTurns, $"Unexpected parTurns on {lvl.LevelId}.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(lvl.ObjectiveDescription), $"Missing objectiveDescription on {lvl.LevelId}.");
                Assert.GreaterOrEqual(lvl.Enemies.Count, expectedMinEnemies[i], $"Too few enemies on {lvl.LevelId}.");

                int area = lvl.GridWidth * lvl.GridHeight;
                Assert.GreaterOrEqual(area, previousArea, $"Level {lvl.LevelId} area should scale monotonically.");
                previousArea = area;

                if (lvl.ObjectiveType == ObjectiveType.Elimination) eliminationCount++;
                else if (lvl.ObjectiveType == ObjectiveType.Defense) defenseCount++;
                else if (lvl.ObjectiveType == ObjectiveType.BossKill) bossKillCount++;

                // Build HexGrid and verify all 4 terrain types + first-2-row spawns + 100% BFS connectivity
                var grid = new HexGrid(lvl.GridWidth, lvl.GridHeight, lvl.BuildSpecialTerrainMap(), balance, lvl.DefensePoint);
                bool hasPlain = false, hasForest = false, hasHill = false, hasObstacle = false;
                foreach (KeyValuePair<HexCoord, HexTile> kv in grid.Tiles)
                {
                    if (kv.Value.TerrainType == TerrainType.Plain) hasPlain = true;
                    else if (kv.Value.TerrainType == TerrainType.Forest) hasForest = true;
                    else if (kv.Value.TerrainType == TerrainType.Hill) hasHill = true;
                    else if (kv.Value.TerrainType == TerrainType.Obstacle) hasObstacle = true;
                }

                Assert.IsTrue(hasPlain && hasForest && hasHill && hasObstacle,
                    $"Level {lvl.LevelId} must contain Plain, Forest, Hill, and Obstacle clusters.");

                HashSet<HexCoord> reachable = CollectPassableComponent(grid, lvl.PlayerSpawnTiles[0]);
                for (int s = 0; s < lvl.PlayerSpawnTiles.Count; s++)
                {
                    Assert.IsTrue(lvl.IsInPlayerDeploymentZone(lvl.PlayerSpawnTiles[s]),
                        $"Level {lvl.LevelId} player spawn {lvl.PlayerSpawnTiles[s]} must be inside first 2 deployment rows.");
                    Assert.IsTrue(reachable.Contains(lvl.PlayerSpawnTiles[s]),
                        $"Level {lvl.LevelId} player spawn {lvl.PlayerSpawnTiles[s]} is disconnected.");
                }

                for (int e = 0; e < lvl.Enemies.Count; e++)
                {
                    Assert.IsTrue(reachable.Contains(lvl.Enemies[e].SpawnCoord),
                        $"Level {lvl.LevelId} enemy {lvl.Enemies[e].InstanceId} at {lvl.Enemies[e].SpawnCoord} is walled off.");
                }

                if (lvl.DefensePoint.HasValue)
                {
                    Assert.IsTrue(reachable.Contains(lvl.DefensePoint.Value),
                        $"Level {lvl.LevelId} defensePoint {lvl.DefensePoint.Value} is walled off.");

                    // Ensure at least one vanguard enemy starts within 5 hexes of DefensePoint for high pressure
                    int closestEnemyDist = int.MaxValue;
                    for (int e = 0; e < lvl.Enemies.Count; e++)
                    {
                        int d = lvl.Enemies[e].SpawnCoord.DistanceTo(lvl.DefensePoint.Value);
                        if (d < closestEnemyDist) closestEnemyDist = d;
                    }

                    Assert.LessOrEqual(closestEnemyDist, 5,
                        $"Defense level {lvl.LevelId} vanguard enemy must exert immediate pressure near DefensePoint.");
                }
            }

            Assert.AreEqual(4, eliminationCount);
            Assert.AreEqual(2, defenseCount);
            Assert.AreEqual(1, bossKillCount);
        }

        [Test]
        public void SaveLoadRoundTrip_PreservesSameTurnSwordBuffImmunityTacticalCooldownsDeploymentAndBossPhase_WithoutTerrainOverrides()
        {
            // Arrange — Load real level_07 and balance.json, mutate rich mid-battle state without any terrain mutations
            var balanceLoader = new JsonBalanceLoader(_streamingAssetsRoot);
            var levelLoader = new JsonLevelLoader(_streamingAssetsRoot);
            BalanceConfig balance = balanceLoader.LoadBalanceConfig();
            LevelDefinition level7 = levelLoader.LoadLevel("level_07");

            var ruleEngine = new RuleEngine(balance);
            var factory = new UnitFactory(balance, ruleEngine);
            var originalSession = new BattleSession(level7, balance, factory.CreatePlayerTacticalSkills());

            Unit playerShield = factory.CreateUnit("P01", Faction.Player, UnitClass.Shield, new HexCoord(0, 3));
            Unit playerSword = factory.CreateUnit("P02", Faction.Player, UnitClass.Sword, new HexCoord(-1, 4)); // Adjacent to Shield
            Unit playerArcher = factory.CreateUnit("P03", Faction.Player, UnitClass.Archer, new HexCoord(3, 4));
            Unit enemyGuard = factory.CreateUnit("E01", Faction.Enemy, UnitClass.Sword, new HexCoord(5, 4), AIType.Aggressive);
            Unit boss = factory.CreateUnit("B01", Faction.Enemy, UnitClass.Boss, new HexCoord(9, 5), AIType.Boss);
            originalSession.RegisterUnit(playerShield);
            originalSession.RegisterUnit(playerSword);
            originalSession.RegisterUnit(playerArcher);
            originalSession.RegisterUnit(enemyGuard);
            originalSession.RegisterUnit(boss);

            originalSession.SetInitialSquadDeployment(new[]
            {
                new SquadSlotSelection(UnitClass.Shield, new HexCoord(0, 3)),
                new SquadSlotSelection(UnitClass.Sword, new HexCoord(-1, 4)),
                new SquadSlotSelection(UnitClass.Archer, new HexCoord(-1, 5))
            });

            originalSession.AdvanceRound();
            originalSession.AdvanceRound(); // Round = 3
            originalSession.Metrics.Restore(kills: 2, flanks: 3);

            // Shield exhausts HealSkill (1/1, +25 HP) & casts GuardSkill (0-damage immunity for Shield + adjacent Sword)
            playerShield.TakeDamage(50); // 135 -> 85 HP
            playerShield.GetSkillById("HealSkill").Execute(originalSession, playerShield, playerShield.Position); // 85 -> 110 HP
            playerShield.GetSkillById("GuardSkill").Execute(originalSession, playerShield, playerShield.Position);
            playerShield.MarkActed();

            // Sword casts BladeFocusSkill (+35% ATK, ConsumeOnAttack=true, HasActed remains false!)
            playerSword.GetSkillById("BladeFocusSkill").Execute(originalSession, playerSword, playerSword.Position);

            // Archer casts RetreatShotSkill against enemyGuard at (5,4) -> jumps back 2 tiles West to (1,4)
            playerArcher.GetSkillById("RetreatShotSkill").Execute(originalSession, playerArcher, enemyGuard.Position);

            // Player casts StoneBarrage & FireArrowVolley targeting enemyGuard at (5,4) — NO terrain changed!
            originalSession.GetPlayerTacticalSkillById("StoneBarrageSkill").Execute(originalSession, null, new HexCoord(5, 4));
            originalSession.GetPlayerTacticalSkillById("FireArrowVolleySkill").Execute(originalSession, null, new HexCoord(5, 5));

            // Boss drops below 50% HP (280 -> 130 HP) -> Enraged Phase 2
            boss.TakeDamage(150);
            boss.ApplyBuff(new StatusBuff(BuffType.Guarding, 0.35f, 1, defenseBonus: 4));

            DateTime saveTime = new DateTime(2026, 11, 20, 14, 30, 0, DateTimeKind.Utc);
            BattleSnapshot snapshotToSave = originalSession.CreateSnapshot(unlockedLevelIndex: 7, campaignTotalScore: 7420, saveTime);

            // Act — Persist to disk and reload using a brand-new JsonSaveStorage instance
            var writerStorage = new JsonSaveStorage(_tempPersistentDir);
            writerStorage.SaveBattle(snapshotToSave);
            string rawSavedJson = File.ReadAllText(Path.Combine(_tempPersistentDir, "saves", "save_slot_1.json"));

            var readerStorage = new JsonSaveStorage(_tempPersistentDir);
            bool hasSave = readerStorage.HasSavedBattle();
            BattleSnapshot loadedSnapshot = readerStorage.LoadBattle();
            BattleSession restoredSession = BattleSession.FromSnapshot(level7, balance, loadedSnapshot, factory);

            // Assert — Clean JSON without terrainOverrides & 100% state fidelity!
            Assert.IsTrue(hasSave);
            Assert.IsFalse(rawSavedJson.Contains("terrainOverrides", StringComparison.Ordinal));
            Assert.AreEqual("level_07", restoredSession.LevelId);
            Assert.AreEqual(3, restoredSession.CurrentRound);

            // Terrain remains completely untouched (level_07 defaults preserved)
            Assert.AreEqual(TerrainType.Plain, restoredSession.Grid.GetTile(new HexCoord(5, 4)).TerrainType);
            Assert.AreEqual(TerrainType.Forest, restoredSession.Grid.GetTile(new HexCoord(5, 5)).TerrainType);

            // Tactical skill cooldowns preserved
            Assert.AreEqual(5, restoredSession.GetPlayerTacticalSkillById("StoneBarrageSkill").CurrentCooldown);
            Assert.AreEqual(4, restoredSession.GetPlayerTacticalSkillById("FireArrowVolleySkill").CurrentCooldown);

            // Deployment positions preserved
            Assert.AreEqual(3, restoredSession.InitialSquadDeployment.Count);
            Assert.AreEqual(new HexCoord(0, 3), restoredSession.InitialSquadDeployment[0].SpawnCoord);

            // Shield + adjacent Sword 1-hit damage block & Skill 1 exhaustion preserved across Save/Load!
            Unit restoredShield = restoredSession.GetUnitById("P01");
            ISkill restoredHeal = restoredShield.GetSkillById("HealSkill");
            Assert.AreEqual(110, restoredShield.CurrentHp);
            Assert.AreEqual(1, restoredHeal.UsesUsed);
            Assert.IsTrue(restoredHeal.IsExhausted);
            Assert.AreEqual(5, restoredShield.GetSkillById("GuardSkill").CurrentCooldown);
            Assert.IsTrue(restoredShield.HasDamageBlock());
            Assert.AreEqual(1, restoredShield.GetRemainingDamageBlocks());
            Assert.IsTrue(restoredShield.IsDamageImmune());
            Assert.IsTrue(rawSavedJson.Contains("\"remainingBlocks\": 1", StringComparison.Ordinal));

            // Sword same-turn AttackBoost (ConsumeOnAttack == true) & 1-hit damage block preserved!
            Unit restoredSword = restoredSession.GetUnitById("P02");
            Assert.IsFalse(restoredSword.HasActed);
            Assert.IsTrue(restoredSword.HasDamageBlock());
            Assert.AreEqual(1, restoredSword.GetRemainingDamageBlocks());
            Assert.IsTrue(restoredSword.IsDamageImmune());
            Assert.AreEqual(1.35f, restoredSword.GetTotalAttackMultiplier(), 1e-5f);
            bool hasConsumeOnAttackBuff = false;
            for (int i = 0; i < restoredSword.ActiveBuffs.Count; i++)
            {
                if (restoredSword.ActiveBuffs[i].BuffType == BuffType.AttackBoost && restoredSword.ActiveBuffs[i].ConsumeOnAttack)
                {
                    hasConsumeOnAttackBuff = true;
                }
            }

            Assert.IsTrue(hasConsumeOnAttackBuff);

            // Verify restored 1-hit block absorbs Hit #1 (0 dmg) and expires so Hit #2 deals normal damage!
            Unit restoredEnemy = restoredSession.GetUnitById("E01");
            CombatResolution restoredHit1 = ruleEngine.ResolveAttack(restoredSession, restoredEnemy, restoredShield);
            bool shieldBlockAfterHit1 = restoredShield.HasDamageBlock();
            CombatResolution restoredHit2 = ruleEngine.ResolveAttack(restoredSession, restoredEnemy, restoredShield);
            Assert.AreEqual(0, restoredHit1.PrimaryDamage);
            Assert.IsFalse(shieldBlockAfterHit1);
            Assert.AreEqual(14, restoredHit2.PrimaryDamage); // Enemy Sword (Atk 23 * 1.24 = 28) vs Shield (Def 14) = 14
            Assert.AreEqual(110 - 14, restoredShield.CurrentHp);

            // Archer retreat position & RetreatShotSkill cooldown preserved
            Unit restoredArcher = restoredSession.GetUnitById("P03");
            Assert.AreEqual(new HexCoord(1, 4), restoredArcher.Position);
            Assert.AreEqual(4, restoredArcher.GetSkillById("RetreatShotSkill").CurrentCooldown);

            // Boss Phase 2 preserved
            Unit restoredBoss = restoredSession.GetUnitById("B01");
            Assert.AreEqual(130, restoredBoss.CurrentHp);
            Assert.IsTrue(restoredBoss.IsEnragedPhase);
            Assert.AreEqual(4, restoredBoss.GetTotalDefenseBonus());
            Assert.AreEqual(0.35f, restoredBoss.GetTotalDamageReduction(), 1e-5f);
        }

        [Test]
        public void CorruptedSaveAndConfigJson_ThrowDedicatedDomainExceptions()
        {
            // Arrange
            var storage = new JsonSaveStorage(_tempPersistentDir);
            var balanceLoader = new JsonBalanceLoader(_streamingAssetsRoot);
            var levelLoader = new JsonLevelLoader(_streamingAssetsRoot);
            BalanceConfig balance = balanceLoader.LoadBalanceConfig();
            LevelDefinition level1 = levelLoader.LoadLevel("level_01");
            var factory = new UnitFactory(balance, new RuleEngine(balance));

            string malformedJson = "{ \"schemaVersion\": \"1.0\", BROKEN_JSON";
            string wrongSchemaSave = "{ \"schemaVersion\": \"9.9\", \"savedAt\": \"2026-11-20T10:00:00Z\" }";
            string invalidHpSave = @"{
              ""schemaVersion"": ""1.0"",
              ""savedAt"": ""2026-11-20T10:00:00Z"",
              ""levelId"": ""level_01"",
              ""unlockedLevelIndex"": 1,
              ""campaignTotalScore"": 0,
              ""currentRound"": 1,
              ""currentPhase"": ""PlayerPhase"",
              ""battleMetrics"": { ""enemyKills"": 0, ""flankCount"": 0 },
              ""units"": [{
                ""instanceId"": ""P01"", ""faction"": ""Player"", ""unitClass"": ""Sword"", ""aiType"": null,
                ""position"": { ""q"": 1, ""r"": 2 },
                ""maxHp"": 100, ""currentHp"": 150, ""atk"": 26, ""def"": 8,
                ""movePoints"": 2, ""remainingMovePoints"": 2, ""hasMoved"": false, ""hasActed"": false,
                ""isEnragedPhase"": false, ""skillStates"": [], ""activeBuffs"": []
              }]
            }";

            string invalidHealUsesSave = @"{
              ""schemaVersion"": ""1.0"",
              ""savedAt"": ""2026-11-20T10:00:00Z"",
              ""levelId"": ""level_01"",
              ""unlockedLevelIndex"": 1,
              ""campaignTotalScore"": 0,
              ""currentRound"": 1,
              ""currentPhase"": ""PlayerPhase"",
              ""battleMetrics"": { ""enemyKills"": 0, ""flankCount"": 0 },
              ""units"": [{
                ""instanceId"": ""P01"", ""faction"": ""Player"", ""unitClass"": ""Sword"", ""aiType"": null,
                ""position"": { ""q"": 1, ""r"": 2 },
                ""maxHp"": 100, ""currentHp"": 90, ""atk"": 26, ""def"": 8,
                ""movePoints"": 2, ""remainingMovePoints"": 2, ""hasMoved"": false, ""hasActed"": false,
                ""isEnragedPhase"": false,
                ""skillStates"": [{ ""skillId"": ""HealSkill"", ""currentCooldown"": 0, ""usesUsed"": 2 }],
                ""activeBuffs"": []
              }]
            }";

            string levelWithEnemyOnObstacle = @"{
              ""schemaVersion"": ""1.0"", ""levelId"": ""bad_lvl"", ""levelIndex"": 1, ""title"": ""Bad"",
              ""gridWidth"": 11, ""gridHeight"": 8, ""maxSquadSlots"": 1, ""objectiveType"": ""Elimination"",
              ""targetTurns"": 0, ""parTurns"": 8, ""maxTurnLimit"": 14, ""baseClearScore"": 500, ""defensePoint"": null,
              ""playerSpawnTiles"": [{ ""q"": 0, ""r"": 2 }],
              ""specialTiles"": [{ ""q"": 4, ""r"": 2, ""terrain"": ""Obstacle"" }],
              ""enemies"": [{ ""instanceId"": ""E01"", ""unitClass"": ""Axe"", ""aiType"": ""Aggressive"", ""q"": 4, ""r"": 2, ""statMultiplier"": 1.0 }]
            }";

            string balanceWithForbiddenBerserker =
                File.ReadAllText(Path.Combine(_streamingAssetsRoot, "config", "balance.json"))
                    .Replace("\"Boss\": {", "\"Berserker\": {");

            string negativeBlocksSave = @"{
              ""schemaVersion"": ""1.0"",
              ""savedAt"": ""2026-11-20T10:00:00Z"",
              ""levelId"": ""level_01"",
              ""unlockedLevelIndex"": 1,
              ""campaignTotalScore"": 0,
              ""currentRound"": 1,
              ""currentPhase"": ""PlayerPhase"",
              ""battleMetrics"": { ""enemyKills"": 0, ""flankCount"": 0 },
              ""units"": [{
                ""instanceId"": ""P01"", ""faction"": ""Player"", ""unitClass"": ""Shield"", ""aiType"": null,
                ""position"": { ""q"": 0, ""r"": 3 },
                ""maxHp"": 130, ""currentHp"": 130, ""atk"": 18, ""def"": 14,
                ""movePoints"": 2, ""remainingMovePoints"": 2, ""hasMoved"": false, ""hasActed"": false,
                ""isEnragedPhase"": false, ""skillStates"": [],
                ""activeBuffs"": [{ ""buffType"": ""DamageImmunity"", ""damageReduction"": 1.0, ""remainingRounds"": 0, ""remainingBlocks"": -1 }]
              }]
            }";

            string invalidMpSave = @"{
              ""schemaVersion"": ""1.0"",
              ""savedAt"": ""2026-11-20T10:00:00Z"",
              ""levelId"": ""level_01"",
              ""unlockedLevelIndex"": 1,
              ""campaignTotalScore"": 0,
              ""currentRound"": 1,
              ""currentPhase"": ""PlayerPhase"",
              ""battleMetrics"": { ""enemyKills"": 0, ""flankCount"": 0 },
              ""units"": [{
                ""instanceId"": ""P01"", ""faction"": ""Player"", ""unitClass"": ""Sword"", ""aiType"": null,
                ""position"": { ""q"": 1, ""r"": 2 },
                ""maxHp"": 100, ""currentHp"": 90, ""atk"": 26, ""def"": 8,
                ""movePoints"": 3, ""remainingMovePoints"": 5, ""hasMoved"": false, ""hasActed"": false,
                ""isEnragedPhase"": false, ""skillStates"": [], ""activeBuffs"": []
              }]
            }";

            string savesDir = Path.Combine(_tempPersistentDir, "saves");
            Directory.CreateDirectory(savesDir);
            File.WriteAllText(Path.Combine(savesDir, "save_slot_1.json"), malformedJson);
            File.WriteAllText(Path.Combine(_tempPersistentDir, "highscores.json"), malformedJson);

            BattleSnapshot tamperedUsesSnapshot = storage.ParseAndValidateBattleSnapshot(invalidHealUsesSave);

            // Act & Assert
            Assert.Throws<SaveCorruptedException>(() => storage.LoadBattle());
            Assert.Throws<SaveCorruptedException>(() => storage.LoadHighScores());
            Assert.Throws<SaveCorruptedException>(() => storage.ParseAndValidateBattleSnapshot(wrongSchemaSave));
            Assert.Throws<SaveCorruptedException>(() => storage.ParseAndValidateBattleSnapshot(invalidHpSave));
            Assert.Throws<SaveCorruptedException>(() => storage.ParseAndValidateBattleSnapshot(invalidMpSave));
            Assert.Throws<SaveCorruptedException>(() => storage.ParseAndValidateBattleSnapshot(negativeBlocksSave));
            Assert.Throws<SaveCorruptedException>(() => BattleSession.FromSnapshot(level1, balance, tamperedUsesSnapshot, factory));
            Assert.Throws<InvalidLevelDataException>(() => levelLoader.ParseAndValidate(levelWithEnemyOnObstacle));
            Assert.Throws<InvalidLevelDataException>(() => balanceLoader.ParseAndValidate(balanceWithForbiddenBerserker));
        }

        [Test]
        public void UserFacingErrorFormatter_SanitizesTechnicalPathsAndDomainMessages()
        {
            // Arrange
            var configEx = new InvalidLevelDataException("Failed to read balance configuration file 'C:\\Secret\\StreamingAssets\\config\\balance.json'.");
            var saveEx = new SaveCorruptedException("Access denied writing file to 'D:\\Users\\Player\\AppData\\LocalLow\\saves\\save_slot_1.json'.");
            var moveEx = new InvalidMoveException("Destination (5, 4) is unreachable for unit 'P01' (blocked, occupied, or exceeds remaining MovePoints).");
            var deployEx = new InvalidMoveException("Spawn coordinate (4, 2) is outside the allowed first 2 deployment rows/lines of level 'level_01'.");

            // Act
            string startupMsg = UserFacingErrorFormatter.FormatStartupConfigError(configEx);
            string saveMsg = UserFacingErrorFormatter.FormatSaveError(saveEx);
            string moveMsg = UserFacingErrorFormatter.FormatInvalidMoveError(moveEx);
            string deployMsg = UserFacingErrorFormatter.FormatSquadSetupError(deployEx);

            // Assert — Friendly localized Vietnamese, zero filesystem paths or raw English stack/exception leaks
            Assert.IsFalse(startupMsg.Contains("C:\\", StringComparison.OrdinalIgnoreCase));
            Assert.IsFalse(startupMsg.Contains("Secret", StringComparison.OrdinalIgnoreCase));
            Assert.IsTrue(startupMsg.Contains("THỬ NẠP LẠI", StringComparison.Ordinal));

            Assert.IsFalse(saveMsg.Contains("D:\\", StringComparison.OrdinalIgnoreCase));
            Assert.IsFalse(saveMsg.Contains("AppData", StringComparison.OrdinalIgnoreCase));

            Assert.IsFalse(moveMsg.Contains("P01", StringComparison.Ordinal));
            Assert.IsTrue(moveMsg.Contains("không thể di chuyển", StringComparison.OrdinalIgnoreCase));

            Assert.IsTrue(deployMsg.Contains("2 hàng đầu", StringComparison.OrdinalIgnoreCase));
        }

        [Test]
        public void CorruptedStartupConfig_EntersPersistentStartupErrorScreenAndRecoversOnValidBootstrap()
        {
            // Arrange — Empty temp directory has no config/balance.json -> startup fails gracefully
            string brokenRoot = Path.Combine(_tempPersistentDir, "broken_streaming");
            Directory.CreateDirectory(brokenRoot);

            var go = new GameObject("StartupErrorTestRoot");
            try
            {
                HudView hud = go.AddComponent<HudView>();
                GameBootstrap bootstrap = go.AddComponent<GameBootstrap>();
                typeof(GameBootstrap)
                    .GetField("_hudView", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    ?.SetValue(bootstrap, hud);

                // Act 1: Bootstrap with corrupted/missing config directory (capture technical log cleanly without Console error noise)
                string capturedTechnicalLog = null;
                bootstrap.BootstrapDependencies(brokenRoot, _tempPersistentDir, msg => capturedTechnicalLog = msg);
                bool bootstrappedWhenBroken = bootstrap.IsBootstrapped;
                AppScreenState screenWhenBroken = hud.CurrentScreen;
                string startupErrorMsg = hud.LastStartupErrorMessage;

                // Act 2: Recover by re-bootstrapping with valid StreamingAssets
                bootstrap.BootstrapDependencies(_streamingAssetsRoot, _tempPersistentDir, msg => capturedTechnicalLog = msg);
                hud.HideStartupError();
                bool bootstrappedAfterRecovery = bootstrap.IsBootstrapped;

                // Assert — Technical detail logged (not swallowed), UI sanitized, StartupError shown & recovers cleanly
                Assert.IsFalse(bootstrappedWhenBroken);
                Assert.AreEqual(AppScreenState.StartupError, screenWhenBroken);
                Assert.IsNotNull(capturedTechnicalLog);
                Assert.IsTrue(capturedTechnicalLog.Contains("Failed to load balance/level configuration", StringComparison.Ordinal));
                Assert.IsFalse(string.IsNullOrWhiteSpace(startupErrorMsg));
                Assert.IsFalse(startupErrorMsg.Contains(brokenRoot, StringComparison.OrdinalIgnoreCase));
                Assert.IsTrue(bootstrappedAfterRecovery);
                Assert.IsNull(bootstrap.StartupErrorMessage);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void FiveSaveSlots_PersistIndependentlyWithCustomAndDefaultNamesAcrossRestarts()
        {
            // Arrange — Create two distinct battles (Level 1 Round 4 & Level 7 Round 2)
            var balanceLoader = new JsonBalanceLoader(_streamingAssetsRoot);
            var levelLoader = new JsonLevelLoader(_streamingAssetsRoot);
            BalanceConfig balance = balanceLoader.LoadBalanceConfig();
            LevelDefinition level1 = levelLoader.LoadLevel("level_01");
            LevelDefinition level7 = levelLoader.LoadLevel("level_07");
            var factory = new UnitFactory(balance, new RuleEngine(balance));

            BattleSession sessionL1 = CreateMinimalBattleSession(level1, balance, factory, round: 4, playerHpDamage: 22);
            BattleSession sessionL7 = CreateMinimalBattleSession(level7, balance, factory, round: 2, playerHpDamage: 40);

            DateTime t1 = new DateTime(2026, 11, 21, 9, 0, 0, DateTimeKind.Utc);
            DateTime t2 = new DateTime(2026, 11, 21, 9, 15, 0, DateTimeKind.Utc);
            BattleSnapshot snapL1 = sessionL1.CreateSnapshot(unlockedLevelIndex: 1, campaignTotalScore: 0, t1);
            BattleSnapshot snapL7 = sessionL7.CreateSnapshot(unlockedLevelIndex: 7, campaignTotalScore: 5200, t2);

            // Act — Save Slot 1 with custom name and Slot 2 with blank name (auto default), then reload from a new storage instance
            var writer = new JsonSaveStorage(_tempPersistentDir);
            int firstEmptyBefore = writer.FindFirstEmptySlot();
            SaveSlotInfo saved1 = writer.SaveBattleToSlot(1, snapL1, "  Màn 1 Lượt 4 - Tiền đồn \n ");
            int nextEmptyAfterSlot1 = writer.FindFirstEmptySlot();
            SaveSlotInfo saved2 = writer.SaveBattleToSlot(2, snapL7, "   ");

            var reopenedReader = new JsonSaveStorage(_tempPersistentDir);
            IReadOnlyList<SaveSlotInfo> allSlots = reopenedReader.GetSaveSlots();
            BattleSnapshot reloaded1 = reopenedReader.LoadBattleFromSlot(1);
            BattleSnapshot reloaded2 = reopenedReader.LoadBattleFromSlot(2);

            // Assert — Both saves coexist independently without overwriting each other, names normalized/defaulted cleanly
            Assert.AreEqual(5, reopenedReader.MaxSaveSlots);
            Assert.AreEqual(1, firstEmptyBefore);
            Assert.AreEqual(2, nextEmptyAfterSlot1);
            Assert.AreEqual(3, reopenedReader.FindFirstEmptySlot());
            Assert.IsFalse(reopenedReader.AreAllSlotsFull());
            Assert.AreEqual(5, allSlots.Count);

            Assert.AreEqual("Màn 1 Lượt 4 - Tiền đồn", saved1.SaveName);
            Assert.AreEqual("Màn 7 - Lượt 2", saved2.SaveName);

            Assert.AreEqual(SaveSlotStatus.Valid, allSlots[0].Status);
            Assert.AreEqual("Màn 1 Lượt 4 - Tiền đồn", allSlots[0].SaveName);
            Assert.AreEqual(1, allSlots[0].LevelNumber);
            Assert.AreEqual(4, allSlots[0].CurrentRound);
            Assert.AreEqual(1, allSlots[0].AlivePlayerUnits);
            Assert.AreEqual(1, allSlots[0].AliveEnemyUnits);

            Assert.AreEqual(SaveSlotStatus.Valid, allSlots[1].Status);
            Assert.AreEqual("Màn 7 - Lượt 2", allSlots[1].SaveName);
            Assert.AreEqual(7, allSlots[1].LevelNumber);
            Assert.AreEqual(2, allSlots[1].CurrentRound);

            Assert.AreEqual(SaveSlotStatus.Empty, allSlots[2].Status);
            Assert.AreEqual(SaveSlotStatus.Empty, allSlots[3].Status);
            Assert.AreEqual(SaveSlotStatus.Empty, allSlots[4].Status);

            Assert.AreEqual("level_01", reloaded1.LevelId);
            Assert.AreEqual(4, reloaded1.CurrentRound);
            Assert.AreEqual(83, reloaded1.Units[0].CurrentHp); // Sword 105 - 22 = 83

            Assert.AreEqual("level_07", reloaded2.LevelId);
            Assert.AreEqual(2, reloaded2.CurrentRound);
            Assert.AreEqual(65, reloaded2.Units[0].CurrentHp); // Sword 105 - 40 = 65
        }

        [Test]
        public void SixthSaveWhenAllFiveSlotsFull_DeletesSelectedOldSlotPermanentlyAndSavesNewBattleIntoFreedSlot()
        {
            // Arrange — Fill all 5 slots with distinct rounds (Rounds 1..5)
            var balanceLoader = new JsonBalanceLoader(_streamingAssetsRoot);
            var levelLoader = new JsonLevelLoader(_streamingAssetsRoot);
            BalanceConfig balance = balanceLoader.LoadBalanceConfig();
            LevelDefinition level1 = levelLoader.LoadLevel("level_01");
            LevelDefinition level5 = levelLoader.LoadLevel("level_05");
            var factory = new UnitFactory(balance, new RuleEngine(balance));
            var storage = new JsonSaveStorage(_tempPersistentDir);

            for (int slot = 1; slot <= 5; slot++)
            {
                BattleSession s = CreateMinimalBattleSession(level1, balance, factory, round: slot, playerHpDamage: slot * 5);
                storage.SaveBattleToSlot(slot, s.CreateSnapshot(1, 0), $"Bản lưu cũ số {slot}");
            }

            bool fullBeforeSixth = storage.AreAllSlotsFull();
            int emptyBeforeSixth = storage.FindFirstEmptySlot();

            // Prepare 6th battle save (Level 5, Round 9) to replace Slot 3 after deleting Slot 3 permanently
            BattleSession sixthSession = CreateMinimalBattleSession(level5, balance, factory, round: 9, playerHpDamage: 33);
            BattleSnapshot sixthSnapshot = sixthSession.CreateSnapshot(unlockedLevelIndex: 5, campaignTotalScore: 3100);

            // Act — Permanently delete Slot 3 and save the 6th battle into Slot 3
            SaveSlotInfo replacedInfo = storage.DeleteAndSaveBattleToSlot(3, sixthSnapshot, "Thủ cổng Lượt 9");
            IReadOnlyList<SaveSlotInfo> slotsAfter = new JsonSaveStorage(_tempPersistentDir).GetSaveSlots();
            BattleSnapshot loadedSlot3 = new JsonSaveStorage(_tempPersistentDir).LoadBattleFromSlot(3);

            // Assert — Slot 3 permanently replaced by 6th save; Slots 1, 2, 4, 5 untouched
            Assert.IsTrue(fullBeforeSixth);
            Assert.AreEqual(-1, emptyBeforeSixth);
            Assert.AreEqual(3, replacedInfo.SlotIndex);
            Assert.AreEqual("Thủ cổng Lượt 9", replacedInfo.SaveName);

            Assert.AreEqual("Bản lưu cũ số 1", slotsAfter[0].SaveName);
            Assert.AreEqual(1, slotsAfter[0].CurrentRound);
            Assert.AreEqual("Bản lưu cũ số 2", slotsAfter[1].SaveName);
            Assert.AreEqual(2, slotsAfter[1].CurrentRound);

            Assert.AreEqual("Thủ cổng Lượt 9", slotsAfter[2].SaveName);
            Assert.AreEqual("level_05", slotsAfter[2].LevelId);
            Assert.AreEqual(5, slotsAfter[2].LevelNumber);
            Assert.AreEqual(9, slotsAfter[2].CurrentRound);
            Assert.AreEqual(72, loadedSlot3.Units[0].CurrentHp); // Sword 105 - 33 = 72

            Assert.AreEqual("Bản lưu cũ số 4", slotsAfter[3].SaveName);
            Assert.AreEqual(4, slotsAfter[3].CurrentRound);
            Assert.AreEqual("Bản lưu cũ số 5", slotsAfter[4].SaveName);
            Assert.AreEqual(5, slotsAfter[4].CurrentRound);
        }

        [Test]
        public void CorruptedAndMissingFieldSlotFiles_AreReportedSafelyWithoutCrashingValidSlots()
        {
            // Arrange — Slot 1 valid, Slot 2 malformed JSON, Slot 3 legacy valid JSON (missing optional saveName),
            // Slot 4 missing required 'units' field, Slot 5 empty
            var balanceLoader = new JsonBalanceLoader(_streamingAssetsRoot);
            var levelLoader = new JsonLevelLoader(_streamingAssetsRoot);
            BalanceConfig balance = balanceLoader.LoadBalanceConfig();
            LevelDefinition level2 = levelLoader.LoadLevel("level_02");
            var factory = new UnitFactory(balance, new RuleEngine(balance));
            var storage = new JsonSaveStorage(_tempPersistentDir);

            BattleSession validSession = CreateMinimalBattleSession(level2, balance, factory, round: 3, playerHpDamage: 10);
            storage.SaveBattleToSlot(1, validSession.CreateSnapshot(2, 500), "Rừng phục kích L3");

            string savesDir = Path.Combine(_tempPersistentDir, "saves");
            File.WriteAllText(Path.Combine(savesDir, "save_slot_2.json"), "{ BROKEN_JSON_CORRUPTED");

            string legacySaveWithoutName = @"{
              ""schemaVersion"": ""1.0"",
              ""savedAt"": ""2026-11-21T10:00:00Z"",
              ""levelId"": ""level_03"",
              ""unlockedLevelIndex"": 3,
              ""campaignTotalScore"": 900,
              ""currentRound"": 5,
              ""currentPhase"": ""PlayerPhase"",
              ""battleMetrics"": { ""enemyKills"": 1, ""flankCount"": 0 },
              ""units"": [{
                ""instanceId"": ""P01"", ""faction"": ""Player"", ""unitClass"": ""Sword"", ""aiType"": null,
                ""position"": { ""q"": 0, ""r"": 2 },
                ""maxHp"": 100, ""currentHp"": 95, ""atk"": 26, ""def"": 8,
                ""movePoints"": 2, ""remainingMovePoints"": 2, ""hasMoved"": false, ""hasActed"": false,
                ""isEnragedPhase"": false, ""skillStates"": [], ""activeBuffs"": []
              }]
            }";
            File.WriteAllText(Path.Combine(savesDir, "save_slot_3.json"), legacySaveWithoutName);

            string missingUnitsFieldSave = @"{
              ""schemaVersion"": ""1.0"",
              ""saveName"": ""Thiếu danh sách quân"",
              ""savedAt"": ""2026-11-21T10:00:00Z"",
              ""levelId"": ""level_01"",
              ""unlockedLevelIndex"": 1,
              ""campaignTotalScore"": 0,
              ""currentRound"": 2,
              ""currentPhase"": ""PlayerPhase"",
              ""battleMetrics"": { ""enemyKills"": 0, ""flankCount"": 0 }
            }";
            File.WriteAllText(Path.Combine(savesDir, "save_slot_4.json"), missingUnitsFieldSave);

            // Act — Scan all 5 slots safely (must NEVER throw!) and verify corrupted slots throw SaveCorruptedException on direct load
            IReadOnlyList<SaveSlotInfo> slots = storage.GetSaveSlots();
            BattleSnapshot loadedSlot1 = storage.LoadBattleFromSlot(1);
            BattleSnapshot loadedSlot3 = storage.LoadBattleFromSlot(3);

            // Assert
            Assert.AreEqual(5, slots.Count);
            Assert.AreEqual(SaveSlotStatus.Valid, slots[0].Status);
            Assert.AreEqual("Rừng phục kích L3", slots[0].SaveName);
            Assert.AreEqual("level_02", loadedSlot1.LevelId);

            Assert.AreEqual(SaveSlotStatus.Corrupted, slots[1].Status);
            Assert.IsFalse(slots[1].IsLoadable);
            Assert.IsTrue(slots[1].IsOccupied);
            Assert.Throws<SaveCorruptedException>(() => storage.LoadBattleFromSlot(2));

            Assert.AreEqual(SaveSlotStatus.Valid, slots[2].Status);
            Assert.AreEqual("Màn 3 - Lượt 5", slots[2].SaveName);
            Assert.AreEqual(3, slots[2].LevelNumber);
            Assert.AreEqual(5, slots[2].CurrentRound);
            Assert.AreEqual("level_03", loadedSlot3.LevelId);

            Assert.AreEqual(SaveSlotStatus.Corrupted, slots[3].Status);
            Assert.IsFalse(slots[3].IsLoadable);
            Assert.Throws<SaveCorruptedException>(() => storage.LoadBattleFromSlot(4));

            Assert.AreEqual(SaveSlotStatus.Empty, slots[4].Status);
            Assert.AreEqual(5, storage.FindFirstEmptySlot());
        }

        [Test]
        public void GameBootstrapFiveSlotWorkflow_HandlesSaveFullCancelReplaceLoadAndCorruptedSafely()
        {
            // Arrange — Spin up headless GameBootstrap + HudView + BattleController backed by real temp disk folder
            var go = new GameObject("FiveSlotBootstrapTestRoot");
            try
            {
                BattleController battleController = go.AddComponent<BattleController>();
                HudView hud = go.AddComponent<HudView>();
                GameBootstrap bootstrap = go.AddComponent<GameBootstrap>();
                var inputAdapter = go.AddComponent<HexStrategy.App.Input.UnityInputAdapter>();

                SetPrivateField(bootstrap, "_battleController", battleController);
                SetPrivateField(bootstrap, "_inputAdapter", inputAdapter);
                SetPrivateField(bootstrap, "_hudView", hud);

                var capturedErrors = new List<string>();
                bootstrap.BootstrapDependencies(_streamingAssetsRoot, _tempPersistentDir, msg => capturedErrors.Add(msg));
                Assert.IsTrue(bootstrap.IsBootstrapped);

                // Start Level 1 and confirm deployment so we are in PlayerPhase
                LevelDefinition level1 = bootstrap.CampaignLevels[0];
                var squad1 = new List<SquadSlotSelection>
                {
                    new SquadSlotSelection(UnitClass.Sword, level1.PlayerSpawnTiles[0]),
                    new SquadSlotSelection(UnitClass.Archer, level1.PlayerSpawnTiles[1])
                };
                bootstrap.BuildBattleController(level1.LevelId, squad1);
                battleController.TurnManager.ConfirmDeployment();

                // Act 1: Save 5 distinct slots via GameBootstrap workflow
                for (int i = 1; i <= 5; i++)
                {
                    bootstrap.OpenSaveSlotMenu();
                    Assert.AreEqual(SaveLoadModalMode.SaveNew, hud.CurrentSaveLoadModalMode);
                    bool saved = bootstrap.SavePendingBattleToEmptySlot(i, $"Chiến dịch Ô {i}");
                    Assert.IsTrue(saved);
                    Assert.IsFalse(hud.IsSaveLoadModalOpen);
                }

                // Act 2: Attempt 6th save -> must open SaveFullReplace modal; then Cancel -> all 5 files stay intact
                bootstrap.OpenSaveSlotMenu();
                SaveLoadModalMode modeOnSixthSave = hud.CurrentSaveLoadModalMode;
                bootstrap.CancelSaveLoadModal();
                bool isOpenAfterCancel = hud.IsSaveLoadModalOpen;
                IReadOnlyList<SaveSlotInfo> slotsAfterCancel = bootstrap.GetSaveSlots();

                // Act 3: Unlock levels & attempt 6th save again on Level 2 -> delete Slot 2 permanently & save new file there
                Assert.IsTrue(bootstrap.TryRedeemUnlockCode(CampaignProfile.UnlockAllLevelsCode, out _));
                LevelDefinition level2 = bootstrap.CampaignLevels[1];
                var squad2 = new List<SquadSlotSelection>
                {
                    new SquadSlotSelection(UnitClass.Lance, level2.PlayerSpawnTiles[0]),
                    new SquadSlotSelection(UnitClass.Shield, level2.PlayerSpawnTiles[1])
                };
                bootstrap.BuildBattleController(level2.LevelId, squad2);
                battleController.TurnManager.ConfirmDeployment();
                bootstrap.OpenSaveSlotMenu();
                bool replacedSlot2 = bootstrap.ReplaceSaveSlotWithPendingBattle(2, "Màn 2 - Phục kích mới");

                // Act 4: Corrupt Slot 4 on disk and verify OpenLoadSlotMenu + LoadSavedBattleFromSlot(4) never crash
                File.WriteAllText(Path.Combine(_tempPersistentDir, "saves", "save_slot_4.json"), "{ invalid");
                bootstrap.OpenLoadSlotMenu();
                SaveLoadModalMode loadModalMode = hud.CurrentSaveLoadModalMode;
                bool loadCorruptedResult = bootstrap.LoadSavedBattleFromSlot(4);
                string corruptedNotification = hud.LastNotification;

                // Act 5: Load valid Slot 2 (Level 2) from Load menu
                bool loadValidSlot2 = bootstrap.LoadSavedBattleFromSlot(2);
                string restoredLevelId = battleController.TurnManager.Session.LevelId;

                // Assert
                Assert.AreEqual(SaveLoadModalMode.SaveFullReplace, modeOnSixthSave);
                Assert.IsFalse(isOpenAfterCancel);
                Assert.AreEqual("Chiến dịch Ô 2", slotsAfterCancel[1].SaveName);

                Assert.IsTrue(replacedSlot2);
                IReadOnlyList<SaveSlotInfo> finalSlots = bootstrap.GetSaveSlots();
                Assert.AreEqual("Màn 2 - Phục kích mới", finalSlots[1].SaveName);
                Assert.AreEqual("level_02", finalSlots[1].LevelId);
                Assert.AreEqual("Chiến dịch Ô 1", finalSlots[0].SaveName);
                Assert.AreEqual(SaveSlotStatus.Corrupted, finalSlots[3].Status);

                Assert.AreEqual(SaveLoadModalMode.Load, loadModalMode);
                Assert.IsFalse(loadCorruptedResult);
                Assert.IsTrue(capturedErrors.Exists(m => m.Contains("Save slot 4 corrupted", StringComparison.Ordinal)));
                Assert.IsFalse(string.IsNullOrWhiteSpace(corruptedNotification));
                Assert.IsFalse(corruptedNotification.Contains(_tempPersistentDir, StringComparison.OrdinalIgnoreCase));

                Assert.IsTrue(loadValidSlot2);
                Assert.AreEqual("level_02", restoredLevelId);
                Assert.IsFalse(hud.IsSaveLoadModalOpen);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void FiveSaveSlots_PreserveExactRemainingMovePointsAcrossAllSlotsAndReplayResetsMp()
        {
            // Arrange — Save 5 independent battles with distinct partial MP values across all 5 slots:
            // Slot 1: Sword 3/3 MP, Shield 2/2 MP
            // Slot 2: Sword 2/3 MP, Shield 1/2 MP
            // Slot 3: Sword 1/3 MP, Shield 0/2 MP
            // Slot 4: Sword 0/3 MP, Shield 2/2 MP
            // Slot 5: Sword 2/3 MP, Shield 0/2 MP
            var balanceLoader = new JsonBalanceLoader(_streamingAssetsRoot);
            var levelLoader = new JsonLevelLoader(_streamingAssetsRoot);
            BalanceConfig balance = balanceLoader.LoadBalanceConfig();
            LevelDefinition level1 = levelLoader.LoadLevel("level_01");
            var ruleEngine = new RuleEngine(balance);
            var factory = new UnitFactory(balance, ruleEngine);
            var storage = new JsonSaveStorage(_tempPersistentDir);

            (int swordSpend, int shieldSpend)[] slotMpScenarios =
            {
                (0, 0),
                (1, 1),
                (2, 2),
                (3, 0),
                (1, 2)
            };

            for (int i = 0; i < slotMpScenarios.Length; i++)
            {
                int slotIndex = i + 1;
                var session = new BattleSession(level1, balance, factory.CreatePlayerTacticalSkills());
                Unit sword = factory.CreateUnit("P01", Faction.Player, UnitClass.Sword, new HexCoord(0, 1));
                Unit shield = factory.CreateUnit("P02", Faction.Player, UnitClass.Shield, new HexCoord(0, 3));
                Unit enemy = factory.CreateUnit("E01", Faction.Enemy, UnitClass.Axe, new HexCoord(6, 2), AIType.Aggressive);
                session.RegisterUnit(sword);
                session.RegisterUnit(shield);
                session.RegisterUnit(enemy);
                session.CaptureCurrentDeployment();

                if (slotMpScenarios[i].swordSpend > 0)
                {
                    HexCoord dest = new HexCoord(slotMpScenarios[i].swordSpend, 1);
                    session.Grid.MoveUnit(sword, dest);
                    sword.MoveTo(dest, slotMpScenarios[i].swordSpend);
                }

                if (slotMpScenarios[i].shieldSpend > 0)
                {
                    HexCoord dest = new HexCoord(slotMpScenarios[i].shieldSpend, 3);
                    session.Grid.MoveUnit(shield, dest);
                    shield.MoveTo(dest, slotMpScenarios[i].shieldSpend);
                }

                BattleSnapshot snap = session.CreateSnapshot(unlockedLevelIndex: 1, campaignTotalScore: 0);
                storage.SaveBattleToSlot(slotIndex, snap, $"MP Slot {slotIndex}");
            }

            // Act & Assert — Reload all 5 slots from a fresh JsonSaveStorage and verify exact MP fidelity
            var reloadedStorage = new JsonSaveStorage(_tempPersistentDir);
            for (int i = 0; i < slotMpScenarios.Length; i++)
            {
                int slotIndex = i + 1;
                BattleSnapshot loadedSnap = reloadedStorage.LoadBattleFromSlot(slotIndex);
                BattleSession restored = BattleSession.FromSnapshot(level1, balance, loadedSnap, factory);

                Unit restoredSword = restored.GetUnitById("P01");
                Unit restoredShield = restored.GetUnitById("P02");

                int expectedSwordRemaining = 3 - slotMpScenarios[i].swordSpend;
                int expectedShieldRemaining = 2 - slotMpScenarios[i].shieldSpend;

                Assert.AreEqual(3, restoredSword.MovePoints, $"Slot {slotIndex} Sword max MP");
                Assert.AreEqual(expectedSwordRemaining, restoredSword.RemainingMovePoints, $"Slot {slotIndex} Sword remaining MP");
                Assert.AreEqual(expectedSwordRemaining > 0, restoredSword.CanMoveMore, $"Slot {slotIndex} Sword CanMoveMore");

                Assert.AreEqual(2, restoredShield.MovePoints, $"Slot {slotIndex} Shield max MP");
                Assert.AreEqual(expectedShieldRemaining, restoredShield.RemainingMovePoints, $"Slot {slotIndex} Shield remaining MP");
                Assert.AreEqual(expectedShieldRemaining > 0, restoredShield.CanMoveMore, $"Slot {slotIndex} Shield CanMoveMore");
            }

            // Act & Assert — Replay/Reset creates fresh units with full MP restored (0 carry-over)
            var replaySession = new BattleSession(level1, balance, factory.CreatePlayerTacticalSkills());
            Unit freshSword = factory.CreateUnit("P01", Faction.Player, UnitClass.Sword, new HexCoord(0, 1));
            Unit freshShield = factory.CreateUnit("P02", Faction.Player, UnitClass.Shield, new HexCoord(0, 3));
            replaySession.RegisterUnit(freshSword);
            replaySession.RegisterUnit(freshShield);

            Assert.AreEqual(3, freshSword.RemainingMovePoints);
            Assert.AreEqual(2, freshShield.RemainingMovePoints);
            Assert.IsFalse(freshSword.HasMoved);
            Assert.IsFalse(freshShield.HasMoved);
        }

        [Test]
        public void SaveLoadRoundTrip_PreservesLancePendingMpPenaltyAcrossTurnsAndReplayResetsCleanly()
        {
            // Arrange — Player Lance casts PiercingThrustSkill on Enemy Sword (3 MP) -> PendingMpPenalty == 1.
            // Save while pending across slots, reload preserves PendingMpPenalty;
            // tick Enemy's next turn -> RemainingMovePoints = 2, MaxMP = 3 (immutable), PendingMpPenalty = 0 immediately;
            // save & reload again -> still 2/3 MP; tick next turn -> full 3/3 MP restored; Clean Replay starts at 3/3 & 0 penalty.
            var balanceLoader = new JsonBalanceLoader(_streamingAssetsRoot);
            var levelLoader = new JsonLevelLoader(_streamingAssetsRoot);
            BalanceConfig balance = balanceLoader.LoadBalanceConfig();
            LevelDefinition level1 = levelLoader.LoadLevel("level_01");
            var ruleEngine = new RuleEngine(balance);
            var factory = new UnitFactory(balance, ruleEngine);
            var storage = new JsonSaveStorage(_tempPersistentDir);

            var session = new BattleSession(level1, balance, factory.CreatePlayerTacticalSkills());
            Unit lance = factory.CreateUnit("P01", Faction.Player, UnitClass.Lance, new HexCoord(1, 2));
            Unit enemySword = factory.CreateUnit("E01", Faction.Enemy, UnitClass.Sword, new HexCoord(2, 2), AIType.Aggressive);
            session.RegisterUnit(lance);
            session.RegisterUnit(enemySword);
            session.CaptureCurrentDeployment();

            lance.GetSkillById("PiercingThrustSkill").Execute(session, lance, enemySword.Position);

            // Act 1 — Save & reload while PendingMpPenalty == 1 (slot 1 and slot 5 to verify 5-slot support)
            BattleSnapshot snapPending = session.CreateSnapshot(1, 0, playerName: "Lý Thường Kiệt");
            storage.SaveBattleToSlot(1, snapPending, "Lance Pending Debuff");
            storage.SaveBattleToSlot(5, snapPending, "Lance Pending Slot5");
            SaveSlotInfo slotInfo = new JsonSaveStorage(_tempPersistentDir).GetSaveSlotInfo(1);
            BattleSnapshot loadedPending = new JsonSaveStorage(_tempPersistentDir).LoadBattleFromSlot(5);
            BattleSession restoredPending = BattleSession.FromSnapshot(level1, balance, loadedPending, factory);
            Unit restoredEnemyPending = restoredPending.GetUnitById("E01");
            int pendingAfterReload = restoredEnemyPending.PendingMpPenalty;
            int maxMpWhilePending = restoredEnemyPending.MovePoints;

            // Act 2 — Enemy's next turn starts -> RemainingMovePoints drops 3 -> 2, PendingMpPenalty immediately resets to 0, MovePoints stays 3
            restoredEnemyPending.TickTurnStart();
            int remainingMpOnPenalizedTurn = restoredEnemyPending.RemainingMovePoints;
            int maxMpOnPenalizedTurn = restoredEnemyPending.MovePoints;
            int pendingAfterFirstTick = restoredEnemyPending.PendingMpPenalty;

            BattleSnapshot snapActive = restoredPending.CreateSnapshot(1, 0, playerName: "Lý Thường Kiệt");
            storage.SaveBattleToSlot(2, snapActive, "Lance Penalized Turn");
            BattleSnapshot loadedPenalized = new JsonSaveStorage(_tempPersistentDir).LoadBattleFromSlot(2);
            BattleSession restoredPenalized = BattleSession.FromSnapshot(level1, balance, loadedPenalized, factory);
            Unit restoredEnemyAfterSecondReload = restoredPenalized.GetUnitById("E01");
            int remainingMpAfterSecondReload = restoredEnemyAfterSecondReload.RemainingMovePoints;
            int maxMpAfterSecondReload = restoredEnemyAfterSecondReload.MovePoints;
            int pendingAfterSecondReload = restoredEnemyAfterSecondReload.PendingMpPenalty;

            // Act 3 — Turn after penalized turn -> restores full 3/3 MovePoints; Replay creates clean enemy at 3/3 & 0 penalty
            restoredEnemyAfterSecondReload.TickTurnStart();
            Unit replayFreshEnemy = factory.CreateUnit("E01", Faction.Enemy, UnitClass.Sword, new HexCoord(2, 2), AIType.Aggressive);

            // Assert
            Assert.AreEqual("Lý Thường Kiệt", loadedPending.PlayerName);
            Assert.AreEqual("Lý Thường Kiệt", slotInfo.PlayerName);
            Assert.AreEqual(1, pendingAfterReload);
            Assert.AreEqual(3, maxMpWhilePending);

            Assert.AreEqual(2, remainingMpOnPenalizedTurn);
            Assert.AreEqual(3, maxMpOnPenalizedTurn);
            Assert.AreEqual(0, pendingAfterFirstTick);
            Assert.AreEqual(2, remainingMpAfterSecondReload);
            Assert.AreEqual(3, maxMpAfterSecondReload);
            Assert.AreEqual(0, pendingAfterSecondReload);

            Assert.AreEqual(3, restoredEnemyAfterSecondReload.MovePoints);
            Assert.AreEqual(3, restoredEnemyAfterSecondReload.RemainingMovePoints);
            Assert.AreEqual(0, restoredEnemyAfterSecondReload.PendingMpPenalty);

            Assert.AreEqual(3, replayFreshEnemy.MovePoints);
            Assert.AreEqual(3, replayFreshEnemy.RemainingMovePoints);
            Assert.AreEqual(0, replayFreshEnemy.PendingMpPenalty);
        }

        [Test]
        public void CampaignProgression_SequentialLevelUnlockPersistsAcrossRestartsAndRejectsLockedLevels()
        {
            // Arrange — Fresh GameBootstrap backed by clean persistentDir starts at UnlockedLevelIndex == 1
            var go1 = new GameObject("SeqUnlockTest1");
            var go2 = new GameObject("SeqUnlockTest2");
            try
            {
                BattleController bc1 = go1.AddComponent<BattleController>();
                HudView hud1 = go1.AddComponent<HudView>();
                GameBootstrap bootstrap1 = go1.AddComponent<GameBootstrap>();
                var input1 = go1.AddComponent<HexStrategy.App.Input.UnityInputAdapter>();
                SetPrivateField(bootstrap1, "_battleController", bc1);
                SetPrivateField(bootstrap1, "_inputAdapter", input1);
                SetPrivateField(bootstrap1, "_hudView", hud1);
                SetPrivateField(bootstrap1, "_battleResultDelaySeconds", 0f);
                bootstrap1.BootstrapDependencies(_streamingAssetsRoot, _tempPersistentDir);

                LevelDefinition level1 = bootstrap1.CampaignLevels[0];
                LevelDefinition level2 = bootstrap1.CampaignLevels[1];
                var squad1 = new[] { new SquadSlotSelection(UnitClass.Sword, level1.PlayerSpawnTiles[0]) };
                var squad2 = new[] { new SquadSlotSelection(UnitClass.Sword, level2.PlayerSpawnTiles[0]) };

                // Act 1 — Attempt to start locked Level 2 before clearing Level 1 -> MUST throw InvalidMoveException!
                int unlockedInitially = bootstrap1.UnlockedLevelIndex;
                Assert.Throws<InvalidMoveException>(() => bootstrap1.BuildBattleController(level2.LevelId, squad2));

                // Act 2 — Clear Level 1 (Victory) -> unlocks Level 2 and persists to campaign_profile.json
                bootstrap1.BuildBattleController(level1.LevelId, squad1);
                bc1.TurnManager.ConfirmDeployment();
                bootstrap1.OnBattleEnded(BattleOutcome.Victory, new ScoreBreakdown(500, 100, 150, 200, 0));
                int unlockedAfterVictory = bootstrap1.UnlockedLevelIndex;

                // Act 3 — Restart into a fresh GameBootstrap instance reading same persistentDir
                BattleController bc2 = go2.AddComponent<BattleController>();
                HudView hud2 = go2.AddComponent<HudView>();
                GameBootstrap bootstrap2 = go2.AddComponent<GameBootstrap>();
                var input2 = go2.AddComponent<HexStrategy.App.Input.UnityInputAdapter>();
                SetPrivateField(bootstrap2, "_battleController", bc2);
                SetPrivateField(bootstrap2, "_inputAdapter", input2);
                SetPrivateField(bootstrap2, "_hudView", hud2);
                bootstrap2.BootstrapDependencies(_streamingAssetsRoot, _tempPersistentDir);

                // Assert — Level 2 is now unlocked across restart, Level 3 remains locked!
                Assert.AreEqual(1, unlockedInitially);
                Assert.AreEqual(2, unlockedAfterVictory);
                Assert.AreEqual(2, bootstrap2.UnlockedLevelIndex);
                Assert.DoesNotThrow(() => bootstrap2.BuildBattleController(level2.LevelId, squad2));
                LevelDefinition level3 = bootstrap2.CampaignLevels[2];
                var squad3 = new[] { new SquadSlotSelection(UnitClass.Sword, level3.PlayerSpawnTiles[0]) };
                Assert.Throws<InvalidMoveException>(() => bootstrap2.BuildBattleController(level3.LevelId, squad3));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go1);
                UnityEngine.Object.DestroyImmediate(go2);
            }
        }

        [Test]
        public void SettingsUnlockCode_Code202418848UnlocksAll7LevelsPersistently_AndWrongCodeIsRejected()
        {
            // Arrange
            var go1 = new GameObject("UnlockCodeTest1");
            var go2 = new GameObject("UnlockCodeTest2");
            try
            {
                BattleController bc1 = go1.AddComponent<BattleController>();
                HudView hud1 = go1.AddComponent<HudView>();
                GameBootstrap bootstrap1 = go1.AddComponent<GameBootstrap>();
                var input1 = go1.AddComponent<HexStrategy.App.Input.UnityInputAdapter>();
                SetPrivateField(bootstrap1, "_battleController", bc1);
                SetPrivateField(bootstrap1, "_inputAdapter", input1);
                SetPrivateField(bootstrap1, "_hudView", hud1);
                bootstrap1.BootstrapDependencies(_streamingAssetsRoot, _tempPersistentDir);

                // Act 1 — Wrong codes rejected cleanly, progression stays at 1
                bool emptyResult = bootstrap1.TryRedeemUnlockCode("   ", out _);
                bool wrongResult = bootstrap1.TryRedeemUnlockCode("202418849", out string wrongMsg);
                int unlockedAfterWrong = bootstrap1.UnlockedLevelIndex;

                // Act 2 — Valid code "202418848" (even with surrounding whitespace) unlocks all 7 levels persistently
                bool validResult = bootstrap1.TryRedeemUnlockCode("  202418848  ", out string okMsg);
                int unlockedAfterValid = bootstrap1.UnlockedLevelIndex;

                // Act 3 — Fresh GameBootstrap instance reads persisted campaign_profile.json -> all 7 levels unlocked
                BattleController bc2 = go2.AddComponent<BattleController>();
                HudView hud2 = go2.AddComponent<HudView>();
                GameBootstrap bootstrap2 = go2.AddComponent<GameBootstrap>();
                var input2 = go2.AddComponent<HexStrategy.App.Input.UnityInputAdapter>();
                SetPrivateField(bootstrap2, "_battleController", bc2);
                SetPrivateField(bootstrap2, "_inputAdapter", input2);
                SetPrivateField(bootstrap2, "_hudView", hud2);
                bootstrap2.BootstrapDependencies(_streamingAssetsRoot, _tempPersistentDir);

                LevelDefinition level7 = bootstrap2.CampaignLevels[6];
                var squad7 = new[] { new SquadSlotSelection(UnitClass.Sword, level7.PlayerSpawnTiles[0]) };

                // Assert
                Assert.IsFalse(emptyResult);
                Assert.IsFalse(wrongResult);
                Assert.IsFalse(string.IsNullOrWhiteSpace(wrongMsg));
                Assert.AreEqual(1, unlockedAfterWrong);

                Assert.IsTrue(validResult);
                Assert.IsTrue(okMsg.Contains("7/7", StringComparison.Ordinal));
                Assert.AreEqual(7, unlockedAfterValid);
                Assert.AreEqual(7, bootstrap2.UnlockedLevelIndex);
                Assert.DoesNotThrow(() => bootstrap2.BuildBattleController(level7.LevelId, squad7));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go1);
                UnityEngine.Object.DestroyImmediate(go2);
            }
        }

        [Test]
        public void PlayerNameValidation_Enforces1To20CharsWithTrim_AndPersistsToProfileAndHighScores()
        {
            // Arrange — Boundary test values: empty, spaces-only, 1 char, trimmed valid, exact 20 chars, 21 chars
            string exactly20 = "12345678901234567890";
            string tooLong21 = "123456789012345678901";

            // Act & Assert — Pure Core CampaignProfile validation
            Assert.IsFalse(CampaignProfile.TryValidatePlayerName(null, out _, out _));
            Assert.IsFalse(CampaignProfile.TryValidatePlayerName("", out _, out _));
            Assert.IsFalse(CampaignProfile.TryValidatePlayerName("     ", out _, out _));
            Assert.IsFalse(CampaignProfile.TryValidatePlayerName(tooLong21, out _, out _));

            Assert.IsTrue(CampaignProfile.TryValidatePlayerName("A", out string norm1, out _));
            Assert.AreEqual("A", norm1);
            Assert.IsTrue(CampaignProfile.TryValidatePlayerName("  " + exactly20 + "  ", out string norm20, out _));
            Assert.AreEqual(exactly20, norm20);
            Assert.IsTrue(CampaignProfile.TryValidatePlayerName("  Trần Hưng Đạo  ", out string normVi, out _));
            Assert.AreEqual("Trần Hưng Đạo", normVi);

            // Integration through GameBootstrap -> persisted CampaignProfile + HighScore submission
            var go = new GameObject("PlayerNameTest");
            try
            {
                BattleController bc = go.AddComponent<BattleController>();
                HudView hud = go.AddComponent<HudView>();
                GameBootstrap bootstrap = go.AddComponent<GameBootstrap>();
                var input = go.AddComponent<HexStrategy.App.Input.UnityInputAdapter>();
                SetPrivateField(bootstrap, "_battleController", bc);
                SetPrivateField(bootstrap, "_inputAdapter", input);
                SetPrivateField(bootstrap, "_hudView", hud);
                SetPrivateField(bootstrap, "_battleResultDelaySeconds", 0f);
                bootstrap.BootstrapDependencies(_streamingAssetsRoot, _tempPersistentDir);

                Assert.IsFalse(bootstrap.ConfirmNewCampaignPlayerName("   "));
                Assert.IsFalse(bootstrap.ConfirmNewCampaignPlayerName(tooLong21));
                Assert.IsTrue(bootstrap.ConfirmNewCampaignPlayerName("  Trần Hưng Đạo  "));
                Assert.AreEqual("Trần Hưng Đạo", bootstrap.CurrentPlayerName);
                Assert.AreEqual("Trần Hưng Đạo", hud.CurrentPlayerName);

                // Verify HighScore entry records the confirmed player name on Victory
                LevelDefinition level1 = bootstrap.CampaignLevels[0];
                bootstrap.BuildBattleController(level1.LevelId, new[] { new SquadSlotSelection(UnitClass.Sword, level1.PlayerSpawnTiles[0]) });
                bc.TurnManager.ConfirmDeployment();
                bootstrap.OnBattleEnded(BattleOutcome.Victory, new ScoreBreakdown(500, 100, 150, 300, 30));

                var reloadedStorage = new JsonSaveStorage(_tempPersistentDir);
                CampaignProfile persistedProfile = reloadedStorage.LoadCampaignProfile();
                IReadOnlyList<HighScoreEntry> scores = reloadedStorage.LoadHighScores();

                Assert.AreEqual("Trần Hưng Đạo", persistedProfile.PlayerName);
                Assert.AreEqual(2, persistedProfile.UnlockedLevelIndex);
                Assert.AreEqual(1, scores.Count);
                Assert.AreEqual("Trần Hưng Đạo", scores[0].PlayerName);
                Assert.AreEqual(1080, scores[0].Score);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void DefenseKeep_SaveLoadSlotAndCleanReplay_PreservesKeepHpDefAndDifficultyThenResetsOnReplay()
        {
            // Arrange
            var go = new GameObject("DefenseKeepSaveLoadTest");
            try
            {
                BattleController bc = go.AddComponent<BattleController>();
                HudView hud = go.AddComponent<HudView>();
                GameBootstrap bootstrap = go.AddComponent<GameBootstrap>();
                var input = go.AddComponent<HexStrategy.App.Input.UnityInputAdapter>();
                SetPrivateField(bootstrap, "_battleController", bc);
                SetPrivateField(bootstrap, "_inputAdapter", input);
                SetPrivateField(bootstrap, "_hudView", hud);
                bootstrap.BootstrapDependencies(_streamingAssetsRoot, _tempPersistentDir);
                bootstrap.TryRedeemUnlockCode("202418848", out _);
                bootstrap.SetDifficulty(DifficultyLevel.Hard);

                LevelDefinition level5 = bootstrap.CampaignLevels[4];
                var squad = new[]
                {
                    new SquadSlotSelection(UnitClass.Shield, level5.PlayerSpawnTiles[0]),
                    new SquadSlotSelection(UnitClass.Sword, level5.PlayerSpawnTiles[1])
                };
                bootstrap.BuildBattleController(level5.LevelId, squad);
                bc.TurnManager.ConfirmDeployment();

                // Damage Cổng Thành Phía Bắc (260 -> 185 HP)
                bc.TurnManager.Session.DefenseStructure.TakeDamage(75);
                Assert.AreEqual(185, bc.TurnManager.Session.DefenseStructure.CurrentHp);

                // Act 1: Save to Slot 2 -> teardown -> reload Slot 2
                Assert.IsTrue(bc.TryCreatePendingSaveSnapshot(out BattleSnapshot snap, out _));
                var storage = new JsonSaveStorage(_tempPersistentDir);
                storage.SaveBattleToSlot(2, snap, "CongBac_185HP");

                bootstrap.OpenMainMenu();
                Assert.IsTrue(bootstrap.LoadSavedBattleFromSlot(2));
                BattleSession loadedSession = bc.TurnManager.Session;

                // Act 2: Clean Replay on Level 5 resets Keep HP back to full 260
                int loadedKeepHp = loadedSession.DefenseStructure.CurrentHp;
                DifficultyLevel loadedDiff = loadedSession.Difficulty;
                bootstrap.RestartCurrentBattle();
                int replayKeepHp = bc.TurnManager.Session.DefenseStructure.CurrentHp;

                // Assert
                Assert.AreEqual(DifficultyLevel.Hard, loadedDiff);
                Assert.AreEqual(185, loadedKeepHp);
                Assert.AreEqual(260, loadedSession.DefenseStructure.MaxHp);
                Assert.AreEqual(10, loadedSession.DefenseStructure.Def);
                Assert.AreEqual(260, replayKeepHp);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void HighScores_SchemaV2PersistenceAndLegacyV1Migration_SeparatesTop10ByLevelSafely()
        {
            // Arrange — Write a legacy Schema v1.0 flat "entries" JSON to persistentDataPath
            var storage = new JsonSaveStorage(_tempPersistentDir);
            string highScoresPath = Path.Combine(_tempPersistentDir, "highscores.json");
            const string legacyV1Json = @"{
  ""schemaVersion"": ""1.0"",
  ""entries"": [
    { ""playerName"": ""Alpha"", ""levelId"": ""level_01"", ""score"": 1450, ""turnsUsed"": 4, ""survivingUnits"": 4, ""achievedAt"": ""2026-11-01T10:00:00Z"" },
    { ""playerName"": ""Beta"", ""levelId"": ""level_03"", ""score"": 1920, ""turnsUsed"": 6, ""survivingUnits"": 5, ""achievedAt"": ""2026-11-02T10:00:00Z"" }
  ]
}";
            File.WriteAllText(highScoresPath, legacyV1Json);
            var service = new HighScoreService(storage);

            // Act 1: Load legacy v1 -> buckets into level_01 & level_03, then submit new score -> saves as Schema v2.0
            IReadOnlyDictionary<string, IReadOnlyList<HighScoreEntry>> migrated = service.GetTopScoresByLevel();
            service.SubmitScore(new HighScoreEntry("Gamma", "level_01", 1600, 3, 4, new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc)));

            string upgradedJson = File.ReadAllText(highScoresPath);
            IReadOnlyDictionary<string, IReadOnlyList<HighScoreEntry>> reloaded = new HighScoreService(new JsonSaveStorage(_tempPersistentDir)).GetTopScoresByLevel();

            // Assert
            Assert.AreEqual(1, migrated["level_01"].Count);
            Assert.AreEqual("Alpha", migrated["level_01"][0].PlayerName);
            Assert.AreEqual(1, migrated["level_03"].Count);
            Assert.AreEqual("Beta", migrated["level_03"][0].PlayerName);

            Assert.IsTrue(upgradedJson.Contains("\"schemaVersion\": \"2.0\"", StringComparison.Ordinal));
            Assert.AreEqual(2, reloaded["level_01"].Count);
            Assert.AreEqual("Gamma", reloaded["level_01"][0].PlayerName);
            Assert.AreEqual(1, reloaded["level_03"].Count);
        }

        [Test]
        public void CampaignProfile_PersistsDifficultyAndFirstTimeTutorialFlags_DisablingAutoReplayOnSecondRun()
        {
            // Arrange
            var go1 = new GameObject("TutorialPersistTest1");
            var go2 = new GameObject("TutorialPersistTest2");
            try
            {
                BattleController bc1 = go1.AddComponent<BattleController>();
                HudView hud1 = go1.AddComponent<HudView>();
                Level1TutorialView tut1 = go1.AddComponent<Level1TutorialView>();
                GameBootstrap bootstrap1 = go1.AddComponent<GameBootstrap>();
                var input1 = go1.AddComponent<HexStrategy.App.Input.UnityInputAdapter>();
                SetPrivateField(bootstrap1, "_battleController", bc1);
                SetPrivateField(bootstrap1, "_inputAdapter", input1);
                SetPrivateField(bootstrap1, "_hudView", hud1);
                SetPrivateField(bootstrap1, "_level1TutorialView", tut1);
                bootstrap1.BootstrapDependencies(_streamingAssetsRoot, _tempPersistentDir);
                InvokeBindHudEvents(bootstrap1);

                // First launch opens Level 1 SquadPrep -> tutorial auto-starts!
                bootstrap1.SetDifficulty(DifficultyLevel.Easy);
                bootstrap1.OpenSquadPrep("level_01");
                bool autoStartedSquadFirstTime = tut1.IsActive;

                // Skip/finish SquadPrep tutorial -> persisted
                tut1.AdvanceStep();
                tut1.AdvanceStep();
                tut1.AdvanceStep();
                tut1.AdvanceStep();
                Assert.IsFalse(tut1.IsActive);

                // Start Level 1 Battle -> Battle tutorial auto-starts!
                LevelDefinition level1 = bootstrap1.CampaignLevels[0];
                bootstrap1.BuildBattleController(level1.LevelId, new[] { new SquadSlotSelection(UnitClass.Sword, level1.PlayerSpawnTiles[0]) });
                bool autoStartedBattleFirstTime = tut1.IsActive;

                // Advance through all 8 Battle steps cleanly
                bc1.TurnManager.ConfirmDeployment(); // Step 0 -> Step 1
                tut1.NotifyFirstPlayerUnitMoved("P01", 1, 2, 3); // Step 1 -> Step 2
                while (tut1.IsActive)
                {
                    tut1.TryAdvanceFromUserInteraction();
                }

                // Act 2: Second launch with fresh GameBootstrap reads persisted campaign_profile.json
                BattleController bc2 = go2.AddComponent<BattleController>();
                HudView hud2 = go2.AddComponent<HudView>();
                Level1TutorialView tut2 = go2.AddComponent<Level1TutorialView>();
                GameBootstrap bootstrap2 = go2.AddComponent<GameBootstrap>();
                var input2 = go2.AddComponent<HexStrategy.App.Input.UnityInputAdapter>();
                SetPrivateField(bootstrap2, "_battleController", bc2);
                SetPrivateField(bootstrap2, "_inputAdapter", input2);
                SetPrivateField(bootstrap2, "_hudView", hud2);
                SetPrivateField(bootstrap2, "_level1TutorialView", tut2);
                bootstrap2.BootstrapDependencies(_streamingAssetsRoot, _tempPersistentDir);
                InvokeBindHudEvents(bootstrap2);

                bootstrap2.OpenSquadPrep("level_01");
                bool autoStartedSquadSecondTime = tut2.IsActive;
                bootstrap2.BuildBattleController(level1.LevelId, new[] { new SquadSlotSelection(UnitClass.Sword, level1.PlayerSpawnTiles[0]) });
                bool autoStartedBattleSecondTime = tut2.IsActive;

                // Assert
                Assert.IsTrue(autoStartedSquadFirstTime);
                Assert.IsTrue(autoStartedBattleFirstTime);
                Assert.AreEqual(DifficultyLevel.Easy, bootstrap2.CurrentDifficulty);
                Assert.IsTrue(bootstrap2.CampaignProfile.HasCompletedSquadPrepTutorial);
                Assert.IsTrue(bootstrap2.CampaignProfile.HasCompletedBattleTutorial);
                Assert.IsFalse(autoStartedSquadSecondTime);
                Assert.IsFalse(autoStartedBattleSecondTime);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go1);
                UnityEngine.Object.DestroyImmediate(go2);
            }
        }

        [Test]
        public void GameBootstrap_EmptyInitialSquadPrepAndContinueHighestUnlockedLevel_BehavesCleanly()
        {
            // Arrange
            var go = new GameObject("EmptySquadAndContinueTest");
            try
            {
                BattleController bc = go.AddComponent<BattleController>();
                HudView hud = go.AddComponent<HudView>();
                GameBootstrap bootstrap = go.AddComponent<GameBootstrap>();
                var input = go.AddComponent<HexStrategy.App.Input.UnityInputAdapter>();
                SetPrivateField(bootstrap, "_battleController", bc);
                SetPrivateField(bootstrap, "_inputAdapter", input);
                SetPrivateField(bootstrap, "_hudView", hud);
                SetPrivateField(bootstrap, "_battleResultDelaySeconds", 0f);
                bootstrap.BootstrapDependencies(_streamingAssetsRoot, _tempPersistentDir);
                InvokeBindHudEvents(bootstrap);

                // Act 1: Fresh OpenSquadPrep starts at 0/N (empty queue)
                bootstrap.OpenSquadPrep("level_01");
                int initialDraftCount = hud.PrepDraftClasses.Count;

                // Attempting to start with 0 units keeps SquadPrep open & warns player
                hud.TriggerStartBattleCurrentSquad();
                AppScreenState screenAfterEmptyStart = hud.CurrentScreen;

                // Win Level 1 -> Level 2 unlocks -> Continue opens Level 2 directly with empty queue
                LevelDefinition level1 = bootstrap.CampaignLevels[0];
                bootstrap.BuildBattleController(level1.LevelId, new[] { new SquadSlotSelection(UnitClass.Sword, level1.PlayerSpawnTiles[0]) });
                bc.TurnManager.ConfirmDeployment();
                bootstrap.OnBattleEnded(BattleOutcome.Victory, new ScoreBreakdown(500, 50, 150, 100, 0));

                bootstrap.ContinueFromHighestUnlockedLevel();
                int continuedDraftCount = hud.PrepDraftClasses.Count;

                // Assert
                Assert.AreEqual(0, initialDraftCount);
                Assert.AreEqual(AppScreenState.SquadPrep, screenAfterEmptyStart);
                Assert.AreEqual(2, bootstrap.UnlockedLevelIndex);
                Assert.AreEqual(AppScreenState.SquadPrep, hud.CurrentScreen);
                Assert.AreEqual(0, continuedDraftCount);
                Assert.That(hud.LastNotification, Is.Not.Empty);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void MainMenuDifficultySelector_SyncsTwoWayWithSettings_PersistsAndAppliesToNewCampaignAndContinue()
        {
            // Arrange — MainMenu + Settings + GameBootstrap backed by temporary disk folder
            GameObject canvas1 = CreateMinimalMainMenuCanvas("MainMenuDiffCanvas1", out GameObject mainMenu1);
            GameObject canvas2 = CreateMinimalMainMenuCanvas("MainMenuDiffCanvas2", out GameObject mainMenu2);
            var go1 = new GameObject("MainMenuDiffBootstrap1");
            var go2 = new GameObject("MainMenuDiffBootstrap2");
            try
            {
                BattleController bc1 = go1.AddComponent<BattleController>();
                HudView hud1 = go1.AddComponent<HudView>();
                GameBootstrap bootstrap1 = go1.AddComponent<GameBootstrap>();
                var input1 = go1.AddComponent<HexStrategy.App.Input.UnityInputAdapter>();
                SetPrivateField(hud1, "_mainMenuPanel", mainMenu1);
                SetPrivateField(bootstrap1, "_battleController", bc1);
                SetPrivateField(bootstrap1, "_inputAdapter", input1);
                SetPrivateField(bootstrap1, "_hudView", hud1);
                SetPrivateField(bootstrap1, "_battleResultDelaySeconds", 0f);
                bootstrap1.BootstrapDependencies(_streamingAssetsRoot, _tempPersistentDir);
                InvokeBindHudEvents(bootstrap1);
                bootstrap1.OpenMainMenu();

                // Assert initial single MainMenu difficulty button shows "Độ khó: Trung bình" & modal is closed
                Assert.IsNotNull(hud1.MainMenuDifficultyButton);
                Assert.AreEqual("Độ khó: Trung bình", GetButtonLabelText(hud1.MainMenuDifficultyButton));
                Assert.IsFalse(hud1.IsDifficultyModalOpen);
                Assert.AreEqual(DifficultyLevel.Normal, bootstrap1.CurrentDifficulty);

                // Act 1: Click MainMenu Difficulty button -> opens modal -> choose Hard -> auto-closes & updates label + Settings + Battle
                hud1.MainMenuDifficultyButton.onClick.Invoke();
                bool modalOpenedAfterClick = hud1.IsDifficultyModalOpen;
                Assert.AreEqual(3, hud1.DifficultyModalButtons.Count);
                Assert.IsTrue(IsDifficultyFrameActive(hud1.DifficultyModalButtons[1]));

                hud1.DifficultyModalButtons[2].onClick.Invoke();
                bool modalClosedAfterSelection = !hud1.IsDifficultyModalOpen;
                DifficultyLevel diffAfterMainMenuHard = bootstrap1.CurrentDifficulty;
                string buttonTextAfterHard = GetButtonLabelText(hud1.MainMenuDifficultyButton);

                bootstrap1.OpenSettingsMenu();
                var settingsButtons = (UnityEngine.UI.Button[])GetPrivateField(hud1, "_difficultyButtons");
                bool hardFrameOnSettings = IsDifficultyFrameActive(settingsButtons[2]);
                bootstrap1.CloseSettingsMenu();

                Assert.IsTrue(bootstrap1.ConfirmNewCampaignPlayerName("HùngVương"));
                LevelDefinition level1 = bootstrap1.CampaignLevels[0];
                bootstrap1.BuildBattleController(level1.LevelId, new[] { new SquadSlotSelection(UnitClass.Sword, level1.PlayerSpawnTiles[0]) });
                BattleSession hardSession = bc1.TurnManager.Session;
                Unit hardEnemyE01 = hardSession.GetUnitById("E01"); // Axe base 115 * 0.92 * 1.15 = 121.67 -> 122

                // Win Level 1 to unlock Level 2
                bc1.TurnManager.ConfirmDeployment();
                bootstrap1.OnBattleEnded(BattleOutcome.Victory, new ScoreBreakdown(500, 50, 150, 100, 0));

                // Act 2: Change difficulty via Settings to Easy -> verify MainMenu button text syncs back & persists across relaunch -> Continue
                bootstrap1.OpenMainMenu();
                bootstrap1.OpenSettingsMenu();
                settingsButtons[0].onClick.Invoke();
                bootstrap1.CloseSettingsMenu();
                string buttonTextAfterEasySettings = GetButtonLabelText(hud1.MainMenuDifficultyButton);

                BattleController bc2 = go2.AddComponent<BattleController>();
                HudView hud2 = go2.AddComponent<HudView>();
                GameBootstrap bootstrap2 = go2.AddComponent<GameBootstrap>();
                var input2 = go2.AddComponent<HexStrategy.App.Input.UnityInputAdapter>();
                SetPrivateField(hud2, "_mainMenuPanel", mainMenu2);
                SetPrivateField(bootstrap2, "_battleController", bc2);
                SetPrivateField(bootstrap2, "_inputAdapter", input2);
                SetPrivateField(bootstrap2, "_hudView", hud2);
                bootstrap2.BootstrapDependencies(_streamingAssetsRoot, _tempPersistentDir);
                InvokeBindHudEvents(bootstrap2);
                bootstrap2.OpenMainMenu();

                DifficultyLevel persistedDiff = bootstrap2.CurrentDifficulty;
                string persistedButtonLabel2 = GetButtonLabelText(hud2.MainMenuDifficultyButton);

                bootstrap2.ContinueFromHighestUnlockedLevel();
                LevelDefinition level2 = bootstrap2.CampaignLevels[1];
                bootstrap2.BuildBattleController(level2.LevelId, new[] { new SquadSlotSelection(UnitClass.Sword, level2.PlayerSpawnTiles[0]) });
                BattleSession easyContinuedSession = bc2.TurnManager.Session;
                Unit easyLevel2EnemyE01 = easyContinuedSession.GetUnitById("E01"); // Lance base 110 * 0.98 * 0.85 = 91.63 -> 92

                // Assert
                Assert.IsTrue(modalOpenedAfterClick);
                Assert.IsTrue(modalClosedAfterSelection);
                Assert.AreEqual(DifficultyLevel.Hard, diffAfterMainMenuHard);
                Assert.AreEqual("Độ khó: Khó", buttonTextAfterHard);
                Assert.IsTrue(hardFrameOnSettings);
                Assert.AreEqual(DifficultyLevel.Hard, hardSession.Difficulty);
                Assert.AreEqual(122, hardEnemyE01.MaxHp);

                Assert.AreEqual("Độ khó: Dễ", buttonTextAfterEasySettings);
                Assert.AreEqual(DifficultyLevel.Easy, persistedDiff);
                Assert.AreEqual("Độ khó: Dễ", persistedButtonLabel2);
                Assert.AreEqual("level_02", easyContinuedSession.LevelId);
                Assert.AreEqual(DifficultyLevel.Easy, easyContinuedSession.Difficulty);
                Assert.AreEqual(92, easyLevel2EnemyE01.MaxHp);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go1);
                UnityEngine.Object.DestroyImmediate(go2);
                UnityEngine.Object.DestroyImmediate(canvas1);
                UnityEngine.Object.DestroyImmediate(canvas2);
            }
        }

        [Test]
        public void DifficultyModalUnlockCode_Code202418848UnlocksAll7LevelsPersistently_KeepsPopupOpenOnError_AndPreservesDifficultySelection()
        {
            // Arrange
            GameObject canvas1 = CreateMinimalMainMenuCanvas("DiffUnlockCanvas1", out GameObject mainMenu1);
            GameObject canvas2 = CreateMinimalMainMenuCanvas("DiffUnlockCanvas2", out GameObject mainMenu2);
            var go1 = new GameObject("DiffUnlockBootstrap1");
            var go2 = new GameObject("DiffUnlockBootstrap2");
            try
            {
                BattleController bc1 = go1.AddComponent<BattleController>();
                HudView hud1 = go1.AddComponent<HudView>();
                GameBootstrap bootstrap1 = go1.AddComponent<GameBootstrap>();
                var input1 = go1.AddComponent<HexStrategy.App.Input.UnityInputAdapter>();
                SetPrivateField(hud1, "_mainMenuPanel", mainMenu1);
                SetPrivateField(bootstrap1, "_battleController", bc1);
                SetPrivateField(bootstrap1, "_inputAdapter", input1);
                SetPrivateField(bootstrap1, "_hudView", hud1);
                bootstrap1.BootstrapDependencies(_streamingAssetsRoot, _tempPersistentDir);
                InvokeBindHudEvents(bootstrap1);
                bootstrap1.OpenMainMenu();

                // Act 1: Open DifficultyModalPanel -> default status empty when not all unlocked yet
                hud1.MainMenuDifficultyButton.onClick.Invoke();
                bool openedInitially = hud1.IsDifficultyModalOpen;
                string initialFeedback = hud1.CurrentDifficultyModalUnlockCodeFeedback;

                var unlockInput = (UnityEngine.UI.InputField)GetPrivateField(hud1, "_difficultyModalUnlockCodeInputField");
                var unlockBtn = (UnityEngine.UI.Button)GetPrivateField(hud1, "_difficultyModalUnlockCodeButton");

                // Act 2: Empty submit & invalid code submit via Enter keep modal open and show "Mã không hợp lệ!"
                hud1.CurrentDifficultyModalUnlockCodeInput = "   ";
                unlockBtn.onClick.Invoke();
                bool stillOpenAfterEmpty = hud1.IsDifficultyModalOpen;
                string feedbackAfterEmpty = hud1.CurrentDifficultyModalUnlockCodeFeedback;
                int unlockedAfterEmpty = bootstrap1.UnlockedLevelIndex;

                hud1.CurrentDifficultyModalUnlockCodeInput = "  12345  ";
                unlockInput.onSubmit.Invoke(hud1.CurrentDifficultyModalUnlockCodeInput);
                bool stillOpenAfterWrong = hud1.IsDifficultyModalOpen;
                string feedbackAfterWrong = hud1.CurrentDifficultyModalUnlockCodeFeedback;
                int unlockedAfterWrong = bootstrap1.UnlockedLevelIndex;

                // Act 3: Valid code "  202418848  " unlocks all 7 levels persistently, updates feedback & MainMenu "Tiếp tục (Màn 7)"
                hud1.CurrentDifficultyModalUnlockCodeInput = "  202418848  ";
                unlockBtn.onClick.Invoke();
                bool stillOpenAfterValid = hud1.IsDifficultyModalOpen;
                string feedbackAfterValid = hud1.CurrentDifficultyModalUnlockCodeFeedback;
                string inputAfterValid = hud1.CurrentDifficultyModalUnlockCodeInput;
                int unlockedAfterValid = bootstrap1.UnlockedLevelIndex;

                var continueCampaignBtn1 = (UnityEngine.UI.Button)GetPrivateField(hud1, "_continueCampaignButton");
                string continueLabelAfterValid = GetButtonLabelText(continueCampaignBtn1);

                // Act 4: Selecting DifficultyLevel.Hard from same modal still applies difficulty and closes popup cleanly
                hud1.DifficultyModalButtons[2].onClick.Invoke();
                bool closedAfterDifficultyPick = !hud1.IsDifficultyModalOpen;
                DifficultyLevel difficultyAfterPick = bootstrap1.CurrentDifficulty;

                // Act 5: Relaunch fresh GameBootstrap reading persisted campaign_profile.json -> modal reports already unlocked 7/7
                BattleController bc2 = go2.AddComponent<BattleController>();
                HudView hud2 = go2.AddComponent<HudView>();
                GameBootstrap bootstrap2 = go2.AddComponent<GameBootstrap>();
                var input2 = go2.AddComponent<HexStrategy.App.Input.UnityInputAdapter>();
                SetPrivateField(hud2, "_mainMenuPanel", mainMenu2);
                SetPrivateField(bootstrap2, "_battleController", bc2);
                SetPrivateField(bootstrap2, "_inputAdapter", input2);
                SetPrivateField(bootstrap2, "_hudView", hud2);
                bootstrap2.BootstrapDependencies(_streamingAssetsRoot, _tempPersistentDir);
                InvokeBindHudEvents(bootstrap2);
                bootstrap2.OpenMainMenu();
                hud2.MainMenuDifficultyButton.onClick.Invoke();
                string reopenedFeedbackOnFreshLaunch = hud2.CurrentDifficultyModalUnlockCodeFeedback;

                // Assert
                Assert.IsTrue(openedInitially);
                Assert.AreEqual(string.Empty, initialFeedback);
                Assert.IsNotNull(unlockInput);
                Assert.IsNotNull(unlockBtn);

                Assert.IsTrue(stillOpenAfterEmpty);
                Assert.AreEqual("Mã không hợp lệ!", feedbackAfterEmpty);
                Assert.AreEqual(1, unlockedAfterEmpty);

                Assert.IsTrue(stillOpenAfterWrong);
                Assert.AreEqual("Mã không hợp lệ!", feedbackAfterWrong);
                Assert.AreEqual(1, unlockedAfterWrong);

                Assert.IsTrue(stillOpenAfterValid);
                Assert.AreEqual("Đã mở khóa toàn bộ 7 màn chơi!", feedbackAfterValid);
                Assert.AreEqual(string.Empty, inputAfterValid);
                Assert.AreEqual(7, unlockedAfterValid);
                Assert.AreEqual("Tiếp tục (Màn 7)", continueLabelAfterValid);

                Assert.IsTrue(closedAfterDifficultyPick);
                Assert.AreEqual(DifficultyLevel.Hard, difficultyAfterPick);

                Assert.AreEqual(7, bootstrap2.UnlockedLevelIndex);
                Assert.AreEqual("Đã mở khóa đủ 7/7 màn", reopenedFeedbackOnFreshLaunch);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go1);
                UnityEngine.Object.DestroyImmediate(go2);
                UnityEngine.Object.DestroyImmediate(canvas1);
                UnityEngine.Object.DestroyImmediate(canvas2);
            }
        }

        [Test]
        public void HighScoresPanel_TabOrderStaysFixedLeftToRightAndActiveTabHasHighContrastText()
        {
            // Arrange
            GameObject canvasGo = CreateMinimalHighScoresCanvas("HighScoresTabOrderCanvas", out GameObject highScoresPanel, out UnityEngine.UI.Text scoresText);
            var hostGo = new GameObject("HighScoresTabOrderHud");
            try
            {
                HudView hud = hostGo.AddComponent<HudView>();
                SetPrivateField(hud, "_highScoresPanel", highScoresPanel);
                SetPrivateField(hud, "_highScoresText", scoresText);

                var scoresByLevel = new Dictionary<string, IReadOnlyList<HighScoreEntry>>();
                for (int lvl = 1; lvl <= 7; lvl++)
                {
                    scoresByLevel[$"level_{lvl:D2}"] = new[]
                    {
                        new HighScoreEntry($"Hero{lvl}", $"level_{lvl:D2}", 1000 + lvl * 100, 5, 4, new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc))
                    };
                }

                // Act & Assert — click scrambled sequence of tabs and verify fixed left-to-right order (Màn 1 -> Màn 7) + crisp contrast
                hud.ShowHighScoresByLevel(scoresByLevel, initialLevelIndex: 1);
                Assert.AreEqual(7, hud.HighScoreTabButtons.Count);

                int[] clickOrder = { 5, 2, 7, 1, 4, 3, 6 };
                for (int step = 0; step < clickOrder.Length; step++)
                {
                    int targetLevel = clickOrder[step];
                    hud.HighScoreTabButtons[targetLevel - 1].onClick.Invoke();
                    Assert.AreEqual(targetLevel, hud.ActiveHighScoreTabLevelIndex);
                    Assert.That(scoresText.text, Does.Contain($"BẢNG XẾP HẠNG MÀN {targetLevel}"));

                    for (int i = 0; i < 7; i++)
                    {
                        UnityEngine.UI.Button tabBtn = hud.HighScoreTabButtons[i];
                        Assert.AreEqual(i, tabBtn.transform.GetSiblingIndex(), $"After clicking tab {targetLevel}, Màn {i + 1} must stay at sibling index {i}.");

                        UnityEngine.UI.Image bg = tabBtn.GetComponent<UnityEngine.UI.Image>();
                        UnityEngine.UI.Text txt = tabBtn.GetComponentInChildren<UnityEngine.UI.Text>();
                        bool isActive = (i + 1) == targetLevel;

                        if (isActive)
                        {
                            float bgLuminance = 0.299f * bg.color.r + 0.587f * bg.color.g + 0.114f * bg.color.b;
                            float textLuminance = 0.299f * txt.color.r + 0.587f * txt.color.g + 0.114f * txt.color.b;
                            Assert.Greater(bgLuminance, 0.75f, "Active parchment tab must stay bright.");
                            Assert.Less(textLuminance, 0.25f, "Active tab text must be dark ink for strong contrast.");
                            Assert.AreEqual(FontStyle.Bold, txt.fontStyle);
                        }
                        else
                        {
                            float textLuminance = 0.299f * txt.color.r + 0.587f * txt.color.g + 0.114f * txt.color.b;
                            Assert.Greater(textLuminance, 0.75f, "Inactive dark-bronze tab must keep light readable text.");
                        }
                    }
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(hostGo);
                UnityEngine.Object.DestroyImmediate(canvasGo);
            }
        }

        [Test]
        public void HighScores_PersistsDifficultyLabelWithMultipliedScore_AndSafelyDefaultsLegacyEntriesWithoutDifficulty()
        {
            // Arrange — Legacy v2.0 entry missing "difficulty" + fresh Easy/Normal/Hard entries on level_02
            var storage = new JsonSaveStorage(_tempPersistentDir);
            string highScoresPath = Path.Combine(_tempPersistentDir, "highscores.json");
            const string legacyV2WithoutDifficulty = @"{
  ""schemaVersion"": ""2.0"",
  ""maxEntriesPerLevel"": 10,
  ""levels"": {
    ""level_01"": [
      { ""playerName"": ""LegacyCmdr"", ""levelId"": ""level_01"", ""score"": 1200, ""turnsUsed"": 6, ""survivingUnits"": 4, ""achievedAt"": ""2026-11-10T10:00:00Z"" }
    ]
  }
}";
            File.WriteAllText(highScoresPath, legacyV2WithoutDifficulty);

            var service = new HighScoreService(storage);
            var timestamp = new DateTime(2026, 12, 5, 8, 0, 0, DateTimeKind.Utc);
            GameObject canvasGo = CreateMinimalHighScoresCanvas("DiffHighScoresCanvas", out GameObject highScoresPanel, out UnityEngine.UI.Text scoresText);
            var hostGo = new GameObject("DiffHighScoresHud");

            try
            {
                // Act
                IReadOnlyList<HighScoreEntry> legacyLoaded = service.GetTopScoresForLevel("level_01");
                service.SubmitScore(new HighScoreEntry("EasyRun", "level_02", 1408, turnsUsed: 7, survivingUnits: 4, timestamp, DifficultyLevel.Easy));
                service.SubmitScore(new HighScoreEntry("NormalRun", "level_02", 1760, turnsUsed: 7, survivingUnits: 4, timestamp, DifficultyLevel.Normal));
                service.SubmitScore(new HighScoreEntry("HardRun", "level_02", 2640, turnsUsed: 7, survivingUnits: 4, timestamp, DifficultyLevel.Hard));

                string persistedJson = File.ReadAllText(highScoresPath);
                IReadOnlyDictionary<string, IReadOnlyList<HighScoreEntry>> reloadedByLevel =
                    new HighScoreService(new JsonSaveStorage(_tempPersistentDir)).GetTopScoresByLevel();

                HudView hud = hostGo.AddComponent<HudView>();
                SetPrivateField(hud, "_highScoresPanel", highScoresPanel);
                SetPrivateField(hud, "_highScoresText", scoresText);
                hud.ShowHighScoresByLevel(reloadedByLevel, initialLevelIndex: 2);

                // Assert — Legacy entry safely defaults to Normal; level_02 entries keep Hard > Normal > Easy + labels
                Assert.AreEqual(1, legacyLoaded.Count);
                Assert.AreEqual(DifficultyLevel.Normal, legacyLoaded[0].Difficulty);

                IReadOnlyList<HighScoreEntry> level2Scores = reloadedByLevel["level_02"];
                Assert.AreEqual(3, level2Scores.Count);
                Assert.AreEqual("HardRun", level2Scores[0].PlayerName);
                Assert.AreEqual(DifficultyLevel.Hard, level2Scores[0].Difficulty);
                Assert.AreEqual(2640, level2Scores[0].Score);

                Assert.AreEqual("NormalRun", level2Scores[1].PlayerName);
                Assert.AreEqual(DifficultyLevel.Normal, level2Scores[1].Difficulty);
                Assert.AreEqual(1760, level2Scores[1].Score);

                Assert.AreEqual("EasyRun", level2Scores[2].PlayerName);
                Assert.AreEqual(DifficultyLevel.Easy, level2Scores[2].Difficulty);
                Assert.AreEqual(1408, level2Scores[2].Score);

                Assert.IsTrue(persistedJson.Contains("\"difficulty\": \"Hard\"", StringComparison.Ordinal));
                Assert.IsTrue(persistedJson.Contains("\"difficulty\": \"Normal\"", StringComparison.Ordinal));
                Assert.IsTrue(persistedJson.Contains("\"difficulty\": \"Easy\"", StringComparison.Ordinal));

                Assert.IsTrue(scoresText.text.Contains("HardRun [Khó] | 2640 điểm", StringComparison.Ordinal));
                Assert.IsTrue(scoresText.text.Contains("NormalRun [Trung bình] | 1760 điểm", StringComparison.Ordinal));
                Assert.IsTrue(scoresText.text.Contains("EasyRun [Dễ] | 1408 điểm", StringComparison.Ordinal));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(hostGo);
                UnityEngine.Object.DestroyImmediate(canvasGo);
            }
        }

        [Test]
        public void SaveLoad_RejectsNegativePendingMpPenalty_AndMigratesLegacyPendingMovePenaltyBuff()
        {
            // Arrange
            var storage = new JsonSaveStorage(_tempPersistentDir);
            const string negativePenaltySave = @"{
              ""schemaVersion"": ""1.0"",
              ""savedAt"": ""2026-12-10T10:00:00Z"",
              ""levelId"": ""level_01"",
              ""unlockedLevelIndex"": 1,
              ""campaignTotalScore"": 0,
              ""currentRound"": 2,
              ""currentPhase"": ""PlayerPhase"",
              ""battleMetrics"": { ""enemyKills"": 0, ""flankCount"": 0 },
              ""units"": [{
                ""instanceId"": ""P01"", ""faction"": ""Player"", ""unitClass"": ""Sword"", ""aiType"": null,
                ""position"": { ""q"": 1, ""r"": 2 },
                ""maxHp"": 105, ""currentHp"": 90, ""atk"": 23, ""def"": 8,
                ""movePoints"": 3, ""remainingMovePoints"": 3, ""pendingMpPenalty"": -1,
                ""hasMoved"": false, ""hasActed"": false, ""isEnragedPhase"": false,
                ""skillStates"": [], ""activeBuffs"": []
              }]
            }";

            const string legacyPendingSave = @"{
              ""schemaVersion"": ""1.0"",
              ""savedAt"": ""2026-12-10T10:00:00Z"",
              ""levelId"": ""level_01"",
              ""unlockedLevelIndex"": 1,
              ""campaignTotalScore"": 0,
              ""currentRound"": 2,
              ""currentPhase"": ""PlayerPhase"",
              ""battleMetrics"": { ""enemyKills"": 0, ""flankCount"": 0 },
              ""units"": [{
                ""instanceId"": ""P01"", ""faction"": ""Player"", ""unitClass"": ""Sword"", ""aiType"": null,
                ""position"": { ""q"": 1, ""r"": 2 },
                ""maxHp"": 105, ""currentHp"": 90, ""atk"": 23, ""def"": 8,
                ""movePoints"": 3, ""remainingMovePoints"": 3,
                ""hasMoved"": false, ""hasActed"": false, ""isEnragedPhase"": false,
                ""skillStates"": [],
                ""activeBuffs"": [{ ""buffType"": ""MovePenalty"", ""damageReduction"": 0.0, ""remainingRounds"": 1, ""movePointsPenalty"": 1, ""pendingNextTurn"": true }]
              }]
            }";

            // Act
            BattleSnapshot migratedSnapshot = storage.ParseAndValidateBattleSnapshot(legacyPendingSave);

            // Assert
            Assert.Throws<SaveCorruptedException>(() => storage.ParseAndValidateBattleSnapshot(negativePenaltySave));
            Assert.AreEqual(1, migratedSnapshot.Units.Count);
            Assert.AreEqual(1, migratedSnapshot.Units[0].PendingMpPenalty);
            Assert.AreEqual(0, migratedSnapshot.Units[0].ActiveBuffs.Count);
        }

        [Test]
        public void SquadPrepSummary_All7Levels_FormatsExactThreeConciseLinesWithoutTurnLimitsOrOverflowText()
        {
            // Arrange
            var levelLoader = new JsonLevelLoader(_streamingAssetsRoot);
            IReadOnlyList<LevelDefinition> levels = levelLoader.LoadAllLevels();

            // Act & Assert
            Assert.AreEqual(7, levels.Count);
            for (int i = 0; i < levels.Count; i++)
            {
                LevelDefinition level = levels[i];
                string summary = HudView.FormatSquadPrepSummary(level, unlockedLevelIndex: 7);
                string[] lines = summary.Split('\n');

                Assert.AreEqual(3, lines.Length, $"Expected exactly 3 lines for {level.LevelId}, got:\n{summary}");
                Assert.That(lines[0], Does.StartWith($"Màn {level.LevelIndex}/7: {level.Title}"));
                Assert.That(lines[1], Does.StartWith("Mục tiêu: "));
                Assert.AreEqual($"Bản đồ: {level.GridWidth}x{level.GridHeight} | Lượt chuẩn: {level.ParTurns}", lines[2]);

                Assert.IsFalse(summary.Contains("Tối đa", StringComparison.Ordinal));
                Assert.IsFalse(summary.Contains("Đã mở khóa", StringComparison.Ordinal));
                Assert.IsFalse(summary.Contains("Đội hình đã chọn", StringComparison.Ordinal));
                Assert.IsFalse(summary.Contains("Chỉ huy", StringComparison.Ordinal));
                Assert.IsFalse(summary.Contains("lượt)", StringComparison.Ordinal));

                if (level.ObjectiveType == ObjectiveType.Defense)
                {
                    Assert.That(lines[1], Does.Contain(level.DefenseObjective.Name));
                    Assert.That(lines[1], Does.Contain($"{level.DefenseObjective.MaxHp} HP"));
                    Assert.That(lines[1], Does.Contain($"{level.DefenseObjective.Def} DEF"));
                    Assert.That(lines[1], Does.Contain("& diệt hết địch"));
                }
            }
        }

        private static GameObject CreateMinimalHighScoresCanvas(
            string name,
            out GameObject highScoresPanel,
            out UnityEngine.UI.Text scoresText)
        {
            var canvasGo = new GameObject(name, typeof(RectTransform), typeof(Canvas));
            highScoresPanel = new GameObject("HighScoresPanel", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            highScoresPanel.transform.SetParent(canvasGo.transform, worldPositionStays: false);

            var card = new GameObject("HighScoresCard", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.VerticalLayoutGroup));
            card.transform.SetParent(highScoresPanel.transform, worldPositionStays: false);

            var listBox = new GameObject("HighScoresListBox", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            listBox.transform.SetParent(card.transform, worldPositionStays: false);

            var txtGo = new GameObject("HighScoresText", typeof(RectTransform), typeof(UnityEngine.UI.Text));
            txtGo.transform.SetParent(listBox.transform, worldPositionStays: false);
            scoresText = txtGo.GetComponent<UnityEngine.UI.Text>();

            return canvasGo;
        }

        private static string GetButtonLabelText(UnityEngine.UI.Button button)
        {
            UnityEngine.UI.Text txt = button != null ? button.GetComponentInChildren<UnityEngine.UI.Text>(includeInactive: true) : null;
            return txt != null ? txt.text : string.Empty;
        }

        private static GameObject CreateMinimalMainMenuCanvas(string name, out GameObject mainMenuPanel)
        {
            var canvasGo = new GameObject(name, typeof(RectTransform), typeof(Canvas));
            mainMenuPanel = new GameObject("MainMenuPanel", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            mainMenuPanel.transform.SetParent(canvasGo.transform, worldPositionStays: false);

            var menuCard = new GameObject("MenuCard", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.VerticalLayoutGroup));
            menuCard.transform.SetParent(mainMenuPanel.transform, worldPositionStays: false);

            var titleGo = new GameObject("TitleText", typeof(RectTransform), typeof(UnityEngine.UI.Text));
            titleGo.transform.SetParent(menuCard.transform, worldPositionStays: false);

            var dividerGo = new GameObject("MenuTitleDivider", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            dividerGo.transform.SetParent(menuCard.transform, worldPositionStays: false);

            var btnNewGo = new GameObject("BtnNewCampaign", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            btnNewGo.transform.SetParent(menuCard.transform, worldPositionStays: false);

            return canvasGo;
        }

        private static bool IsDifficultyFrameActive(UnityEngine.UI.Button button)
        {
            if (button == null)
            {
                return false;
            }

            Transform frameTf = button.transform.Find("DifficultySelectedFrame");
            UnityEngine.UI.Image img = frameTf != null ? frameTf.GetComponent<UnityEngine.UI.Image>() : null;
            return img != null && img.enabled;
        }

        private static object GetPrivateField(object target, string fieldName)
        {
            return target.GetType()
                .GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.GetValue(target);
        }

        private static void InvokeBindHudEvents(GameBootstrap bootstrap)
        {
            bootstrap.GetType()
                .GetMethod("BindHudEvents", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.Invoke(bootstrap, null);
        }

        private static BattleSession CreateMinimalBattleSession(
            LevelDefinition level,
            BalanceConfig balance,
            UnitFactory factory,
            int round,
            int playerHpDamage)
        {
            var session = new BattleSession(level, balance, factory.CreatePlayerTacticalSkills());
            Unit player = factory.CreateUnit("P01", Faction.Player, UnitClass.Sword, level.PlayerSpawnTiles[0]);
            if (playerHpDamage > 0)
            {
                player.TakeDamage(playerHpDamage);
            }

            EnemySpawnDefinition enemyDef = level.Enemies[0];
            Unit enemy = factory.CreateUnit(
                enemyDef.InstanceId,
                Faction.Enemy,
                enemyDef.UnitClass,
                enemyDef.SpawnCoord,
                enemyDef.AIType,
                enemyDef.StatMultiplier);

            session.RegisterUnit(player);
            session.RegisterUnit(enemy);
            session.CaptureCurrentDeployment();

            for (int r = 1; r < round; r++)
            {
                session.AdvanceRound();
            }

            return session;
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            target.GetType()
                .GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.SetValue(target, value);
        }

        private static HashSet<HexCoord> CollectPassableComponent(HexGrid grid, HexCoord start)
        {
            var visited = new HashSet<HexCoord>();
            var queue = new Queue<HexCoord>();
            visited.Add(start);
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                HexCoord current = queue.Dequeue();
                IReadOnlyList<HexTile> neighbors = grid.GetNeighborTiles(current);
                for (int i = 0; i < neighbors.Count; i++)
                {
                    HexTile neighbor = neighbors[i];
                    if (neighbor.IsPassable && visited.Add(neighbor.Coord))
                    {
                        queue.Enqueue(neighbor.Coord);
                    }
                }
            }

            return visited;
        }
    }
}
