# IronHex: Tactical Siege (`HexStrategy_Nhom21_v2026`)

> **Học phần:** Bài tập lớn Lập trình hướng đối tượng (**MI4090** — ĐHBK Hà Nội)  
> **Quy mô nhóm:** 01 sinh viên (Nhóm 21)  
> **Phân nhánh:** Game Chiến thuật theo lượt trên bản đồ lục giác 2D (*Hex-grid Turn-based Tactical Strategy*)  
> **Công nghệ & Nền tảng:** C# + Unity 2D (`Unity 6000.6.10f1`), đóng gói chạy độc lập trên **Windows 64-bit (`.exe`)**

---

## 1. Giới thiệu & Luật chơi Cốt lõi

**IronHex: Tactical Siege** là trò chơi chiến thuật theo lượt trên lưới lục giác **Pointy-Top (Axial/Cube)** mang phong cách chiến tranh trung cổ, tập trung vào tư duy vị trí, quản lý điểm di chuyển (`MP`), khắc chế binh chủng, tận dụng địa hình và phối hợp kỹ năng:

- **Tam giác Vũ khí Trung cổ:** `Sword > Axe > Lance > Sword` (+25% khi khắc chế, −20% khi bị khắc chế).
- **Hệ thống Điểm Di chuyển (`MP`), Sức tấn công theo MP & Chi phí Địa hình (đọc từ `balance.json`):**
  - **Cơ động cao (`3 MP`):** `Sword`, `Lance`, `Archer` — có thể đi 3 ô `Plain`, hoặc kết hợp `1 Plain (1 MP) + 1 Forest/Hill (2 MP)` trong cùng lượt.
  - **Hạng nặng (`2 MP`):** `Axe`, `Shield`, `Boss` — bước vào `Forest`/`Hill` (`2 MP`) tiêu tốn trọn vẹn MP trong lượt.
  - **MP tỉ lệ thuận sức tấn công (`remainingMpAttackBonusPerPoint = 0.08`):** Đơn vị còn càng nhiều `MP` khi tấn công chủ động thì sức tấn công càng cao (`+8% ATK / MP còn lại`: đứng yên 3 MP được **+24%**, 2 MP được **+16%**, vừa chạy hết 0 MP là **+0%**; không áp dụng cho phản công). Bonus sát thương từ MP hiển thị trực tiếp trên `CombatPreviewPanel` và HUD.
  - **Chi phí ô địa hình:** `Plain = 1 MP (+0 DEF)`, `Forest = 2 MP (+3 DEF)`, `Hill = 2 MP (+2 DEF, +10% ATK, +1 tầm bắn Cung thủ)`, `Obstacle = 999` (chặn di chuyển & đâm xuyên).
  - **Di chuyển nhiều bước theo MP còn lại:** Chừng nào đơn vị còn sống, chưa kết thúc hành động (`!HasActed`) và còn `RemainingMovePoints > 0`, người chơi có thể di chuyển nhiều bước liên tiếp trong lượt; HUD hiển thị trực quan thanh `MP hiện tại / MP tối đa (+X% ATK)`, bản đồ hiện nhãn chi phí `1MP / 2MP / 3MP` trên ô khả thi, preview đường đi `-X MP` khi trỏ chuột và báo lý do rõ ràng nếu thiếu MP hoặc bị chặn lối.
