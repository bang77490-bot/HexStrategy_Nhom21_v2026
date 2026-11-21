# IronHex: Tactical Siege (`HexStrategy_Nhom21_v2026`)

> **Học phần:** Bài tập lớn Lập trình hướng đối tượng (**MI4090** — ĐHBK Hà Nội)  
> **Quy mô nhóm:** 01 sinh viên (Nhóm 21)  
> **Phân nhánh:** Game Chiến thuật theo lượt trên bản đồ lục giác 2D (*Hex-grid Turn-based Tactical Strategy*)  
> **Công nghệ & Nền tảng:** C# + Unity 2D (`Unity 6000.6.10f1`), đóng gói chạy độc lập trên **Windows 64-bit (`.exe`)**

---

## 1. Giới thiệu & Luật chơi Cốt lõi

**IronHex: Tactical Siege** là trò chơi chiến thuật theo lượt trên lưới lục giác **Pointy-Top (Axial/Cube)**, tập trung vào tư duy vị trí, khắc chế binh chủng, tận dụng địa hình và phối hợp kỹ năng — không có yếu tố may rủi hay tiền tệ mua quân:

- **Tam giác Vũ khí Trung cổ:** `Sword > Axe > Lance > Sword` (+25% khi khắc chế, −20% khi bị khắc chế).
- **5 Binh chủng Người chơi + 1 Thủ lĩnh Boss (0 Berserker):**
  - **Kiếm (`Sword`):** Tiên phong cân bằng; Kỹ năng 2 *Tụ Lực Kiếm (`BladeFocusSkill`)* tăng +35% ATK đánh ngay trong cùng lượt.
  - **Rìu (`Axe`):** Sát thương vật lý cao nhất; Kỹ năng 2 *Chém Quay (`WhirlwindSkill`)* gây sát thương AoE 6 ô kề không bị phản công.
  - **Thương (`Lance`):** Công thủ toàn diện; Kỹ năng 2 *Đâm Xuyên (`PiercingThrustSkill`)* đâm thẳng tia 2 ô (bị chặn bởi `Obstacle`).
  - **Cung (`Archer`):** Tầm xa 2 ô (+1 tầm trên `Hill`), **không bị đơn vị cận chiến phản công**; Kỹ năng 2 *Bắn Nhảy Lùi (`RetreatShotSkill`)* vừa bắn vừa nhảy lùi tối đa 2 ô.
  - **Khiên (`Shield`):** Máu và giáp cao giữ tuyến trước; Kỹ năng 2 *Khiên Chắn Đồng Đội (`GuardSkill`)* tạo khiên chặn 1 đòn (0 sát thương) cho bản thân và đồng minh 6 ô kề.
  - **Thủ lĩnh (`Boss` — Màn 7):** `270` HP gốc (`284` HP ở Màn 7 với `statMultiplier 1.05`), tự động chuyển sang **Pha 2 (Cuồng nộ / Cố thủ)** một chiều khi `HP <= 50%` (`<= 135 HP` gốc / `<= 142 HP` ở Màn 7), sở hữu *Địa Chấn Thiết Giáp (`SiegeQuakeSkill`)*.
  - Mọi binh chủng đều có Kỹ năng 1 *Hồi Máu (`HealSkill`)* (+25 HP, giới hạn 1 lần/trận). Ngoài ra người chơi có **2 Kỹ năng Chiến thuật Chỉ huy** dùng trên toàn chiến trường: *Pháo Bắn Đá (`StoneBarrageSkill`, tầm 1–6)* và *Mưa Tên Lửa (`FireArrowVolleySkill`, tầm 1–7)*.
- **Đội hình trước trận (Không tiền tệ):** Chọn quân theo giới hạn slot cố định (`4–6` slot tùy màn) và tự do xếp vị trí trong **2 hàng đầu** (`SquadPrep` → `ConfirmDeployment`).
- **Chiến dịch 7 màn chơi JSON (`level_01.json` .. `level_07.json`):** Kết hợp 3 loại mục tiêu: **Tiêu diệt (`Elimination` — Màn 1–4)**, **Thủ thành (`Defense` — Màn 5–6)**, và **Công thành / Boss (`BossKill` — Màn 7)**.

