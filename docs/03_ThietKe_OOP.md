# BƯỚC 3: THIẾT KẾ HƯỚNG ĐỐI TƯỢNG, UML, DESIGN PATTERN & SCHEMA DỮ LIỆU (`IronHex: Tactical Siege`)

> **Dự án:** `IronHex: Tactical Siege` (`HexStrategy_Nhom21_v2026`)
> **Học phần:** Bài tập lớn Lập trình hướng đối tượng (MI4090 – ĐHBK Hà Nội), nhóm 01 sinh viên
> **Tài liệu nguồn đối chiếu:** `GEMINI.md`, `docs/01_KhaoSat_GDD.md`, `docs/02_PhanTich.md`
> **Hồ sơ thiết kế đi kèm:**
> - Sơ đồ Lớp UML: `docs/uml/class_diagram.puml`
> - Sơ đồ Tuần tự hành động theo lượt: `docs/uml/sequence_turn_action.puml`
> - Sơ đồ Máy trạng thái trận đấu & đơn vị: `docs/uml/state_machine.puml`
> - Cấu hình cân bằng & 7 màn chơi thực tế: `Assets/StreamingAssets/config/balance.json`, `Assets/StreamingAssets/levels/level_01.json` .. `level_07.json`

---

## Phần 1 — Kiến trúc Phân tầng (3 Tầng) & Đồ thị DIP/DI

### 1.1. Kiến trúc 3 Tầng Assembly Definitions (`.asmdef`)

Dự án áp dụng **Clean / Layered Architecture 3 tầng** được cưỡng chế trực tiếp ở mức trình biên dịch C# thông qua 3 tệp Unity Assembly Definition (`.asmdef`):

1. **Tầng Lõi Miền — `HexStrategy.Core` (`Assets/Scripts/Core/HexStrategy.Core.asmdef`):**
   - Thiết lập `"noEngineReferences": true`, `"references": []`.
   - **Thuần C# 100%:** Tuyệt đối **0** `using UnityEngine`, **0** `using UnityEditor`, **0** `System.IO`, **0** thư viện giải mã JSON và **0** API Audio.
   - Chứa toàn bộ thực thể miền (`Entities/`), luật chơi & dịch vụ chiến thuật (`Rules/`), chiến thuật AI (`AI/`), các mẫu thiết kế GoF (`Patterns/`), hợp đồng giao tiếp theo DIP (`Interfaces/`), và cây ngoại lệ nghiệp vụ (`Exceptions/`).
   - Cho phép chạy toàn bộ bộ kiểm thử đơn vị và tích hợp NUnit EditMode hoàn toàn *headless*, tốc độ dưới 1 giây mà không cần dựng Unity Scene.

2. **Tầng Dữ liệu & Lưu trữ — `HexStrategy.Data` (`Assets/Scripts/Data/HexStrategy.Data.asmdef`):**
   - Chỉ tham chiếu một chiều tới `HexStrategy.Core`.
   - Triển khai các interface đọc/ghi do `Core` định nghĩa (`IBalanceRepository`, `ILevelRepository`, `ISaveStorage`, `IRandomProvider`).
   - Đảm nhiệm đọc cấu hình cân bằng & 7 màn chơi từ `Application.streamingAssetsPath`, lưu/nạp tiến độ trận (`save_slot_1.json`) & BXH (`highscores.json`) tại `Application.persistentDataPath`, kiểm chứng toàn vẹn dữ liệu và ném `InvalidLevelDataException` hoặc `SaveCorruptedException` khi dữ liệu lỗi.

3. **Tầng Trình diễn & Lắp ráp — `HexStrategy.App` (`Assets/Scripts/App/HexStrategy.App.asmdef`):**
   - Tham chiếu `HexStrategy.Core` và `HexStrategy.Data`.
   - Chứa **Composition Root** (`Bootstrap/GameBootstrap.cs`) lắp ráp toàn bộ đồ thị phụ thuộc bằng **Constructor Injection**, cùng các `MonoBehaviour` đóng vai trò **Thin Adapter**: nhận thao tác chuột/phím (`Input/UnityInputAdapter`), hiển thị bàn cờ & HUD (`View/BattleView`, `View/HudView`), và phát âm thanh (`Audio/AudioController`).
   - **Tuyệt đối 0 luật chơi trong `Update()`:** `Update()` chỉ đọc thao tác người dùng chuyển thành `BattleCommand` và phát hoạt ảnh nội suy Sprite; mọi xác thực di chuyển, công thức sát thương, điều kiện thắng/thua và AI đều thực thi trong `HexStrategy.Core`.

### 1.2. Đồ thị Phụ thuộc Đảo ngược (DIP) & Constructor Injection

```mermaid
flowchart TB
    subgraph APP ["Tầng 3: HexStrategy.App (Unity MonoBehaviour — Thin Adapters)"]
        BOOT["GameBootstrap<br/>(Composition Root — Constructor DI)"]
        CTRL["BattleController"]
        INP["UnityInputAdapter"]
        VIEW["BattleView / HudView"]
        AUD["AudioController"]
    end

    subgraph DATA ["Tầng 2: HexStrategy.Data (JSON I/O & Persistence)"]
        BAL["JsonBalanceLoader"]
        LVL["JsonLevelLoader"]
        SAV["JsonSaveStorage"]
        RND["SystemRandomProvider"]
    end

    subgraph CORE ["Tầng 1: HexStrategy.Core (Pure C# — noEngineReferences: true)"]
        subgraph IFACES ["Core/Interfaces (Hợp đồng DIP / ISP)"]
            I_INP["«interface» IInputProvider"]
            I_SAV["«interface» ISaveStorage"]
            I_OBS["«interface» IGameObserver"]
            I_RND["«interface» IRandomProvider"]
            I_PATH["«interface» IPathfinder"]
            I_BAL["«interface» IBalanceRepository"]
            I_LVL["«interface» ILevelRepository"]
        end

        subgraph DOMAIN ["Core/Entities, Rules, AI, Patterns"]
            TURN["TurnManager"]
            RULE["RuleEngine + IDamageCalculator"]
            PATH["Pathfinder"]
            AI["IAIStrategy (3 AI)"]
            SESS["BattleSession / HexGrid / Unit"]
            FAC["IUnitFactory / UnitFactory"]
            HS["HighScoreService"]
        end
    end

    %% Realization (DIP: Tầng ngoài phụ thuộc vào Interface của Core)
    INP -.->|implements| I_INP
    VIEW -.->|implements| I_OBS
    AUD -.->|implements| I_OBS
    BAL -.->|implements| I_BAL
    LVL -.->|implements| I_LVL
    SAV -.->|implements| I_SAV
    RND -.->|implements| I_RND
    PATH -.->|implements| I_PATH

    %% Core sử dụng Interface của chính nó
    TURN --> I_OBS
    TURN --> I_PATH
    TURN --> AI
    TURN --> RULE
    TURN --> SESS
    HS --> I_SAV

    %% Composition Root lắp ráp toàn bộ bằng Constructor Injection
    BOOT -.->|injects| CTRL
    BOOT -.->|injects| TURN
    BOOT -.->|creates| SAV
    BOOT -.->|creates| LVL
    BOOT -.->|creates| BAL
    CTRL --> I_INP
    CTRL --> TURN
    CTRL --> I_SAV
```

### 1.3. Danh mục Interface Gọn theo ISP & Tiêm Phụ thuộc (Constructor Injection)

Thay vì gộp một interface khổng lồ (`IGameSystem`), các ranh giới giao tiếp được tách nhỏ theo **Interface Segregation Principle (ISP)** để mỗi bên triển khai chỉ nhận đúng hợp đồng mình cần:

| Interface (`Core`) | Nhóm vai trò (ISP) | Phương thức cốt lõi | Tầng triển khai Production | Bản giả lập Test (`Fakes/`) |
| :--- | :--- | :--- | :--- | :--- |
| **`IInputProvider`** | Đọc lệnh người chơi | `PollNextCommand()`, `HasPendingCommand()` | `UnityInputAdapter` (`App`) | `FakeInputProvider` |
| **`ISaveStorage`** | Lưu / nạp trận & BXH | `SaveBattle()`, `LoadBattle()`, `HasSavedBattle()`, `SaveHighScores()`, `LoadHighScores()` | `JsonSaveStorage` (`Data`) | `FakeSaveStorage` |
| **`IGameObserver`** | Lắng nghe sự kiện trận | `OnUnitMoved()`, `OnUnitDamaged()`, `OnSkillUsed()`, `OnUnitDefeated()`, `OnBossPhaseChanged()`, `OnTurnChanged()`, `OnBattleEnded()` | `BattleView`, `HudView`, `AudioController` (`App`) | `FakeGameObserver` |
| **`IRandomProvider`** | Nguồn ngẫu nhiên tất định | `NextInt(min, max)`, `NextDouble()` | `SystemRandomProvider` (`Data`) | `FakeRandomProvider` |
| **`IPathfinder`** | Tìm đường trên HexGrid | `GetReachableTiles()`, `FindShortestPath()` | `Pathfinder` (`Core`) | Dùng trực tiếp `Pathfinder` hoặc Stub |
| **`IAIStrategy`** | Quyết định hành động AI | `DecideAction(session, actingUnit)` | `AggressiveAI`, `TriangleHunterAI`, `BossAI` (`Core`) | `FakeAIStrategy` |
| **`ISkill`** | Thực thi kỹ năng chủ động | `CanExecute()`, `PreviewEffect()`, `Execute()`, `TickCooldown()`, `RestoreCooldown()` | `PushSkill`, `GuardSkill`, `HealSkill` (`Core`) | Stub `ISkill` |
| **`IDamageCalculator`** | Chuỗi tính sát thương động | `Evaluate(DamageRequest)` | `BaseDamageCalculator` + 5 Decorator (`Core`) | Kiểm thử từng Decorator độc lập |
| **`IUnitFactory`** | Khởi tạo thực thể `Unit` | `CreateUnit(...)`, `RestoreUnit(UnitSnapshot)` | `UnitFactory` (`Core`) | Dùng trực tiếp với `BalanceConfig` mẫu |
| **`IBalanceRepository`** | Nạp cấu hình cân bằng | `LoadBalanceConfig()` | `JsonBalanceLoader` (`Data`) | `InMemoryBalanceRepository` |
| **`ILevelRepository`** | Nạp danh sách 7 màn chơi | `LoadLevel(id)`, `LoadAllLevels()` | `JsonLevelLoader` (`Data`) | `InMemoryLevelRepository` |