- **5 Binh chủng Người chơi + 1 Thủ lĩnh Boss:**
  - **Kiếm (`Sword` — `105 HP`, `23 ATK`, `8 DEF`, `3 MP`):** Tiên phong cơ động; Kỹ năng 2 *Tụ Lực Kiếm (`AttackBuffSkill` / `BladeFocusSkill`, CD 3)* tăng +35% ATK và đánh ngay trong cùng lượt (`EndsCasterTurn = false`).
  - **Rìu (`Axe` — `115 HP`, `28 ATK`, `6 DEF`, `2 MP`):** Sát thương cận chiến cao nhất quân thường; Kỹ năng 2 *Chém Quay (`WhirlwindSkill`, CD 4)* gây sát thương AoE 6 ô kề (`0.85×`) không bị phản công và **hồi +2 HP cho mỗi mục tiêu địch trúng chiêu** (kẹp `<= MaxHP`).
  - **Thương (`Lance` — `110 HP`, `24 ATK`, `9 DEF`, `3 MP`):** Công thủ toàn diện; Kỹ năng 2 *Đâm Xuyên (`PiercingThrustSkill`, CD 4)* đâm thẳng tia 2 ô (`0.90×`, dừng trước `Obstacle`, không phản công) và làm **đơn vị địch trúng chiêu bị giảm 1 MP trong đúng 1 lượt kế tiếp (`PendingMpPenalty`, không làm giảm `MaxMP` gốc)** và tự hồi đầy MP ở lượt sau đó (lưu bền vững qua Save/Load 5 ô & reset sạch khi Replay).
  - **Cung (`Archer` — `80 HP`, `22 ATK`, `4 DEF`, `3 MP`):** Tầm xa `2..2` ô (`2..3` ô trên `Hill`), **không bị đơn vị cận chiến phản công**; Kỹ năng 2 *Bắn Nhảy Lùi (`RetreatShotSkill`, CD 4)* bắn (`0.96×`) rồi nhảy lùi tối đa 2 ô.
  - **Khiên (`Shield` — `135 HP`, `17 ATK`, `14 DEF`, `2 MP`):** Giữ tuyến trước; Kỹ năng 2 *Khiên Chắn Đồng Đội (`GuardSkill`, CD 5)* tạo khiên đỡ 1 lần sát thương (`0 ST`) cho bản thân và đồng minh 1 ô xung quanh (6 ô kề).
  - **Thủ lĩnh (`Boss` — Màn 7, `280 HP` gốc / `294 HP` với `statMultiplier 1.05`, `33 ATK` gốc / `35 ATK`, `12 DEF` gốc / `13 DEF`, `2 MP`):** Tự động chuyển sang **Pha 2 (Cuồng nộ / Cố thủ)** khóa một chiều khi `CurrentHp * 2 <= MaxHp` (`<= 140 HP` gốc / `<= 147 HP` ở Màn 7), sở hữu *Địa Chấn Thiết Giáp (`SiegeQuakeSkill`, CD 3)*.
  - Mọi binh chủng đều có Kỹ năng 1 *Hồi Máu (`HealSkill`)* (`+25 HP`, tầm `0..1`, **tối đa 1 lần/trận**). Người chơi còn có **2 Kỹ năng Chiến thuật Chỉ huy**: *Pháo Bắn Đá (`StoneBarrageSkill`, tầm `1..6`, CD `5`, base `26`)* và *Mưa Tên Lửa (`FireArrowVolleySkill`, tầm `1..7`, CD `4`, base `21`)*.
- **Đội hình trước trận theo slot cố định & Định danh Chỉ huy:** Khi chọn **"Chiến dịch mới"** ở Menu chính, hộp thoại `"Tên của ngài là:"` yêu cầu nhập tên chỉ huy (`1–20` ký tự sau khi cắt khoảng trắng hai đầu), lưu bền vững trong hồ sơ chiến dịch và hiển thị trên HUD, bảng kết quả, ô lưu và Bảng Xếp hạng Top 10 riêng cho từng màn. Từ Menu chính có thể bấm **"Tiếp tục (Màn X)"** để vào thẳng màn cao nhất đã mở khóa (phân biệt rõ với **"Tải trận đã lưu"** cho **5 ô lưu độc lập**). Khi vào `SquadPrepPanel` mới, hàng chờ đội hình bắt đầu ở trạng thái **trống (`0/N` slot)** để người chơi chủ động chọn `1..maxSquadSlots` (`4–6` slot) từ 5 binh chủng rồi tự do xếp/hoán đổi vị trí trong **2 hàng đầu** ở pha `SquadPrep` → `ConfirmDeployment`.
- **Chiến dịch 7 màn chơi Mở khóa Tuần tự, Thủ thành Thành trì, Độ khó & Hướng dẫn Lần đầu (Không giới hạn lượt đi):** Ban đầu mở khóa **Màn 1**; chiến thắng Màn N sẽ mở khóa Màn N+1 (lưu bền vững trong `campaign_profile.json`), kết hợp **Tiêu diệt (`Elimination` — Màn 1–4)**, **Thủ thành có Thành trì/Cổng thành cố định (`Defense` — Màn 5–6 với HP/DEF riêng; `HP <= 0` → Thua, `VICTORY` chỉ đạt khi diệt hết địch và Thành trì còn `HP > 0`)**, và **Công thành / Boss (`BossKill` — Màn 7)** — không có điều kiện thua do hết lượt (`MaxTurns`), chỉ giữ `ParTurns` để tính thưởng điểm BXH. Menu chính hiển thị **Logo `IronHex: Tactical Siege`** phong cách chiến tranh trung cổ cùng mục **Cài đặt (`SettingsPanel`)** cho phép chọn **3 mức độ khó (`Dễ`, `Trung bình`, `Khó`)** ảnh hưởng trực tiếp tới chỉ số địch (`0.85×` / `1.00×` / `1.15×`), độ sắc bén/ưu tiên kỹ năng của AI và **hệ số nhân điểm BXH (`0.80×` / `1.00×` / `1.50×`, đọc từ `balance.json`)**, thanh trượt `BGM`/`SFX`, và ô nhập mã mở khóa **`202418848`**. Khung mô tả màn ở `SquadPrepPanel` hiển thị gọn tối đa 3 dòng (`Màn X/7`, `Mục tiêu`, `Bản đồ | Lượt chuẩn`). Màn 1 tích hợp hướng dẫn tương tác nền đặc trên cùng (`Level1TutorialView` — **4 bước** tại Chọn quân + **8 bước** trong trận gồm bước di chuyển đầu tiên và thẻ nhấn mạnh chỉ số **MP bị trừ & +8% ATK/MP**) chỉ tự chạy ở **lần chơi đầu tiên** kèm nút nhỏ `? Hướng dẫn` / `? HD` để xem lại bất kỳ lúc nào; khi kỹ năng có hồi chiêu vừa hồi xong ở đầu lượt, HUD và quân cờ sẽ phát sáng viền vàng, hiện huy hiệu sẵn sàng và phát âm thanh thông báo.

