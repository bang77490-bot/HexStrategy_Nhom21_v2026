using System;
using System.Collections.Generic;
using System.IO;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Exceptions;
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
        public void RealStreamingAssets_LoadsBalanceAndAll7CampaignLevelsCleanly()
        {
            // Arrange
            var balanceLoader = new JsonBalanceLoader(_streamingAssetsRoot);
            var levelLoader = new JsonLevelLoader(_streamingAssetsRoot);

            // Act
            BalanceConfig balance = balanceLoader.LoadBalanceConfig();
            IReadOnlyList<LevelDefinition> levels = levelLoader.LoadAllLevels();

            // Assert — Verify 7 distinct levels with expected objectives (4 Elimination, 2 Defense, 1 BossKill)
            Assert.AreEqual("1.0", balance.SchemaVersion);
            Assert.AreEqual(6, balance.Units.Count); // Sword, Axe, Lance, Archer, Shield, Boss (0 Berserker)
            Assert.AreEqual(7, levels.Count);

            int eliminationCount = 0;
            int defenseCount = 0;
            int bossKillCount = 0;
            for (int i = 0; i < levels.Count; i++)
            {
                Assert.AreEqual(i + 1, levels[i].LevelIndex);
                if (levels[i].ObjectiveType == ObjectiveType.Elimination) eliminationCount++;
                else if (levels[i].ObjectiveType == ObjectiveType.Defense) defenseCount++;
                else if (levels[i].ObjectiveType == ObjectiveType.BossKill) bossKillCount++;
            }

            Assert.AreEqual(4, eliminationCount);
            Assert.AreEqual(2, defenseCount);
            Assert.AreEqual(1, bossKillCount);
        }

        [Test]
        public void SaveLoadRoundTrip_Preserves100PercentOfBattleSessionUnitsCooldownsBuffsAndBossPhase()
        {
            // Arrange — Load real level_07 and balance.json, mutate rich mid-battle state
            var balanceLoader = new JsonBalanceLoader(_streamingAssetsRoot);
            var levelLoader = new JsonLevelLoader(_streamingAssetsRoot);
            BalanceConfig balance = balanceLoader.LoadBalanceConfig();
            LevelDefinition level7 = levelLoader.LoadLevel("level_07");

            var ruleEngine = new RuleEngine(balance);
            var factory = new UnitFactory(balance, ruleEngine);
            var originalSession = new BattleSession(level7, balance);

            Unit playerShield = factory.CreateUnit("P01", Faction.Player, UnitClass.Shield, new HexCoord(1, 1));
            Unit playerAxe = factory.CreateUnit("P02", Faction.Player, UnitClass.Axe, new HexCoord(0, 2));
            Unit boss = factory.CreateUnit("B01", Faction.Enemy, UnitClass.Boss, new HexCoord(7, 3), AIType.Boss);
            originalSession.RegisterUnit(playerShield);
            originalSession.RegisterUnit(playerAxe);
            originalSession.RegisterUnit(boss);

            // Mutate round, metrics, movement, HP, skill cooldown, Guard buff, and Boss Phase 2
            originalSession.AdvanceRound();
            originalSession.AdvanceRound(); // Round = 3
            originalSession.Metrics.Restore(kills: 2, flanks: 3, collisions: 1);

            playerShield.TakeDamage(38); // 140 -> 102 HP
            playerShield.GetSkillById("GuardSkill").Execute(originalSession, playerShield, playerShield.Position);
            playerShield.MarkActed();

            originalSession.Grid.MoveUnit(playerAxe, new HexCoord(1, 2));
            playerAxe.MoveTo(new HexCoord(1, 2), 1);
            playerAxe.GetSkillById("PushSkill").RestoreCooldown(2);

            boss.TakeDamage(142); // 260 -> 118 HP (<= 50% => IsEnragedPhase == true)
            boss.ApplyBuff(new StatusBuff(BuffType.Guarding, 0.40f, 1));

            DateTime saveTime = new DateTime(2026, 11, 20, 14, 30, 0, DateTimeKind.Utc);
            BattleSnapshot snapshotToSave = originalSession.CreateSnapshot(unlockedLevelIndex: 7, campaignTotalScore: 7420, saveTime);

            // Act — Persist to disk and reload using a brand-new JsonSaveStorage instance
            var writerStorage = new JsonSaveStorage(_tempPersistentDir);
            writerStorage.SaveBattle(snapshotToSave);

            var readerStorage = new JsonSaveStorage(_tempPersistentDir);
            bool hasSave = readerStorage.HasSavedBattle();
            BattleSnapshot loadedSnapshot = readerStorage.LoadBattle();
            BattleSession restoredSession = BattleSession.FromSnapshot(level7, balance, loadedSnapshot, factory);

            // Assert — 100% state fidelity
            Assert.IsTrue(hasSave);
            Assert.AreEqual("level_07", restoredSession.LevelId);
            Assert.AreEqual(3, restoredSession.CurrentRound);
            Assert.AreEqual(TurnPhase.PlayerPhase, restoredSession.CurrentPhase);
            Assert.AreEqual(7, loadedSnapshot.UnlockedLevelIndex);
            Assert.AreEqual(7420, loadedSnapshot.CampaignTotalScore);
            Assert.AreEqual(2, restoredSession.Metrics.EnemyKills);
            Assert.AreEqual(3, restoredSession.Metrics.FlankCount);
            Assert.AreEqual(1, restoredSession.Metrics.CollisionCount);

            Unit restoredShield = restoredSession.GetUnitById("P01");
            Assert.AreEqual(102, restoredShield.CurrentHp);
            Assert.IsTrue(restoredShield.HasActed);
            Assert.AreEqual(2, restoredShield.GetSkillById("GuardSkill").CurrentCooldown);
            Assert.AreEqual(0.40f, restoredShield.GetTotalDamageReduction(), 1e-5f);

            Unit restoredAxe = restoredSession.GetUnitById("P02");
            Assert.AreEqual(new HexCoord(1, 2), restoredAxe.Position);
            Assert.IsTrue(restoredAxe.HasMoved);
            Assert.AreEqual(2, restoredAxe.RemainingMovePoints);
            Assert.AreEqual(2, restoredAxe.GetSkillById("PushSkill").CurrentCooldown);

            Unit restoredBoss = restoredSession.GetUnitById("B01");
            Assert.AreEqual(118, restoredBoss.CurrentHp);
            Assert.IsTrue(restoredBoss.IsEnragedPhase);
            Assert.AreEqual(0.40f, restoredBoss.GetTotalDamageReduction(), 1e-5f);
        }

        [Test]
        public void CorruptedSaveAndConfigJson_ThrowDedicatedDomainExceptions()
        {
            // Arrange
            var storage = new JsonSaveStorage(_tempPersistentDir);
            var balanceLoader = new JsonBalanceLoader(_streamingAssetsRoot);
            var levelLoader = new JsonLevelLoader(_streamingAssetsRoot);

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
                ""position"": { ""q"": 0, ""r"": 1 },
                ""maxHp"": 100, ""currentHp"": 150, ""atk"": 26, ""def"": 8,
                ""movePoints"": 3, ""remainingMovePoints"": 3, ""hasMoved"": false, ""hasActed"": false,
                ""isEnragedPhase"": false, ""skillStates"": [], ""activeBuffs"": []
              }]
            }";

            string levelWithEnemyOnObstacle = @"{
              ""schemaVersion"": ""1.0"", ""levelId"": ""bad_lvl"", ""levelIndex"": 1, ""title"": ""Bad"",
              ""gridWidth"": 7, ""gridHeight"": 5, ""maxSquadSlots"": 1, ""objectiveType"": ""Elimination"",
              ""targetTurns"": 0, ""parTurns"": 5, ""maxTurnLimit"": 8, ""baseClearScore"": 500, ""defensePoint"": null,
              ""playerSpawnTiles"": [{ ""q"": 0, ""r"": 1 }],
              ""specialTiles"": [{ ""q"": 4, ""r"": 2, ""terrain"": ""Obstacle"" }],
              ""enemies"": [{ ""instanceId"": ""E01"", ""unitClass"": ""Axe"", ""aiType"": ""Aggressive"", ""q"": 4, ""r"": 2, ""statMultiplier"": 1.0 }]
            }";

            string balanceWithForbiddenBerserker =
                File.ReadAllText(Path.Combine(_streamingAssetsRoot, "config", "balance.json"))
                    .Replace("\"Boss\": {", "\"Berserker\": {");

            // Write corrupted save file to disk to test file-based LoadBattle error path
            string savesDir = Path.Combine(_tempPersistentDir, "saves");
            Directory.CreateDirectory(savesDir);
            File.WriteAllText(Path.Combine(savesDir, "save_slot_1.json"), malformedJson);
            File.WriteAllText(Path.Combine(_tempPersistentDir, "highscores.json"), malformedJson);

            // Act & Assert
            Assert.Throws<SaveCorruptedException>(() => storage.LoadBattle());
            Assert.Throws<SaveCorruptedException>(() => storage.LoadHighScores());
            Assert.Throws<SaveCorruptedException>(() => storage.ParseAndValidateBattleSnapshot(wrongSchemaSave));
            Assert.Throws<SaveCorruptedException>(() => storage.ParseAndValidateBattleSnapshot(invalidHpSave));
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
    }
}
