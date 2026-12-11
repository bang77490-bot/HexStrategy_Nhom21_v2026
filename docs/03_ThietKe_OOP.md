# BƯỚC 3: THIẾT KẾ HƯỚNG ĐỐI TƯỢNG, UML, DESIGN PATTERN & SCHEMA DỮ LIỆU (`IronHex: Tactical Siege`)

> **Dự án:** `IronHex: Tactical Siege` (`HexStrategy_Nhom21_v2026`)
> **Học phần:** Bài tập lớn Lập trình hướng đối tượng (MI4090 – ĐHBK Hà Nội), nhóm 01 sinh viên
> **Tài liệu nguồn đối chiếu:** `GEMINI.md`, `docs/01_KhaoSat_GDD.md`, `docs/02_PhanTich.md`
> **Hồ sơ thiết kế đi kèm (đã đồng bộ 100% với mã nguồn):**
> - Sơ đồ Use Case: [usecase.puml](uml/usecase.puml) — [usecase.png](uml/usecase.png) | [usecase.svg](uml/usecase.svg)
> - Sơ đồ Lớp UML: [class_diagram.puml](uml/class_diagram.puml) — [class_diagram.png](uml/class_diagram.png) | [class_diagram.svg](uml/class_diagram.svg)
> - Sơ đồ Tuần tự hành động theo lượt: [sequence_turn_action.puml](uml/sequence_turn_action.puml) — [sequence_turn_action.png](uml/sequence_turn_action.png) | [sequence_turn_action.svg](uml/sequence_turn_action.svg)
> - Sơ đồ Máy trạng thái trận đấu & đơn vị: [state_machine.puml](uml/state_machine.puml) — [state_machine.png](uml/state_machine.png) | [state_machine.svg](uml/state_machine.svg)
> - Cấu hình cân bằng & 7 màn chơi thực tế: `Assets/StreamingAssets/config/balance.json`, `Assets/StreamingAssets/levels/level_01.json` .. `level_07.json`

---

## Phần 1 — Kiến trúc Phân tầng (3 Tầng) & Đồ thị DIP/DI

### 1.1. Kiến trúc 3 Tầng Assembly Definitions (`.asmdef`)

Dự án áp dụng **Clean / Layered Architecture 3 tầng** được cưỡng chế trực tiếp ở mức trình biên dịch C# thông qua 3 tệp Unity Assembly Definition (`.asmdef`):

1. **Tầng Lõi Miền — `HexStrategy.Core` (`Assets/Scripts/Core/HexStrategy.Core.asmdef`):**
   - Thiết lập `"noEngineReferences": true`, `"references": []`.
   - **Thuần C# 100%:** Tuyệt đối **0** `using UnityEngine`, **0** `using UnityEditor`, **0** `System.IO`, **0** thư viện giải mã JSON và **0** API Audio.
   - Chứa toàn bộ thực thể miền (`Entities/`), luật chơi & dịch vụ chiến thuật (`Rules/`), chiến thuật AI (`AI/`), các mẫu thiết kế GoF (`Patterns/`), hợp đồng giao tiếp theo DIP (`Interfaces/`), và cây ngoại lệ nghiệp vụ (`Exceptions/`).
   - Cho phép chạy toàn bộ **121 ca kiểm thử NUnit EditMode** (**84 Unit + 37 Integration & Regression**) hoàn toàn *headless* mà không cần dựng Unity Scene.

2. **Tầng Dữ liệu & Lưu trữ — `HexStrategy.Data` (`Assets/Scripts/Data/HexStrategy.Data.asmdef`):**
   - Thiết lập `"noEngineReferences": true`, `"references": ["HexStrategy.Core"]` — hoàn toàn **độc lập với `UnityEngine`** (0 tham chiếu `UnityEngine`, 0 lời gọi `Application.streamingAssetsPath` hay `Application.persistentDataPath` trong tầng `Data`).
   - Triển khai các interface đọc/ghi do `Core` định nghĩa (`IBalanceRepository`, `ILevelRepository`, `ISaveStorage`, `ICampaignProfileStorage`) và mở rộng `ISaveSlotStorage : ISaveStorage` cho hệ thống **5 ô lưu độc lập đặt tên tự do** (`SaveSlotInfo`, `SaveSlotStatus`).
   - Nhận các chuỗi đường dẫn thư mục (`string streamingAssetsRoot` và `string persistentDataRoot`) **được tiêm qua Dependency Injection** từ `GameBootstrap` ở tầng `App` (`JsonBalanceLoader(streamingAssetsRoot)`, `JsonLevelLoader(streamingAssetsRoot)`, `JsonSaveStorage(persistentDataRoot)`).
   - Đọc cấu hình cân bằng (gồm 3 mức độ khó kèm `scoreMultiplier` & thông số Thành trì mặc định) và 7 màn chơi, lưu/nạp hồ sơ chiến dịch (`campaign_profile.json` — tên chỉ huy, tiến trình mở khóa màn, mức độ khó & cờ hoàn thành hướng dẫn lần đầu), tiến độ trận (`save_slot_1.json` .. `save_slot_5.json` gồm `difficulty` & `defenseStructure`) và BXH Top 10 riêng cho từng màn (`highscores.json` `schemaVersion: "2.0"` lưu kèm `difficulty`, tự mặc định `Normal` với bản ghi cũ và tự di trú `"1.0"`), kiểm chứng toàn vẹn dữ liệu và ném `InvalidLevelDataException` hoặc `SaveCorruptedException` khi dữ liệu lỗi.