**Luồng lắp ráp tại Composition Root (`GameBootstrap`):**
1. Khởi tạo tầng `Data`: `JsonBalanceLoader(Application.streamingAssetsPath)`, `JsonLevelLoader(Application.streamingAssetsPath)`, `JsonSaveStorage(Application.persistentDataPath)`, `SystemRandomProvider()`.
2. Nạp `BalanceConfig`, khởi tạo dịch vụ tầng `Core`: `RuleEngine(balance)`, `Pathfinder()`, `MoveValidator(pathfinder)`, `VictoryEvaluator()`, `ScoreCalculator(balance)`, `UnitFactory(balance, ruleEngine)`, `HighScoreService(saveStorage)`, và từ điển `IReadOnlyDictionary<AIType, IAIStrategy>`.
3. Khởi tạo `BattleSession` (từ `LevelDefinition` + đội hình đã kiểm chứng hoặc từ `BattleSnapshot`), khởi tạo `TurnManager(...)` qua Constructor Injection.
4. Đăng ký các `IGameObserver` (`BattleView`, `HudView`, `AudioController`) vào `TurnManager.Subscribe(...)` và tiêm `IInputProvider`, `TurnManager`, `ISaveStorage` vào `BattleController`. Hủy đăng ký tường minh trong `OnDestroy()` để bảo đảm **0 rò rỉ Event**.

### 1.4. Phản biện Đánh đổi Kiến trúc (W — Trade-off Analysis)

| Lựa chọn phản mẫu (Anti-pattern) | Hệ quả kỹ thuật nếu vi phạm trong `IronHex: Tactical Siege` | Chi phí / Đánh đổi khi dùng 3 tầng + Constructor DI |
| :--- | :--- | :--- |
| **1. Nhét luật chơi vào `MonoBehaviour.Update()`** | (a) Không thể chạy NUnit EditMode Test nếu không dựng Scene Unity, biến kiểm thử thành thao tác tay tốn thời gian và dễ bỏ sót trường hợp biên `R04`/`R10`; (b) Luật chiến thuật theo lượt bị gắn chặt vào tốc độ khung hình (`deltaTime`), gây lỗi nhảy pha hoặc bỏ qua phản công khi FPS sụt giảm; (c) Thay đổi giao diện/animation dễ làm gãy công thức sát thương hoặc điều kiện thắng. | Phải viết thêm lớp Adapter mỏng (`BattleController`, `UnityInputAdapter`, `BattleView`) và trung chuyển sự kiện qua `IGameObserver`, tăng số lượng tệp mã nguồn ở tầng `App` ban đầu (~15–20% mã kết nối). |
| **2. Dùng Singleton toàn cục (`GameManager.Instance`) cho Core** | (a) Trạng thái `static` tồn tại xuyên suốt giữa các ca kiểm thử NUnit gây nhiễm bẩn chéo (*test pollution*), đặc biệt nguy hiểm khi test `BossUnit` chuyển pha, `Cooldown` và `HighScore`; (b) Che giấu đồ thị phụ thuộc (Hidden Dependencies), khiến `RuleEngine` hoặc `TurnManager` không rõ mình đang gọi ngầm dịch vụ nào; (c) Không thể tạo đồng thời 2 phiên `BattleSession` song song (ví dụ một phiên thật và một phiên mô phỏng AI/test tích hợp). | Chuỗi tham số constructor tại `GameBootstrap` dài hơn và phải quản lý tường minh vòng đời đối tượng khi chuyển Scene (`Scene_MainMenu` → `Scene_SquadPrep` → `Scene_Battle`). Đánh đổi này hoàn toàn xứng đáng vì kiểm soát được 100% tính tái lập (*determinism*) và độ tin cậy của hệ thống. |

---

## Phần 2 — Sơ đồ Lớp UML ($\ge 15$ Lớp Thực chất) & 6 Quan hệ UML

> **Sơ đồ đầy đủ:** Xem tệp PlantUML `docs/uml/class_diagram.puml`. Sơ đồ và bảng từ điển dưới đây khớp 100% về tên lớp, namespace, visibility (`+` public, `-` private, `#` protected), `static`, thuộc tính, phương thức và cả 6 quan hệ UML.

### 2.1. Danh mục Chi tiết các Lớp, Abstract, Interface, Value Object & Enum

> Theo **Khóa 1 Checklist MI4090**, chỉ tính các lớp có hành vi nghiệp vụ & bất biến miền thực chất (loại bỏ DTO chỉ có `get/set` và Enum $\le 2$ giá trị như `Faction`, `BuffType`). Dự án đạt **34 lớp thực chất trong `Core`** (và **44 lớp thực chất** trên toàn hệ thống 3 tầng), vượt xa định mức $\ge 15$.

#### a) Nhóm Value Objects & Enum giàu nghĩa (`HexStrategy.Core.Entities`)

| Tên kiểu | Loại | Trường (`-` private / `+ static`) | Phương thức chính (`+`) | Bất biến miền (`Invariants`) |
| :--- | :--- | :--- | :--- | :--- |
| **`HexCoord`** | `readonly struct` | `+ static Directions : IReadOnlyList<HexCoord>`<br/>`- _q : int`, `- _r : int` | `+ DistanceTo(other)`, `+ Add(offset)`, `+ Subtract(other)`, `+ GetNeighbors()`, `+ static FromOddR(col, row)` | $Q + R + S == 0$ (với `S => -_q - _r`); bất biến hoàn toàn. |
| **`CombatPreview`** | `readonly struct` | `- _expectedDamage : int`, `- _expectedCounterDamage : int`, `- _triangleRelation : TriangleRelation`, `- _isFlanking : bool`, `- _hasHillAttackBonus : bool`, `- _willTriggerCounter : bool`, `- _isLethal : bool` | `+ NetDamageTrade() : int` | `_expectedDamage >= 1`; `_expectedCounterDamage >= 0`; nếu `!_willTriggerCounter` thì `_expectedCounterDamage == 0`. |
| **`SkillPreview`** | `readonly struct` | `- _skillType : SkillType`, `- _estimatedDamage : int`, `- _estimatedHeal : int`, `- _causesCollision : bool`, `- _displacesFromDefensePoint : bool`, `- _displacesFromDefensiveTerrain : bool`, `- _grantedDamageReduction : float` | Property chỉ đọc toàn bộ thông số chiến thuật | `_estimatedDamage >= 0`, `_estimatedHeal >= 0`, `0 <= _grantedDamageReduction < 1`. |
| **`AIAction`** | `readonly struct` | `- _actionType : AIActionType`, `- _moveDestination : HexCoord`, `- _movePath : IReadOnlyList<HexCoord>`, `- _skillId : string`, `- _targetCoord : HexCoord?`, `- _evaluationScore : float` | `+ static CreateWait(...)`, `+ static CreateAttack(...)`, `+ static CreateSkill(...)` | `Attack`/`UseSkill` bắt buộc có `_targetCoord != null`; `UseSkill` bắt buộc có `_skillId` không rỗng. |
| **`ScoreBreakdown`** | `readonly struct` | `- _baseClearScore`, `- _killScore`, `- _survivalScore`, `- _parTurnScore`, `- _flankScore`, `- _collisionScore` (`int`) | `+ TotalScore : int` | Mọi hạng mục điểm $\ge 0$; `TotalScore == 0` khi `Defeat`. |
| **`HighScoreEntry`** | `sealed class` | `- _playerName : string`, `- _levelId : string`, `- _score : int`, `- _turnsUsed : int`, `- _survivingUnits : int`, `- _achievedAtUtc : DateTime` | `+ CompareTo(other : HighScoreEntry) : int` | `_playerName` không rỗng, `_score >= 0`, `_turnsUsed >= 1`, `_survivingUnits >= 0`. |

**Enum giàu nghĩa ($\ge 3$ giá trị):** `UnitClass` (`Sword`, `Axe`, `Lance`, `Archer`, `Shield`, `Boss` — **0 Berserker**), `WeaponType` (`Sword`, `Axe`, `Lance`, `Bow`, `Shield`, `BossHeavy`), `TerrainType` (`Plain`, `Forest`, `Hill`, `Obstacle`), `TurnPhase` (`SquadPrep`, `PlayerPhase`, `EnemyPhase`, `Victory`, `Defeat`), `ObjectiveType` (`Elimination`, `Defense`, `BossKill`), `AIType` (`Aggressive`, `TriangleHunter`, `Boss`), `SkillType` (`Push`, `Guard`, `Heal`), `TriangleRelation` (`Advantage`, `Neutral`, `Disadvantage`), `AIActionType` (`Wait`, `Attack`, `UseSkill`), `BattleOutcome` (`Ongoing`, `Victory`, `Defeat`).

#### b) Nhóm Thực thể Miền (`HexStrategy.Core.Entities`)