---

## 2. Kiến trúc 3 Tầng (Assembly Definitions) & Mẫu Thiết kế

Dự án tách biệt nghiêm ngặt thành 3 tầng thông qua `.asmdef`, **không dùng Singleton toàn cục** cho Core Logic, mọi phụ thuộc tiêm qua **Constructor Injection** tại `GameBootstrap`:

```text
Assets/Scripts/
├── Core/  (HexStrategy.Core.asmdef — noEngineReferences: true, 0 UnityEngine, 0 System.IO)
│   ├── Entities/    # Unit, ArcherUnit, BossUnit, HexCoord, HexGrid, HexTile, BattleSession,
│   │                # SkillBase, TacticalAoESkillBase, 9 kỹ năng, StatusBuff, BalanceConfig, LevelDefinition...
│   ├── Rules/       # TurnManager, RuleEngine, Pathfinder (Dijkstra + A* + MinHeap), MoveValidator,
│   │                # VictoryEvaluator, ScoreCalculator, SquadSetupValidator, HighScoreService
│   ├── AI/          # AIStrategyBase (Template Method), AggressiveAI, TriangleHunterAI, BossAI
│   ├── Patterns/    # UnitFactory, BaseDamageCalculator, DamageCalculatorDecorator + 6 Concrete Decorators
│   ├── Interfaces/  # IInputProvider, ISaveStorage, IGameObserver, IPathfinder,
│   │                # IAIStrategy, ISkill, IDamageCalculator, IUnitFactory, IBalanceRepository, ILevelRepository
│   └── Exceptions/  # GameException -> InvalidMoveException, InvalidLevelDataException, SaveCorruptedException
├── Data/  (HexStrategy.Data.asmdef -> chỉ tham chiếu HexStrategy.Core)
│   └── JsonBalanceLoader, JsonLevelLoader, JsonSaveStorage (ghi nguyên tử .tmp), JsonValidationHelper
└── App/   (HexStrategy.App.asmdef -> tham chiếu Core, Data, Unity.InputSystem)
    ├── Bootstrap/   # GameBootstrap (Composition Root), BattleController, UserFacingErrorFormatter
    ├── Input/       # UnityInputAdapter (: IInputProvider), HexCoordinateMapper
    ├── View/        # BattleView*, HudView*, Level1TutorialView*, ProceduralHexSpriteFactory*, ProceduralUiSpriteFactory (* tách partial theo trách nhiệm)
    ├── Audio/       # AudioController (: IGameObserver), AudioMixState, AudioCueResolver, ProceduralAudioClipFactory
    └── Editor/      # IronHexSceneUiBuilder (Editor-only, không đóng gói vào bản .exe)
```

**5 Mẫu Design Pattern GoF thực chạy trong vòng lặp game (đủ 3 nhóm):**
1. **Factory** (*Creational*): `IUnitFactory` / `UnitFactory` tạo đơn vị & kỹ năng từ `balance.json` và khôi phục từ `UnitSnapshot`.
2. **Decorator** (*Structural*): `IDamageCalculator` + `BaseDamageCalculator` + 6 Decorator (`AttackBuff`, `Triangle`, `Terrain`, `Flanking`, `GuardShield`, `CounterAttack`).
3. **Strategy** (*Behavioral*): `IAIStrategy` (`AggressiveAI`, `TriangleHunterAI`, `BossAI`) và đa hình kỹ năng `ISkill`.
4. **Template Method** (*Behavioral*): `AIStrategyBase.DecideAction(...)` và `TacticalAoESkillBase`.
5. **Observer** (*Behavioral*): `IGameObserver` + `TurnManager` phát sự kiện tới `BattleView`, `HudView`, `AudioController`, `GameBootstrap`.