---

## 2. Kiến trúc 3 Tầng (Assembly Definitions) & Mẫu Thiết kế

Dự án tách biệt nghiêm ngặt thành 3 tầng thông qua `.asmdef`, **không dùng Singleton toàn cục** cho Core Logic, mọi phụ thuộc tiêm qua **Constructor Injection** tại `GameBootstrap`:

```text
Assets/Scripts/
├── Core/  (HexStrategy.Core.asmdef — noEngineReferences: true, 0 UnityEngine, 0 System.IO)
│   ├── Entities/    # Unit, SwordUnit, AxeUnit, LanceUnit, ArcherUnit, ShieldUnit, BossUnit,
│   │                # DefenseStructure, DifficultyLevel/Config, CampaignProfile, HexCoord, HexGrid,
│   │                # HexTile, BattleSession, BattleSnapshot, MovePreview, CombatPreview, SkillPreview,
│   │                # SkillBase, TacticalAoESkillBase, 9 kỹ năng, StatusBuff...
│   ├── Rules/       # TurnManager, RuleEngine, Pathfinder (Dijkstra + A* + MinHeap), MoveValidator,
│   │                # VictoryEvaluator, ScoreCalculator, SquadSetupValidator, HighScoreService (Top 10/màn)
│   ├── AI/          # AIStrategyBase (Template Method + theo dõi Độ khó), AggressiveAI, TriangleHunterAI, BossAI
│   ├── Patterns/    # UnitFactory, BaseDamageCalculator, DamageCalculatorDecorator + 7 Concrete Decorators
│   ├── Interfaces/  # IInputProvider, ISaveStorage, ICampaignProfileStorage, IGameObserver, IPathfinder,
│   │                # IAIStrategy, ISkill, IDamageCalculator, IUnitFactory, IBalanceRepository, ILevelRepository
│   └── Exceptions/  # GameException -> InvalidMoveException, InvalidLevelDataException, SaveCorruptedException
├── Data/  (HexStrategy.Data.asmdef — noEngineReferences: true, 0 UnityEngine; chỉ tham chiếu Core & nhận string path DI)
│   └── JsonBalanceLoader, JsonLevelLoader, JsonSaveStorage (5 ô lưu nguyên tử .tmp, campaign_profile.json, highscores.json v2.0), SaveSlotModels (ISaveSlotStorage), JsonValidationHelper
└── App/   (HexStrategy.App.asmdef -> tham chiếu Core, Data, Unity.InputSystem)
    ├── Bootstrap/   # GameBootstrap (Composition Root), BattleController, CampaignProgressionService, AppSettingsAndAudioCoordinator,
    │                # SaveSlotCoordinator, TutorialFlowCoordinator, BattleCommandDispatcher, BattleInputRouter, UserFacingErrorFormatter
    ├── Input/       # UnityInputAdapter (: IInputProvider), HexCoordinateMapper
    ├── View/        # BattleView*, HudView (Thin Coordinator + Presenters/: MainMenuPresenter, SettingsAndProfilePresenter, SquadPrepPresenter,
    │                # HighScoreTabPresenter, BattleHudPresenter, SkillTooltipPresenter, SaveLoadModalPresenter), Level1TutorialView*, SpriteFactories
    ├── Audio/       # AudioController (: IGameObserver, gồm SkillReady chime), AudioMixState, ProceduralAudioClipFactory
    └── Editor/      # IronHexSceneUiBuilder (Editor-only, sinh PNG/UI, không đóng gói vào bản .exe)
```