| STT | Tên lớp | Loại | Trường (`-` / `#`) | Phương thức chính (`+` / `#`) | Bất biến miền |
| :---: | :--- | :--- | :--- | :--- | :--- |
| 1 | **`Unit`** | `abstract class` | `- _id`, `- _faction`, `- _unitClass`, `- _weaponType`, `- _position`, `- _maxHp`, `- _currentHp`, `- _atk`, `- _def`, `- _movePoints`, `- _remainingMovePoints`, `- _minRange`, `- _maxRange`, `- _hasMoved`, `- _hasActed`, `- _skills : List<ISkill>`, `- _activeBuffs : List<StatusBuff>` | `+ virtual TakeDamage(int)`, `+ Heal(int)`, `+ MoveTo(HexCoord, int)`, `+ ForceDisplaceTo(HexCoord)`, `+ virtual GetEffectiveMaxRange(TerrainType)`, `+ virtual CanMeleeCounter`, `+ virtual IsEnragedPhase`, `+ ApplyBuff(StatusBuff)`, `+ GetTotalDamageReduction()`, `+ TickTurnStart()`, `+ MarkActed()` | `0 <= _currentHp <= _maxHp`, `_movePoints >= 0`, `0 <= _remainingMovePoints <= _movePoints`; phơi bày `Skills` & `ActiveBuffs` dạng `IReadOnlyList<T>`. |
| 2–5 | **`SwordUnit`**, **`AxeUnit`**, **`LanceUnit`**, **`ShieldUnit`** | `sealed class : Unit` | Kế thừa từ `Unit`, định danh `UnitClass` & `WeaponType` tương ứng | Thừa kế hành vi cận chiến chuẩn (`CanMeleeCounter => true`), nạp chỉ số hoàn toàn từ `BalanceConfig` qua `UnitFactory` | Thỏa LSP 100%, không cần downcast. |
| 6 | **`ArcherUnit`** | `sealed class : Unit` | `- _hillRangeBonus : int` | `+ override CanMeleeCounter => false`, `+ override GetEffectiveMaxRange(TerrainType)` (`+1` trên `Hill`) | `_minRange >= 2`, `_hillRangeBonus >= 0`, `CanMeleeCounter == false`. |
| 7 | **`BossUnit`** | `sealed class : Unit` | `- _isEnragedPhase : bool`, `- _enrageThreshold : float` | `+ override IsEnragedPhase`, `+ override TakeDamage(int)` (bật `_isEnragedPhase = true` khi `CurrentHp > 0 && CurrentHp * 2 <= MaxHp`), `+ RestoreEnragedState(bool)` | Chuyển pha 1 chiều tại ngưỡng nguyên `CurrentHp * 2 <= MaxHp`. |
| 8 | **`StatusBuff`** | `sealed class` | `- _buffType`, `- _damageReduction : float`, `- _remainingRounds : int` | `+ TickRound()`, `+ IsExpired : bool` | `_remainingRounds >= 0`, `0 <= _damageReduction < 1`. |
| 9 | **`SkillBase`** | `abstract class : ISkill` | `- _skillId`, `- _skillType`, `- _maxCooldown`, `- _currentCooldown`, `- _minRange`, `- _maxRange` | `# TriggerCooldown()`, `+ virtual CanExecute(...)`, `+ abstract PreviewEffect(...)`, `+ abstract Execute(...)`, `+ TickCooldown()`, `+ RestoreCooldown(int)` | `0 <= _currentCooldown <= _maxCooldown`. |
| 10–12 | **`PushSkill`**, **`GuardSkill`**, **`HealSkill`** | `sealed class : SkillBase` | Tham số đọc từ `BalanceConfig` (`_damageMultiplier`, `_collisionDamage` / `_damageReduction`, `_durationRounds` / `_healAmount`); riêng `PushSkill` có `- _ruleEngine` | Override `CanExecute`, `PreviewEffect`, `Execute` với 3 cơ chế tách biệt hoàn toàn (`R07`) | Mọi tham số dương và hợp lệ theo config; không `override` rỗng. |
| 13 | **`HexTile`** | `sealed class` | `- _coord`, `- _terrainType`, `- _moveCost`, `- _defenseBonus`, `- _attackMultiplier`, `- _isPassable`, `- _triggersCollision`, `- _isDefensePoint`, `- _occupant : Unit` | `+ CanPassThrough(Faction)`, `+ CanStopOn()`, `+ PlaceUnit(Unit)`, `+ RemoveUnit()` | Không cho phép đặt `Unit` lên `Obstacle` hoặc đè lên `_occupant != null`. |
| 14 | **`HexGrid`** | `sealed class` | `- _width`, `- _height`, `- _tiles : Dictionary<HexCoord, HexTile>`, `- _defensePoint : HexCoord?` | `+ IsInBounds(HexCoord)`, `+ GetTile(HexCoord)`, `+ GetNeighborTiles(HexCoord)`, `+ MoveUnit(Unit, HexCoord)`, `+ IsFlanking(...)`, `+ GetPushDestination(...)` | `_width > 0`, `_height > 0`; phơi bày `Tiles` dạng `IReadOnlyDictionary<HexCoord, HexTile>`. |
| 15 | **`BattleMetrics`** | `sealed class` | `- _enemyKills`, `- _flankCount`, `- _collisionCount` (`int`) | `+ RecordKill()`, `+ RecordFlank()`, `+ RecordCollision()`, `+ Restore(...)` | Mọi bộ đếm $\ge 0$. |
| 16 | **`BattleSession`** | `sealed class` | `- _levelId`, `- _grid`, `- _units : List<Unit>`, `- _metrics`, `- _currentRound`, `- _currentPhase`, `- _objectiveType` | `+ RegisterUnit(Unit)`, `+ GetAliveUnits(Faction)`, `+ GetUnitById(string)`, `+ RemoveDefeatedFromGrid()`, `+ SetPhase(TurnPhase)`, `+ AdvanceRound()`, `+ CreateSnapshot(...)` | `_currentRound >= 1`; phơi bày `Units` dạng `IReadOnlyList<Unit>`. |

#### c) Nhóm Pattern, AI, Dịch vụ Miền, Ngoại lệ & Adapter 2 Tầng ngoài

- **Patterns (`Core/Patterns/` — 8 lớp):** `BaseDamageCalculator`, `DamageCalculatorDecorator` (`abstract`), `TriangleModifierDecorator`, `TerrainModifierDecorator`, `FlankingModifierDecorator`, `GuardShieldDecorator`, `CounterAttackDecorator`, `UnitFactory`.
- **AI Strategies (`Core/AI/` — 4 lớp):** `AIStrategyBase` (`abstract`), `AggressiveAI`, `TriangleHunterAI`, `BossAI`.
- **Domain Services (`Core/Rules/` — 8 lớp):** `RuleEngine`, `Pathfinder`, `MoveValidator`, `SquadSetupValidator`, `VictoryEvaluator`, `ScoreCalculator`, `HighScoreService`, `TurnManager`.
- **Exceptions (`Core/Exceptions/` — 4 lớp):** `GameException` (`abstract`), `InvalidMoveException`, `InvalidLevelDataException`, `SaveCorruptedException`.
- **Data Adapters (`HexStrategy.Data/` — 4 lớp):** `JsonBalanceLoader`, `JsonLevelLoader`, `JsonSaveStorage`, `SystemRandomProvider`.
- **App Adapters (`HexStrategy.App/` — 6 lớp):** `GameBootstrap`, `BattleController`, `UnityInputAdapter`, `BattleView`, `HudView`, `AudioController`.

### 2.2. Giải thích Ngữ nghĩa Vòng đời của Đủ 6 Quan hệ UML

| STT | Quan hệ UML | Ký hiệu PlantUML | Ngữ nghĩa vòng đời chuẩn OOP | Áp dụng chính xác trong `IronHex: Tactical Siege` |
| :---: | :--- | :---: | :--- | :--- |
| 1 | **Inheritance** (Kế thừa lớp) | `<\|--` | Quan hệ `is-a` tái sử dụng trạng thái, bất biến & khung thực thi từ lớp cha trừu tượng; lớp con thỏa LSP. | `Unit <\|-- {SwordUnit, AxeUnit, LanceUnit, ArcherUnit, ShieldUnit, BossUnit}`; `SkillBase <\|-- {PushSkill, GuardSkill, HealSkill}`; `AIStrategyBase <\|-- {AggressiveAI, TriangleHunterAI, BossAI}`; `DamageCalculatorDecorator <\|-- 5 Concrete Decorators`; `GameException <\|-- {InvalidMoveException, InvalidLevelDataException, SaveCorruptedException}`. |
| 2 | **Realization** (Hiện thực hóa Interface) | `<\|..` | Lớp cam kết thực thi trọn vẹn hợp đồng hành vi mà không chia sẻ trạng thái cài đặt; cốt lõi của DIP. | `ISkill <\|.. SkillBase`; `IAIStrategy <\|.. AIStrategyBase`; `IPathfinder <\|.. Pathfinder`; `IDamageCalculator <\|.. BaseDamageCalculator, DamageCalculatorDecorator`; `IUnitFactory <\|.. UnitFactory`; `ISaveStorage <\|.. JsonSaveStorage`; `ILevelRepository <\|.. JsonLevelLoader`; `IBalanceRepository <\|.. JsonBalanceLoader`; `IInputProvider <\|.. UnityInputAdapter`; `IGameObserver <\|.. {BattleView, HudView, AudioController}`. |
| 3 | **Composition** (Hợp thành — Sở hữu chặt) | `*--` | Lớp toàn thể **tự khởi tạo nội bộ (`new`)** đối tượng thành phần và quản lý toàn bộ vòng đời; khi cha bị hủy, con bắt buộc hủy theo và không được chia sẻ ra ngoài. | `HexGrid *-- "35..88" HexTile` (`HexGrid` tự tạo mọi `HexTile` trong constructor); `BattleSession *-- "1" HexGrid` và `BattleSession *-- "1" BattleMetrics` (tạo mới gắn với 1 phiên trận); `Unit *-- "0..*" StatusBuff` (gắn, tick và xóa nội bộ trong `Unit`). |
| 4 | **Aggregation** (Tập hợp — Sở hữu lỏng) | `o--` | Đối tượng thành phần được **tạo từ bên ngoài và truyền vào** qua Constructor/Method Injection; khi lớp chứa bị hủy (vd: `Restart Level`), thành phần vẫn có thể tồn tại độc lập. | `TurnManager o-- "0..*" IGameObserver` (`BattleView`, `HudView`, `AudioController` sống theo Unity Scene, đăng ký/hủy qua `Subscribe`/`Unsubscribe`); `TurnManager o-- "3" IAIStrategy` (tiêm từ `GameBootstrap`, tái sử dụng qua nhiều màn); `BattleSession o-- "1..*" Unit` & `Unit o-- "1..2" ISkill` (do `UnitFactory` tạo ngoài rồi truyền vào); `DamageCalculatorDecorator o-- "1" IDamageCalculator` (bọc đối tượng truyền từ ngoài vào). |
| 5 | **Association** (Liên kết trường) | `-->` | Lớp giữ tham chiếu dạng `private` field tới đối tượng khác để cộng tác lâu dài, **không sở hữu vòng đời**. | `HexTile --> "0..1" Unit : _occupant` (`HexTile` chỉ trỏ tới đơn vị đang đứng trên ô, khi đơn vị rời đi hoặc chết thì gán `null`); `TurnManager --> BattleSession / RuleEngine / MoveValidator / IPathfinder / VictoryEvaluator / ScoreCalculator`; `HighScoreService --> ISaveStorage`; `BattleController --> IInputProvider / TurnManager`. |
| 6 | **Dependency** (Phụ thuộc tạm thời) | `..>` | Lớp chỉ sử dụng tạm đối tượng khác trong phạm vi thân phương thức (tham số, biến cục bộ, giá trị trả về hoặc ném ngoại lệ), không lưu thành field. | `RuleEngine ..> CombatPreview` (`<<creates>>`); `ISkill ..> SkillPreview`; `IAIStrategy ..> AIAction`; `ScoreCalculator ..> ScoreBreakdown`; `UnitFactory ..> Unit / ISkill`; `MoveValidator ..> InvalidMoveException` (`<<throws>>`); `JsonLevelLoader ..> InvalidLevelDataException`; `JsonSaveStorage ..> SaveCorruptedException`; `GameBootstrap ..> TurnManager / BattleController` (`<<wires DI>>`). |