---

## 3. Hướng dẫn Chạy Clean-Room (≤ 3 phút)

### Cách 1: Chạy trực tiếp bản đóng gói Windows (`.exe`) — Khuyến nghị khi chấm
1. Giải nén / mở thư mục gói sản phẩm **`SanPham/`** (đảm bảo giữ nguyên `HexStrategy_Nhom21_v2026.exe`, `HexStrategy_Nhom21_v2026_Data/`, `MonoBleedingEdge/`, `UnityPlayer.dll` trong cùng thư mục).
2. Nhấp đúp **`HexStrategy_Nhom21_v2026.exe`** để khởi chạy ngay — không cần cài đặt Unity hay sửa bất kỳ đường dẫn nào.
3. **Tệp dữ liệu ngoài (có thể chỉnh sửa không cần biên dịch lại):**
   - Cân bằng đơn vị / địa hình / kỹ năng: `HexStrategy_Nhom21_v2026_Data/StreamingAssets/config/balance.json`
   - 7 màn chơi chiến dịch: `HexStrategy_Nhom21_v2026_Data/StreamingAssets/levels/level_01.json` .. `level_07.json`
4. **Tệp lưu bền vững (tự động tạo khi chơi trên Windows):**
   - Trạng thái Save trận đấu: `%USERPROFILE%\AppData\LocalLow\<CompanyName>\HexStrategy_Nhom21_v2026\saves\save_slot_1.json`
   - Bảng điểm cao Top 10: `%USERPROFILE%\AppData\LocalLow\<CompanyName>\HexStrategy_Nhom21_v2026\highscores.json`

### Cách 2: Mở & Build từ mã nguồn bằng Unity Editor
1. Cài đặt **Unity Hub** và **Unity Editor `6000.6.10f1`** (module *Windows Build Support*).
2. Mở thư mục dự án `HexStrategy_Nhom21_v2026` trong Unity Hub.
3. Mở scene chính `Assets/Scenes/SampleScene.unity` và nhấn **Play**.
4. *(Tùy chọn)* Build Windows `.exe`: `File → Build Profiles → Windows → Build`.

---

## 4. Bảng Phím Điều khiển & Thao tác trên Windows

| Thao tác / Phím | Chức năng | Ghi chú |
| :--- | :--- | :--- |
| **Chuột trái (`LMB`)** | Chọn quân / Xếp vị trí đầu trận (2 hàng đầu) / Di chuyển tới ô xanh / Tấn công ô đỏ / Thi triển kỹ năng lên ô tím | Di chuột (*Hover*) vào địch trong tầm sẽ hiện **Combat Preview** (dự báo sát thương, Tam giác, `Flanking`, phản công). |
| **Chuột phải (`RMB`)** | Hủy chế độ kỹ năng hoặc bỏ chọn đơn vị hiện tại | Không tiêu tốn lượt. |
| **`1` / `2`** | Bật / tắt Kỹ năng 1 (*Hồi Máu*) hoặc Kỹ năng 2 đặc trưng của đơn vị đang chọn | Hỗ trợ cả phím số trên và Numpad. |
| **`3` / `4`** | Bật / tắt Kỹ năng Chiến thuật Chỉ huy 1 (*Pháo Bắn Đá*) / 2 (*Mưa Tên Lửa*) | Thi triển trong `PlayerPhase` trên ô địch thuộc tầm. |
| **`Space` hoặc `E`** | Chờ (`Wait`) — kết thúc hành động cho đơn vị đang chọn | Đặt `HasActed = true`. |
| **`Tab`** | Chuyển nhanh sang đơn vị đồng minh kế tiếp chưa hành động (`!HasActed`) | Hỗ trợ điều khiển nhanh trên bản đồ lớn. |
| **`Enter`** | Xác nhận đội hình đầu trận (*Bắt đầu trận*) hoặc Kết thúc lượt người chơi (*End Turn*) | Hỗ trợ cả `Return` và `Numpad Enter`. |
| **`WASD` / Phím mũi tên** | Di chuyển camera quan sát chiến trường | Kẹp tự động trong biên bản đồ. |
| **Cuộn chuột (`Scroll`)** | Phóng to / thu nhỏ camera (`Zoom`) | Hữu ích ở màn 5–7 (`13×10` → `15×11`). |
| **`Esc`** | Hủy chọn kỹ năng; nếu không chọn kỹ năng thì mở / đóng **Pause Menu** | Khóa tương tác bàn cờ và giảm nhẹ BGM khi Pause. |
| **`F5` / `F9`** | Lưu nhanh (`Save → save_slot_1.json`) / Nạp nhanh (`Load ← save_slot_1.json`) | Chỉ cho phép lưu trong `PlayerPhase`. |
| **`H`** | Bật / tắt bảng tra cứu nhanh Luật chơi, Tam giác Vũ khí, Địa hình & Phím tắt | Không ảnh hưởng trạng thái trận. |

