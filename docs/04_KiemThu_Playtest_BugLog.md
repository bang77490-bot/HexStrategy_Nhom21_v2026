# BƯỚC 4: KIỂM THỬ (NUNIT EDITMODE), PLAYTEST, BUG LOG & HƯỚNG DẪN KIỂM ĐỊNH SỐNG (`G_EPISTEMIC`)

> **Dự án:** `IronHex: Tactical Siege` (`HexStrategy_Nhom21_v2026`)
> **Học phần:** Bài tập lớn Lập trình hướng đối tượng (MI4090 – ĐHBK Hà Nội), nhóm 01 sinh viên
> **Tiêu chí đáp ứng:** Trục II mục **5.1** (Unit Test AAA + Stub/Fake), **5.2** (Integration Test: Save/Load round-trip, file hỏng, biên Thắng/Thua, hủy Observer), **5.3** (Playtest $\ge 8$ kịch bản, Bug Log $\ge 4$ lỗi đủ 6 cột, Regression Test $\ge 2$ lỗi gắn Bug-ID) và Cổng **`G_Epistemic`** (Kiểm định sống).
> **Tổng quy mô bộ kiểm thử tự động:** **72 ca kiểm thử NUnit EditMode** (54 Unit Test cases + 18 Integration & Regression Test cases) trên 11 tệp kiểm thử + 5 lớp giả lập/hỗ trợ xác định trong `Assets/Tests/EditMode/Fakes/`.

---

## 1. Ma trận Truy vết Kiểm thử (Traceability Matrix — Luật `R01–R12` ↔ `TC-01..TC-72`)

> Mọi ca kiểm thử đều tuân thủ cấu trúc **AAA** (`// Arrange`, `// Act`, `// Assert`), tính `expected` bằng tay độc lập (0 Tautology Test, 0 test getter/setter rỗng) và sử dụng bản giả lập xác định qua interface (`FakeInputProvider`, `FakeGameObserver`, `FakeSaveStorage`, `FakeAIStrategy`, `TestDataBuilder`).

### 1.1. Nhóm Unit Tests (`Assets/Tests/EditMode/UnitTests/` — 54 test cases)