### 2.3. Phân tích Đánh đổi chọn `abstract class` vs `interface` (W)

- **Khi nào chọn `abstract class` (`Unit`, `SkillBase`, `AIStrategyBase`, `DamageCalculatorDecorator`, `GameException`):**
  - Khi các lớp con chia sẻ **trạng thái nội bộ (`private` fields) + bất biến miền chung + khung thuật toán chung (Template Method)**.
  - Ví dụ: Mọi binh chủng đều phải bảo vệ bất biến `0 <= _currentHp <= _maxHp`, `_remainingMovePoints >= 0`, `TickTurnStart()` và danh sách `_activeBuffs`. Nếu dùng `interface IUnit`, cả 6 lớp (`SwordUnit`..`BossUnit`) sẽ phải lặp lại hàng trăm dòng kiểm tra bất biến (vi phạm DRY và dễ phát sinh sai lệch).
  - Tuy nhiên, C# chỉ hỗ trợ **đơn kế thừa lớp** — nếu chỉ có `abstract class` mà không tách hợp đồng `interface`, sẽ khó tạo Mock/Fake nhẹ trong kiểm thử hoặc kết hợp đa vai trò.
- **Khi nào chọn `interface` (`IInputProvider`, `ISaveStorage`, `IGameObserver`, `IRandomProvider`, `IPathfinder`, `IAIStrategy`, `ISkill`, `IDamageCalculator`):**
  - Khi định nghĩa **ranh giới vượt tầng (Cross-Assembly DIP)** hoặc **hợp đồng khả năng thuần túy** không chia sẻ trường dữ liệu.
  - Ví dụ: `BattleView` và `AudioController` ở tầng `App` bắt buộc đã kế thừa `UnityEngine.MonoBehaviour`, nên chúng **chỉ có thể** hiện thực `IGameObserver` qua `interface`.
- **Chiến lược lai (`Interface` + `Abstract Base`):** Đối với `ISkill` + `SkillBase`, `IAIStrategy` + `AIStrategyBase`, và `IDamageCalculator` + `DamageCalculatorDecorator`, hệ thống khai báo `interface` cho phía gọi (*client* như `TurnManager`, `Unit`, `RuleEngine` phụ thuộc vào hợp đồng tối giản) đồng thời cung cấp lớp `abstract` tái sử dụng mã chung cho các hiện thực chuẩn. Đánh đổi là tăng thêm 1 lớp trừu tượng trung gian, nhưng đổi lại giữ được cả DRY lẫn tính linh hoạt tuyệt đối khi mở rộng OCP và viết Unit Test.

### 2.4. Bảo vệ Bất biến Miền & Đóng gói Nghiêm ngặt

- **Mọi trường dữ liệu đều `private`** (`_camelCase`), chỉ thay đổi qua phương thức nghiệp vụ có kiểm tra điều kiện tiên quyết:
  - `Unit.TakeDamage(int amount)`: từ chối `amount < 0`, luôn kẹp `_currentHp = Math.Max(0, _currentHp - amount)` ⇒ luôn giữ `0 <= CurrentHp <= MaxHp`.
  - `Unit.Heal(int amount)`: từ chối `amount < 0`, luôn kẹp `_currentHp = Math.Min(_maxHp, _currentHp + amount)` ⇒ không bao giờ vượt `MaxHp`.
  - `Unit.MoveTo(HexCoord dest, int moveCost)`: yêu cầu `moveCost >= 0 && moveCost <= _remainingMovePoints` ⇒ luôn giữ `RemainingMovePoints >= 0` và `MovePoints >= 0`.
  - `SkillBase.TickCooldown()` / `RestoreCooldown(int)`: luôn bảo vệ `0 <= _currentCooldown <= _maxCooldown` (`Cooldown >= 0`).
  - `StatusBuff.TickRound()`: luôn kẹp `_remainingRounds = Math.Max(0, _remainingRounds - 1)`.
- **Không lộ collection khả biến:** Mọi danh sách nội bộ (`_units`, `_skills`, `_activeBuffs`, `_tiles`) đều trả về dạng chỉ đọc `IReadOnlyList<T>` hoặc `IReadOnlyDictionary<HexCoord, HexTile>`.
- **0 `is`/`as` downcast & 0 `override` rỗng:** Mọi khác biệt giữa binh chủng (`ArcherUnit` miễn phản công & `+1` tầm trên `Hill`, `BossUnit` đổi pha tại `HP <= 50%`) và kỹ năng (`SkillPreview`) đều xử lý qua đa hình thực thụ (`virtual` / `override` / Interface).

---

## Phần 3 — Sơ đồ Hành vi Động ($\ge 2$ Sơ đồ PlantUML)

### 3.1. Sơ đồ Tuần tự — Một Lượt Hành động Chiến thuật (`docs/uml/sequence_turn_action.puml`)

Sơ đồ mô tả trọn vẹn luồng xử lý một lượt của người chơi đi qua cả 3 tầng kiến trúc (`App` → `Core` → `App` qua `IGameObserver`), bao quát đầy đủ các bước `Input → Validate → Apply → Resolve → Render & Audio`:

1. **Pha Di chuyển (`Move`):**
   - `UnityInputAdapter` (`IInputProvider`) chuyển cú click chuột thành `MoveCommand(unitId, dest)` gửi tới `BattleController` → `TurnManager.ExecutePlayerMove()`.
   - `MoveValidator.ValidateMove()` kiểm tra đúng `PlayerPhase`, đơn vị sống, `!HasMoved`, và `dest` thuộc tập `IPathfinder.GetReachableTiles()`.
   - Nhánh `alt` bất hợp lệ (ô `Obstacle`, đã có quân hoặc vượt `RemainingMovePoints`): ném `InvalidMoveException`, `BattleController` bắt lỗi và báo phản hồi UI mà **không làm biến đổi trạng thái `BattleSession`**.
   - Nhánh hợp lệ: cập nhật `HexGrid.MoveUnit()` + `Unit.MoveTo()`, rồi phát `IGameObserver.OnUnitMoved(unitId, path)` để `BattleView` diễn hoạt di chuyển và `AudioController` phát `sfx_move.wav`.
2. **Pha Tấn công (`Attack` + Tam giác Vũ khí + `Flanking` + Phản công cận chiến):**
   - `MoveValidator.ValidateAttack()` xác thực khoảng cách nằm trong `[MinRange, attacker.GetEffectiveMaxRange(tile.TerrainType)]` (đa hình cho `ArcherUnit` trên `Hill` đạt tầm `2..3`).
   - `RuleEngine.ResolveAttack()` truy vấn `HexGrid.IsFlanking(...)` và lắp chuỗi **Decorator** `IDamageCalculator` (`Base → Triangle → Terrain → Flanking → GuardShield`) để tính `primaryDamage` ($\ge 1$), gọi `target.TakeDamage(primaryDamage)`.
   - Nhánh `opt`: nếu `target` là `BossUnit` lần đầu tụt xuống `CurrentHp * 2 <= MaxHp`, `BossUnit` tự bật `_isEnragedPhase = true` và trả cờ `bossPhaseChanged = true` để thông báo `OnBossPhaseChanged`.
   - Nhánh `opt` **Phản công cận chiến (`R04`)**: chỉ kích hoạt khi đồng thời thỏa `Dist == 1 && target.IsAlive && target.CanMeleeCounter` (do đó `ArcherUnit` bắn tầm $\ge 2$ **không bao giờ bị cận chiến phản công**). Khi phản công, `RuleEngine` bọc thêm `CounterAttackDecorator` (`0.75×`, không tính `Flanking`) và gọi `attacker.TakeDamage(counterDamage)`.
   - `TurnManager` đánh dấu `attacker.MarkActed()`, gọi `BattleSession.RemoveDefeatedFromGrid()`, và phát sự kiện `OnUnitDamaged` / `OnUnitDefeated` tới các `IGameObserver`.
