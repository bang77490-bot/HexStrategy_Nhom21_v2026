using System;
using System.Collections.Generic;
using System.IO;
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

            // Assert — Verify rebalanced config: 6 classes (0 Berserker), base 2 MP, 2 skills each starting with 1-use HealSkill,
            // Sword same-turn BladeFocus (+35%), Archer RetreatShot (2 hexes), Shield 0-damage Guard (CD 5), 2 tactical skills
            Assert.AreEqual("1.0", balance.SchemaVersion);
            Assert.AreEqual(6, balance.Units.Count);
            foreach (KeyValuePair<UnitClass, UnitClassConfig> entry in balance.Units)
            {
                Assert.AreEqual(2, entry.Value.MovePoints, $"Base MovePoints for {entry.Key} must be 2.");
                Assert.AreEqual(2, entry.Value.Skills.Count, $"{entry.Key} must have Skill 1 + Skill 2.");
                Assert.AreEqual("HealSkill", entry.Value.Skills[0], $"{entry.Key} Skill 1 must be HealSkill.");
            }

            Assert.AreEqual(1, balance.GetSkillConfig("HealSkill").MaxUsesPerBattle);
            Assert.AreEqual(25, balance.GetSkillConfig("HealSkill").HealAmount);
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
            Assert.AreEqual(130, balance.GetUnitClassConfig(UnitClass.Shield).MaxHp);
            Assert.AreEqual(270, balance.GetUnitClassConfig(UnitClass.Boss).MaxHp);
            Assert.AreEqual(36, balance.GetUnitClassConfig(UnitClass.Boss).Atk);
            Assert.AreEqual(2, balance.PlayerTacticalSkills.Count);
            Assert.AreEqual("StoneBarrageSkill", balance.PlayerTacticalSkills[0]);
            Assert.AreEqual("FireArrowVolleySkill", balance.PlayerTacticalSkills[1]);
            Assert.AreEqual(5, balance.GetSkillConfig("StoneBarrageSkill").CooldownTurns);
            Assert.AreEqual(4, balance.GetSkillConfig("FireArrowVolleySkill").CooldownTurns);

            // Assert — Verify 7 harder levels with extended maxTurnLimit, tougher Defense stages, first-2-row spawns & 100% connectivity
            int[] expectedSlots = { 4, 4, 5, 5, 5, 6, 6 };
            int[] expectedMaxTurns = { 24, 26, 30, 32, 14, 16, 38 };
            int[] expectedMinEnemies = { 4, 5, 6, 7, 7, 9, 7 };

            Assert.AreEqual(7, levels.Count);
            Assert.AreEqual(11, levels[0].GridWidth);
            Assert.AreEqual(8, levels[0].GridHeight);
            Assert.AreEqual(15, levels[6].GridWidth);
            Assert.AreEqual(11, levels[6].GridHeight);

            // Defense levels (level_05 & level_06) require extended hold turns (10 & 12) and forward contested DefensePoints
            Assert.AreEqual(ObjectiveType.Defense, levels[4].ObjectiveType);
            Assert.AreEqual(10, levels[4].TargetTurns);
            Assert.AreEqual(new HexCoord(0, 4), levels[4].DefensePoint);
            Assert.AreEqual(ObjectiveType.Defense, levels[5].ObjectiveType);
            Assert.AreEqual(12, levels[5].TargetTurns);
            Assert.AreEqual(new HexCoord(1, 5), levels[5].DefensePoint);

            int eliminationCount = 0;
            int defenseCount = 0;
            int bossKillCount = 0;
            int previousArea = 0;

            for (int i = 0; i < levels.Count; i++)
            {
                LevelDefinition lvl = levels[i];
                Assert.AreEqual(i + 1, lvl.LevelIndex);
                Assert.AreEqual(expectedSlots[i], lvl.MaxSquadSlots, $"Unexpected maxSquadSlots on {lvl.LevelId}.");
                Assert.AreEqual(expectedMaxTurns[i], lvl.MaxTurnLimit, $"Unexpected maxTurnLimit on {lvl.LevelId}.");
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
            originalSession.Metrics.Restore(kills: 2, flanks: 3, collisions: 0);

            // Shield exhausts HealSkill (1/1, +25 HP) & casts GuardSkill (0-damage immunity for Shield + adjacent Sword)
            playerShield.TakeDamage(50); // 130 -> 80 HP
            playerShield.GetSkillById("HealSkill").Execute(originalSession, playerShield, playerShield.Position); // 80 -> 105 HP
            playerShield.GetSkillById("GuardSkill").Execute(originalSession, playerShield, playerShield.Position);
            playerShield.MarkActed();

            // Sword casts BladeFocusSkill (+35% ATK, ConsumeOnAttack=true, HasActed remains false!)
            playerSword.GetSkillById("BladeFocusSkill").Execute(originalSession, playerSword, playerSword.Position);

            // Archer casts RetreatShotSkill against enemyGuard at (5,4) -> jumps back 2 tiles West to (1,4)
            playerArcher.GetSkillById("RetreatShotSkill").Execute(originalSession, playerArcher, enemyGuard.Position);

            // Player casts StoneBarrage & FireArrowVolley targeting enemyGuard at (5,4) — NO terrain changed!
            originalSession.GetPlayerTacticalSkillById("StoneBarrageSkill").Execute(originalSession, null, new HexCoord(5, 4));
            originalSession.GetPlayerTacticalSkillById("FireArrowVolleySkill").Execute(originalSession, null, new HexCoord(5, 5));

            // Boss drops below 50% HP (270 -> 125 HP) -> Enraged Phase 2
            boss.TakeDamage(145);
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
            Assert.AreEqual(105, restoredShield.CurrentHp);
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
            Assert.AreEqual(12, restoredHit2.PrimaryDamage); // Enemy Sword (Atk 26) vs Shield (Def 14) = 12
            Assert.AreEqual(105 - 12, restoredShield.CurrentHp);

            // Archer retreat position & RetreatShotSkill cooldown preserved
            Unit restoredArcher = restoredSession.GetUnitById("P03");
            Assert.AreEqual(new HexCoord(1, 4), restoredArcher.Position);
            Assert.AreEqual(4, restoredArcher.GetSkillById("RetreatShotSkill").CurrentCooldown);

            // Boss Phase 2 preserved
            Unit restoredBoss = restoredSession.GetUnitById("B01");
            Assert.AreEqual(125, restoredBoss.CurrentHp);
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
              ""battleMetrics"": { ""enemyKills"": 0, ""flankCount"": 0, ""collisionCount"": 0 },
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
              ""battleMetrics"": { ""enemyKills"": 0, ""flankCount"": 0, ""collisionCount"": 0 },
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
              ""battleMetrics"": { ""enemyKills"": 0, ""flankCount"": 0, ""collisionCount"": 0 },
              ""units"": [{
                ""instanceId"": ""P01"", ""faction"": ""Player"", ""unitClass"": ""Shield"", ""aiType"": null,
                ""position"": { ""q"": 0, ""r"": 3 },
                ""maxHp"": 140, ""currentHp"": 140, ""atk"": 18, ""def"": 14,
                ""movePoints"": 2, ""remainingMovePoints"": 2, ""hasMoved"": false, ""hasActed"": false,
                ""isEnragedPhase"": false, ""skillStates"": [],
                ""activeBuffs"": [{ ""buffType"": ""DamageImmunity"", ""damageReduction"": 1.0, ""remainingRounds"": 0, ""remainingBlocks"": -1 }]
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
            Assert.Throws<SaveCorruptedException>(() => storage.ParseAndValidateBattleSnapshot(negativeBlocksSave));
            Assert.Throws<SaveCorruptedException>(() => BattleSession.FromSnapshot(level1, balance, tamperedUsesSnapshot, factory));
            Assert.Throws<InvalidLevelDataException>(() => levelLoader.ParseAndValidate(levelWithEnemyOnObstacle));
            Assert.Throws<InvalidLevelDataException>(() => balanceLoader.ParseAndValidate(balanceWithForbiddenBerserker));
        }

        [Test]
        public void RandomProviders_AreDeterministicWhenSeededOrFaked()
        {
            // Arrange
            var seededA = new SystemRandomProvider(seed: 42);
            var seededB = new SystemRandomProvider(seed: 42);
            var fake = new Fakes.FakeRandomProvider();
            fake.EnqueueInt(3, 7);
            fake.EnqueueDouble(0.25);

            // Act
            int a1 = seededA.NextInt(0, 100);
            int b1 = seededB.NextInt(0, 100);
            double ad = seededA.NextDouble();
            double bd = seededB.NextDouble();
            int f1 = fake.NextInt(0, 10);
            int f2 = fake.NextInt(0, 10);
            double fd = fake.NextDouble();

            // Assert
            Assert.AreEqual(a1, b1);
            Assert.AreEqual(ad, bd, 1e-12);
            Assert.AreEqual(3, f1);
            Assert.AreEqual(7, f2);
            Assert.AreEqual(0.25, fd, 1e-12);
            Assert.AreEqual(2, fake.NextIntCalls);
            Assert.AreEqual(1, fake.NextDoubleCalls);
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