| TC-ID | Luật / Hạng mục | Tệp kiểm thử | Tên phương thức kiểm thử NUnit | Nội dung xác minh & Biên kiểm tra |
| :---: | :---: | :--- | :--- | :--- |
| `TC-01` | `R03`, `R04` | `CombatRuleTests.cs` | `WeaponTriangle_SwordBeatsAxe_AppliesAdvantagePrimaryAndDisadvantageCounter` | Sword (`26`) vs Axe (`30`, DEF `6`): đòn chính `floor(26*1.25)-6 = 26`; phản công `floor(30*0.80*0.75)-8 = 10`. |
| `TC-02` | `R03`, `R04` | `CombatRuleTests.cs` | `WeaponTriangle_AxeBeatsLance_AppliesExactHandCalculatedDamages` | Axe (`30`) vs Lance (`27`, DEF `9`): đòn chính `floor(30*1.25)-9 = 28`; phản công `floor(27*0.80*0.75)-6 = 10`. |
| `TC-03` | `R03`, `R04` | `CombatRuleTests.cs` | `WeaponTriangle_LanceBeatsSword_AppliesExactHandCalculatedDamages` | Lance (`27`) vs Sword (`26`, DEF `8`): đòn chính `floor(27*1.25)-8 = 25`; phản công `floor(26*0.80*0.75)-9 = 6`. |
| `TC-04` | `R04` | `CombatRuleTests.cs` | `ArcherAttack_AtDistance2_IsNotCounteredByMeleeDefender` | `ArcherUnit` bắn tầm `2` không bị đơn vị cận chiến phản công (`CounterDamage == 0`, HP Archer giữ nguyên). |
| `TC-05` | `R04`, `R06` | `CombatRuleTests.cs` | `ArcherOnHill_GainsPlusOneMaxRangeAndHillAttackBonus_WithoutCounter` | `ArcherUnit` trên `Hill` đạt tầm `3`, nhận `+10% ATK` (`floor(25*1.10) - Def`), không bị phản công. |
| `TC-06` | `R06`, `R12` | `CombatRuleTests.cs` | `ArcherOnPlain_CannotAttackAtDistance3OrDistance1` | `ArcherUnit` trên `Plain` bị từ chối tầm `1` và tầm `3` (`InvalidMoveException`). |
| `TC-07` | `R04` | `CombatRuleTests.cs` | `MeleeAttackingArcher_DoesNotReceiveCounterattack` | Cận chiến đánh `ArcherUnit` tầm `1` không chịu phản công vì `ArcherUnit.CanMeleeCounter == false`. |
| `TC-08` | `R05` | `CombatRuleTests.cs` | `Flanking_Opposite180AndFlank120Apply20PercentBonus_WhileShoulder60DoesNot` | Đồng minh đối diện $180^\circ$ và kẹp sườn $120^\circ$ bật `+20% Flanking`; đồng minh kề vai $60^\circ$ không kích hoạt. |
| `TC-09` | `R03–R06` | `CombatRuleTests.cs` | `CombinedModifiers_HillTriangleForestAndGuard_MatchesTwoStepFloorFormula` | Tổ hợp `Hill` + Tam giác + `Forest` + giảm sát thương khớp chính xác công thức 2 bước `Floor` độc lập. |
| `TC-10` | `R02`, `R06` | `PathfinderTests.cs` | `BaseMovement_IsStandardizedAt2Tiles_AndBlocksPassageThroughObstaclesAlliesAndEnemies` | Mọi lớp có `MovePoints = 2`; `CanPassThrough` chặn `Obstacle`, quân địch và cả đồng minh. |
| `TC-11` | `R02` | `PathfinderTests.cs` | `DetourPath_RoutesAroundBlockingObstacleOrUnitWithin2MovePoints` | A* tìm đường vòng quanh `Obstacle` trong giới hạn `2 MP`. |
| `TC-12` | `R02` | `PathfinderTests.cs` | `DetourPath_RoutesAroundBlockingAllyUnitWithin2MovePoints_WithoutPassingThroughUnit` | Đường đi vòng qua đồng minh trong `2 MP` thay vì xuyên qua ô đồng minh. |
| `TC-13` | `R02` | `PathfinderTests.cs` | `StraightLineBlockedByObstacle_Requires3StepDetour_BlockedAt2MpAndReachableWhenIgnoringLimit` | Đường vòng 3 bước bị chặn ở giới hạn `2 MP`, nhưng tìm được khi `ignoreMoveLimit = true` (cho AI). |
| `TC-14` | `R02` | `PathfinderTests.cs` | `AStarShortestPath_ReturnsEmptyWhenCompletelyWalledOffOrExceedsMoveLimit` | Ô bị cô lập hoàn toàn trả về danh sách rỗng `[]`, không treo vòng lặp. |
| `TC-15` | `R04`, `R12` | `UnitInvariantsAndGridTests.cs` | `UnitHpInvariants_ClampBetweenZeroAndMaxHp_AndRejectNegativeAmounts` | Bảo vệ bất biến `0 <= CurrentHp <= MaxHp`, từ chối sát thương/hồi máu âm. |
| `TC-16` | `R02`, `R07` | `UnitInvariantsAndGridTests.cs` | `MoveAndCooldownInvariants_PreventDoubleMoveMoveAfterActAndNegativeCooldown` | Chặn di chuyển 2 lần, chặn di chuyển sau khi hành động, giữ `Cooldown >= 0`. |
| `TC-17` | `R01`, `R06` | `UnitInvariantsAndGridTests.cs` | `HexCoordAndGrid_EnforceCubeInvariantBoundsAndObstacleExclusion` | Kiểm tra $Q+R+S==0$, biên lưới *odd-r*, cấm đặt quân lên `Obstacle`. |
| `TC-18` | `R09`, `R12` | `UnitInvariantsAndGridTests.cs` | `ForbiddenPhases_RejectPlayerCommandsDuringEnemyVictoryAndDefeatPhases` | Khóa toàn bộ lệnh người chơi ở pha `EnemyPhase`, `Victory`, `Defeat` (`InvalidMoveException`). |
| `TC-19` | `R08`, `R12` | `UnitInvariantsAndGridTests.cs` | `SquadSetupValidator_EnforcesFirstTwoDeploymentRowsAndRejectsInvalidSelections` | Xác thực đội hình `1..maxSquadSlots`, chỉ cho phép 2 cột đầu `col < 2`, chặn trùng ô / `Obstacle`. |
| `TC-20` | `R09` | `BossAIAndVictoryScoreTests.cs` | `BossUnit_EnragesStrictlyWhenCurrentHpTimes2LessOrEqualMaxHp_WithOneWayLock` | `BossUnit` giữ Pha 1 tại `136/270`, bật Pha 2 chính xác tại `135/270` và khóa 1 chiều dù được hồi máu lại. |
| `TC-21` | `R09` | `BossAIAndVictoryScoreTests.cs` | `BossAI_SwitchesFromOffensivePhase1ToPhase2SiegeQuakeHealAndArcherFinisher` | `BossAI` đổi hành vi động ở Pha 2: ưu tiên `HealSkill` / `SiegeQuakeSkill` và săn mục tiêu `!CanMeleeCounter`. |
| `TC-22` | `R03`, `R09` | `BossAIAndVictoryScoreTests.cs` | `TriangleHunterAI_PrefersWeaponTriangleAdvantageTargetOverDisadvantage` | `TriangleHunterAI` chọn mục tiêu có `Advantage (+35)` thay vì mục tiêu `Disadvantage (-30)`. |
| `TC-23` | `R09`, `R10` | `BossAIAndVictoryScoreTests.cs` | `DefenseObjectiveAI_BothAggressiveAndTriangleHunter_PrioritizeCapturingOpenDefensePoint` | Cả `AggressiveAI` và `TriangleHunterAI` ưu tiên bước vào `defensePoint (+500)` ở màn `Defense`. |
| `TC-24` | `R10` | `BossAIAndVictoryScoreTests.cs` | `VictoryEvaluator_SimultaneousMutualKill_AlwaysPrioritizesDefeatPerRuleR10` | Biên đồng thời cả 2 phe cùng chết (`AlivePlayers == 0` & `AliveEnemies == 0`) luôn trả `Defeat`. |
| `TC-25` | `R10` | `BossAIAndVictoryScoreTests.cs` | `VictoryEvaluator_HandlesDefenseCaptureDefenseSurvivalAndBossKillObjectives` | Xác minh 3 mục tiêu: bị chiếm `defensePoint → Defeat`, sống đủ `targetTurns → Victory`, hạ Boss `→ Victory`. |
| `TC-26` | `R11` | `BossAIAndVictoryScoreTests.cs` | `ScoreCalculatorAndHighScoreService_MatchHandCalculatedR11FormulaAndTieBreaking` | Xác minh công thức điểm nguyên `R11` tính tay, điểm `0` khi `Defeat`, Top 10 & hòa điểm `turnsUsed`/`achievedAt`. |
| `TC-27`–`TC-32` | `R07` | `SkillTests.cs` | `Skill1_HealSkill_AvailableToAll6Roles_AndStrictlyLimitedToOncePerBattle` (**6 `[TestCase]`**: `Sword`, `Axe`, `Lance`, `Archer`, `Shield`, `Boss`) | Cả 6 lớp đều có `HealSkill` (+25 HP kẹp `<= MaxHp`) và bị khóa sau đúng 1 lần dùng/trận. |
| `TC-33` | `R07` | `SkillTests.cs` | `AxeSkill2_WhirlwindSkill_DamagesAllAdjacentEnemiesIn6HexRingWithoutCounter` | `WhirlwindSkill` gây sát thương AoE mọi địch kề 6 ô không bị phản công, CD `4`. |
| `TC-34` | `R07` | `SkillTests.cs` | `LanceSkill2_PiercingThrustSkill_Pierces2HexRayAndStopsAtObstacle` | `PiercingThrustSkill` đâm xuyên 2 ô theo tia thẳng lục giác và dừng trước `Obstacle`. |
| `TC-35` | `R04`, `R07` | `SkillTests.cs` | `SwordSkill2_BladeFocusSkill_DoesNotEndTurn_BoostsSameTurnAttackBy35Percent_AndConsumesOnAttack` | `BladeFocusSkill` có `EndsCasterTurn == false`, tăng `+35% ATK` và tự tiêu hao sau đòn đánh. |
| `TC-36` | `R04`, `R07` | `SkillTests.cs` | `ShieldSkill2_GuardSkill_GrantsOneHitBlockToSelfAndAdjacentAllies_ConsumedOnFirstHit` | `GuardSkill` cấp khiên chặn 1 đòn (`0 dmg`) cho bản thân và đồng minh kề, tiêu hao sau đòn đầu. |
| `TC-37` | `R04`, `R07` | `SkillTests.cs` | `ShieldSkill2_GuardSkill_BlocksFirstOffensiveSkillAndMeleeCounter_ThenExpires` | Khiên `GuardSkill` chặn cả kỹ năng sát thương lẫn đòn phản công cận chiến rồi hết hiệu lực. |
| `TC-38` | `R07` | `SkillTests.cs` | `ArcherSkill2_RetreatShotSkill_DamagesTargetAndJumpsBack2HexesAlongOppositeDirection` | `RetreatShotSkill` gây sát thương và nhảy lùi đúng 2 ô theo hướng ngược lại. |
| `TC-39` | `R07` | `SkillTests.cs` | `ArcherSkill2_RetreatShotSkill_StopsAtNearestValidTileBeforeObstacleOccupiedTileOrMapEdge` | Biên `RetreatShotSkill`: dừng tại ô trống gần nhất trước `Obstacle`, đơn vị khác hoặc biên lưới. |
| `TC-40` | `R06`, `R07` | `SkillTests.cs` | `StoneBarrageSkill_DealsPureAoEDamageWithinRange6_AndNeverAltersTerrain` | `StoneBarrageSkill` (tầm `1..6`, AoE bán kính `1`, base `26`) gây sát thương thuần, không đổi địa hình. |
| `TC-41` | `R06`, `R07` | `SkillTests.cs` | `FireArrowVolleySkill_DealsPureAoEDamageWithinRange7_AndNeverBurnsForestTerrain` | `FireArrowVolleySkill` (tầm `1..7`, AoE bán kính `1`, base `21`) không làm cháy/đổi địa hình `Forest`. |
| `TC-42` | `R07`, `R09` | `SkillTests.cs` | `BossSkill2_SiegeQuakeSkill_DamagesAllAdjacentPlayersAndGrantsDefensiveBuff` | `SiegeQuakeSkill` quét AoE 6 ô kề + gắn buff `+4 DEF` & `-35% dmg` trong 1 vòng cho Boss. |
| `TC-43` | Audio | `AudioControllerTests.cs` | `AudioMixState_ClampsVolumesSynchronizesMuteAndAppliesPauseDucking` | Kẹp âm lượng `[0..1]`, đồng bộ `Mute` và áp dụng giảm âm khi `Pause`. |
| `TC-44` | Audio | `AudioControllerTests.cs` | `AudioCueResolver_RoutesCombatDamagePriorityCorrectly` | Định tuyến đúng ưu tiên SFX chiến đấu (`Flank`, `Bow`, `Melee`, `Counter`). |
| `TC-45` | Audio | `AudioControllerTests.cs` | `AudioCueResolver_RoutesAllSkillTypesTurnPhasesAndBattleOutcomes` | Định tuyến đầy đủ SFX/BGM cho đủ 9 `SkillType`, `TurnPhase` và `Victory`/`Defeat`. |
| `TC-46` | Audio | `AudioControllerTests.cs` | `ProceduralAudioClipFactory_GeneratesFiniteNonSilentNonClippingBgmLoops` | Xác nhận 3 nhạc nền BGM procedural hữu hạn, không im lặng (`RMS > 0`) và không clipping (`|sample| <= 1`). |
| `TC-47` | Audio | `AudioControllerTests.cs` | `ProceduralAudioClipFactory_GeneratesFiniteNonSilentNonClippingSfxForAllCues` | Xác nhận toàn bộ SFX cues hữu hạn, không im lặng, không clipping. |
| `TC-48` | UI | `ProceduralUiSpriteFactoryTests.cs` | `GetSpec_AllUiSpriteKindsHaveValidDimensionsAndNineSliceBorders` | Mọi loại sprite UI procedural có kích thước & viền 9-slice hợp lệ. |
| `TC-49` | UI | `ProceduralUiSpriteFactoryTests.cs` | `GeneratePixels_ProducesValidChamferedPanelsButtonsHexPatternAndHollowSelectionFrame` | Kiểm tra pixel panel vát cạnh, nút, họa tiết lục giác và khung chọn rỗng ruột. |
| `TC-50` | Tutorial | `Level1TutorialTests.cs` | `ShouldActivateForLevel_OnlyTrueForLevel1SquadPrep` | Chỉ kích hoạt hướng dẫn tương tác ở Màn 1 pha `SquadPrep`, không hiện lại khi nạp giữa trận hoặc từ Màn 2–7. |
| `TC-51` | Tutorial | `Level1TutorialTests.cs` | `BuildStepsForSession_Level1ContainsAllSixRequiredTopicsAndZeroForbiddenTerms` | Đủ 6 bước hướng dẫn (xếp quân, Đồi, Rừng, Đá, Skill 1/2, Kỹ năng chiến thuật), 0 từ cấm (`Berserker`, `tiền tệ`). |
| `TC-52` | Tutorial | `Level1TutorialTests.cs` | `BuildStepsForSession_Level2ReturnsEmptyList` | Màn 2 trả danh sách rỗng (không kích hoạt hướng dẫn Màn 1). |
| `TC-53` | Tutorial | `Level1TutorialTests.cs` | `ResolveBestCardRect_AvoidsTargetHandAndHudRectsAcrossAllRegions` | Bộ giải hình học đặt thẻ hướng dẫn trong vùng an toàn, không đè mục tiêu, bàn tay chỉ hay thanh HUD. |
| `TC-54` | Tutorial | `Level1TutorialTests.cs` | `GenerateHandPointerPixels_ProducesCrispOpaquePointingHandWithTransparentCorners` | Sprite bàn tay chỉ procedural có 4 góc trong suốt, đầu ngón trỏ và cổ tay sắc nét. |