3. **Pha Đánh giá Thắng/Thua (`R10`) & Chuyển pha (`EnemyPhase`):**
   - `VictoryEvaluator.Evaluate(session, isEndOfEnemyPhase: false)` kiểm tra theo đúng thứ tự ưu tiên biên đồng thời (`AlivePlayers == 0 → Defeat` trước khi xét `Victory`).
   - Nếu trận kết thúc: chuyển pha `Victory`/`Defeat`, tính `ScoreBreakdown` và phát `OnBattleEnded`. Nếu trận tiếp diễn và toàn bộ quân phe `Player` đã `HasActed`: tự động chuyển sang `TurnPhase.EnemyPhase` và kích hoạt `ExecuteEnemyPhase()`.

### 3.2. Sơ đồ Máy Trạng thái — Vòng đời Trận đấu, Đơn vị & Chuyển pha `BossAI` (`docs/uml/state_machine.puml`)

Sơ đồ gồm 2 máy trạng thái kết hợp rõ ràng với chuẩn nhãn `Event [Guard] / Action`:

1. **Máy Trạng thái Trận đấu (`Battle Lifecycle`):**
   - Luồng chính: `MainMenu` → `SquadPrep` → `ActiveBattle` (`PlayerPhase` → `EnemyPhase` → `RoundResolution` → `PlayerPhase`) → `Victory` / `Defeat`.
   - **Kiểm soát trạng thái bị vô hiệu & Chặn chuyển trạng thái cấm (Guard Enforcement):**
     - `SquadPrep`: chặn `ConfirmSquad` khi `[Count == 0 || DuplicateSpawn]` → ném `InvalidMoveException`.
     - `EnemyPhase`: chặn mọi `PlayerInput` và `SaveCommand` (`[FORBIDDEN]`) → ném `InvalidMoveException` (bảo đảm snapshot chỉ lưu ở trạng thái nhất quán trong `PlayerPhase`).
     - `Paused`: khóa hoàn toàn `BoardClick` / `Attack` (`[BLOCKED]`), chỉ chấp nhận `Resume`, `Save [PlayerPhase]`, `Restart`, hoặc `MainMenu`.
     - `Victory` / `Defeat` (`<<Terminal>>`): khóa vĩnh viễn mọi lệnh chiến đấu (`AnyBattleCommand [FORBIDDEN]`), chỉ cho phép chuyển cảnh (`NextLevel` / `Replay` / `Retry` / `MainMenu`).
2. **Máy Trạng thái Đơn vị (`Unit Turn State`) & Chuyển pha Thủ lĩnh (`BossPhase`):**
   - Chu trình lượt đơn vị: `Ready` (`!HasMoved, !HasActed`) → `Moved` (`HasMoved, !HasActed`) → `Acted` (`HasActed`) → `Ready` (khi `OwnerPhaseStarted [IsAlive] / TickTurnStart()`).
   - Chặn chuyển cấm: ở `Moved` cấm gọi `Move` lần 2 (`[FORBIDDEN: HasMoved == true]`); ở `Acted` và `Defeated` (`<<Terminal>>`) cấm mọi hành động → ném `InvalidMoveException`.
   - **Chuyển pha `BossUnit` / `BossAI` tại Màn 7:** Chuyển từ `Phase1_Breaker` (`HP > 50%`) sang `Phase2_EnragedFortress` ngay tại sự kiện `TakeDamage [CurrentHp > 0 && CurrentHp * 2 <= MaxHp] / _isEnragedPhase = true; Notify(OnBossPhaseChanged)`. Quá trình chuyển pha được **khóa một chiều (`One-Way Lock`)** để đảm bảo khi Boss bước vào Pha 2 sẽ duy trì trạng thái Cố thủ (`GuardSkill` ưu tiên `+140`, chiếm `Forest`/`Hill`) & Kết liễu (`!CanMeleeCounter` `+35`, săn mục tiêu thấp máu) đến hết trận.

---

## Phần 4 — Thiết kế Design Pattern GoF (4 Mẫu thuộc đủ 3 Nhóm GoF)

Dự án áp dụng **4 mẫu thiết kế GoF chuẩn** trải đều cả **3 nhóm GoF** (*Creational*, *Structural*, *Behavioral*), giải quyết đúng 4 điểm biến thiên cốt lõi của game chiến thuật theo lượt trên lưới lục giác:

---

### 4.1. Strategy Pattern (Nhóm Behavioral) — Chiến thuật AI Chiến đấu

- **Role chuẩn GoF & Lớp tham gia:**
  - `Strategy` (Interface): `IAIStrategy` (`DecideAction(BattleSession, Unit) : AIAction`).
  - `Abstract Strategy` (kết hợp Template Method giữ DRY): `AIStrategyBase` (duyệt tập ứng viên `V_move`, tie-breaking tất định, gọi các hàm chấm điểm trừu tượng `ScorePosition`, `ScoreAttack`, `ScoreSkill`, `DecideFallbackMove`).
  - `ConcreteStrategy`: `AggressiveAI` (cấp 1 — trực diện), `TriangleHunterAI` (cấp 2 — săn Tam giác Vũ khí, `Flanking`, `Hill`/`Forest`, `PushSkill`/`HealSkill`), `BossAI` (cấp 3 — chiến thuật 2 pha tại `HP <= 50%`).
  - `Context`: `TurnManager` (nhận `IReadOnlyDictionary<AIType, IAIStrategy>` qua Constructor Injection).
- **Cách đổi hành vi lúc chạy (Runtime):**
  - Mỗi đơn vị địch đọc `aiType` từ `level_XX.json`; tại mỗi lượt trong `EnemyPhase`, `TurnManager` tra cứu `IAIStrategy` tương ứng để ra quyết định. Thậm chí cùng một đơn vị có thể được thay đổi chiến thuật giữa trận bằng cách trỏ sang đối tượng `IAIStrategy` khác hoặc thay đổi hành vi động như `BossAI` chuyển pha tức thì khi `unit.IsEnragedPhase` chuyển sang `true` tại `HP <= 50%`.
- **Kịch bản Live OCP (Mở rộng không sửa lớp cũ):**
  - *Yêu cầu mới:* Thêm chiến thuật **`DefensiveGuardianAI`** (luôn ưu tiên bám chốt `defensePoint` / ô `Forest` gần `BossUnit`, chỉ tấn công địch tiến vào bán kính 2 ô).
  - *Thực hiện chuẩn OCP:* Tạo duy nhất lớp mới `DefensiveGuardianAI : AIStrategyBase`, bổ sung giá trị `AIType.DefensiveGuardian` và đăng ký vào từ điển tiêm tại `GameBootstrap`. **Không sửa một dòng code nào** trong `TurnManager`, `AggressiveAI`, `TriangleHunterAI` hay `BossAI`.
- **Nhược điểm & Đánh đổi (W — $\ge 2$ điểm):**
  1. **Tăng số lượng lớp & chi phí lắp ráp:** Mỗi biến thể hành vi AI cần một lớp riêng và phải đăng ký ánh xạ `AIType → IAIStrategy` tại Composition Root; nếu game chỉ có 1 AI đơn giản thì Strategy là thiết kế thừa (*over-engineering*).
  2. **Khó chia sẻ trạng thái phối hợp liên đơn vị (Squad Coordination):** Vì từng `IAIStrategy.DecideAction(session, unit)` ra quyết định cục bộ cho từng đơn vị, để mở rộng lên AI phối hợp theo nhóm (như 2 quân AI chủ động xếp thế kẹp đôi trước khi đánh) cần truyền thêm ngữ cảnh kế hoạch lượt chung vào `BattleSession` hoặc bổ sung tầng điều phối AI cấp đội.

---

### 4.2. Decorator Pattern (Nhóm Structural) — Chuỗi Biến đổi Sát thương, Địa hình & Khiên Phòng thủ

- **Role chuẩn GoF & Lớp tham gia:**
  - `Component` (Interface): `IDamageCalculator` (`Evaluate(DamageRequest request) : DamageCalculation`).
  - `ConcreteComponent`: `BaseDamageCalculator` (khởi tạo giá trị gốc `BaseAtk = attacker.Atk`, `BaseDef = defender.Def`, `AttackMultiplier = 1.0`, `DefenseBonus = 0`, `GuardReduction = 0.0`).
  - `Decorator` (`abstract class`): `DamageCalculatorDecorator` (giữ tham chiếu `# _inner : IDamageCalculator` qua Aggregation).
  - `ConcreteDecorators`:
    - `TriangleModifierDecorator`: áp dụng hệ số Tam giác Vũ khí (`1.25×` / `0.80×` / `1.00×` theo `R03`).
    - `TerrainModifierDecorator`: cộng `DefenseBonus` của ô phòng thủ (`Forest +3`, `Hill +2`) và nhân `AttackMultiplier` của ô tấn công (`Hill × 1.10`) theo `R06`.
    - `FlankingModifierDecorator`: nhân `AttackMultiplier × 1.20` khi cận chiến chủ động có đồng minh kẹp sườn/đối diện (`R05`).
    - `GuardShieldDecorator`: gắn `GuardReduction = defender.GetTotalDamageReduction()` (`0.40` khi có `StatusBuff(Guarding)` từ `GuardSkill`, `R07`).
    - `CounterAttackDecorator`: nhân `AttackMultiplier × 0.75` cho đòn phản công cận chiến (`R04`).
- **Cách đổi hành vi lúc chạy (Runtime):**
  - Với mỗi đòn đánh (hoặc mỗi lần tính `CombatPreview`), `RuleEngine.BuildDamagePipeline(request)` lắp động chuỗi Decorator phù hợp tình huống tại Runtime: đòn chủ động bọc `Base → Triangle → Terrain → Flanking → GuardShield`; đòn phản công (`isCounter == true`) **bỏ qua** `FlankingModifierDecorator` và **bọc thêm** `CounterAttackDecorator`; đòn kỹ năng `PushSkill` bỏ qua `Flanking` và `Counter`. Sau cùng, `DamageCalculation.ComputeFinalDamage(minFinalDamage)` áp dụng chính xác 2 bước làm tròn xuống của `R04`:
    $$\text{RawDmg} = \max\bigl(1,\ \lfloor \text{BaseAtk} \times M_{\text{total}} \rfloor - (\text{BaseDef} + \text{DefBonus})\bigr),\quad \text{FinalDmg} = \max\bigl(1,\ \lfloor \text{RawDmg} \times (1 - \text{GuardReduction}) \rfloor\bigr)$$