**5 Mẫu Design Pattern GoF thực chạy trong vòng lặp game (đủ 3 nhóm):**
1. **Factory** (*Creational*): `IUnitFactory` / `UnitFactory` tạo đơn vị & kỹ năng từ `balance.json` và khôi phục từ `UnitSnapshot`.
2. **Decorator** (*Structural*): `IDamageCalculator` + `BaseDamageCalculator` + **7 Decorator** (`RemainingMpAttack`, `AttackBuff`, `Triangle`, `Terrain`, `Flanking`, `GuardShield`, `CounterAttack`).
3. **Strategy** (*Behavioral*): `IAIStrategy` (`AggressiveAI`, `TriangleHunterAI`, `BossAI`) và đa hình kỹ năng `ISkill`.
4. **Template Method** (*Behavioral*): `AIStrategyBase.DecideAction(...)` và `TacticalAoESkillBase`.
5. **Observer** (*Behavioral*): `IGameObserver` + `TurnManager` phát sự kiện tới `BattleView` (ghi & phát hoạt ảnh lượt Địch từng quân một), `HudView`, `AudioController`, `GameBootstrap`.

---

## 3. Hướng dẫn Chạy Clean-Room (≤ 3 phút)

### Cách 1: Chạy trực tiếp bản đóng gói Windows (`.exe`) — Khuyến nghị khi chấm
1. Giải nén / mở thư mục gói sản phẩm **`SanPham/`** (đảm bảo giữ nguyên `HexStrategy_Nhom21_v2026.exe`, `HexStrategy_Nhom21_v2026_Data/`, `MonoBleedingEdge/`, `UnityPlayer.dll` trong cùng thư mục).
2. Nhấp đúp **`HexStrategy_Nhom21_v2026.exe`** để khởi chạy ngay — không cần cài đặt Unity hay sửa bất kỳ đường dẫn nào.
3. **Tệp dữ liệu ngoài (có thể chỉnh sửa không cần biên dịch lại):**
   - Cân bằng đơn vị / địa hình / kỹ năng: `HexStrategy_Nhom21_v2026_Data/StreamingAssets/config/balance.json`
   - 7 màn chơi chiến dịch: `HexStrategy_Nhom21_v2026_Data/StreamingAssets/levels/level_01.json` .. `level_07.json`
4. **Tệp lưu bền vững (tự động tạo khi chơi trên Windows):**
   - Hồ sơ chiến dịch (tên chỉ huy, tiến trình mở khóa màn, **mức độ khó** & **cờ đã hoàn thành hướng dẫn lần đầu**): `%USERPROFILE%\AppData\LocalLow\<CompanyName>\HexStrategy_Nhom21_v2026\campaign_profile.json`
   - 5 ô lưu trạng thái trận đấu (gồm cả HP Thành trì & độ khó): `%USERPROFILE%\AppData\LocalLow\<CompanyName>\HexStrategy_Nhom21_v2026\saves\save_slot_1.json` .. `save_slot_5.json`
   - Bảng điểm cao Top 10 riêng cho từng màn 1..7 (`schemaVersion: "2.0"`): `%USERPROFILE%\AppData\LocalLow\<CompanyName>\HexStrategy_Nhom21_v2026\highscores.json`