---

## 5. Hướng dẫn Chạy Bộ Kiểm thử Tự động (72 NUnit EditMode Test Cases)

Toàn bộ **72 test cases** (**54 Unit Test cases** + **18 Integration & Regression Test cases**) đặt tại `Assets/Tests/EditMode/` (viết theo chuẩn AAA, dùng 4 Fakes xác định trong `Assets/Tests/EditMode/Fakes/`).

### Chạy trong Unity Editor (Khuyến nghị)
1. Mở dự án trong Unity Editor `6000.6.10f1`.
2. Vào menu **`Window → General → Test Runner`**.
3. Chọn tab **`EditMode`**, nhấn **`Run All`** (chạy *headless*, không cần bấm Play Scene).
4. Kỳ vọng: **72 / 72 PASS (100% xanh)** trong vài giây.

### Chạy bằng dòng lệnh (Unity CLI Batchmode — Windows PowerShell)
*(Đóng Unity Editor trước khi chạy lệnh CLI)*:
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe" `
  -batchmode -nographics -projectPath "." `
  -runTests -testPlatform EditMode `
  -testResults "TestResults_EditMode.xml" `
  -logFile "TestRun_EditMode.log"
```

### Kiểm tra biên dịch thuần C# bằng .NET SDK
```powershell
dotnet build HexStrategy.Tests.EditMode.csproj -nologo -v minimal
```

---

## 6. Cấu trúc Tài liệu & Hồ sơ Bàn giao

- [GEMINI.md](GEMINI.md) — Bộ quy tắc kiến trúc 3 tầng, OOP/SOLID và kiểm thử bắt buộc của dự án.
- [docs/01_KhaoSat_GDD.md](docs/01_KhaoSat_GDD.md) — Đặc tả trò chơi (GDD), Luật `R01–R12`, 7 màn chơi và Bảng Cân bằng khớp 100% JSON.
- [docs/02_PhanTich.md](docs/02_PhanTich.md) — Phân tích Use Case, Từ điển Thực thể và Giả mã Thuật toán (Dijkstra, A*, Utility AI).
- [docs/03_ThietKe_OOP.md](docs/03_ThietKe_OOP.md) — Kiến trúc 3 tầng, DIP/DI, 6 quan hệ UML, 5 mẫu GoF & phân tích Đánh đổi (W).
- [docs/04_KiemThu_Playtest_BugLog.md](docs/04_KiemThu_Playtest_BugLog.md) — Ma trận Truy vết 72 test cases, Bảng Playtest (10 kịch bản), Bug Log (5 lỗi + Regression Tests) & Kịch bản Kiểm định sống (`G_Epistemic`).
- `docs/uml/` — 4 sơ đồ PlantUML đồng bộ 1-1 với mã nguồn: `usecase.puml`, `class_diagram.puml`, `sequence_turn_action.puml`, `state_machine.puml`.