- **Kịch bản Live OCP (Mở rộng không sửa lớp cũ):**
  - *Yêu cầu mới:* Thêm hiệu ứng thời tiết mưa bão (**`WeatherRainDecorator`**: giảm `-15%` sát thương tấn công tầm xa `WeaponType.Bow`) hoặc hào quang tường thành (**`FortressAuraDecorator`**: cộng `+2 DEF` khi đứng cạnh đồng minh `ShieldUnit`).
  - *Thực hiện chuẩn OCP:* Tạo lớp mới kế thừa `DamageCalculatorDecorator` và bọc thêm vào pipeline khi điều kiện kích hoạt. **Không sửa** `BaseDamageCalculator`, `TerrainModifierDecorator`, `GuardShieldDecorator` hay bất kỳ lớp `Unit` nào.
- **Nhược điểm & Đánh đổi (W — $\ge 2$ điểm):**
  1. **Chi phí cấp phát đối tượng ngắn hạn (GC Allocation) & khó gỡ lỗi chuỗi lồng sâu:** Nếu tạo mới 4–5 đối tượng Decorator mỗi lần AI mô phỏng hàng trăm cặp `(pos, target)` trong `DecideAction`, sẽ phát sinh rác bộ nhớ nhỏ (có thể giảm thiểu bằng tái sử dụng instance Decorator không trạng thái hoặc cache theo loại pipeline trong `RuleEngine`), và khi debug phải đi qua nhiều lớp `Evaluate()` lồng nhau.
  2. **Nhạy cảm với thứ tự áp dụng khi có quy tắc không giao hoán:** Các phép cộng/nhân hệ số trước bước `Floor` có tính giao hoán, nhưng nếu tương lai thêm Decorator cộng thẳng sát thương sau `GuardReduction` (sát thương chuẩn), lập trình viên phải kiểm soát chặt thứ tự bọc trong `BuildDamagePipeline` để tránh sai kết quả làm tròn.

---

### 4.3. Observer Pattern (Nhóm Behavioral) — Thông báo Sự kiện Core → UI / Audio (0 `UnityEngine` trong Core)

- **Role chuẩn GoF & Lớp tham gia:**
  - `Subject` (Publisher): `TurnManager` (duy trì danh sách `_observers : List<IGameObserver>`, cung cấp `Subscribe(IGameObserver)` và `Unsubscribe(IGameObserver)`).
  - `Observer` (Interface): `IGameObserver` (`OnUnitMoved`, `OnUnitDamaged`, `OnSkillUsed`, `OnUnitDefeated`, `OnBossPhaseChanged`, `OnTurnChanged`, `OnBattleEnded`).
  - `ConcreteObservers`: `BattleView` (cập nhật Sprite, thanh HP, hiệu ứng VFX), `HudView` (cập nhật lượt, pha, bảng tổng kết), `AudioController` (phát SFX di chuyển/đánh/kỹ năng/thắng/thua & đổi nhạc `bgm_boss.ogg`) tại tầng `HexStrategy.App`, cùng `FakeGameObserver` tại tầng `Tests/EditMode/Fakes/`.
- **Cách đổi hành vi lúc chạy (Runtime):**
  - Tại Runtime, có thể gắn hoặc tháo động các Observer (ví dụ tắt `AudioController` khi chạy headless test, hoặc gắn thêm `CombatLogHudView` chỉ hiển thị khi người chơi bật bảng lịch sử giao tranh) mà `TurnManager` và toàn bộ `HexStrategy.Core` hoàn toàn không biết có bao nhiêu Observer hay chúng đang dùng Unity Engine hay Console.
- **Kịch bản Live OCP (Mở rộng không sửa lớp cũ):**
  - *Yêu cầu mới:* Bổ sung hệ thống ghi nhật ký trận đấu (**`BattleReplayLogger : IGameObserver`**) hoặc hệ thống Thành tựu (**`AchievementTracker : IGameObserver`** theo dõi thành tích "hạ Boss không mất quân").
  - *Thực hiện chuẩn OCP:* Viết lớp mới hiện thực `IGameObserver` và gọi `turnManager.Subscribe(newObserver)` tại `GameBootstrap`. **Không sửa một dòng nào** trong `TurnManager`, `RuleEngine`, `BattleView` hay `AudioController`.
- **Nhược điểm & Đánh đổi (W — $\ge 2$ điểm):**
  1. **Nguy cơ rò rỉ bộ nhớ (Memory / Event Leak) nếu quên `Unsubscribe`:** Khi chuyển cảnh Unity (`Scene_Battle` → `Scene_MainMenu`) hoặc `Restart Level`, nếu `MonoBehaviour` bị `Destroy` nhưng chưa gọi `Unsubscribe`, `TurnManager` vẫn giữ tham chiếu mạnh tới đối tượng đã hủy gây `MissingReferenceException` hoặc rò rỉ RAM. Giải pháp bắt buộc: gọi `Unsubscribe` trong `OnDestroy()` của từng Observer và kiểm thử giải phóng trong Integration Test.
  2. **Thứ tự nhận thông báo không tường minh & rủi ro ngoại lệ dây chuyền:** Các Observer được thông báo tuần tự theo thứ tự đăng ký; nếu một View ở tầng `App` bị lỗi cấu hình UI và ném ngoại lệ giữa chừng, các Observer đứng sau (như `AudioController`) có thể bị bỏ lỡ sự kiện nếu không cô lập xử lý lỗi hoặc nếu Observer lại gọi ngược vào `TurnManager` gây đệ quy sự kiện.

---

### 4.4. Factory Method / Domain Factory Pattern (Nhóm Creational) — Khởi tạo Binh chủng & Kỹ năng từ `balance.json`

- **Role chuẩn GoF & Lớp tham gia:**
  - `Creator` (Interface): `IUnitFactory` (`CreateUnit(...)`, `RestoreUnit(UnitSnapshot)`).
  - `ConcreteCreator`: `UnitFactory` (nhận `BalanceConfig` và `RuleEngine` qua Constructor Injection; đóng gói việc khởi tạo thực thể `Unit` kèm tập `ISkill` tương ứng và áp dụng `statMultiplier` cho quân địch từng màn).
  - `Product` (Abstract): `Unit` và `ISkill`.
  - `ConcreteProducts`: `SwordUnit`, `AxeUnit`, `LanceUnit`, `ArcherUnit`, `ShieldUnit`, `BossUnit` cùng `PushSkill`, `GuardSkill`, `HealSkill`.
- **Cách đổi hành vi lúc chạy (Runtime):**
  - Tại Runtime, khi người chơi chọn bất kỳ tổ hợp đội hình nào trong `Scene_SquadPrep` (`UC02`), khi nạp quân địch từ `level_01..07.json`, hoặc khi khôi phục từ `save_slot_1.json` (`UC05`), hệ thống không bao giờ gọi `new SwordUnit(...)` rải rác mà ủy quyền hoàn toàn cho `UnitFactory`. Thay đổi số liệu trong `balance.json` lập tức đổi chỉ số toàn bộ đơn vị tạo ra mà không cần biên dịch lại mã C#.
- **Kịch bản Live OCP (Mở rộng không sửa lớp cũ):**
  - *Yêu cầu mới:* Bổ sung binh chủng mới (ví dụ **`CrossbowUnit : Unit`** hoặc kỹ năng **`SnareSkill : SkillBase`**) đọc cấu hình từ `balance.json`.
  - *Thực hiện chuẩn OCP:* Tạo lớp sản phẩm mới kế thừa `Unit` / `SkillBase` và mở rộng bảng ánh xạ khởi tạo (`Dictionary<UnitClass, Func<...>>` đăng ký vào `UnitFactory` tại Composition Root) thay vì sửa mã tại `SquadPrepController`, `BattleSession`, `TurnManager` hay `JsonSaveStorage`.
- **Nhược điểm & Đánh đổi (W — $\ge 2$ điểm):**
  1. **Tập trung phụ thuộc tại lớp Factory:** `UnitFactory` cần biết cấu hình của mọi lớp `Unit` và `ISkill` để lắp ghép đúng tham số constructor (`RuleEngine` cho `PushSkill`, `_hillRangeBonus` cho `ArcherUnit`, `_enrageThreshold` cho `BossUnit`), khiến Factory trở thành điểm tập trung nhiều kiểu cụ thể nhất trong tầng `Core`.
  2. **Thêm lớp trung gian khi tạo đối tượng trong Unit Test:** Khi viết kiểm thử đơn vị đơn giản cho một `SwordUnit`, người viết test phải cung cấp `BalanceConfig` mẫu hoặc gọi trực tiếp constructor của `SwordUnit` với bộ chỉ số tối thiểu để giữ test gọn.

---

## Phần 5 — Đặc tả Schema JSON & Ràng buộc Dữ liệu Ngoài

> **Quy tắc đường dẫn bắt buộc (tương thích Windows `.exe` Standalone Build — `GEMINI.md`):**
> - **Tệp chỉ đọc (`balance.json`, `level_01..07.json`):** đặt trong `Assets/StreamingAssets/`, truy cập qua `Path.Combine(Application.streamingAssetsPath, ...)` ở tầng `Data`/`App`.
> - **Tệp ghi được (`save_slot_1.json`, `highscores.json`):** đặt trong `Path.Combine(Application.persistentDataPath, ...)`.
> - **Tuyệt đối cấm** hard-code đường dẫn tuyệt đối (`C:\...`, `D:\...`) và cấm hard-code chỉ số cân bằng/bố cục màn trong mã nguồn C#.

### 5.1. Schema `Assets/StreamingAssets/config/balance.json`

Tệp đã được khởi tạo đầy đủ tại `Assets/StreamingAssets/config/balance.json`, quản lý 5 khối dữ liệu cân bằng chuẩn hóa (`schemaVersion: "1.0"`):