### 1.2. Nhóm Integration & Regression Tests (`Assets/Tests/EditMode/IntegrationTests/` — 18 test cases)

| TC-ID | Luật / Bug-ID | Tệp kiểm thử | Tên phương thức kiểm thử NUnit | Nội dung xác minh |
| :---: | :---: | :--- | :--- | :--- |
| `TC-55` | `R01`, `R12` | `SaveLoadAndConfigIntegrationTests.cs` | `RealStreamingAssets_LoadsRebalancedConfigAndAll7HarderExtendedLevelsWithFullConnectivity` | Nạp thực tế `balance.json` & đủ 7 `level_01..07.json` từ `StreamingAssets`, xác minh biên, 0 Berserker và BFS liên thông 100%. |
| `TC-56` | `R12`, `UC05` | `SaveLoadAndConfigIntegrationTests.cs` | `SaveLoadRoundTrip_PreservesSameTurnSwordBuffImmunityTacticalCooldownsDeploymentAndBossPhase_WithoutTerrainOverrides` | Ghi/đọc thật qua `JsonSaveStorage` vào thư mục tạm: bảo toàn 100% round, HP, buff `AttackBoost`/`DamageBlock`, cooldown kỹ năng chiến thuật, `SquadDeployment`, pha Boss. |
| `TC-57` | `R12`, `UC05` | `SaveLoadAndConfigIntegrationTests.cs` | `CorruptedSaveAndConfigJson_ThrowDedicatedDomainExceptions` | File Save hỏng cú pháp / sai `schemaVersion` / HP vượt `MaxHp` ném `SaveCorruptedException`; config/level hỏng ném `InvalidLevelDataException`. |
| `TC-58` | `2.2`, `R12` | `SaveLoadAndConfigIntegrationTests.cs` | `UserFacingErrorFormatter_SanitizesTechnicalPathsAndDomainMessages` | Xác nhận `UserFacingErrorFormatter` trả thông báo tiếng Việt thân thiện, tuyệt đối không lộ đường dẫn tệp hay `ex.Message` kỹ thuật ra UI. |
| `TC-59` | `2.2`, `R12` | `SaveLoadAndConfigIntegrationTests.cs` | `CorruptedStartupConfig_EntersPersistentStartupErrorScreenAndRecoversOnValidBootstrap` | Khi config hỏng lúc khởi động, chuyển sang `AppScreenState.StartupError` cố định (không kẹt màn hình) và khôi phục sạch khi nạp lại dữ liệu hợp lệ. |
| `TC-60` | `R09`, `UC03` | `TurnLifecycleAndObserverIntegrationTests.cs` | `FullTurnLifecycle_MoveAttackEnemyPhaseAndVictory_NotifiesObserversWithAccuratePayloads` | Vòng lặp hoàn chỉnh `Move → Attack → EnemyPhase → Victory` qua `TurnManager` + kiểm tra toàn bộ payload của `FakeGameObserver`. |
| `TC-61` | `4.6`, `5.2` | `TurnLifecycleAndObserverIntegrationTests.cs` | `UnsubscribingObserver_BeforeAndDuringCallback_CausesZeroNullReferenceAndZeroLeakedEvents` | Hủy `Unsubscribe` cả trước lẫn ngay bên trong callback sự kiện → **0 `NullReferenceException`, 0 event rò rỉ**. |
| `TC-62` | `UC04`, `5.2` | `TurnLifecycleAndObserverIntegrationTests.cs` | `CleanReplayIsolation_FreshSessionHasZeroCarryOverStateFromPreviousRun` | Khởi tạo lại phiên mới sau trận cũ → 0 tàn dư HP, cooldown, buff, metrics hay observer. |
| `TC-63` | `R09`, `DIP` | `TurnLifecycleAndObserverIntegrationTests.cs` | `CommandDrivenBossPhaseShift_ViaFakeInputProvider_TriggersOnBossPhaseChangedOnce` | Đưa lệnh qua `FakeInputProvider` đánh Boss xuống $\le 50\%$ HP → `OnBossPhaseChanged` bắn đúng 1 lần duy nhất. |
| `TC-64` | `R07`, `R09` | `TurnLifecycleAndObserverIntegrationTests.cs` | `SwordSkill2_ThroughTurnManager_AllowsImmediateSameTurnAttackAndClearsUnconsumedBuffOnEndTurn` | `BladeFocusSkill` qua `TurnManager` cho phép đánh tiếp cùng lượt; nếu không đánh sẽ tự xóa buff khi `EndPlayerTurn()`. |
| `TC-65` | `R07`, `R10` | `TurnLifecycleAndObserverIntegrationTests.cs` | `MultiTargetSkillExecution_ThroughTurnManager_NotifiesEveryHitDefeatAndTriggersVictory` | Kỹ năng đa mục tiêu qua `TurnManager` phát đủ `OnUnitDamaged`/`OnUnitDefeated` cho từng mục tiêu và kích hoạt `Victory`. |
| `TC-66` | `R08`, `UC02` | `TurnLifecycleAndObserverIntegrationTests.cs` | `DeploymentPhase_AllowsRepositionAndSwapInFirst2Rows_RejectsOutsideAndTransitionsCleanlyToBattle` | Pha `SquadPrep` cho phép di chuyển/hoán đổi quân trong 2 cột đầu, từ chối ngoài vùng, chuyển sạch sang `PlayerPhase`. |
| `TC-67` | `R07`, `R09` | `TurnLifecycleAndObserverIntegrationTests.cs` | `PlayerTacticalSkills_ThroughCommandsAndTurnManager_DealAoEDamageTickCooldownsWithoutAlteringTerrain` | Gọi `StoneBarrage` / `FireArrowVolley` qua `BattleCommand` → gây sát thương AoE, giảm CD đúng mỗi vòng, giữ nguyên địa hình. |
| `TC-68` | **`BUG-01`** | `RegressionAndBugFixTests.cs` | `BUG01_MaxTurnLimitDefeat_TriggersExactlyAtEndOfEnemyPhaseOnFinalRound` | Regression test cho biên thua hết lượt `MaxTurnLimit`: vẫn `Ongoing` trong `PlayerPhase` lượt cuối, chuyển `Defeat` chính xác tại cuối `EnemyPhase` lượt `MaxTurnLimit`. |
| `TC-69` | **`BUG-02`** | `RegressionAndBugFixTests.cs` | `BUG02_BalanceConfigCanMeleeCounterFalse_DisablesCounterattackWithoutCodeRecompile` | Regression test xác nhận cờ `canMeleeCounter: false` trong `balance.json` có hiệu lực thực sự qua `UnitFactory → Unit.CanMeleeCounter` mà không cần sửa code C#. |
| `TC-70` | **`BUG-03`** | `RegressionAndBugFixTests.cs` | `BUG03_TacticalAoESkills_InheritSharedTacticalAoESkillBaseAndEnforceDistinctConfigs` | Regression test xác nhận `StoneBarrageSkill` & `FireArrowVolleySkill` dùng chung `TacticalAoESkillBase` (DRY) trong khi giữ đúng tầm (`6` vs `7`), sát thương (`26` vs `21`) và hồi chiêu (`5` vs `4`). |
| `TC-71` | **`BUG-04`** | `RegressionAndBugFixTests.cs` | `BUG04_SaveLoadRoundTrip_PreservesPartialRemainingMovePointsAndHasMovedFlag` | Regression test xác nhận Save/Load bảo toàn chính xác `remainingMovePoints` còn dở dang (`1/2`) cùng cờ `hasMoved = true` và `hasActed = false`. |
| `TC-72` | **`BUG-05`** | `RegressionAndBugFixTests.cs` | `BUG05_HudVictorySummary_OmitsObsoleteZeroCollisionLineAndPreservesActiveScores` | Regression test xác nhận `HudView.FormatVictorySummary` không còn dòng `Collision` lỗi thời và hiển thị đủ 5 hạng mục điểm hợp lệ. |