3. **Tầng Trình diễn & Lắp ráp — `HexStrategy.App` (`Assets/Scripts/App/HexStrategy.App.asmdef`):**
   - Tham chiếu `HexStrategy.Core` và `HexStrategy.Data`.
   - Đọc `Application.streamingAssetsPath` và `Application.persistentDataPath` tại **Composition Root** (`Bootstrap/GameBootstrap.cs`), tiêm chuỗi đường dẫn (`string` path) xuống các adapter tầng `Data`, và lắp ráp toàn bộ đồ thị phụ thuộc bằng **Constructor Injection**.
   - Tách trách nhiệm theo **Single Responsibility Principle (SRP)** thành các nhóm gọn nhẹ gắn kết cao:
     + **Bootstrap SRP Coordinators (`Assets/Scripts/App/Bootstrap/`):** `GameBootstrap` ủy quyền sang `CampaignProgressionService`, `AppSettingsAndAudioCoordinator`, `SaveSlotCoordinator`, `TutorialFlowCoordinator`; `BattleController` ủy quyền sang `BattleCommandDispatcher` và `BattleInputRouter` (giữ nguyên toàn bộ `[SerializeField]`, public API và event cho `SampleScene.unity`).
     + **HudView SRP Presenters (`Assets/Scripts/App/View/Presenters/`):** `HudView` giữ tham chiếu UI & delegate sự kiện, ủy quyền hiển thị cho `MainMenuPresenter`, `SettingsAndProfilePresenter`, `SquadPrepPresenter`, `HighScoreTabPresenter`, `BattleHudPresenter`, `SkillTooltipPresenter`, và `SaveLoadModalPresenter` (cùng partial hỗ trợ `HudView.Theme.cs` & `HudView.HelpOverlay.cs`).
     + **Input, View & Audio Adapters:** `UnityInputAdapter`, `HexCoordinateMapper`, `BattleView*`, `Level1TutorialView*`, `ProceduralHexSpriteFactory*`, `ProceduralUiSpriteFactory`, `AudioController`, `AudioMixState`, `ProceduralAudioClipFactory`.
   - **Tuyệt đối 0 luật chơi trong `Update()`:** `Update()` chỉ gom input thành `BattleCommand` và cập nhật trình diễn; mọi kiểm tra di chuyển (`MoveValidator.EvaluateMove`), công thức sát thương, điều kiện thắng/thua và AI đều thực thi trong `HexStrategy.Core`.

### 1.2. Đồ thị Phụ thuộc Đảo ngược (DIP) & Constructor Injection

```mermaid
flowchart TB
    subgraph APP ["Tầng 3: HexStrategy.App (Unity MonoBehaviour, SRP Coordinators & Presenters)"]
        BOOT["GameBootstrap<br/>(Composition Root — Constructor DI + string Paths)"]
        COORDS["SRP Coordinators<br/>(CampaignProgression, AppSettingsAndAudio,<br/>SaveSlot, TutorialFlow)"]
        CTRL["BattleController<br/>(+ BattleCommandDispatcher, BattleInputRouter)"]
        INP["UnityInputAdapter"]
        VIEW["BattleView / HudView (+ 7 SRP Presenters)"]
        AUD["AudioController + AudioMixState"]
    end

    subgraph DATA ["Tầng 2: HexStrategy.Data (Pure C# — noEngineReferences: true, DI Paths)"]
        BAL["JsonBalanceLoader(string root)"]
        LVL["JsonLevelLoader(string root)"]
        SAV["JsonSaveStorage(string root)"]
    end

    subgraph CORE ["Tầng 1: HexStrategy.Core (Pure C# — noEngineReferences: true)"]
        subgraph IFACES ["Core/Interfaces (11 Hợp đồng DIP / ISP)"]
            I_INP["«interface» IInputProvider"]
            I_SAV["«interface» ISaveStorage"]
            I_PROF["«interface» ICampaignProfileStorage"]
            I_OBS["«interface» IGameObserver"]
            I_PATH["«interface» IPathfinder"]
            I_BAL["«interface» IBalanceRepository"]
            I_LVL["«interface» ILevelRepository"]
        end

        subgraph DOMAIN ["Core/Entities, Rules, AI, Patterns"]
            TURN["TurnManager"]
            RULE["RuleEngine + IDamageCalculator (7 Decorators)"]
            PATH["Pathfinder"]
            AI["IAIStrategy / AIStrategyBase (3 AI)"]
            SESS["BattleSession / CampaignProfile / HexGrid / Unit / ISkill (9 Skills)"]
            FAC["IUnitFactory / UnitFactory"]
            HS["HighScoreService"]
        end
    end

    INP -.->|implements| I_INP
    VIEW -.->|implements| I_OBS
    AUD -.->|implements| I_OBS
    BAL -.->|implements| I_BAL
    LVL -.->|implements| I_LVL
    SAV -.->|implements| I_SAV
    PATH -.->|implements| I_PATH

    TURN --> I_OBS
    TURN --> I_PATH
    TURN --> AI
    TURN --> RULE
    TURN --> SESS
    HS --> I_SAV

    BOOT -.->|injects paths| SAV
    BOOT -.->|injects paths| LVL
    BOOT -.->|injects paths| BAL
    BOOT -.->|composes| COORDS
    BOOT -.->|injects| CTRL
    BOOT -.->|injects| TURN
    CTRL --> I_INP
    CTRL --> TURN
    CTRL --> I_SAV
```

### 1.3. Danh mục 11 Interface trong `Core` (+ 1 Interface mở rộng `ISaveSlotStorage` ở `Data`) & Tiêm Phụ thuộc (Constructor Injection)