### Cách 2: Mở & Build từ mã nguồn bằng Unity Editor
1. Cài đặt **Unity Hub** và **Unity Editor `6000.6.10f1`** (module *Windows Build Support*).
2. Mở thư mục dự án `HexStrategy_Nhom21_v2026` trong Unity Hub.
3. Mở scene chính `Assets/Scenes/SampleScene.unity`.
4. *(Khi cần dựng/đồng bộ lại UI mới nhất)* Vào menu **`Tools → IronHex → Build Complete UI & Wire Scene`**, nhấn **`Ctrl + S`** lưu scene rồi nhấn **Play**.
5. *(Tùy chọn)* Build Windows `.exe`: `File → Build Profiles → Windows → Build`.

---

## 4. Bảng Phím Điều khiển & Thao tác trên Windows

| Thao tác / Phím | Chức năng | Ghi chú |
| :--- | :--- | :--- |
| **Chuột trái (`LMB`)** | Chọn quân / Xếp vị trí đầu trận (2 hàng đầu) / Di chuyển nhiều bước theo MP (ô xanh) / Tấn công ô đỏ (hoặc cam Flank) / Thi triển kỹ năng lên ô tím | Trỏ chuột (*Hover*) vào địch trong tầm hiện **Combat Preview**; trỏ vào ô đất hiện **chi phí MP đường đi / địa hình** (`-X MP → Còn Y/Z MP`) hoặc báo lý do **thiếu MP / bị chặn**. |
| **Chuột phải (`RMB`)** | Hủy chế độ kỹ năng hoặc bỏ chọn đơn vị hiện tại | Không tiêu tốn lượt. |
| **`1` / `2`** | Bật / tắt Kỹ năng 1 (*Hồi Máu*, 1 lần/trận) hoặc Kỹ năng 2 đặc trưng của đơn vị đang chọn | Hỗ trợ cả phím số trên và Numpad. |
| **`3` / `4`** | Bật / tắt Kỹ năng Chiến thuật Chỉ huy 1 (*Pháo Bắn Đá*) / 2 (*Mưa Tên Lửa*) | Thi triển trong `PlayerPhase` trên ô địch thuộc tầm. |
| **`Space` hoặc `E`** | Chờ (`Wait`) — kết thúc hành động cho đơn vị đang chọn | Đặt `HasActed = true`. |
| **`Tab`** | Chuyển nhanh sang đơn vị đồng minh kế tiếp chưa hành động (`!HasActed`) | Hỗ trợ điều khiển nhanh trên bản đồ lớn. |
| **`Enter`** | Xác nhận đội hình đầu trận (*Bắt đầu trận*) hoặc Kết thúc lượt người chơi (*End Turn*) | Hỗ trợ cả `Return` và `Numpad Enter`. |
| **`WASD` / Phím mũi tên** | Di chuyển camera quan sát chiến trường | Kẹp tự động trong biên bản đồ. |
| **Cuộn chuột (`Scroll`)** | Phóng to / thu nhỏ camera (`Zoom`) | Hữu ích ở màn 5–7 (`13×10` → `15×11`). |
| **`Esc`** | Đóng modal Lưu/Nạp, hủy chọn kỹ năng; nếu không thì mở / đóng **Pause Menu** | Khóa tương tác bàn cờ và giảm nhẹ BGM khi Pause. |
| **`F5` / `F9`** | Mở bảng **Lưu 5 ô lưu** (đặt tên tệp, hoặc xóa vĩnh viễn 1 ô cũ khi đầy) / Mở bảng **Nạp 5 ô lưu** | Chỉ cho phép lưu trong `PlayerPhase`; 5 ô lưu độc lập (`save_slot_1..5.json`). |
| **`H`** | Bật / tắt bảng tra cứu nhanh Luật chơi, Tam giác Vũ khí, Địa hình, MP & Phím tắt | Không ảnh hưởng trạng thái trận. |

---

## 5. Hướng dẫn Chạy Bộ Kiểm thử Tự động (121 NUnit EditMode Test Cases)

Toàn bộ **121 test cases** (**84 Unit Test cases** + **37 Integration & Regression Test cases**) đặt tại `Assets/Tests/EditMode/` (viết theo chuẩn AAA, dùng 5 Fakes/Builders xác định trong `Assets/Tests/EditMode/Fakes/`).