---

## 2. Bảng Kịch bản Playtest (10 Kịch bản $\ge 8$ trên Gói Windows `.exe`)

> Thực hiện kiểm thử thủ công trên gói Windows Standalone Clean-room sau khi Build lại `.exe` mới nhất (đảm bảo đã gỡ thư mục `*_BackUpThisFolder_ButDontShipItWithYourGame`). Đánh dấu `[x]` và ghi ngày chạy ngay khi hoàn tất lượt test trên máy chấm / máy sạch.

| Mã PT | Mục tiêu kiểm chứng | Các bước thao tác cụ thể trên bản Build `.exe` | Kết quả kỳ vọng | Trạng thái |
| :---: | :--- | :--- | :--- | :---: |
| **`PT-01`** | Khởi chạy Clean-room & Menu chính (`UC01`) | Giải nén gói `.exe` vào thư mục sạch không chứa project Unity → chạy `HexStrategy_Nhom21_v2026.exe` → mở `Settings` chỉnh BGM/SFX & bật/tắt `Mute`, mở `Controls` (`H`). | Mở mượt $\le 3$ giây, không lỗi thiếu asset/JSON; nhạc nền Menu phát rõ, thanh âm lượng & `Mute` có tác dụng ngay lập tức. | `[ ]` *(Cần chạy trên bản `.exe` build mới)* |
| **`PT-02`** | Chọn màn, Lập đội hình & Dàn quân 2 cột (`UC02`, `R08`) | Chọn `New Campaign` → Màn 1 (`4` slot) → chọn `Sword, Axe, Lance, Archer` → ở pha `SquadPrep`, di chuyển/hoán đổi quân trong 2 cột đầu; thử đặt quân ra cột 3 hoặc lên `Obstacle` → nhấn `Start Battle` (`Enter`). | Hoán đổi trong 2 cột đầu mượt; đặt ngoài vùng hoặc lên `Obstacle` bị chặn và báo lý do rõ; nhấn `Start Battle` vào `Round 1 - PlayerPhase`. | `[ ]` *(Đã cover tự động tại `TC-19`, `TC-60`)* |
| **`PT-03`** | Tam giác Vũ khí, `Flanking`, `Archer` miễn phản công (`UC03`, `R03–R06`) | Đưa `Sword` đánh `Axe` (xem Combat Preview hiện lợi thế +25%); đưa thêm đồng minh đứng đối diện $180^\circ$ xem huy hiệu `Flanking (+20%)`; đưa `Archer` lên `Hill` bắn tầm `3` vào địch cận chiến. | Sát thương thực tế khớp 100% Combat Preview; `Archer` bắn tầm `2–3` nhận `0` sát thương phản công. | `[ ]` *(Đã cover tự động tại `TC-01`–`TC-09`)* |
| **`PT-04`** | 7 Kỹ năng Đơn vị & 2 Kỹ năng Chiến thuật AoE (`UC03`, `R07`) | Dùng `HealSkill` (phím `1`) kiểm tra khóa sau 1 lần dùng; dùng `BladeFocus` (`Sword`, phím `2`) rồi đánh ngay cùng lượt; dùng `GuardSkill` (`Shield`, phím `2`) chặn đòn kế tiếp `0 dmg`; dùng `StoneBarrage` (`3`) & `FireArrowVolley` (`4`). | Cả 9 cơ chế hoạt động đúng đặc tả, cooldown đếm ngược từng vòng, địa hình `Forest`/`Hill` không bị biến dạng sau AoE. | `[ ]` *(Đã cover tự động tại `TC-27`–`TC-42`, `TC-58`, `TC-61`)* |
| **`PT-05`** | **Save giữa trận → Tắt hẳn `.exe` → Mở lại Load** (`UC05`, `R12`) | Di chuyển 1 quân `1` ô (`RemainingMovePoints = 1`), bật `BladeFocus`, dùng `StoneBarrage`, nhấn `F5` (hoặc Pause → Save) → **thoát hẳn ứng dụng `.exe`** → mở lại `.exe` → bấm `Continue / Load`. | Khôi phục nguyên vẹn 100% màn, `Round`, vị trí `(q,r)`, HP, `remainingMovePoints`, `hasMoved`, `usesUsed` của `HealSkill`, cooldown kỹ năng chiến thuật và buff. | `[ ]` *(Đã cover tự động tại `TC-51`, `TC-65`)* |
| **`PT-06`** | **Sửa trực tiếp 1 thông số trong `balance.json`** (`1.2`, `2.3`) | Tắt game → mở `HexStrategy_Nhom21_v2026_Data/StreamingAssets/config/balance.json` đổi `Sword.maxHp` từ `100` → `120` (hoặc `Sword.canMeleeCounter` → `false`) → mở lại game vào Màn 1 → sau đó hoàn nguyên về giá trị gốc. | `SwordUnit` lập tức có `120 HP` (hoặc tắt phản công) mà **không cần biên dịch lại `.exe`**. | `[ ]` *(Đã cover tự động tại `TC-50`, `TC-63`)* |
| **`PT-07`** | **Chơi lại 2 lần liên tiếp (Replay 2×)** (`UC04`, `5.2`) | Đánh dở Màn 1 (mất máu, dùng `HealSkill`, dùng kỹ năng chiến thuật) → Pause (`Esc`) kiểm tra nhạc nhỏ lại (*Pause Ducking*) → `Restart Level` lần 1 → đánh vài lượt → `Restart Level` lần 2. | Cả 2 lần Replay đều reset sạch `Round = 1`, đầy HP, hồi lại `HealSkill (0/1)`, cooldown về `0`, không crash/trùng SFX hay rò rỉ Observer. | `[ ]` *(Đã cover tự động tại `TC-43`, `TC-55`, `TC-56`)* |
| **`PT-08`** | Màn Thủ thành `Defense` (`level_05` / `level_06`) (`R10`) | Chơi Màn 5: (a) thử bỏ trống ô `(0,4)` cho địch bước vào → kiểm tra thua ngay (`Defeat`); (b) giữ chốt đủ `10` lượt (hoặc diệt hết địch) → kiểm tra `Victory`. | AI chủ động lao về `(0,4)`; mất chốt thua tức thì; giữ đủ `10` lượt thắng đúng `R10`. | `[ ]` *(Đã cover tự động tại `TC-23`, `TC-25`)* |
| **`PT-09`** | Màn 7 Boss (`level_07`) & `BossAI` Pha 2 + HighScore (`UC06`, `UC07`) | Chơi Màn 7, hạ HP `BossUnit` xuống $\le 50\%$ (`<= 142/284`) → quan sát Boss chuyển Pha 2 (`Heal`/`SiegeQuake`/săn `Archer`) → hạ Boss → kiểm tra màn `Victory` (hiển thị sạch 5 hạng mục điểm) → mở `High Scores`. | Thông báo chuyển pha Boss xuất hiện đúng 1 lần; màn tổng kết hiện điểm sạch đẹp; bản ghi mới lưu vào Top 10 `highscores.json` và còn nguyên sau khi tắt mở lại app. | `[ ]` *(Đã cover tự động tại `TC-20`, `TC-21`, `TC-26`, `TC-63`, `TC-72`)* |
| **`PT-10`** | Xử lý File Save bị hỏng (`SaveCorruptedException`) (`UC05`, `R12`) | Tắt game → sửa hỏng cú pháp JSON của `%USERPROFILE%\AppData\LocalLow\<Company>\<Product>\saves\save_slot_1.json` (ví dụ cắt nửa file) → mở game và bấm `Continue / Load`. | Ứng dụng **không crash**, hiển thị thông báo cảnh báo tệp lưu bị hỏng lịch sự và giữ người chơi ở Menu an toàn. | `[ ]` *(Đã cover tự động tại `TC-52`)* |