| Interface | Nhóm vai trò (ISP) | Phương thức cốt lõi | Tầng triển khai Production | Bản giả lập Test (`Fakes/`) |
| :--- | :--- | :--- | :--- | :--- |
| **`IInputProvider`** (`Core`) | Đọc lệnh người chơi | `PollNextCommand()`, `HasPendingCommand()` | `UnityInputAdapter` (`App`) | `FakeInputProvider` |
| **`ISaveStorage`** (`Core`) | Lưu / nạp trận & BXH | `SaveBattle()`, `LoadBattle()`, `HasSavedBattle()`, `SaveHighScores()`, `LoadHighScores()` | `JsonSaveStorage` (`Data`) | `FakeSaveStorage` |
| **`ICampaignProfileStorage`** (`Core`) | Lưu / nạp hồ sơ chiến dịch (tên chỉ huy & tiến trình mở khóa màn 1..7) | `SaveCampaignProfile(CampaignProfile)`, `LoadCampaignProfile()` | `JsonSaveStorage` (`Data`) | `FakeSaveStorage` |
| **`ISaveSlotStorage`** (`Data : ISaveStorage`) | Quản lý 5 ô lưu đặt tên | `GetSaveSlots()`, `FindFirstEmptySlot()`, `SaveBattleToSlot()`, `LoadBattleFromSlot()`, `DeleteSaveSlot()`, `DeleteAndSaveBattleToSlot()` | `JsonSaveStorage` (`Data`) | `FakeSaveStorage` |
| **`IGameObserver`** (`Core`) | Lắng nghe sự kiện trận | `OnUnitMoved()`, `OnUnitDamaged()`, `OnSkillUsed()`, `OnUnitDefeated()`, `OnBossPhaseChanged()`, `OnTurnChanged()`, `OnBattleEnded()` | `BattleView`, `HudView`, `AudioController`, `GameBootstrap` (`App`) | `FakeGameObserver` |
| **`IPathfinder`** (`Core`) | Tìm đường trên HexGrid | `GetReachableTiles()`, `FindShortestPath()`, `FindShortestPathFrom()` | `Pathfinder` (`Core`) | Dùng trực tiếp `Pathfinder` |
| **`IAIStrategy`** (`Core`) | Quyết định hành động AI | `DecideAction(session, actingUnit)` | `AggressiveAI`, `TriangleHunterAI`, `BossAI` (`Core`) | `FakeAIStrategy` |
| **`ISkill`** (`Core`) | Thực thi kỹ năng chủ động | `CanExecute()`, `CanExecuteFromPosition()`, `PreviewEffect()`, `Execute()`, `TickCooldown()`, `RestoreState()` | `SkillBase` → `TacticalAoESkillBase` + 9 lớp kỹ năng (`Core`) | Kiểm thử từng kỹ năng trực tiếp |
| **`IDamageCalculator`** (`Core`) | Chuỗi tính sát thương động | `Evaluate(DamageRequest)` | `BaseDamageCalculator` + **7 Decorators** (`Core`) | Kiểm thử từng Decorator & tổ hợp |
| **`IUnitFactory`** (`Core`) | Khởi tạo thực thể `Unit` & kỹ năng | `CreateUnit(...)`, `RestoreUnit(UnitSnapshot)`, `CreatePlayerTacticalSkills()` | `UnitFactory` (`Core`) | Dùng trực tiếp với `TestDataBuilder` |
| **`IBalanceRepository`** (`Core`) | Nạp cấu hình cân bằng | `LoadBalanceConfig()` | `JsonBalanceLoader` (`Data`) | `TestDataBuilder.CreateStandardBalance()` |
| **`ILevelRepository`** (`Core`) | Nạp danh sách 7 màn chơi | `LoadLevel(id)`, `LoadAllLevels()` | `JsonLevelLoader` (`Data`) | `JsonLevelLoader` đọc `StreamingAssets` |

### 1.4. Phản biện Đánh đổi Kiến trúc (W — Trade-off Analysis)

| Lựa chọn phản mẫu (Anti-pattern) | Hệ quả kỹ thuật nếu vi phạm | Chi phí / Đánh đổi khi dùng 3 tầng + Constructor DI |
| :--- | :--- | :--- |
| **1. Nhét luật chơi vào `MonoBehaviour.Update()`** | (a) Không chạy được NUnit EditMode Test headless; (b) Luật chiến thuật theo lượt gắn vào `deltaTime`, dễ nhảy pha hoặc mất phản công khi tụt FPS; (c) Sửa UI/animation dễ làm gãy công thức sát thương hoặc điều kiện thắng. | Cần thêm lớp Adapter mỏng (`BattleController`, `UnityInputAdapter`, `BattleView`) và cầu nối sự kiện `IGameObserver` (~15–20% mã kết nối ở tầng `App`). |
| **2. Dùng Singleton toàn cục (`GameManager.Instance`) cho Core** | (a) Trạng thái `static` gây nhiễm bẩn chéo giữa các ca NUnit Test (*test pollution*); (b) Che giấu đồ thị phụ thuộc; (c) Không thể chạy đồng thời nhiều phiên `BattleSession` độc lập (ví dụ Replay sạch hoặc kiểm thử tích hợp). | Chuỗi tham số constructor tại `GameBootstrap` dài hơn và phải quản lý rõ vòng đời `Subscribe`/`Unsubscribe` Observer. Đổi lại đảm bảo 100% tính tất định (*determinism*) và cô lập kiểm thử. |

---

## Phần 2 — Sơ đồ Lớp UML ($\ge 15$ Lớp Thực chất) & 6 Quan hệ UML

> **Sơ đồ đầy đủ:** Xem tệp PlantUML [class_diagram.puml](uml/class_diagram.puml) — bản xuất ảnh: [class_diagram.png](uml/class_diagram.png) | [class_diagram.svg](uml/class_diagram.svg). Sơ đồ và bảng từ điển dưới đây khớp 100% với mã nguồn thực tế trong `Assets/Scripts/`.

![Sơ đồ Lớp UML — IronHex: Tactical Siege](uml/class_diagram.png)

### 2.1. Thống kê Lớp Thực chất (Theo Khóa 1 Checklist MI4090)

Loại bỏ toàn bộ DTO JSON rỗng (`*Dto`) và Enum $\le 2$ giá trị (`Faction`), dự án có **50+ lớp/VO thực chất trong `Core`** và **80+ lớp thực chất trên toàn hệ thống 3 tầng** (vượt xa yêu cầu $\ge 15$):