### Chạy trong Unity Editor (Khuyến nghị)
1. Mở dự án trong Unity Editor `6000.6.10f1`.
2. Vào menu **`Window → General → Test Runner`**.
3. Chọn tab **`EditMode`**, nhấn **`Run All`** (chạy *headless*, không cần bấm Play Scene).
4. Kỳ vọng: **121 / 121 PASS (100% xanh)** trong vài giây.

### Chạy bằng dòng lệnh (Unity CLI Batchmode — Windows PowerShell)
*(Đóng Unity Editor trước khi chạy lệnh CLI)*:
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe" `
  -batchmode -nographics -projectPath "." `
  -runTests -testPlatform EditMode `
  -testResults "docs/TestResults_EditMode.xml" `
  -logFile "TestRun_EditMode.log" `
  -quit
```
- **Minh chứng kết quả XML:** [docs/TestResults_EditMode.xml](docs/TestResults_EditMode.xml) *(khi đóng Unity Editor, chạy lệnh trên để xuất/cập nhật tệp XML `121/121 PASS`)*.

### Kiểm tra biên dịch thuần C# bằng .NET SDK
```powershell
dotnet build HexStrategy.Core.csproj -nologo -v minimal
dotnet build HexStrategy.Data.csproj -nologo -v minimal
dotnet build HexStrategy.App.csproj -nologo -v minimal
dotnet build HexStrategy.App.Editor.csproj -nologo -v minimal
dotnet build HexStrategy.Tests.EditMode.csproj -nologo -v minimal
```

---

## 6. Cấu trúc Tài liệu, Sơ đồ UML & Hồ sơ Bàn giao

- [GEMINI.md](GEMINI.md) — Bộ quy tắc kiến trúc 3 tầng, OOP/SOLID và kiểm thử bắt buộc của dự án.
- [docs/01_KhaoSat_GDD.md](docs/01_KhaoSat_GDD.md) — Đặc tả trò chơi (GDD), Luật `R01–R12`, 7 màn chơi và Bảng Cân bằng khớp 100% JSON.
- [docs/02_PhanTich.md](docs/02_PhanTich.md) — Phân tích Use Case, Từ điển Thực thể và Giả mã Thuật toán (Dijkstra, A*, Utility AI).
- [docs/03_ThietKe_OOP.md](docs/03_ThietKe_OOP.md) — Kiến trúc 3 tầng (`Core` & `Data` đều `noEngineReferences: true`, SRP cho tầng `App`), DIP/DI, 6 quan hệ UML, 5 mẫu GoF & phân tích Đánh đổi (W).
- [docs/04_KiemThu_Playtest_BugLog.md](docs/04_KiemThu_Playtest_BugLog.md) — Ma trận Truy vết **121 test cases** (**84 Unit + 37 Integration & Regression** từ `TC-01` đến `TC-121`), Bảng Playtest (10 kịch bản `PT-01..PT-10`, tiêu chí **5.2**), Bug Log (9 lỗi + Regression Tests, tiêu chí **5.2**) & Kịch bản Kiểm định sống (`G_Epistemic`, tiêu chí **5.3**).
- [docs/TestResults_EditMode.xml](docs/TestResults_EditMode.xml) — Minh chứng kết quả chạy bộ kiểm thử NUnit EditMode (`121/121`).
- **`docs/uml/` — 4 sơ đồ PlantUML + bản xuất `.png` & `.svg` đồng bộ 1-1 với mã nguồn:**
  - Use Case Diagram: [usecase.puml](docs/uml/usecase.puml) | [usecase.png](docs/uml/usecase.png) | [usecase.svg](docs/uml/usecase.svg)
  - Class Diagram: [class_diagram.puml](docs/uml/class_diagram.puml) | [class_diagram.png](docs/uml/class_diagram.png) | [class_diagram.svg](docs/uml/class_diagram.svg)
  - Sequence Diagram: [sequence_turn_action.puml](docs/uml/sequence_turn_action.puml) | [sequence_turn_action.png](docs/uml/sequence_turn_action.png) | [sequence_turn_action.svg](docs/uml/sequence_turn_action.svg)
  - State Machine Diagram: [state_machine.puml](docs/uml/state_machine.puml) | [state_machine.png](docs/uml/state_machine.png) | [state_machine.svg](docs/uml/state_machine.svg)

![Sơ đồ Lớp UML — IronHex: Tactical Siege](docs/uml/class_diagram.png)