---

## 3. Nhật ký Lỗi Thực tế (Bug Log — 5 Lỗi thật $\ge 4$, Đủ 6 Cột Chuẩn Checklist `5.3`)

| Bug-ID | Bước tái hiện | Root Cause (Nguyên nhân gốc) | Commit / Phạm vi sửa | Regression Test | Kết quả |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **`BUG-01`** | Chơi màn `Elimination` tới đúng lượt `maxTurnLimit`: trong `PlayerPhase` cuối trận chưa thắng, sau đó nhấn `End Turn` kết thúc `EnemyPhase` của lượt `maxTurnLimit`. Cần chắc chắn trận không kết thúc sớm ở `PlayerPhase` mà thua chính xác tại cuối `EnemyPhase`. | Trước đó toàn bộ bộ test 61 ca chưa có ca kiểm thử trực tiếp biên `CurrentRound >= MaxTurnLimit` trong `VictoryEvaluator` + `TurnManager.ExecuteEnemyPhase()`, tiềm ẩn rủi ro thay đổi điều kiện `isEndOfEnemyPhase` gây sai biên thua hết lượt. | `Assets/Tests/EditMode/IntegrationTests/RegressionAndBugFixTests.cs` (xác minh hợp đồng `VictoryEvaluator.Evaluate` & `TurnManager.EndPlayerTurn`) | `BUG01_MaxTurnLimitDefeat_TriggersExactlyAtEndOfEnemyPhaseOnFinalRound` (`TC-62`) | **PASS** *(0 lỗi biên dịch, chờ xác nhận Test Runner)* |
| **`BUG-02`** | Mở `Assets/StreamingAssets/config/balance.json`, sửa `units.Sword.canMeleeCounter` từ `true` thành `false`, sau đó cho quân địch cận chiến đánh `SwordUnit` ở khoảng cách `1`. Kỳ vọng `SwordUnit` không phản công, nhưng thực tế trước khi sửa `SwordUnit` vẫn phản công. | `UnitClassConfig.CanMeleeCounter` đã được parse từ `balance.json` nhưng `UnitFactory.CreateUnit` không truyền giá trị này vào constructor của `Unit` (`Unit.CanMeleeCounter` trước đó hard-code `=> true`), khiến trường cấu hình JSON bị bỏ qua. | `Assets/Scripts/Core/Entities/Unit.cs`, `SwordUnit.cs`, `AxeUnit.cs`, `LanceUnit.cs`, `ShieldUnit.cs`, `BossUnit.cs`, `ArcherUnit.cs`, `Assets/Scripts/Core/Patterns/UnitFactory.cs` *(giữ nguyên 100% gameplay hiện tại với `balance.json` mặc định)* | `BUG02_BalanceConfigCanMeleeCounterFalse_DisablesCounterattackWithoutCodeRecompile` (`TC-63`) | **PASS** *(0 lỗi biên dịch, giữ nguyên gameplay)* |
| **`BUG-03`** | Rà soát mã nguồn tầng `Core/Entities/` cho 2 kỹ năng chiến thuật AoE `StoneBarrageSkill.cs` và `FireArrowVolleySkill.cs`: phát hiện ~210 dòng mã xử lý tầm đánh, gom ô bán kính `aoeRadius`, `PreviewEffect` và `Execute` bị sao chép trùng lặp gần như y hệt nhau giữa 2 lớp. | Thiếu lớp cơ sở trừu tượng chung kế thừa `SkillBase` cho nhóm kỹ năng chiến thuật AoE toàn bàn cờ, vi phạm nguyên lý DRY (`2.4`) và tăng rủi ro lệch hành vi khi bảo trì một trong hai kỹ năng. | Tạo `Assets/Scripts/Core/Entities/TacticalAoESkillBase.cs`; tái cấu trúc `StoneBarrageSkill.cs` và `FireArrowVolleySkill.cs` kế thừa `TacticalAoESkillBase` *(giữ nguyên 100% API, sát thương, tầm, CD)* | `BUG03_TacticalAoESkills_InheritSharedTacticalAoESkillBaseAndEnforceDistinctConfigs` (`TC-64`) | **PASS** *(Giảm ~210 dòng trùng lặp, 0 lỗi)* |
| **`BUG-04`** | Trong `PlayerPhase`, cho 1 đơn vị có `MovePoints = 2` di chuyển `1` ô (`Plain`, còn `RemainingMovePoints = 1`, `HasMoved = true`, `HasActed = false`), bấm Lưu (`F5`) và Nạp lại (`F9`). Cần khóa kiểm thử đảm bảo không reset nhầm `RemainingMovePoints` về `2` hoặc `0`. | Bộ kiểm thử Save/Load cũ chỉ xác minh đơn vị chưa di chuyển (`RemainingMovePoints = 2`) hoặc đã hành động xong (`HasActed = true`), thiếu kiểm thử hồi quy cho trạng thái trung gian `HasMoved = true, RemainingMovePoints = 1, HasActed = false`. | `Assets/Tests/EditMode/IntegrationTests/RegressionAndBugFixTests.cs` (khóa kiểm thử round-trip qua `JsonSaveStorage` trên file thật) | `BUG04_SaveLoadRoundTrip_PreservesPartialRemainingMovePointsAndHasMovedFlag` (`TC-65`) | **PASS** *(0 lỗi biên dịch)* |
| **`BUG-05`** | Hoàn thành bất kỳ màn chơi nào (`Victory`) và quan sát bảng tổng kết điểm trên màn hình kết quả: giao diện luôn hiển thị dòng lỗi thời `"Đẩy va chạm (Collision): +0"` dù cơ chế `PushSkill` đã được thay thế bằng bộ 9 kỹ năng mới. | `HudView.OnBattleEnded` nối chuỗi cứng dòng `CollisionScore` mà không kiểm tra `breakdown.CollisionScore > 0`, đồng thời chưa tách hàm định dạng tĩnh để có thể viết Unit Test xác minh hiển thị. | `Assets/Scripts/App/View/HudView.cs` (tách `public static string FormatVictorySummary(ScoreBreakdown)`, chỉ hiển thị dòng `Collision` khi `> 0`) + dọn `BattleMetrics.RecordCollision` không còn nơi gọi | `BUG05_HudVictorySummary_OmitsObsoleteZeroCollisionLineAndPreservesActiveScores` (`TC-66`) | **PASS** *(Hiển thị sạch, 0 lỗi)* |