- **Entities & Value Objects (`Core/Entities/` — 31+ lớp/struct):** `HexCoord`, `CombatPreview`, `MovePreview`, `SkillPreview`, `AIAction`, `ScoreBreakdown`, `HighScoreEntry`, `BattleCommand`, `SquadSlotSelection`, `DifficultyConfig`, `DefenseObjectiveDefinition`, `CampaignProfile`, `DefenseStructure`, `Unit`, `SwordUnit`, `AxeUnit`, `LanceUnit`, `ArcherUnit`, `ShieldUnit`, `BossUnit`, `StatusBuff`, `SkillBase`, `TacticalAoESkillBase`, `HealSkill`, `AttackBuffSkill` (ID `"BladeFocusSkill"`), `WhirlwindSkill`, `PiercingThrustSkill`, `RetreatShotSkill`, `GuardSkill`, `SiegeQuakeSkill`, `StoneBarrageSkill`, `FireArrowVolleySkill`, `HexTile`, `HexGrid`, `BattleMetrics`, `BattleSession`, `BattleSnapshot` (`UnitSnapshot`, `DefenseStructureSnapshot`, `SkillStateSnapshot`, `BuffStateSnapshot`, `BattleMetricsSnapshot`).
- **Patterns (`Core/Patterns/` — 10 lớp + 2 struct):** `BaseDamageCalculator`, `DamageCalculatorDecorator`, `AttackBuffDecorator`, `TriangleModifierDecorator`, `RemainingMpAttackDecorator`, `TerrainModifierDecorator`, `FlankingModifierDecorator`, `GuardShieldDecorator`, `CounterAttackDecorator`, `UnitFactory` (+ `DamageRequest`, `DamageCalculation`).
- **AI Strategies (`Core/AI/` — 4 lớp):** `AIStrategyBase`, `AggressiveAI`, `TriangleHunterAI`, `BossAI`.
- **Domain Services (`Core/Rules/` — 8 lớp):** `RuleEngine`, `Pathfinder`, `MoveValidator`, `SquadSetupValidator`, `VictoryEvaluator`, `ScoreCalculator`, `HighScoreService`, `TurnManager`.
- **Exceptions (`Core/Exceptions/` — 4 lớp):** `GameException`, `InvalidMoveException`, `InvalidLevelDataException`, `SaveCorruptedException`.
- **Data Adapters (`HexStrategy.Data/` — 5 kiểu, `noEngineReferences: true`):** `JsonBalanceLoader`, `JsonLevelLoader`, `JsonSaveStorage`, `SaveSlotInfo` (+ `SaveSlotStatus`, `ISaveSlotStorage`), `JsonValidationHelper`.
- **App Adapters & SRP Coordinators/Presenters (`HexStrategy.App/` — 27 lớp runtime):**
  - `Bootstrap/` (9 lớp): `GameBootstrap` *(Composition Root)*, `CampaignProgressionService`, `AppSettingsAndAudioCoordinator`, `SaveSlotCoordinator`, `TutorialFlowCoordinator`, `BattleController`, `BattleCommandDispatcher`, `BattleInputRouter`, `UserFacingErrorFormatter`.
  - `Input/` (2 lớp): `UnityInputAdapter`, `HexCoordinateMapper`.
  - `View/` (6 lớp + 7 Presenters): `BattleView` *(partial)*, `HudView` *(partial)*, `Level1TutorialView` *(partial)*, `SkillButtonRightClickHandler`, `ProceduralHexSpriteFactory` *(partial)*, `ProceduralUiSpriteFactory`, và 7 Presenter trong `View/Presenters/` (`MainMenuPresenter`, `SettingsAndProfilePresenter`, `SquadPrepPresenter`, `HighScoreTabPresenter`, `BattleHudPresenter`, `SkillTooltipPresenter`, `SaveLoadModalPresenter`).
  - `Audio/` (3 lớp): `AudioController`, `AudioMixState` *(chứa `AudioCueResolver`)*, `ProceduralAudioClipFactory`.
- **Enum giàu nghĩa ($\ge 3$ giá trị — 14 Enum trong `Core`):** `UnitClass`, `WeaponType`, `TerrainType`, `ObjectiveType`, `TurnPhase`, `AIType`, **`DifficultyLevel`**, `SkillType`, `BuffType`, `TriangleRelation`, `AIActionType`, `BattleOutcome`, `BattleCommandType`, `MoveBlockReason`.

### 2.2. Giải thích Ngữ nghĩa Vòng đời của Đủ 6 Quan hệ UML

| STT | Quan hệ UML | Ký hiệu PlantUML | Ngữ nghĩa vòng đời chuẩn OOP | Áp dụng chính xác trong `IronHex: Tactical Siege` |
| :---: | :--- | :---: | :--- | :--- |
| 1 | **Inheritance** (Kế thừa lớp) | `<\|--` | Quan hệ `is-a` tái sử dụng trạng thái, bất biến & khung thực thi từ lớp cha trừu tượng; lớp con thỏa LSP. | `Unit <\|-- {SwordUnit, AxeUnit, LanceUnit, ArcherUnit, ShieldUnit, BossUnit}`; `SkillBase <\|-- {HealSkill, AttackBuffSkill, WhirlwindSkill, PiercingThrustSkill, RetreatShotSkill, GuardSkill, SiegeQuakeSkill, TacticalAoESkillBase}`; `TacticalAoESkillBase <\|-- {StoneBarrageSkill, FireArrowVolleySkill}`; `AIStrategyBase <\|-- {AggressiveAI, TriangleHunterAI, BossAI}`; `DamageCalculatorDecorator <\|-- 7 Concrete Decorators`; `GameException <\|-- 3 Concrete Exceptions`; `ISaveStorage <\|-- ISaveSlotStorage`. |
| 2 | **Realization** (Hiện thực hóa Interface) | `<\|..` | Lớp cam kết thực thi trọn vẹn hợp đồng hành vi mà không chia sẻ trạng thái cài đặt; cốt lõi của DIP. | `ISkill <\|.. SkillBase`; `IAIStrategy <\|.. AIStrategyBase`; `IPathfinder <\|.. Pathfinder`; `IDamageCalculator <\|.. BaseDamageCalculator, DamageCalculatorDecorator`; `IUnitFactory <\|.. UnitFactory`; `ISaveSlotStorage <\|.. JsonSaveStorage`; `ICampaignProfileStorage <\|.. JsonSaveStorage`; `ILevelRepository <\|.. JsonLevelLoader`; `IBalanceRepository <\|.. JsonBalanceLoader`; `IInputProvider <\|.. UnityInputAdapter`; `IGameObserver <\|.. {BattleView, HudView, AudioController, GameBootstrap}`. |
| 3 | **Composition** (Hợp thành — Sở hữu chặt) | `*--` | Lớp toàn thể **tự khởi tạo nội bộ (`new`)** và quản lý vòng đời thành phần; hủy cha là hủy con. | `HexGrid *-- "88..165" HexTile`; `BattleSession *-- "1" HexGrid`; `BattleSession *-- "1" BattleMetrics`; `BattleSession *-- "0..1" DefenseStructure`; `Unit *-- "0..*" StatusBuff`; `AudioController *-- "1" AudioMixState`; `GameBootstrap *-- {CampaignProgressionService, AppSettingsAndAudioCoordinator, SaveSlotCoordinator, TutorialFlowCoordinator}`; `BattleController *-- {BattleCommandDispatcher, BattleInputRouter}`; `HudView *-- {MainMenuPresenter, SettingsAndProfilePresenter, SquadPrepPresenter, HighScoreTabPresenter, BattleHudPresenter, SkillTooltipPresenter, SaveLoadModalPresenter}`. |
| 4 | **Aggregation** (Tập hợp — Sở hữu lỏng) | `o--` | Thành phần được **tạo từ bên ngoài và truyền vào** qua Constructor/Method Injection; tồn tại độc lập vòng đời. | `TurnManager o-- "0..*" IGameObserver`; `TurnManager o-- "3" IAIStrategy`; `BattleSession o-- "1..*" Unit`; `BattleSession o-- "0..2" ISkill` (tactical skills); `Unit o-- "2" ISkill`; `DamageCalculatorDecorator o-- "1" IDamageCalculator`. |
| 5 | **Association** (Liên kết trường) | `-->` | Lớp giữ tham chiếu `private` field để cộng tác lâu dài, **không sở hữu vòng đời**. | `HexTile --> "0..1" Unit : _occupant`; `HexTile --> "0..1" DefenseStructure : _defenseStructure`; `TurnManager --> BattleSession / RuleEngine / MoveValidator / IPathfinder / VictoryEvaluator / ScoreCalculator`; `HighScoreService --> ISaveStorage`; `BattleController / BattleCommandDispatcher / BattleInputRouter --> {IInputProvider, TurnManager, RuleEngine, IPathfinder, MoveValidator, ISaveStorage}`; `CampaignProgressionService --> ICampaignProfileStorage`; `SaveSlotCoordinator --> ISaveSlotStorage`. |
| 6 | **Dependency** (Phụ thuộc tạm thời) | `..>` | Lớp chỉ dùng tạm đối tượng trong thân phương thức (tham số, biến cục bộ, giá trị trả về, ngoại lệ). | `RuleEngine ..> CombatPreview`; `MoveValidator ..> MovePreview / InvalidMoveException`; `ISkill ..> SkillPreview`; `IAIStrategy ..> AIAction`; `ScoreCalculator ..> ScoreBreakdown`; `UnitFactory ..> Unit / ISkill`; `JsonLevelLoader ..> InvalidLevelDataException`; `JsonSaveStorage ..> SaveCorruptedException`; `GameBootstrap ..> JsonBalanceLoader / JsonLevelLoader / JsonSaveStorage : <<injects string path>>`; `GameBootstrap ..> TurnManager / BattleController : <<wires DI>>`. |