| Khối JSON | Trường bắt buộc | Ràng buộc hợp lệ (`JsonBalanceLoader`) |
| :--- | :--- | :--- |
| **`combat`** | `triangleAdvantageMultiplier` (`1.25`), `triangleDisadvantageMultiplier` (`0.80`), `flankingMultiplier` (`1.20`), `counterAttackMultiplier` (`0.75`), `minFinalDamage` (`1`) | Tất cả hệ số `> 0`; `triangleAdvantageMultiplier > 1.0`; `0 < triangleDisadvantageMultiplier < 1.0`; `minFinalDamage >= 1`. |
| **`scoring`** | `killBonus` (`50`), `survivingUnitBonus` (`150`), `parTurnSavedBonus` (`100`), `flankHitBonus` (`30`), `collisionHitBonus` (`40`) | Tất cả giá trị nguyên `>= 0`. |
| **`terrains`** | Đủ 4 khóa: `Plain`, `Forest`, `Hill`, `Obstacle`; mỗi khóa gồm `moveCost`, `defenseBonus`, `attackMultiplier`, `archerRangeBonus`, `isPassable`, `triggersCollision` | Đủ 4 loại địa hình; `moveCost >= 1`; `defenseBonus >= 0`; `attackMultiplier > 0`; `archerRangeBonus >= 0`; `Obstacle` phải có `isPassable == false`. |
| **`skills`** | Đủ 3 khóa: `PushSkill`, `GuardSkill`, `HealSkill` kèm `skillType`, `minRange`, `maxRange`, `cooldown` và tham số cơ chế riêng | `0 <= minRange <= maxRange`; `cooldown >= 0`; `damageMultiplier > 0`, `pushDistance >= 1`, `collisionDamage >= 0`; `0 < damageReduction < 1`, `durationRounds >= 1`; `healAmount > 0`. |
| **`units`** | Đủ 6 khóa: `Sword`, `Axe`, `Lance`, `Archer`, `Shield`, `Boss` (tuyệt đối **không có `Berserker`**) kèm `weaponType`, `maxHp`, `atk`, `def`, `movePoints`, `minRange`, `maxRange`, `canMeleeCounter`, `skills` (và `enrageHpThreshold: 0.50` cho `Boss`) | `maxHp > 0`, `atk > 0`, `def >= 0`, `movePoints >= 0`, `1 <= minRange <= maxRange`; mọi tên trong `skills` phải tồn tại trong khối `skills`; `0 < enrageHpThreshold < 1`. |

### 5.2. Schema 7 Màn chơi (`Assets/StreamingAssets/levels/level_01.json` .. `level_07.json`)

Cả 7 tệp màn chơi đã được tạo thực tế trong `Assets/StreamingAssets/levels/` và kiểm chứng toán học (biên *odd-r* $0 \le r < \text{gridHeight}$ và $0 \le q + \lfloor r/2 \rfloor < \text{gridWidth}$, 0 trùng tọa độ, 0 đơn vị nằm trên `Obstacle`, BFS liên thông 100% giữa mọi điểm xuất quân – quân địch – chốt phòng thủ):

| Tệp JSON | Tên màn | Kích thước | `maxSquadSlots` | `objectiveType` (`targetTurns`) | `parTurns` / `maxTurnLimit` | `baseClearScore` | `defensePoint` | Quân địch (Số lượng & AI) |
| :--- | :--- | :---: | :---: | :--- | :---: | :---: | :---: | :--- |
| `level_01.json` | Trận Tiền Đồn Đồng Cỏ | `7×5` | `3` | `Elimination` (`0`) | `6 / 10` | `500` | `null` | `3` địch (`0.85×`): 2 Axe, 1 Sword (`Aggressive`) |
| `level_02.json` | Rừng Phục Kích | `8×5` | `3` | `Elimination` (`0`) | `8 / 12` | `500` | `null` | `4` địch: 2 Lance (`TriangleHunter`), 1 Sword, 1 Archer (`Aggressive`) |
| `level_03.json` | Đỉnh Đồi Xạ Thủ | `8×6` | `4` | `Elimination` (`0`) | `9 / 13` | `750` | `null` | `5` địch: 2 Archer (`Aggressive` trên `Hill`), 2 Shield, 1 Axe (`TriangleHunter`) |
| `level_04.json` | Hẻm Núi Kẹp Gọng Kìm | `9×6` | `4` | `Elimination` (`0`) | `9 / 14` | `750` | `null` | `5` địch: Sword, Axe, Lance, Archer (`TriangleHunter`), Shield (`Aggressive`) |
| `level_05.json` | Cổng Thành Phía Bắc | `9×7` | `4` | `Defense` (`6`) | `6 / 6` | `1000` | `(0, 3)` | `6` địch: 2 Axe, 1 Sword (`Aggressive`), 2 Lance, 1 Archer (`TriangleHunter`) |
| `level_06.json` | Pháo Đài Vòng Ngoài | `10×7` | `5` | `Defense` (`7`) | `7 / 7` | `1000` | `(4, 3)` | `7` địch (2 cánh Bắc–Nam): 2 Sword, 1 Lance, 2 Archer (`TriangleHunter`), 2 Axe (`Aggressive`) |
| `level_07.json` | Thành Cổ Thiết Giáp | `11×8` | `5` | `BossKill` (`0`) | `10 / 15` | `1500` | `null` | `5` địch: **1 `BossUnit`** (`BossAI`), 1 Shield (`Aggressive`), 1 Sword, 1 Lance, 1 Archer (`TriangleHunter`) |

**Cấu trúc trường bắt buộc của mỗi `level_XX.json`:**
- Siêu dữ liệu: `schemaVersion` (`"1.0"`), `levelId`, `levelIndex` (`1..7`), `title`.
- Kích thước & Luật màn: `gridWidth` (`>= 5`), `gridHeight` (`>= 5`), `maxSquadSlots` (`3..5`), `objectiveType`, `targetTurns`, `parTurns`, `maxTurnLimit`, `baseClearScore`, `defensePoint` (`{ "q", "r" }` hoặc `null`).
- Bố cục bản đồ & quân: `playerSpawnTiles` (đúng `maxSquadSlots` tọa độ), `specialTiles` (các ô `Forest`/`Hill`/`Obstacle`; ô còn lại mặc định là `Plain`), `enemies` (mỗi phần tử gồm `instanceId`, `unitClass`, `aiType`, `q`, `r`, `statMultiplier`).

### 5.3. Schema Dữ liệu Lưu trữ (`persistentDataPath`)

#### a) Tệp Lưu Trạng thái Trận: `<persistentDataPath>/saves/save_slot_1.json`

Đảm bảo khôi phục **100% trạng thái trận đấu** sau khi thoát hẳn ứng dụng Windows `.exe` và mở lại:
- **Thông tin phiên:** `schemaVersion` (`"1.0"`), `savedAt` (ISO-8601 UTC), `levelId`, `unlockedLevelIndex` (`1..7`), `campaignTotalScore` (`>= 0`), `currentRound` (`>= 1`), `currentPhase` (chỉ chấp nhận `"PlayerPhase"` khi lưu).
- **Bộ đếm điểm (`battleMetrics`):** `enemyKills`, `flankCount`, `collisionCount` (đều `>= 0`).
- **Danh sách đầy đủ đơn vị còn sống (`units[]`):** `instanceId`, `faction`, `unitClass`, `aiType` (`null` cho Player), `position { q, r }`, `maxHp`, `currentHp`, `atk`, `def`, `movePoints`, `remainingMovePoints`, `hasMoved`, `hasActed`, `isEnragedPhase` (trạng thái Pha 2 của `BossUnit`), `skillStates[] { skillId, currentCooldown }`, `activeBuffs[] { buffType, damageReduction, remainingRounds }`.
- **Chiến lược ghi an toàn (*Atomic Save*):** `JsonSaveStorage` ghi ra tệp tạm `save_slot_1.json.tmp`, kiểm tra ghi xong rồi mới `File.Replace` / ghi đè sang `save_slot_1.json` nhằm tránh hỏng tệp khi mất điện đột ngột.

#### b) Tệp Bảng Xếp hạng: `<persistentDataPath>/highscores.json`

- Trường gốc: `schemaVersion` (`"1.0"`), `maxEntries` (`10`), `entries[]`.
- Mỗi phần tử `entries[i]`: `playerName` (không rỗng), `levelId` (`level_01..level_07`), `score` (`>= 0`), `turnsUsed` (`>= 1`), `survivingUnits` (`>= 0`), `achievedAt` (ISO-8601 UTC).
- Sắp xếp chuẩn `R11` trong `HighScoreEntry.CompareTo`: `score` giảm dần → `turnsUsed` tăng dần → `achievedAt` mới hơn; cắt giữ tối đa 10 phần tử.

### 5.4. Ma trận Kiểm chứng Toàn vẹn & Cây Ngoại lệ (`InvalidLevelDataException`, `SaveCorruptedException`)