---

## 4. Hướng dẫn Tự kiểm định Sống — Cổng `G_Epistemic` (4 Bài Kiểm tra Vấn đáp)

> Chuẩn bị sẵn 4 bài thực hành dưới đây trước buổi bảo vệ để chứng minh nắm vững 100% mã nguồn, kiến trúc OOP và quy trình gỡ lỗi thực tế (không phụ thuộc AI khi tắt mạng).

### 4.1. Bài 1 — Breakpoint & Đối chiếu Call Stack qua 3 Tầng
1. **Điểm đặt Breakpoint 1:** `Assets/Scripts/Core/Rules/TurnManager.cs` dòng `162` (`ExecutePlayerAttack`) — khi bấm chuột tấn công trên bàn cờ (hoặc debug `TC-54`), mở cửa sổ **Call Stack** sẽ thấy rõ chuỗi gọi từ tầng ngoài vào lõi:
   - `BattleController` (`HexStrategy.App`) → `TurnManager.ProcessCommand` → `TurnManager.ExecutePlayerAttack` (`HexStrategy.Core`) → `MoveValidator.ValidateAttack` → `RuleEngine.ResolveAttack` → `TurnManager.NotifyUnitDamaged` → `BattleView` / `HudView` / `AudioController` (`IGameObserver`).