### 2.3. Phân tích Đánh đổi chọn `abstract class` vs `interface` (W)

- **Chọn `abstract class` (`Unit`, `SkillBase`, `TacticalAoESkillBase`, `AIStrategyBase`, `DamageCalculatorDecorator`, `GameException`):** Khi các lớp con chia sẻ trạng thái `private`, bất biến miền chung và khung thuật toán chung (Template Method). Ví dụ: gom chung logic AoE tầm xa của `StoneBarrageSkill` và `FireArrowVolleySkill` vào `TacticalAoESkillBase` loại bỏ hơn 200 dòng mã trùng (DRY).
- **Chọn `interface` (`IInputProvider`, `ISaveStorage`, `ICampaignProfileStorage`, `IGameObserver`, `IPathfinder`, `IAIStrategy`, `ISkill`, `IDamageCalculator`, `IUnitFactory`, `IBalanceRepository`, `ILevelRepository`):** Khi định nghĩa ranh giới vượt tầng (`App`/`Data` → `Core`) hoặc khi lớp triển khai đã kế thừa `MonoBehaviour`.
- **Chiến lược lai (`Interface` + `Abstract Base`):** Client phụ thuộc vào `interface` tối giản (`ISkill`, `IAIStrategy`, `IDamageCalculator`), còn các hiện thực chuẩn kế thừa lớp `abstract` để tái sử dụng mã và giữ DRY.

### 2.4. Bảo vệ Bất biến Miền & Đóng gói Nghiêm ngặt

- Mọi trường dữ liệu đều `private` (`_camelCase`), chỉ thay đổi qua phương thức nghiệp vụ có kiểm tra điều kiện tiên quyết: `0 <= CurrentHp <= MaxHp` (trên cả `Unit` và `DefenseStructure`), `MovePoints >= 0`, `PendingMpPenalty >= 0`, `0 <= RemainingMovePoints <= MovePoints`, `0 <= CurrentCooldown <= MaxCooldown`, `UsesUsed >= 0`, `RemainingRounds >= 0`, `RemainingBlocks >= 0`, `Enum.IsDefined(DifficultyLevel)`.
- Mọi danh sách nội bộ (`_units`, `_skills`, `_activeBuffs`, `_tiles`, `_playerTacticalSkills`) chỉ trả ra dạng `IReadOnlyList<T>` / `IReadOnlyDictionary<HexCoord, HexTile>`.
- **0 `is`/`as` downcast** thay thế đa hình và **0 `override` rỗng** / `NotSupportedException`.

---

## Phần 3 — Sơ đồ Hành vi Động ($\ge 2$ Sơ đồ PlantUML)

### 3.1. Sơ đồ Tuần tự — [docs/uml/sequence_turn_action.puml](uml/sequence_turn_action.puml) ([PNG](uml/sequence_turn_action.png) | [SVG](uml/sequence_turn_action.svg))

![Sơ đồ Tuần tự hành động theo lượt — IronHex: Tactical Siege](uml/sequence_turn_action.png)