| Tệp dữ liệu | Tình huống lỗi / dữ liệu bị chỉnh sửa hỏng | Ngoại lệ ném ra (`Core/Exceptions/`) | Hành vi xử lý an toàn ở tầng `App` (0 `catch {}` rỗng) |
| :--- | :--- | :--- | :--- |
| `balance.json` | Thiếu tệp, JSON cú pháp hỏng, sai `schemaVersion`, thiếu binh chủng/địa hình/kỹ năng, `maxHp <= 0`, `movePoints < 0`, hoặc phát hiện class lạ (`Berserker`). | `InvalidLevelDataException` | `MainMenuController` bắt ngoại lệ tường minh, ghi log lỗi chi tiết, khóa nút vào chiến dịch và hiện hộp thoại báo lỗi cấu hình. |
| `level_01..07.json` | Tọa độ `(q, r)` ngoài biên *odd-r*; trùng tọa độ `specialTiles`/`playerSpawnTiles`/`enemies`; đơn vị hoặc `defensePoint` nằm trên `Obstacle`; `playerSpawnTiles.Length != maxSquadSlots`; màn `Defense` thiếu `defensePoint` hoặc `targetTurns <= 0`; màn `BossKill` thiếu `BossUnit`; `statMultiplier <= 0`. | `InvalidLevelDataException` | `SquadPrepController` bắt ngoại lệ, không cho phép khởi tạo `BattleSession`, hiển thị tên màn & nguyên nhân dữ liệu hỏng rõ ràng. |
| `save_slot_1.json` | JSON bị cắt/sai cú pháp, sai `schemaVersion`, tham chiếu `levelId` không tồn tại, `currentRound < 1`, `currentHp < 0` hoặc `currentHp > maxHp`, `currentCooldown < 0`, `remainingRounds < 0`, 2 đơn vị trùng vị trí `(q, r)`, hoặc đơn vị đứng trên `Obstacle` của màn tương ứng. | `SaveCorruptedException` | `SaveLoadController` bắt ngoại lệ tường minh, giữ nguyên người chơi tại Menu/trận an toàn (không crash game), hiển thị cảnh báo tệp lưu bị hỏng và đề xuất chơi mới. |
| `highscores.json` | JSON hỏng cú pháp, sai `schemaVersion`, bản ghi có `score < 0`, `turnsUsed < 1`, hoặc `playerName` rỗng. | `SaveCorruptedException` | `HighScorePanelView` / `HighScoreService` bắt ngoại lệ tường minh, thông báo tệp BXH bị lỗi và cho phép người chơi đặt lại bảng BXH sạch (hoặc lưu kết quả mới khi thắng). |
| Thao tác trong trận | Di chuyển lên `Obstacle`/ô có quân, hết `MovePoints`, đánh ngoài tầm, dùng kỹ năng đang `Cooldown > 0`, hoặc ra lệnh khi `EnemyPhase`/`Paused`/`Victory`/`Defeat`. | `InvalidMoveException` | `BattleController` bắt ngoại lệ, phát âm phản hồi nhẹ và hiện thông báo lý do trên HUD, bảo toàn 100% bất biến trạng thái trận. |

---

## Phần 6 — Bảng Tự kiểm đối chiếu Bước 3 với Checklist MI4090

| Mã Checklist | Yêu cầu Tiêu chí MI4090 (Nhóm 01 người) | Mức đáp ứng trong Bước 3 | Vị trí minh chứng cụ thể | Trạng thái |
| :---: | :--- | :--- | :--- | :---: |
| **`1.2`** | **Save/Load đủ trạng thái, dữ liệu hóa màn chơi & bảng điểm:** thông số cân bằng & toàn bộ màn chơi đọc từ tệp JSON ngoài (không hard-code); schema Save/Load khôi phục 100% trạng thái + HighScore + xử lý tệp hỏng. | **Đạt đầy đủ:** Đã tạo thực tế `balance.json` và đủ **7 màn chơi** (`level_01.json`..`level_07.json`) đã kiểm chứng biên & liên thông 100%; đặc tả đầy đủ schema `save_slot_1.json`, `highscores.json` tại `persistentDataPath` và ma trận kiểm chứng ném `InvalidLevelDataException` / `SaveCorruptedException`. | `Assets/StreamingAssets/config/balance.json`; `Assets/StreamingAssets/levels/level_01..07.json`; `docs/03_ThietKe_OOP.md` — **Phần 5** | **Đạt (100%)** |
| **`1.3`** | **Chiều sâu nội dung & Cân bằng độ khó (Balancing):** đủ 5 binh chủng + `BossUnit` (không Berserker, không tiền tệ mua quân), 4 địa hình, 3 kỹ năng khác cơ chế, 3 AI chiến thuật, 7 màn khả thắng 100%. | **Đạt đầy đủ:** `balance.json` dữ liệu hóa 100% bảng cân bằng 6 lớp đơn vị, 4 địa hình, 3 kỹ năng, Tam giác Vũ khí, phản công, `Flanking`, hệ số điểm; 7 tệp màn chơi JSON phủ đủ `7×5` đến `11×8`, 3–5 slot quân, 3 loại mục tiêu (`4 Elimination`, `2 Defense`, `1 BossKill`), đảm bảo thông suốt đường đi và đa dạng chiến thuật. | `Assets/StreamingAssets/config/balance.json`; `Assets/StreamingAssets/levels/level_01..07.json`; `docs/03_ThietKe_OOP.md` — **Phần 5.1–5.2** | **Đạt (100%)** |
| **`4.1`** | **Kiến trúc phân tầng (`Core` / `Data` / `App`) & Tách Engine:** `Core` thuần C# 100% (`noEngineReferences: true`), 0 luật chơi trong `Update()`, `MonoBehaviour` chỉ làm Thin Adapter. | **Đạt đầy đủ:** Định nghĩa tường minh 3 tầng `.asmdef` (`HexStrategy.Core` ← `HexStrategy.Data` ← `HexStrategy.App`), đồ thị Mermaid 3 tầng và phản biện đánh đổi (W) khi đặt luật vào `Update()` hoặc dùng Singleton toàn cục cho Core. | `docs/03_ThietKe_OOP.md` — **Phần 1** (`1.1`, `1.2`, `1.4`) | **Đạt (100%)** |
| **`4.2`** | **DIP, ISP & Dependency Injection:** tách interface gọn theo vai trò, tiêm phụ thuộc qua Constructor Injection tại Composition Root, không Singleton toàn cục cho Core Logic. | **Đạt đầy đủ:** Thiết kế 11 interface gọn theo ISP (`IInputProvider`, `ISaveStorage`, `IGameObserver`, `IRandomProvider`, `IPathfinder`, `IAIStrategy`, `ISkill`, `IDamageCalculator`, `IUnitFactory`, `IBalanceRepository`, `ILevelRepository`), mô tả đầy đủ quy trình lắp ráp DI tại `GameBootstrap` và ánh xạ sang bộ `Fakes/` cho NUnit. | `docs/03_ThietKe_OOP.md` — **Phần 1** (`1.2`, `1.3`, `1.4`); `docs/uml/class_diagram.puml` | **Đạt (100%)** |
| **`4.3`** | **Sơ đồ Lớp UML ($\ge 15$ lớp thực chất) & Đủ 6 Quan hệ UML:** hiển thị visibility `+/-/#`, `static`, phân biệt đúng ngữ nghĩa vòng đời `Composition` vs `Aggregation`, có giải thích `abstract class` vs `interface` (W). | **Vượt định mức:** Sơ đồ PlantUML `class_diagram.puml` và từ điển lớp mô tả **34 lớp thực chất trong `Core`** (44 lớp toàn hệ thống), khớp 100% giữa tài liệu & sơ đồ, thể hiện và giải thích chuẩn xác đủ 6 quan hệ (`Inheritance`, `Realization`, `Composition`, `Aggregation`, `Association`, `Dependency`) kèm phân tích đánh đổi `abstract class` vs `interface` (W). | `docs/uml/class_diagram.puml`; `docs/03_ThietKe_OOP.md` — **Phần 2** (`2.1`, `2.2`, `2.3`) | **Đạt (100%)** |
| **`4.4`** | **Đóng gói, Bất biến miền, Đa hình & LSP:** mọi trường `private`, bảo vệ bất biến (`0 <= CurrentHp <= MaxHp`, `MovePoints >= 0`, `Cooldown >= 0`, `IReadOnlyList<T>`), không Anemic Model, không `is`/`as` downcast, không `override` rỗng. | **Đạt đầy đủ:** Đặc tả rõ từng bất biến miền và phương thức bảo vệ trên `Unit`, `ArcherUnit`, `BossUnit`, `SkillBase`, `StatusBuff`, `HexTile`, `HexGrid`, `BattleSession`; mọi hành vi đặc thù đều thiết kế bằng đa hình (`GetEffectiveMaxRange`, `CanMeleeCounter`, `IsEnragedPhase`, `SkillPreview`). | `docs/03_ThietKe_OOP.md` — **Phần 2** (`2.1`, `2.4`) | **Đạt (100%)** |
| **`4.5`** | **Sơ đồ Hành vi Động ($\ge 2$ sơ đồ PlantUML):** Sequence Diagram qua các tầng/đối tượng và State Machine có `Event [Guard] / Action`, thể hiện rõ trạng thái bị vô hiệu/chặn chuyển cấm & chuyển pha Boss. | **Đạt đầy đủ:** Xây dựng 2 sơ đồ PlantUML chi tiết: `sequence_turn_action.puml` (luồng `Move` + `Attack`/`Flanking`/`Counter`/`BossPhase` + `VictoryEvaluator` + `IGameObserver`) và `state_machine.puml` (vòng đời trận đấu, vòng đời đơn vị, đầy đủ Guard chặn chuyển trạng thái cấm và khóa 1 chiều chuyển Pha 2 của `BossAI` tại `HP <= 50%`). | `docs/uml/sequence_turn_action.puml`; `docs/uml/state_machine.puml`; `docs/03_ThietKe_OOP.md` — **Phần 3** | **Đạt (100%)** |
| **`4.6`** | **Design Pattern GoF ($\ge 3$ mẫu thuộc $\ge 2$ nhóm GoF):** nêu rõ Role GoF, Runtime switching, kịch bản Live OCP không sửa lớp cũ và $\ge 2$ đánh đổi (W) cho từng mẫu. | **Vượt định mức:** Thiết kế sâu **4 mẫu GoF thuộc cả 3 nhóm**: **Strategy** (Behavioral — `IAIStrategy`), **Decorator** (Structural — `IDamageCalculator`), **Observer** (Behavioral — `IGameObserver`), và **Factory Method** (Creational — `IUnitFactory`); mỗi mẫu có đủ Role chuẩn GoF, cơ chế đổi hành vi Runtime, kịch bản Live OCP cụ thể và 2 phản biện đánh đổi (W). | `docs/03_ThietKe_OOP.md` — **Phần 4** (`4.1`–`4.4`); `docs/uml/class_diagram.puml` | **Đạt (100%)** |