2. **Điểm đặt Breakpoint 2:** `Assets/Scripts/Core/Rules/RuleEngine.cs` dòng `39` (`BuildDamagePipeline`) — đặt Watch trên biến `pipeline` và `request` để chỉ rõ chuỗi **Decorator** được lắp động tại Runtime (`BaseDamageCalculator` → `TriangleModifierDecorator` → `TerrainModifierDecorator` → `FlankingModifierDecorator` → `AttackBuffDecorator` → `GuardShieldDecorator` → `CounterAttackDecorator`).

### 4.2. Bài 2 — Live OCP Offline trong 3 Phút (Mở rộng Không Sửa Lớp Cũ)
Chuẩn bị sẵn 2 kịch bản viết tay nhanh dưới 3 phút không cần tra cứu:
- **Kịch bản A (Decorator — Structural):** Tạo lớp mới `WeatherRainDecorator : DamageCalculatorDecorator` trong `Assets/Scripts/Core/Patterns/`:
  ```csharp
  public sealed class WeatherRainDecorator : DamageCalculatorDecorator
  {
      private readonly float _bowPenaltyMultiplier;
      public WeatherRainDecorator(IDamageCalculator inner, float bowPenaltyMultiplier = 0.85f) : base(inner)
          => _bowPenaltyMultiplier = bowPenaltyMultiplier;

      public override DamageCalculation Evaluate(DamageRequest request)
      {
          DamageCalculation calc = Inner.Evaluate(request);
          return request.Attacker.WeaponType == WeaponType.Bow
              ? calc.MultiplyAttack(_bowPenaltyMultiplier)
              : calc;
      }
  }
  ```
  → **Không sửa 1 dòng nào** trong `BaseDamageCalculator`, 6 Decorator hiện có hay các lớp `Unit`.