Mô tả trọn vẹn chu trình `Input → Validate → Apply → Resolve → Notify` qua cả 3 tầng (`App` → `Core` → `App`):
1. **Di chuyển (`Move`):** `MoveValidator.ValidateMove` (qua `EvaluateMove -> MovePreview`) xác thực `PlayerPhase`, `!HasActed`, `RemainingMovePoints > 0`, và `IPathfinder.GetReachableTiles()`; nhánh sai ném `InvalidMoveException` (phân biệt rõ thiếu MP, hết MP, vật cản, lối bị chặn, Thành trì còn sống) không làm biến đổi trạng thái; nhánh đúng cập nhật `HexGrid`/`Unit` (`_remainingMovePoints -= moveCost`) và phát `OnUnitMoved` (cho phép tiếp tục đi bước kế tiếp nếu vẫn còn MP).
2. **Tấn công (`Attack`), Công thành (`ResolveAttackOnDefenseStructure`) hoặc Kỹ năng (`UseSkill` / `UseTacticalSkill`):** `RuleEngine` lắp chuỗi **7 Decorators** đúng thứ tự (`Base → RemainingMpAttack → AttackBuff → Triangle → Terrain → [Flanking] → GuardShield → [CounterAttack]` nếu phản công), kiểm tra khiên `GuardSkill` (`RemainingBlocks > 0` chặn `0 dmg`), tiêu hao `AttackBoost` sau đòn đánh, kích hoạt khóa 1 chiều Pha 2 cho `BossUnit` nếu `CurrentHp * 2 <= MaxHp`, và chỉ kích hoạt phản công khi `Dist == 1 && target.IsAlive && target.CanMeleeCounter`. Ở màn `Defense`, địch có thể đánh `DefenseStructure` qua `RuleEngine.ResolveAttackOnDefenseStructure()`.
3. **Đánh giá Thắng/Thua (`R10`), Chuyển pha & Cooldown Ready:** `VictoryEvaluator.Evaluate(...)` ưu tiên `AlivePlayers == 0 → Defeat` và `DefenseStructure.IsDestroyed → Defeat` trước `Victory`; khi kết thúc `EnemyPhase`, đầu `PlayerPhase` tiếp theo gọi `TickTurnStartAndCollectReadySkills()` / `TickPlayerTacticalSkillCooldownsAndCollectReady()` ghi vào `RecentlyReadySkillKeys` để `BattleView`, `HudView` & `AudioController` phát sáng vàng + chime thông báo.

### 3.2. Sơ đồ Máy Trạng thái — [docs/uml/state_machine.puml](uml/state_machine.puml) ([PNG](uml/state_machine.png) | [SVG](uml/state_machine.svg))

![Sơ đồ Máy Trạng thái — IronHex: Tactical Siege](uml/state_machine.png)

Gồm 2 máy trạng thái kết hợp chuẩn nhãn `Event [Guard] / Action`:
1. **Vòng đời Trận đấu:** `MainMenu` (kèm Logo & `"Tiếp tục (Màn X)"`) → `SquadPrepMenu` (bắt đầu trống `0/N` slot) → `ActiveBattle` (`DeploymentPhase` chỉ chấp nhận `RepositionDeployment` trong 2 cột đầu `col < 2` và `ConfirmDeployment`; `PlayerPhase` ↔ `EnemyPhase` ↔ `RoundResolution`, cùng trạng thái `Paused` khóa thao tác bàn cờ & bật *Pause Ducking*) → `Victory` / `Defeat` (`<<Terminal>>` khóa vĩnh viễn mọi lệnh chiến đấu).
2. **Vòng đời Đơn vị & Chuyển pha Boss:** `Ready` → `Moved` (vẫn có thể tiếp tục di chuyển chừng nào `RemainingMovePoints > 0 && !HasActed`) → `Acted` (riêng `AttackBuffSkill` giữ chưa `HasActed` để đánh tiếp trong lượt) → `Defeated` (`<<Terminal>>`). `BossUnit` chuyển 1 chiều từ `Phase1_Breaker` sang `Phase2_EnragedFortress` tại `CurrentHp > 0 && CurrentHp * 2 <= MaxHp` (`<= 140/280` gốc; Màn 7: `<= 147/294`).

---

## Phần 4 — Thiết kế Design Pattern GoF (5 Mẫu thuộc đủ 3 Nhóm GoF)

Dự án cài đặt và **thực sự gọi trong luồng chạy chính** **5 mẫu thiết kế GoF** trải đều cả **3 nhóm GoF** (*Creational*, *Structural*, *Behavioral*):

### 4.1. Strategy Pattern (Behavioral) — Chiến thuật AI (`IAIStrategy`)
- **Role GoF:** `Strategy` (`IAIStrategy`), `ConcreteStrategy` (`AggressiveAI`, `TriangleHunterAI`, `BossAI`), `Context` (`TurnManager` nhận `IReadOnlyDictionary<AIType, IAIStrategy>` qua Constructor DI).
- **Runtime Switching:** Mỗi đơn vị địch đọc `aiType` từ `level_XX.json`; tại mỗi lượt `EnemyPhase`, `TurnManager` điều phối sang đúng chiến thuật tương ứng mà không dùng `if/switch` logic AI trong `TurnManager`, đồng thời nhân trọng số chiến thuật & ưu tiên kỹ năng theo `DifficultyConfig` (`Easy` / `Normal` / `Hard`).
- **Kịch bản Live OCP:** Thêm `DefensiveGuardianAI : AIStrategyBase` + đăng ký ở `GameBootstrap` mà **không sửa** `TurnManager`, `AggressiveAI`, `TriangleHunterAI` hay `BossAI`.
- **Đánh đổi (W — 2 điểm):** (1) Tăng số lượng lớp & chi phí đăng ký ánh xạ tại Composition Root; (2) Mỗi `DecideAction` quyết định độc lập theo từng đơn vị nên khó phối hợp đa đơn vị nếu không bổ sung ngữ cảnh kế hoạch cấp đội.

### 4.2. Template Method Pattern (Behavioral) — Khung AI & Kỹ năng (`AIStrategyBase`, `SkillBase`, `TacticalAoESkillBase`)
- **Role GoF:** `AbstractClass` (`AIStrategyBase`, `SkillBase`, `TacticalAoESkillBase`) cố định xương sống thuật toán (`DecideAction` duyệt `V_move`, tie-breaking tất định, gọi fallback; `TacticalAoESkillBase` cố định kiểm tra tầm, gom vùng AoE bán kính 1, tính preview và gây sát thương thuần); `ConcreteClass` chỉ override các bước biến thiên (`ScorePosition`, `ScoreAttack`, `ScoreSkill`, `DecideFallbackMove`, hoặc cấu hình kỹ năng).
- **Runtime & OCP:** Loại bỏ lặp mã giữa 3 chiến thuật AI và giữa `StoneBarrageSkill` / `FireArrowVolleySkill`; thêm kỹ năng AoE mới chỉ cần tạo lớp con 20 dòng kế thừa `TacticalAoESkillBase`.
- **Đánh đổi (W — 2 điểm):** (1) Lớp con phụ thuộc chặt vào cấu trúc khung của lớp cha (kế thừa chặt hơn Composition); (2) Nếu một kỹ năng tương lai có quy tắc nhắm mục tiêu phi tuyến khác hoàn toàn khung chung thì nên kế thừa trực tiếp `SkillBase` thay vì ép vào `TacticalAoESkillBase`.