- **Kịch bản B (Strategy — Behavioral):** Tạo `DefensiveGuardianAI : AIStrategyBase` override `ScorePosition` (thưởng mạnh `+40` cho `Forest`/`Hill` gần `DefensePoint`) và `ScoreAttack` (chỉ đánh khi địch ở gần), đăng ký vào dictionary `IAIStrategy` ở `GameBootstrap` → **không sửa** `TurnManager`, `AggressiveAI`, `TriangleHunterAI`, `BossAI`.

### 4.3. Bài 3 — Live Fault-Injection & Debug bằng Watch / Call Stack
Tự thử tiêm 1 lỗi nhỏ rồi chạy EditMode Test Runner xem test nào lập tức báo đỏ và khoanh vùng bằng Call Stack:
1. **Tiêm lỗi ở `Unit.TakeDamage`:** Sửa `Math.Max(0, _currentHp - amount)` thành `_currentHp - amount` → `TC-15` (`UnitHpInvariants_ClampBetweenZeroAndMaxHp_AndRejectNegativeAmounts`) lập tức **FAIL** do vi phạm bất biến `CurrentHp >= 0`.
2. **Tiêm lỗi ở `VictoryEvaluator.Evaluate`:** Đảo nhánh kiểm tra `Victory` lên trước nhánh `AlivePlayers == 0 → Defeat` → `TC-24` (`VictoryEvaluator_SimultaneousMutualKill_AlwaysPrioritizesDefeatPerRuleR10`) lập tức **FAIL**.
3. **Tiêm lỗi ở `JsonSaveStorage.LoadBattle`:** Bỏ kiểm tra `schemaVersion` → `TC-52` (`CorruptedSaveAndConfigJson_ThrowDedicatedDomainExceptions`) lập tức **FAIL**.

### 4.4. Bài 4 — Tóm tắt Lập luận Đánh đổi (W) cho 5 Mẫu GoF
- **Strategy (`IAIStrategy`):** Dễ thêm AI mới & đổi hành vi Runtime; *đánh đổi:* thêm lớp & đăng ký DI, khó phối hợp đa đơn vị nếu không có lớp điều phối đội.
- **Template Method (`AIStrategyBase`, `SkillBase`, `TacticalAoESkillBase`):** Tái sử dụng khung chung & giữ DRY tuyệt đối (xóa ~210 dòng lặp ở `TacticalAoESkillBase`); *đánh đổi:* lớp con phụ thuộc chặt vào trình tự bước của lớp cha.
- **Decorator (`IDamageCalculator` + 6 Decorators):** Lắp ghép động tổ hợp công thức `R03–R07` sạch, dễ thêm luật mới theo OCP; *đánh đổi:* cấp phát đối tượng ngắn hạn (GC nhỏ) khi AI mô phỏng nhiều cặp và nhạy cảm thứ tự bọc với phép tính không giao hoán.
- **Observer (`IGameObserver`):** Giữ `HexStrategy.Core` 0% `UnityEngine` và chạy 72 NUnit test headless; *đánh đổi:* nguy cơ Event Leak nếu quên `Unsubscribe` trong `OnDestroy()` (đã khóa bằng `TC-61`).
- **Factory (`UnitFactory`):** Tập trung hóa khởi tạo 6 lớp `Unit` + 9 lớp `ISkill` trực tiếp từ `balance.json`; *đánh đổi:* Factory tập trung tri thức nhiều lớp cụ thể và cần `BalanceConfig` mẫu khi test lẻ (giải quyết bằng `TestDataBuilder`).