### 4.3. Decorator Pattern (Structural) — Chuỗi 7 Bộ Biến đổi Sát thương (`IDamageCalculator`)
- **Role GoF:** `Component` (`IDamageCalculator`), `ConcreteComponent` (`BaseDamageCalculator`), `Decorator` (`DamageCalculatorDecorator`), và **7 `ConcreteDecorators`** theo đúng thứ tự bọc từ trong ra ngoài trong `RuleEngine.BuildDamagePipeline`:
  1. `RemainingMpAttackDecorator` (`1 + 0.08 × RemainingMovePoints` cho đòn tấn công & kỹ năng chủ động `!isCounter` — đứng yên `3 MP`: `+24%`, `2 MP`: `+16%`, hết `0 MP`: `+0%`)
  2. `AttackBuffDecorator` (`+35% ATK` từ `AttackBuffSkill` / `"BladeFocusSkill"`)
  3. `TriangleModifierDecorator` (`1.25×` / `0.80×` / `1.00×` theo `R03`)
  4. `TerrainModifierDecorator` (`Forest +3 DEF`, `Hill +2 DEF & ×1.10 ATK` theo `R06`)
  5. `FlankingModifierDecorator` (`×1.20 ATK` khi kẹp sườn/đối diện theo `R05`, chỉ cho đòn chủ động)
  6. `GuardShieldDecorator` (chặn `0 dmg` khi có `DamageImmunity` block 1 đòn, hoặc cộng `UnitDefBonus` & giảm `GuardReduction` như `SiegeQuake -35%`)
  7. `CounterAttackDecorator` (`×0.75 ATK` cho đòn phản công cận chiến `R04`)
- **Runtime Switching:** `RuleEngine.BuildDamagePipeline(request)` lắp động đúng chuỗi Decorator cho từng ngữ cảnh (đòn chủ động, đòn phản công bỏ `Flanking` + thêm `CounterAttack`, đòn kỹ năng bỏ `Flanking`/`Counter`).
- **Kịch bản Live OCP:** Thêm `WeatherRainDecorator : DamageCalculatorDecorator` giảm `-15%` sát thương `WeaponType.Bow` mà **không sửa** bất kỳ Decorator hay lớp `Unit` hiện có.
- **Đánh đổi (W — 2 điểm):** (1) Tạo đối tượng ngắn hạn mỗi lần lắp pipeline khi AI mô phỏng nhiều ứng viên (tạo áp lực GC nhẹ); (2) Khi thêm các phép biến đổi không giao hoán (ví dụ sát thương chuẩn sau bước trừ giáp) cần kiểm soát thứ tự bọc trong `BuildDamagePipeline`.

### 4.4. Observer Pattern (Behavioral) — Phát Sự kiện Core → View / HUD / Audio (`IGameObserver`)
- **Role GoF:** `Subject` (`TurnManager` với `Subscribe`/`Unsubscribe`), `Observer` (`IGameObserver`), `ConcreteObservers` (`BattleView`, `HudView`, `AudioController` tại `App`; `FakeGameObserver` tại `Tests`).
- **Runtime Switching:** Tách tuyệt đối lõi `Core` khỏi Unity; có thể bật/tắt hoặc gắn thêm Observer như `BattleReplayLogger` tại Runtime không sửa `TurnManager`.
- **Đánh đổi (W — 2 điểm):** (1) Nguy cơ rò rỉ Event / `MissingReferenceException` nếu quên `Unsubscribe` khi hủy Scene/Replay (đã phòng thủ bằng snapshot danh sách duyệt khi phát sự kiện & kiểm thử riêng trong `TurnLifecycleAndObserverIntegrationTests`); (2) Thứ tự nhận thông báo phụ thuộc thứ tự đăng ký và cần tránh Observer gọi ngược đệ quy vào `TurnManager`.

### 4.5. Factory Method / Domain Factory Pattern (Creational) — Khởi tạo Đơn vị & Kỹ năng từ JSON (`IUnitFactory` / `UnitFactory`)
- **Role GoF:** `Creator` (`IUnitFactory`), `ConcreteCreator` (`UnitFactory`), `Product` (`Unit`, `ISkill`), `ConcreteProducts` (6 lớp `Unit` + 9 lớp `ISkill`).
- **Runtime Switching:** Mọi thao tác tạo quân mới, nạp địch theo `statMultiplier * difficultyConfig.EnemyStatMultiplier` (đã làm tròn `AwayFromZero`), khôi phục từ `UnitSnapshot` và tạo 2 kỹ năng chiến thuật đều đi qua `UnitFactory` đọc trực tiếp `BalanceConfig` (`balance.json`) — chỉnh thông số JSON (kể cả `canMeleeCounter`, HP, ATK, cooldown, hệ số độ khó) có hiệu lực ngay không cần biên dịch lại code.
- **Kịch bản Live OCP:** Thêm binh chủng hoặc kỹ năng mới chỉ cần tạo lớp con và bổ sung nhánh tạo trong `UnitFactory` + khai báo JSON mà không sửa `BattleSession`, `TurnManager`, `JsonSaveStorage` hay UI.
- **Đánh đổi (W — 2 điểm):** (1) `UnitFactory` tập trung tri thức về nhiều lớp cụ thể để lắp đúng tham số constructor; (2) Trong Unit Test đơn lẻ cần truyền `BalanceConfig` mẫu (giải quyết gọn qua `TestDataBuilder`).

---

## Phần 5 — Đặc tả Schema JSON & Ma trận Kiểm chứng Toàn vẹn (`R12`)

- **Đường dẫn tương đối chuẩn Windows `.exe` (DI từ `App` → `Data`):** Tầng `Data` (`noEngineReferences: true`) hoàn toàn không gọi API `UnityEngine.Application`; tại Composition Root (`GameBootstrap` ở tầng `App`), `Application.streamingAssetsPath` và `Application.persistentDataPath` được đọc và tiêm xuống dạng chuỗi đường dẫn (`string`) cho `JsonBalanceLoader`, `JsonLevelLoader` và `JsonSaveStorage`:
  - Config & 7 màn chơi (`streamingAssetsRoot`): `config/balance.json` (kèm `difficulties` với `scoreMultiplier` & `defenseObjective`), `levels/level_01..07.json`.
  - Dữ liệu bền vững (`persistentDataRoot`): `campaign_profile.json` (`playerName`, `unlockedLevelIndex`, `difficulty`, `hasCompletedSquadPrepTutorial`, `hasCompletedBattleTutorial`), **5 ô lưu đặt tên** (`saves/save_slot_1..5.json` gồm `difficulty` & `defenseStructure`) & HighScores Top 10 riêng cho từng màn (`highscores.json` `schemaVersion: "2.0"` lưu kèm `difficulty`, tự di trú `v1.0`).
- **Tóm tắt 7 màn chơi hiện hành (không giới hạn lượt tối đa):** `level_01` (`11×8`, 4 slot, `Elimination`, 4 địch) → `level_02` (`12×8`, 4 slot, `Elimination`, 5 địch) → `level_03` (`12×9`, 5 slot, `Elimination`, 6 địch) → `level_04` (`13×9`, 5 slot, `Elimination`, 7 địch) → `level_05` (`13×10`, 5 slot, `Defense` bảo vệ `Cổng Thành Phía Bắc` `(0,4)` `260 HP / 10 DEF` & diệt hết địch, 7 địch) → `level_06` (`14×10`, 6 slot, `Defense` bảo vệ `Pháo Đài Trung Tâm` `(1,5)` `320 HP / 12 DEF` & diệt hết địch, 9 địch) → `level_07` (`15×11`, 6 slot, `BossKill B01`, 7 địch).
- **Ma trận Ngoại lệ (0 `catch {}` rỗng):**
  - Lỗi `balance.json` hoặc `level_01..07.json` (sai cú pháp, thiếu trường, `MaxHp <= 0`, `Def < 0`, tọa độ ngoài lưới, quân/Thành trì trên `Obstacle`, thiếu `defensePoint`/`Boss`) → ném **`InvalidLevelDataException`**.
  - Lỗi `save_slot_1..5.json`, `campaign_profile.json` hoặc `highscores.json` (JSON hỏng, sai `schemaVersion`, `CurrentHp > MaxHp`, `RemainingMovePoints > MovePoints`, `PendingMpPenalty < 0`, `Cooldown < 0`, trùng tọa độ, lưu ở ngoài `PlayerPhase`) → ném **`SaveCorruptedException`**.
  - Lỗi thao tác trận / dàn quân (di chuyển sai ô, ngoài 2 cột `SquadPrep`, thiếu/hết `MP`, lối bị chặn bởi đơn vị/Thành trì, đánh ngoài tầm, dùng kỹ năng đang CD hoặc hết lượt `HealSkill`, gửi lệnh ở `EnemyPhase`/`Victory`/`Defeat`) → ném **`InvalidMoveException`**, giữ nguyên trạng thái trận.

---

## Phần 6 — Bảng Tự kiểm đối chiếu Bước 3 với Checklist MI4090

| Mã Checklist | Yêu cầu Tiêu chí MI4090 | Mức đáp ứng thực tế | Vị trí minh chứng | Trạng thái |
| :---: | :--- | :--- | :--- | :---: |
| **`4.1`** | Kiến trúc phân tầng (`Core` / `Data` / `App`), `Core` & `Data` thuần C# (`noEngineReferences: true`), 0 luật trong `Update()`, `App` đạt SRP | 3 `.asmdef` tách biệt, 0 `UnityEngine` trong `Core` và `Data` (`noEngineReferences: true`), `GameBootstrap`/`BattleController`/`HudView` tách SRP rõ ràng, 0 circular dependency, có phân tích đánh đổi W. | `Assets/Scripts/*/*.asmdef`; `Bootstrap/`, `View/Presenters/`; Phần **1** | **Đạt (100%)** |
| **`4.2`** | DIP, ISP & Constructor DI (0 Singleton toàn cục cho Core) | 11 interface gọn theo ISP trong `Core` + `ISaveSlotStorage` ở `Data` (12 tổng); `GameBootstrap` tiêm `string` path xuống `Data` & lắp Constructor DI toàn đồ thị; đầy đủ `Fakes/` cho test. | `Assets/Scripts/Core/Interfaces/`; `SaveSlotModels.cs`; `GameBootstrap.cs`; Phần **1.1–1.3** | **Đạt (100%)** |
| **`4.3`** | Sơ đồ Lớp UML ($\ge 15$ lớp thực chất) & đủ 6 quan hệ UML + phân tích `abstract` vs `interface` | 50+ lớp/VO thực chất trong `Core` (80+ toàn hệ thống gồm `Data` & 27 lớp runtime `App` SRP) + **14 Enum giàu nghĩa**, đủ 6 quan hệ UML chính xác vòng đời, xuất đủ `.png`/`.svg`. | [class_diagram.puml](uml/class_diagram.puml) ([PNG](uml/class_diagram.png) \| [SVG](uml/class_diagram.svg)); Phần **2** | **Đạt (100%)** |
| **`4.4`** | Đóng gói, Bất biến miền, Đa hình & LSP (0 `is/as` downcast, 0 `override` rỗng) | 100% field `private`, bảo vệ bất biến trên mọi Entity (gồm `DefenseStructure` & `CampaignProfile`), chỉ trả `IReadOnlyList`/`IReadOnlyDictionary`, 0 downcast, 0 `override` rỗng. | `Assets/Scripts/Core/Entities/`; Phần **2.4** | **Đạt (100%)** |
| **`4.5`** | Sơ đồ Hành vi Động ($\ge 2$ sơ đồ PlantUML: Sequence + State Machine) | 2 sơ đồ PlantUML chi tiết + bản xuất `.png`/`.svg` có `Event [Guard] / Action`, trạng thái bị vô hiệu/cấm, Cooldown Ready, Công thành Thành trì và chuyển pha Boss 1 chiều. | [sequence_turn_action.puml](uml/sequence_turn_action.puml), [state_machine.puml](uml/state_machine.puml) (+ `.png`/`.svg`); Phần **3** | **Đạt (100%)** |
| **`4.6`** | Design Pattern GoF ($\ge 3$ mẫu thuộc $\ge 2$ nhóm) kèm Role, Runtime, Live OCP & $\ge 2$ đánh đổi (W) | **5 mẫu GoF thuộc đủ 3 nhóm** (Strategy, Template Method, Decorator [7], Observer, Factory) đều chạy thật trong luồng chính. | `Assets/Scripts/Core/Patterns/`, `AI/`, `Rules/`; Phần **4** | **Đạt (100%)** |
