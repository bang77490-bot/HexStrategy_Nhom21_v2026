# BƯỚC 2: PHÂN TÍCH TRÒ CHƠI & THUẬT TOÁN (`IronHex: Tactical Siege`)

> **Dự án:** `IronHex: Tactical Siege` (`HexStrategy_Nhom21_v2026`)
> **Học phần:** Bài tập lớn Lập trình hướng đối tượng (MI4090 – ĐHBK Hà Nội), nhóm 01 sinh viên
> **Tài liệu nguồn đối chiếu:** `GEMINI.md`, `docs/01_KhaoSat_GDD.md`, `docs/uml/usecase.puml`
> **Phạm vi:** Phân tích chức năng – màn chơi (`3.1`), từ điển lớp thực thể & Value Object (`3.2`), giả mã thuật toán cốt lõi & AI (`3.3`) đồng bộ 100% với mã nguồn `HexStrategy.Core`, `balance.json` và `levels/level_01..07.json`.

---

## Phần 1 — Màn chơi & Use Case (`3.1`)

### 1.1. Cây phân cấp chức năng (Functional Hierarchy Tree)

Toàn bộ chức năng của `IronHex: Tactical Siege` được phân rã theo 4 phân hệ nghiệp vụ khép kín, tách biệt tuyệt đối giữa tầng trình diễn (`HexStrategy.App`), tầng dữ liệu (`HexStrategy.Data`) và lõi luật thuần C# (`HexStrategy.Core`):

```mermaid
flowchart TD
    ROOT["IronHex: Tactical Siege"]

    ROOT --> M1["1. Menu, Cài đặt & Xếp hạng"]
    ROOT --> M2["2. Chiến dịch, Chọn Quân & Dàn trận (SquadPrep)"]
    ROOT --> M3["3. Điều hành Chiến trường Theo lượt"]
    ROOT --> M4["4. Phiên chơi, Lưu/Nạp & Tổng kết"]

    M1 --> M1_1["1.1 Menu chính: Logo, Tiếp tục Màn cao nhất, Chiến dịch mới (UC01)"]
    M1 --> M1_2["1.2 Cài đặt BGM/SFX, 3 Mức Độ khó & Bảng Phím tắt (UC01a)"]
    M1 --> M1_3["1.3 Xem Bảng Xếp hạng Top 10 theo 7 Tab Màn (UC07)"]

    M2 --> M2_1["2.1 Chọn Màn trong Chiến dịch 7 Màn (UC02)"]
    M2 --> M2_2["2.2 Nạp & Kiểm chứng Màn chơi & Thành trì JSON (UC02a)"]
    M2 --> M2_3["2.3 Chọn Quân (trống 0/N slot -> 4-6 quân) & Dàn quân 2 cột đầu (UC02b)"]

    M3 --> M3_1["3.1 Di chuyển & Hex Pathfinding (UC03a)"]
    M3 --> M3_2["3.2 Tấn công, Tam giác, Flanking & Phản công (UC03b)"]
    M3 --> M3_3["3.3 7 Kỹ năng Đơn vị & 2 Kỹ năng Chiến thuật AoE (UC03c)"]
    M3 --> M3_4["3.4 Pha Địch & Chiến thuật AI 3 Cấp (UC03d)"]
    M3 --> M3_5["3.5 Dự báo Sát thương & Tra cứu Nhanh (UC03e)"]

    M4 --> M4_1["4.1 Tạm dừng, Pause Ducking, Tiếp tục & Chơi lại (UC04)"]
    M4 --> M4_2["4.2 Lưu & Nạp Trạng thái Trận JSON (UC05)"]
    M4 --> M4_3["4.3 Đánh giá Thắng/Thua, Tính Điểm & Chuyển màn (UC06)"]
```

### 1.2. Đặc tả chi tiết 7 Use Cases (`UC01`–`UC07`)

> Sơ đồ Use Case PlantUML tương ứng đặt tại [docs/uml/usecase.puml](uml/usecase.puml) — bản xuất ảnh: [usecase.png](uml/usecase.png) | [usecase.svg](uml/usecase.svg) (3 Actor: `Player`, `AI System`, `Local Storage`; 7 Use Case chính `UC01`–`UC07` cùng các luồng `<<include>>` và `<<extend>>`).

![Sơ đồ Use Case — IronHex: Tactical Siege](uml/usecase.png)

#### `UC01` — Điều hướng Menu chính & Cài đặt Hệ thống
- **Tác nhân:** `Player`
- **Tiền điều kiện:** Ứng dụng khởi chạy thành công trên Windows, `GameBootstrap` đã nạp xong `balance.json` và 7 màn chơi qua `JsonBalanceLoader` / `JsonLevelLoader`.
- **Hậu điều kiện:** Chuyển đúng sang màn chọn chiến dịch, mở thẳng màn cao nhất đã mở qua **"Tiếp tục (Màn X)"**, mở danh sách 5 ô lưu để nạp trận, mở bảng điểm cao 7 tab, chỉnh âm thanh/mức độ khó hoặc thoát ứng dụng sạch (hủy toàn bộ Observer).
- **Luồng chính:** Hiển thị Menu kèm **Logo `IronHex: Tactical Siege`** với **`Tiếp tục (Màn X)`** (vào thẳng `SquadPrepPanel` với màn cao nhất đã mở khóa), `Chiến dịch mới (Chọn màn 1..7)`, `Tải trận đã lưu` (mở modal 5 ô lưu), `Bảng Xếp Hạng (Top 10)`, `Cài đặt` (`SettingsPanel`), `Hướng dẫn [H]`, `Âm thanh: BẬT/TẮT`, `Thoát trò chơi`; `AudioController` phát BGM Menu procedural; người chơi chọn `Chiến dịch mới` → hộp thoại đặt tên `"Tên của ngài là:"` (`1–20` ký tự sau trim, lưu vào `CampaignProfile` / `campaign_profile.json`) → `UC02`.
- **Luồng phụ:** `A1 (UC01a)` mở `SettingsPanel` chỉnh thanh trượt `BGM`/`SFX`, chọn **3 mức độ khó (`Dễ`, `Trung bình`, `Khó`)** (lưu bền vững trong `campaign_profile.json`), hoặc nhập mã mở khóa toàn bộ 7 màn **`202418848`** (`GameBootstrap.TryRedeemUnlockCode`), xem bảng hướng dẫn/phím tắt `[H]`; `A2` nạp/xóa từ 5 ô lưu (`UC05`); `A3` xem/đặt lại BXH từng màn (`UC07`); `A4` thoát sạch.
- **Luồng ngoại lệ:** `E1` thiếu/hỏng `balance.json` → `JsonBalanceLoader` ném `InvalidLevelDataException`, `GameBootstrap` chuyển sang màn `StartupError` thân thiện (hỗ trợ `THỬ NẠP LẠI` / `THOÁT GAME`, 0 `catch {}` rỗng).

#### `UC02` — Chọn Màn chơi, Lập Đội hình & Dàn quân (`SquadPrep`)
- **Tác nhân:** `Player`, `Local Storage`
- **Tiền điều kiện:** Danh sách 7 tệp `level_01.json`..`level_07.json` hợp lệ trong `Assets/StreamingAssets/levels/`.
- **Hậu điều kiện:** `BattleSession` được khởi tạo trong pha `TurnPhase.SquadPrep` (áp dụng hệ số Độ khó cho quân địch và Thành trì cho màn `Defense`), cho phép người chơi di chuyển/hoán đổi vị trí đội hình trong 2 cột xuất quân đầu tiên (`col ∈ {0, 1}`), sau đó gọi `ConfirmDeployment()` chuyển sang `TurnPhase.PlayerPhase`, `Round = 1`.
- **Luồng chính:**
  1. Chọn màn chơi đã mở khóa (`1..UnlockedLevelIndex`, ban đầu chỉ mở Màn 1, thắng Màn N mở Màn N+1 hoặc dùng mã `"202418848"` trong Cài đặt; màn chưa mở bị khóa rõ ràng và chặn bắt đầu trận) → **`<<include>> UC02a`**: `JsonLevelLoader` nạp và kiểm chứng biên lưới, địa hình, thông số Thành trì (`defenseObjective`) & tọa độ quân địch (`R12`), hiển thị đội hình đối thủ dự kiến.
  2. Khi mở `SquadPrepPanel` mới, hàng chờ đội hình bắt đầu ở trạng thái **trống (`0/N` slot)** để người chơi tự tay bấm `+ Thêm` chọn `1..maxSquadSlots` (`4–6`) đơn vị từ 5 lớp (`Sword`, `Axe`, `Lance`, `Archer`, `Shield`) → **`<<include>> UC02b`**: `SquadSetupValidator` xác thực theo `R08`. Riêng Màn 1 tự động hiển thị chuỗi hướng dẫn Chọn quân **4 bước** chỉ trong **lần chơi đầu tiên** (`!HasCompletedSquadPrepTutorial`; luôn có nút nhỏ `? Hướng dẫn` để xem lại).
  3. Trong pha `SquadPrep`, người chơi gọi `TurnManager.RepositionDeploymentUnit()` để di chuyển hoặc hoán đổi vị trí quân trong 2 cột đầu bản đồ (`HexGrid.IsInPlayerDeploymentZone`). Lần đầu chơi Màn 1 (`!HasCompletedBattleTutorial`) tự bật hướng dẫn tương tác **8 bước** trong trận (nền đặc trên khungsortingOrder `50` + dim scrim: Bước 1 đợi xác nhận `BẮT ĐẦU TRẬN`, **Bước 2 đợi di chuyển đầu tiên**, **Bước 3 nhấn mạnh huy hiệu MP bị trừ & +8% ATK/MP**, Bước 4–8 hướng dẫn địa hình & kỹ năng; TopBar luôn có nút `? HD` nhỏ để xem lại).
  4. Nhấn `BẮT ĐẦU TRẬN` (`Enter`) → `TurnManager.ConfirmDeployment()` chuyển sang `TurnPhase.PlayerPhase` (`UC03`).
- **Luồng ngoại lệ:** `E1` dữ liệu màn lỗi → ném `InvalidLevelDataException`; `E2` chọn `0` quân, vượt `maxSquadSlots`, trùng ô hoặc đặt quân ngoài 2 cột đầu / lên `Obstacle` → ném `InvalidMoveException`.

#### `UC03` — Điều khiển Chiến thuật Theo lượt
- **Tác nhân:** `Player`, `AI System`
- **Tiền điều kiện:** `BattleSession` đang ở `TurnPhase.PlayerPhase` hoặc `TurnPhase.EnemyPhase`.
- **Hậu điều kiện:** Mọi lệnh hợp lệ cập nhật đồng bộ `HexGrid`, `Unit`, `BattleMetrics`, phát sự kiện tới `IGameObserver` và chuyển pha đúng chu trình `R09`.
- **Luồng chính (Turn Loop `Input → Validate → Apply → Resolve → Render`):**
  1. Đầu `PlayerPhase`: `TurnManager` gọi `TickTurnStartAndCollectReadySkills()` trên mọi quân `Player` còn sống (khôi phục đầy `MP`) và `TickPlayerTacticalSkillCooldownsAndCollectReady()` trên 2 kỹ năng chiến thuật, ghi `RecentlyReadySkillKeys` để `HudView` & `BattleView` làm nổi bật nút/quân có kỹ năng vừa hồi xong kèm âm thanh `SkillReady`.
  2. **`<<include>> UC03a` (Di chuyển theo MP):** `Pathfinder.GetReachableTiles()` tính tập ô đi được theo `RemainingMovePoints` (`3 MP` cho `Sword/Lance/Archer`, `2 MP` cho `Axe/Shield/Boss`; `Plain = 1`, `Forest = 2`, `Hill = 2`, không xuyên qua `Obstacle`, đơn vị khác hay Thành trì Thủ thành còn sống). `MoveValidator.EvaluateMove()` / `ValidateMove()` xác thực; `Unit.MoveTo()` trừ `moveCost` và phát `OnUnitMoved`. Khi `CanMoveMore == true` (`!HasActed && RemainingMovePoints > 0`), đơn vị có thể tiếp tục di chuyển thêm bước trong cùng lượt; nếu không đủ MP hoặc bị chặn lối sẽ hiển thị rõ lý do qua `UserFacingErrorFormatter.FormatMoveBlockedReason()`.
  3. **`<<include>> UC03b` (Tấn công):** `RuleEngine.ResolveAttack()` lắp chuỗi **7 Decorator** theo đúng thứ tự (`Base → RemainingMpAttack (+8%/MP còn lại) → AttackBuff → Triangle → Terrain → [Flanking] → GuardShield → [CounterAttack]`). Nếu mục tiêu có khiên `GuardSkill` (`RemainingBlocks > 0`), đòn đánh bị chặn (`0 dmg`, tiêu hao 1 lượt chặn qua `TryConsumeDamageBlock()`). Phản công cận chiến kích hoạt khi thỏa 4 điều kiện `R04` (`ArcherUnit` miễn phản công tầm xa; phản công không nhận bonus MP). Ở màn `Defense`, địch có thể đánh `DefenseStructure` qua `RuleEngine.ResolveAttackOnDefenseStructure()`.
  4. **`<<include>> UC03c` (Kỹ năng Chủ động & Chiến thuật):**
     - Phím `1`: `HealSkill` (tầm `0..1`, `+25 HP`, tối đa `1` lần/trận cho mọi lớp).
     - Phím `2`: Kỹ năng 2 đặc trưng lớp (`AttackBuffSkill` / `"BladeFocusSkill"` không kết thúc lượt, `WhirlwindSkill`, `PiercingThrustSkill`, `RetreatShotSkill`, `GuardSkill`, `SiegeQuakeSkill`).
     - Phím `3`/`4`: 2 Kỹ năng Chiến thuật AoE phe Người chơi (`StoneBarrageSkill`, `FireArrowVolleySkill` kế thừa `TacticalAoESkillBase`).
  5. Sau mỗi hành động, `VictoryEvaluator` kiểm tra Thắng/Thua theo thứ tự ưu tiên biên `R10`. Nếu kết thúc → `UC06`.
  6. Khi toàn bộ quân `Player` đã `HasActed == true` hoặc người chơi nhấn `End Turn` (`Enter`), xóa buff `AttackBoost` chưa tiêu hao (`ConsumeAttackBuffs()`) và chuyển sang `EnemyPhase`.
  7. **`<<include>> UC03d` (Pha Địch — `AI System`):** `TurnManager` gọi `TickTurnStart()` cho phe `Enemy`, sau đó duyệt tuần tự theo `instanceId` tăng dần. Mỗi đơn vị gọi `IAIStrategy.DecideAction()` (`AggressiveAI`, `TriangleHunterAI`, `BossAI`); nếu `Sword` AI chọn `AttackBuffSkill` (`EndsCasterTurn == false`), AI tiếp tục thực hiện đòn đánh ngay trong cùng lượt. `BattleView` phát lại từng quân AI theo nhịp (`BattleView.EnemyPlayback.cs`).
  8. Cuối `EnemyPhase`: chạy `VictoryEvaluator(..., isEndOfEnemyPhase: true)` kiểm tra điều kiện Thắng/Thua (`R10`, **không còn giới hạn số lượt tối đa**), tăng `CurrentRound += 1` và quay về `PlayerPhase`.
- **Luồng phụ:** `A1 (UC03e)` Di chuột xem **Combat Preview** (địch trong tầm), **Move/MP Preview** (đường đi `-X MP → Còn Y/Z MP` hoặc thiếu MP), **Terrain Preview** (chi phí MP & hiệu ứng địa hình) và phím `H` xem bảng tra cứu nhanh; `A2` `Wait` (`Space`/`E`); `A3` hủy chọn (`RMB`/`Esc`).
- **Luồng ngoại lệ:** `E1` mọi thao tác trái luật hoặc sai pha → ném `InvalidMoveException`, bảo toàn 100% trạng thái trận.

#### `UC04` — Tạm dừng, Tiếp tục, Đổi Đội hình & Chơi lại Màn
- Nhấn `Esc` mở Pause Overlay, khóa lệnh bàn cờ và kích hoạt *Pause Ducking* trên `AudioMixState`.
- Cho phép `Resume`, bật/tắt độc lập `BGM`/`SFX`, `Save Game` (`UC05`, chỉ cho phép ở `PlayerPhase`), `Restart Level` (khởi tạo mới hoàn toàn `BattleSession` từ `initialSquadDeployment`, 0 rò rỉ trạng thái cũ), `Chọn lại đội hình màn này` (`ReturnToCurrentLevelSquadPrep`), hoặc `Return to Main Menu`.

#### `UC05` — Lưu & Nạp Trạng thái Trận đấu (5 Ô lưu đặt tên — JSON)
- Lưu ở `PlayerPhase` (`F5` / nút `Lưu` / Pause → Save): mở `SaveLoadModalPanel` hiển thị đủ **5 ô lưu độc lập (`save_slot_1.json` .. `save_slot_5.json`)**, cho nhập tên tùy chỉnh (mặc định `"Màn X - Lượt Y"`). `BattleSession.CreateSnapshot()` đóng gói đầy đủ `levelId`, `unlockedLevelIndex`, `campaignTotalScore`, `currentRound`, **`difficulty`**, **`defenseStructure`** (`id`, `displayName`, `q`, `r`, `maxHp`, `currentHp`, `def`), `battleMetrics`, `playerTacticalSkillStates`, `initialSquadDeployment`, và toàn bộ `units[]` (kèm `movePoints`, `remainingMovePoints`, **`pendingMpPenalty`**, `hasMoved`, `hasActed`, `isEnragedPhase`, `skillStates` gồm `usesUsed`, `activeBuffs` gồm `remainingBlocks`/`consumeOnAttack`) rồi ghi nguyên tử `.tmp` qua `JsonSaveStorage.SaveBattleToSlot()`. Khi cả 5 ô đều đầy, modal cho phép chọn 1 ô cũ để xóa vĩnh viễn rồi lưu mới (`DeleteAndSaveBattleToSlot()`).
- Nạp lại (`Tải trận đã lưu` / `F9` / nút `Nạp`): `JsonSaveStorage.GetSaveSlots()` quét an toàn cả 5 ô (một ô hỏng đánh dấu `SaveSlotStatus.Corrupted` không ảnh hưởng các ô hợp lệ khác); chọn ô hợp lệ gọi `LoadBattleFromSlot()` kiểm chứng schema & bất biến miền; nếu tệp hỏng/bị sửa sai ném `SaveCorruptedException` và thông báo thân thiện mà không crash ứng dụng.

#### `UC06` — Tổng kết Thắng / Thua & Chuyển màn
- `VictoryEvaluator` chuyển pha sang `TurnPhase.Victory` hoặc `TurnPhase.Defeat`, phát `OnBattleEnded(outcome, breakdown)`.
- `ScoreCalculator.Calculate` tính điểm gốc từ 5 thành phần rồi nhân hệ số `DifficultyConfig.ScoreMultiplier` từ `balance.json` (`Dễ ×0.80`, `Trung bình ×1.00`, `Khó ×1.50`).
- `HudView.FormatVictorySummary(breakdown)` hiển thị chi tiết 5 hạng mục điểm (`BaseClearScore`, `Kills`, `Survivors`, `ParTurnSaved`, `Flank`), dòng `Độ khó: <Tên> (x<Hệ số> điểm)` và `TỔNG ĐIỂM`.
- Khi `Victory`: mở khóa màn kế tiếp và ghi bản ghi kèm `Difficulty` vào Top 10 riêng cho màn vừa thắng qua `HighScoreService.SubmitScore()`.

#### `UC07` — Xem Bảng Xếp hạng 7 Tab Kiểu Chrome (High Scores)
- Đọc Top 10 bản ghi độc lập từng màn (`level_01..level_07`) từ `highscores.json` (`schemaVersion: "2.0"`, tự di trú `v1.0`, tự mặc định `Normal` với bản ghi cũ thiếu trường `difficulty`), sắp xếp chuẩn `R11` (`score` giảm → `turnsUsed` tăng → `achievedAt` mới). `HighScoresPanel` hiển thị thanh **7 Tab kiểu Google Chrome (`Màn 1`..`Màn 7`)** nối liền khung danh sách kèm huy hiệu mức độ khó (`[Dễ]`, `[Trung bình]`, `[Khó]`) bên cạnh mỗi kỷ lục; hỗ trợ đặt lại riêng từng màn (`ResetScoresForLevel`). Xử lý an toàn cả khi chưa có tệp lẫn khi tệp hỏng (`SaveCorruptedException`).

---

### 1.3. Bảng ánh xạ 1-1 Use Case & 7 Màn chơi ↔ Kiến trúc 3 Tầng

#### a) Ánh xạ Use Case ↔ Tầng `App` / `Data` / `Core`

| Mã UC | Tầng `App` (Thin Adapters) | Tầng `Data` (JSON I/O) | Tầng `Core` (Pure C# — 0 `UnityEngine`) |
| :--- | :--- | :--- | :--- |
| **UC01** | `BattleController`, `HudView`, `AudioController`, `AudioMixState` | `JsonBalanceLoader`, `JsonSaveStorage` (`campaign_profile.json`) | `BalanceConfig`, `CampaignProfile`, `DifficultyLevel`, `DifficultyConfig` |
| **UC02** | `BattleController`, `BattleView`, `HudView`, `Level1TutorialView`, `UnityInputAdapter` | `JsonLevelLoader`, `JsonBalanceLoader` | `LevelDefinition`, `DefenseObjectiveDefinition`, `SquadSetupValidator`, `UnitFactory`, `BattleSession`, `TurnManager` |
| **UC03** | `BattleController`, `UnityInputAdapter` (`IInputProvider`), `BattleView`, `HudView`, `AudioController` (`IGameObserver`) | *(Không I/O trong lượt)* | `TurnManager`, `BattleSession`, `HexGrid`, `Unit` (6 lớp), `DefenseStructure`, `RuleEngine` (7 Decorators), `Pathfinder`, `MoveValidator`, `ISkill` (9 lớp), `IAIStrategy` (3 lớp) |
| **UC04** | `BattleController`, `HudView`, `AudioController` | `JsonLevelLoader` (khi `Restart`) | `TurnManager`, `BattleSession` |
| **UC05** | `BattleController`, `HudView` | `JsonSaveStorage` (`ISaveStorage`), `JsonLevelLoader` | `BattleSnapshot`, `DefenseStructureSnapshot`, `BattleSession`, `SaveCorruptedException` |
| **UC06** | `BattleController`, `HudView`, `AudioController` | `JsonSaveStorage` (`ISaveStorage`) | `VictoryEvaluator`, `ScoreCalculator`, `HighScoreService`, `ScoreBreakdown` |
| **UC07** | `BattleController`, `HudView` | `JsonSaveStorage` (`ISaveStorage`) | `HighScoreService`, `HighScoreEntry` |

#### b) Đường cong Độ khó qua 7 Màn chơi (`level_01..07.json`)

| Màn chơi | Kích thước (Số ô) | Slot : Địch (`statScale`) | Mục tiêu & Lượt chuẩn (`Par`) | Tỉ lệ AI Nâng cao (`TH` / `Boss`) | Điểm nhấn Chiến thuật & Chống Spam |
| :---: | :---: | :---: | :--- | :---: | :--- |
| **Màn 1** | `11×8` (`88` ô) | `4 : 4` (`0.92×`) | `Elimination` (`Par 12`) | `25%` (`1 TH`) | Làm quen Tam giác Vũ khí, MP tỉ lệ thuận ATK, `Flanking`, `BladeFocus` & kỹ năng chiến thuật AoE. |
| **Màn 2** | `12×8` (`96` ô) | `4 : 5` (`0.98×`) | `Elimination` (`Par 14`) | `80%` (`4 TH`) | Rừng `Forest` dày (`+3 DEF`, `2 MP`), `Archer` trên đồi + `RetreatShot`, chống lao mù vào rừng. |
| **Màn 3** | `12×9` (`108` ô) | `5 : 6` (`1.00×`) | `Elimination` (`Par 16`) | `83%` (`5 TH`) | Cụm 7 `Hill` + 2 `Archer` + 2 `Shield` địch; cần `PiercingThrust (-1 MP 1 lượt sau)` xuyên tuyến & AoE phá cụm. |
| **Màn 4** | `13×9` (`117` ô) | `5 : 7` (`1.02×`) | `Elimination` (`Par 18`) | `86%` (`6 TH`) | Hẻm `Obstacle` kẹp gọng kìm, địch đủ 5 lớp; chống tuyệt đối đội hình đơn sắc. |
| **Màn 5** | `13×10` (`130` ô) | `5 : 7` (`1.02×`) | **`Defense`** `Cổng Thành Phía Bắc (0,4)` (`260 HP / 10 DEF`) & diệt hết địch (`Par 10`) | `57%` (`4 TH`) | Thủ thành công trình cố định có HP/DEF: AI công thành (`ScoreDefenseStructureAttack`), buộc bảo vệ Cổng Thành **VÀ** tiêu diệt toàn bộ 7 địch (`HP <= 0` → `Defeat`). |
| **Màn 6** | `14×10` (`140` ô) | `6 : 9` (`1.05×`) | **`Defense`** `Pháo Đài Trung Tâm (1,5)` (`320 HP / 12 DEF`) & diệt hết địch (`Par 12`) | `67%` (`6 TH`) | Pháo đài 2 cánh Bắc–Nam (9 địch), ép tách 6 quân giữ 2 hướng, triệt xạ thủ bắn Pháo đài & dọn sạch toàn bộ địch. |
| **Màn 7** | `15×11` (`165` ô) | `6 : 7` (`1.05×` Boss / `1.03×` hộ vệ) | **`BossKill`** `B01` (`Par 22`) | `86%` (`5 TH + 1 Boss`) | Thành 2 lớp, `BossUnit` (`294 HP`) + `BossAI` đổi Pha 2 tại `HP <= 50%` (`<= 147 HP`, `HealSkill`, `SiegeQuake`, săn `Archer`). |

---

## Phần 2 — Từ điển Lớp Thực thể & Value Object (`3.2`)

> Toàn bộ kiểu dưới đây nằm trong `HexStrategy.Core` (`noEngineReferences: true`), bảo đảm: 0 Anemic Domain Model, 0 `is`/`as` downcast thay đa hình, 0 `override` rỗng, mọi danh sách nội bộ phơi bày qua `IReadOnlyList<T>` / `IReadOnlyDictionary<K,V>`.

### 2.1. Value Objects (Bất biến — Immutable)

| Tên kiểu | Loại | Trường `private` cốt lõi | Hành vi chính | Bất biến miền (`Invariants`) |
| :--- | :--- | :--- | :--- | :--- |
| **`HexCoord`** | `readonly struct` | `_q`, `_r` (`S => -_q - _r`) | `DistanceTo()`, `Add()`, `Subtract()`, `GetNeighbors()`, `FromOddR()`, `ToOddR()` | $Q + R + S == 0$ luôn đúng. |
| **`CombatPreview`** | `readonly struct` | `_expectedDamage`, `_expectedCounterDamage`, `_triangleRelation`, `_isFlanking`, `_hasHillAttackBonus`, `_willTriggerCounter`, `_isLethal` | Đọc kết quả dự báo giao tranh không biến đổi trạng thái | `_expectedDamage >= 0` (`0` khi bị `GuardSkill` chặn); nếu `!_willTriggerCounter` thì `_expectedCounterDamage == 0`. |
| **`MovePreview`** | `readonly struct` | `_destination`, `_terrainType`, `_tileMoveCost`, `_terrainDefenseBonus`, `_terrainAttackMultiplier`, `_pathMoveCost`, `_remainingMovePointsBefore`, `_maxMovePoints`, `_remainingMovePointsAfter`, `_stepCount`, `_blockReason`, `_path` | Dự báo chi phí MP đường đi, địa hình, MP còn lại hoặc lý do bị chặn (`MoveBlockReason`, `MissingMovePoints`) hoàn toàn trong Core | `_tileMoveCost >= 1`, `_pathMoveCost >= 0`, `RemainingMovePointsBefore/After >= 0`, `CanMove == (_blockReason == MoveBlockReason.None)`. |
| **`SkillPreview`** | `readonly struct` | `_skillType`, `_estimatedDamage`, `_estimatedHeal`, `_affectedTargetsCount`, `_grantedDamageReduction`, `_grantedDefenseBonus`, `_grantedAttackBonusMultiplier`, `_retreatDistance`, `_durationRounds`, `_grantedBlockHits` | Cho phép `IAIStrategy` chấm điểm mọi kỹ năng hoàn toàn đa hình (0 downcast) | `_estimatedDamage >= 0`, `_estimatedHeal >= 0`, `_affectedTargetsCount >= 0`, `0 <= _grantedDamageReduction <= 1`. |
| **`AIAction`** | `readonly struct` | `_actionType`, `_moveDestination`, `_movePath`, `_skillId`, `_targetCoord`, `_evaluationScore` | `CreateWait(...)`, `CreateAttack(...)`, `CreateSkill(...)` | `Attack`/`UseSkill` bắt buộc có `_targetCoord != null`; `UseSkill` bắt buộc có `_skillId`. |
| **`ScoreBreakdown`** | `readonly struct` | `_baseClearScore`, `_killScore`, `_survivalScore`, `_parTurnScore`, `_flankScore`, `_difficulty`, `_difficultyMultiplier` | `RawScore`, `TotalScore` (nhân hệ số độ khó `AwayFromZero`) | Mọi thành phần điểm $\ge 0$, `DifficultyMultiplier > 0`; `TotalScore == 0` khi `Defeat`. |
| **`HighScoreEntry`** | `sealed class` | `_playerName`, `_levelId`, `_score`, `_turnsUsed`, `_survivingUnits`, `_achievedAtUtc`, `_difficulty` | `CompareTo(HighScoreEntry)` theo chuẩn hòa điểm `R11` | `_playerName` không rỗng, `_score >= 0`, `_turnsUsed >= 1`, `_survivingUnits >= 0`, `Enum.IsDefined(Difficulty)`. |
| **`BattleCommand`** | `readonly struct` | `_commandType`, `_actorUnitId`, `_targetUnitId`, `_skillId`, `_targetCoord` | Factory tĩnh tạo đủ 8 loại lệnh (`Move`, `Attack`, `UseSkill`, `Wait`, `EndTurn`, `UseTacticalSkill`, `RepositionDeployment`, `ConfirmDeployment`) | Tách tuyệt đối input Unity khỏi lõi `TurnManager`. |
| **`DamageRequest` / `DamageCalculation`** | `readonly struct` | Đầu vào & bộ tích lũy trung gian cho chuỗi Decorator | `ComputeFinalDamage(minFinalDamage)` | Giữ chính xác công thức 2 bước `Floor` và kiểm tra khiên chặn đòn `R04`. |

### 2.2. Thực thể Miền (`Entities`)

| Tên lớp | Loại | Hành vi chính | Bất biến miền (`Invariants`) |
| :--- | :--- | :--- | :--- |
| **`Unit`** | `abstract class` | `TakeDamage(int)`, `Heal(int)`, `MoveTo(HexCoord, int)`, `ForceDisplaceTo(HexCoord)`, `CanMoveMore`, `GetEffectiveMaxRange(TerrainType)`, `CanMeleeCounter` (nạp từ `balance.json`), `IsEnragedPhase`, `ApplyBuff(StatusBuff)`, `ApplyPendingMpPenalty(int)`, `TryConsumeDamageBlock()`, `ConsumeAttackBuffs()`, `GetTotalDamageReduction()`, `GetTotalDefenseBonus()`, `GetTotalAttackMultiplier()`, `TickTurnStart()`, `MarkActed()`, `RestoreState(...)` | `0 <= _currentHp <= _maxHp`, `_movePoints >= 0` (bất biến), `_pendingMpPenalty >= 0`, `0 <= _remainingMovePoints <= _movePoints`; `Skills` & `ActiveBuffs` chỉ đọc `IReadOnlyList<T>`. |
| **`SwordUnit`**, **`AxeUnit`**, **`LanceUnit`**, **`ShieldUnit`** | `sealed class : Unit` | Định danh binh chủng và vũ khí trong Tam giác Vũ khí; kế thừa toàn bộ bất biến & đọc `movePoints`/`canMeleeCounter` từ `BalanceConfig` qua `UnitFactory`. | Thỏa LSP 100%, không hard-code chỉ số. |
| **`ArcherUnit`** | `sealed class : Unit` | `override CanMeleeCounter => false`, `override GetEffectiveMaxRange(TerrainType)` (`+1` trên `Hill`). | `_minRange >= 2`, `CanMeleeCounter == false`. |
| **`BossUnit`** | `sealed class : Unit` | `override IsEnragedPhase`, `override TakeDamage(int)` bật khóa 1 chiều `_isEnragedPhase = true` khi `CurrentHp > 0 && CurrentHp * 2 <= MaxHp`, `RestoreEnragedState(bool)`. | Kiểm tra ngưỡng bằng số nguyên (tránh sai số `float`). |
| **`HexTile`** | `sealed class` | `CanPassThrough(Unit mover)` (chặn `Obstacle` và mọi đơn vị khác kể cả đồng minh), `CanStopOn()`, `PlaceUnit(Unit)`, `RemoveUnit()`. | Không bao giờ cho đặt quân lên `Obstacle` hoặc đè lên `_occupant != null`. |
| **`HexGrid`** | `sealed class` | `IsInBounds`, `IsInPlayerDeploymentZone` (2 cột đầu `0 <= col < 2`), `GetTile`, `GetNeighborTiles`, `PlaceUnit`, `MoveUnit`, `RemoveUnit`, `IsFlanking`. | `_width > 0`, `_height > 0`; phơi bày `Tiles` dạng `IReadOnlyDictionary<HexCoord, HexTile>`. |
| **`StatusBuff`** | `sealed class` | Hỗ trợ 3 loại `BuffType` (`Guarding`, `AttackBoost`, `DamageImmunity`): `TickRound()`, `TryConsumeHitBlock()`, `HasDamageBlock`, `GrantsDamageImmunity`, `IsExpired`. | `_remainingRounds >= 0`, `_remainingBlocks >= 0`, `0 <= _damageReduction <= 1`. |
| **`CampaignProfile`** | `sealed class` | Quản lý định danh chỉ huy (`TryValidatePlayerName` 1..20 ký tự sau trim, `SetPlayerName`), tiến trình mở khóa tuần tự (`IsLevelUnlocked`, `UnlockNextLevelAfterVictory`, `TryUnlockAllLevelsWithCode("202418848")`), **Độ khó (`Difficulty`, `SetDifficulty`)** và **cờ hoàn thành hướng dẫn lần đầu (`HasCompletedSquadPrepTutorial`, `HasCompletedBattleTutorial`)**. | `1 <= _playerName.Length <= 20`, `1 <= _unlockedLevelIndex <= 7`, `Enum.IsDefined(DifficultyLevel)`. |
| **`DefenseStructure` & `DefenseObjectiveDefinition`** | `sealed class` | Công trình Thành trì / Cổng thành cố định trong màn Thủ thành (`DisplayName`, `Position`, `MaxHp`, `CurrentHp`, `Def`, `TakeDamage(int)`, `RestoreHp(int)`, `IsAlive`, `IsDestroyed`). | `MaxHp > 0`, `Def >= 0`, `0 <= CurrentHp <= MaxHp`. |
| **`SkillBase`** | `abstract class : ISkill` | Quản lý `Cooldown`, `MaxUsesPerBattle` (`UsesUsed`), `EndsCasterTurn`, `ConsumeUseAndTriggerCooldown()`, `TickCooldown()`, `RestoreState(int cooldown, int usesUsed)`. | `0 <= _currentCooldown <= _maxCooldown`, `_usesUsed >= 0`. |
| **`TacticalAoESkillBase`** | `abstract class : SkillBase` | Lớp cơ sở DRY cho các kỹ năng AoE tầm xa toàn bàn cờ (`StoneBarrageSkill`, `FireArrowVolleySkill`): kiểm tra tầm, gom ô trong `aoeRadius`, tính `PreviewEffect` & thực thi `Execute` thuần sát thương không biến đổi địa hình. | `_baseDamage > 0`, `_aoeRadius >= 0`. |
| **7 Kỹ năng Đơn vị + 2 Kỹ năng Chiến thuật** | `sealed class` | `HealSkill`, `AttackBuffSkill` (`"BladeFocusSkill"`), `WhirlwindSkill`, `PiercingThrustSkill`, `RetreatShotSkill`, `GuardSkill`, `SiegeQuakeSkill`, `StoneBarrageSkill`, `FireArrowVolleySkill`. | Mỗi lớp cài đặt 1 cơ chế chiến thuật riêng biệt, không có `override` rỗng. |
| **`BattleMetrics`**, **`BattleSession`**, **`BattleSnapshot`** | `sealed class` | Quản lý toàn vẹn trạng thái trận đấu, tập quân sống/chết, Thành trì Thủ thành (`DefenseStructure`), Độ khó (`Difficulty`), kỹ năng vừa hồi chiêu (`RecentlyReadySkillKeys`), kỹ năng chiến thuật, pha `SquadPrep` và đóng gói/khôi phục snapshot 100% (`DefenseStructureSnapshot`, `Difficulty`, `RemainingMovePoints`). | `_currentRound >= 1`, không trùng `instanceId`, không trùng tọa độ quân còn sống hay Thành trì còn sống. |

### 2.3. Enum giàu nghĩa ($\ge 3$ giá trị — 14 Enum) & Cây Ngoại lệ (4 lớp)

- **14 Enum giàu nghĩa:** `UnitClass` (6), `WeaponType` (6), `TerrainType` (4), `ObjectiveType` (3), `TurnPhase` (5), `AIType` (3), **`DifficultyLevel` (3: `Easy`, `Normal`, `Hard`)**, `SkillType` (9), `BuffType` (3), `TriangleRelation` (3), `AIActionType` (3), `BattleOutcome` (3), `BattleCommandType` (8), `MoveBlockReason` (9). *(Loại `Faction` 2 giá trị khỏi định mức Khóa 1).*
- **Cây Ngoại lệ (`Core/Exceptions/`):** `GameException` (`abstract`) → `InvalidMoveException`, `InvalidLevelDataException`, `SaveCorruptedException`.

---

## Phần 3 — Giả mã Thuật toán Chơi & AI (`3.3`)

### 3.1. Thuật toán 1: Hex Bounded Dijkstra & A* Pathfinding (`Pathfinder.cs`)

#### a) Heuristic & Tính tối ưu
Trên lưới Axial `(q, r)` với $s = -q - r$:
$$h(A, B) = \frac{\lvert q_A - q_B \rvert + \lvert r_A - r_B \rvert + \lvert s_A - s_B \rvert}{2} \times c_{\min},\quad c_{\min} = 1$$
Vì mọi bước đi hợp lệ đều có chi phí $\ge 1$, $h$ vừa *admissible* vừa *consistent*, bảo đảm A* trả về đường đi ngắn nhất ngay lần đầu rút `goal`.

#### b) Giả mã chuẩn hóa theo mã nguồn `Pathfinder.cs`

```text
CONST HEX_DIRECTIONS = [(+1,0), (+1,-1), (0,-1), (-1,0), (-1,+1), (0,+1)]

FUNCTION GetReachableTiles(grid: HexGrid, unit: Unit) -> Map<HexCoord, int>:
    result <- EmptyMap()
    IF unit == null OR NOT unit.IsAlive OR unit.RemainingMovePoints <= 0:
        RETURN result

    start <- unit.Position
    maxBudget <- unit.RemainingMovePoints
    bestCost[start] <- 0
    openSet <- MinPriorityQueue<(cost, r, q), HexCoord>()
    openSet.Enqueue((0, start.R, start.Q), start)

    WHILE NOT openSet.IsEmpty():
        (currentCost, current) <- openSet.Dequeue()
        IF currentCost > bestCost[current]: CONTINUE

        FOR EACH dir IN HEX_DIRECTIONS:
            nextCoord <- current.Add(dir)
            IF NOT grid.IsInBounds(nextCoord): CONTINUE
            nextTile <- grid.GetTile(nextCoord)

            // Luật R02: CanPassThrough(unit) chặn Obstacle VÀ chặn mọi đơn vị khác (kể cả đồng minh)
            IF NOT nextTile.CanPassThrough(unit): CONTINUE

            newCost <- currentCost + nextTile.MoveCost
            IF newCost > maxBudget: CONTINUE

            IF (nextCoord NOT IN bestCost) OR (newCost < bestCost[nextCoord]):
                bestCost[nextCoord] <- newCost
                openSet.Enqueue((newCost, nextCoord.R, nextCoord.Q), nextCoord)
                IF nextTile.CanStopOn():
                    result[nextCoord] <- newCost

    RETURN result

FUNCTION FindShortestPathFrom(grid: HexGrid, unit: Unit, start: HexCoord, goal: HexCoord, ignoreMoveLimit: bool) -> List<HexCoord>:
    IF NOT grid.IsInBounds(start) OR NOT grid.IsInBounds(goal): RETURN []
    IF start == goal: RETURN [start]
    IF NOT grid.GetTile(goal).CanStopOn(): RETURN []

    maxBudget <- ignoreMoveLimit ? INT_MAX : unit.RemainingMovePoints
    IF maxBudget <= 0: RETURN []

    // Hex A* với khóa ưu tiên tất định (fScore, hScore, r, q)
    gScore[start] <- 0
    openSet.Enqueue((start.DistanceTo(goal), start.DistanceTo(goal), start.R, start.Q), start)

    WHILE NOT openSet.IsEmpty():
        current <- openSet.Dequeue()
        IF current IN closedSet: CONTINUE
        IF current == goal: RETURN ReconstructPath(cameFrom, start, goal)
        closedSet.Add(current)

        FOR EACH dir IN HEX_DIRECTIONS:
            neighbor <- current.Add(dir)
            IF NOT grid.IsInBounds(neighbor) OR (neighbor IN closedSet): CONTINUE
            neighborTile <- grid.GetTile(neighbor)
            IF NOT neighborTile.CanPassThrough(unit): CONTINUE

            tentativeG <- gScore[current] + neighborTile.MoveCost
            IF tentativeG > maxBudget: CONTINUE

            IF (neighbor NOT IN gScore) OR (tentativeG < gScore[neighbor]):
                cameFrom[neighbor] <- current
                gScore[neighbor] <- tentativeG
                h <- neighbor.DistanceTo(goal)
                openSet.Enqueue((tentativeG + h, h, neighbor.R, neighbor.Q), neighbor)

    RETURN []
```

#### c) Độ phức tạp & Trường hợp biên
- Với bản đồ lớn nhất Màn 7 (`15×11`, $V = 165$ ô, bậc tối đa $6 \Rightarrow E \le 6V$):
  - **Hex A\*:** Thời gian $O(V \log V)$ ($165 \log_2 165 \approx 1{,}215$ bước $\ll 0.1\text{ ms}$), không gian $O(V)$.
  - **Bounded Dijkstra ($M \in \{2, 3\}$):** Với `MovePoints` tối đa $M = 3$, số ô trong bán kính 3 tối đa $V_3 = 1 + 3(3)(4) = 37$ ô (với $M = 2$ tối đa $V_2 = 19$ ô) $\Rightarrow O(V_M \log V_M)$, không gian $O(V_M)$.
- **Trường hợp biên đã phủ kiểm thử (`PathfinderTests.cs` — 8 ca kiểm thử):** `goal == start`, `goal` là `Obstacle`/ngoài biên/đã bị chiếm, hành lang bị đồng minh chặn (phải đi vòng không xuyên qua), đường bị chắn kín trả về `[]`, đường 3 bước bị chặn ở giới hạn `2 MP` (`Axe`) nhưng tìm được khi `ignoreMoveLimit = true`, phân biệt quân cơ động `3 MP` vs hạng nặng `2 MP` trên `Plain`/`Forest`/`Hill`, di chuyển nhiều bước tiêu hao dần MP và báo `MoveBlockReason` chính xác khi thiếu/hết MP.

---

### 3.2. Thuật toán 2: Tactical AI Decision & Target Scoring (`AIStrategyBase` + 3 AI)

#### a) Khung Template Method (`AIStrategyBase.DecideAction`)
1. Bảo vệ biên: nếu `!unit.IsAlive || unit.HasActed || (enemies.Count == 0 && !hasAliveDefenseObjective)` → trả `AIAction.CreateWait(unit.Position)`.
2. Tập vị trí ứng viên $V_{\text{move}} = \{\text{unit.Position}\} \cup \text{SortDeterministic}(\text{Pathfinder.GetReachableTiles}(grid, unit))$.
3. Với mỗi `pos ∈ V_move`:
   - Tính `posScore = ScorePosition(session, unit, pos, tile, enemies)` (gồm định hướng tiếp cận `DefenseStructure` ở màn `Defense`).
   - Duyệt mọi `target ∈ enemies` (và `session.DefenseStructure` nếu còn sống ở màn `Defense` trong tầm `[MinRange, effectiveMaxRange]`): gọi `RuleEngine.CalculateAttackPreview(...)` / `CalculateStructureAttackDamage(...)`, chấm `posScore + ScoreAttack(...)` (hoặc `ScoreDefenseStructureAttack(...)`, nhân hệ số `DifficultyConfig.AiTacticalFocusMultiplier`).
   - Duyệt mọi `skill ∈ unit.Skills` đang `IsReady`: thu thập tọa độ mục tiêu hợp lệ theo `SkillType` (`Self`, `Ally`, `Enemy`, `Line`), gọi `skill.PreviewEffect(...)`, chấm `posScore + ScoreSkill(...) + DifficultyConfig.AiSkillUsageBonus` (chỉ xét nếu `skillScore > 0`).
   - Cập nhật `bestAction` bằng phá hòa tất định (`totalScore` → `Attack > UseSkill > Wait` → `targetCoord (R, Q)` → `pos (R, Q)`).
4. Nếu `bestAction != null` → trả `bestAction`; ngược lại gọi `DecideFallbackMove(...)` tiến sát mục tiêu ưu tiên (hoặc các ô trong tầm công phá `DefenseStructure` ở màn `Defense`).

#### b) Bảng Trọng số Khớp 100% Mã nguồn (`AggressiveAI.cs`, `TriangleHunterAI.cs`, `BossAI.cs`)

| Hàm chấm điểm | `AggressiveAI` | `TriangleHunterAI` | `BossAI` (Pha 1 vs Pha 2 `HP <= 50%`) |
| :--- | :--- | :--- | :--- |
| **`ScorePosition`** | Khoảng cách `DefenseStructure`: `-2.5×dist×focus`; `Hill`: `+3` | Khoảng cách `DefenseStructure`: `-2.5×dist×focus`; `Hill`: `+25` (tăng tầm `Archer`) / `+15`; `Forest`: `+15`; `!CanMeleeCounter`: `-25/địch kề` | Pha 1: `Hill +10`.<br/>Pha 2: `Forest +25`, `Hill +20`. |
| **`ScoreAttack`** | `dmg×1.5`, `Lethal +100`, `Flank +10`, `-0.25×counter`; đánh Thành trì: `(145 + dmg×3.2)×focus` (`+650` nếu phá hủy) | `(dmg×1.5 + Advantage +35/-30 + Flank +20 + Lethal +120) × focus`, `-0.80×counter`; đánh Thành trì qua `ScoreDefenseStructureAttack` | Pha 1: `dmg×1.5`, `Flank +20`, `Lethal +110`, `-0.35×counter`.<br/>Pha 2: `Lethal +160`, `missingHpRatio×45`, `!CanMeleeCounter +35`, `-0.70×counter`. |
| **`ScoreSkill`** | Cộng `aiSkillUsageBonus` (`Easy -40`, `Normal 0`, `Hard +25`); `Whirlwind`, `Piercing`, `Heal`, `Guard`, `AttackBuff`, `RetreatShot` | Cộng `aiSkillUsageBonus` (`Easy -40`, `Normal 0`, `Hard +25`); ưu tiên `Whirlwind +40`, `Piercing +45`, `Heal` đồng minh, `Guard`, `AttackBuff`, `RetreatShot` | Pha 2: **`Heal +150`** (`HP <= 45%`), **`SiegeQuake +140 + dmg×1.3`** (nếu chưa có buff giảm sát thương).<br/>Chung: `SiegeQuake` $\ge 2$ mục tiêu `dmg×1.5 + 45`; Pha 1 $\ge 1$ mục tiêu `dmg×1.4 + 15`. |
| **`DecideFallbackMove`** | Tiến về địch gần nhất hoặc ô kề công thành (`FindBestDefenseStructureApproachGoal`), `preferCover = false`. | Ưu tiên mục tiêu có lợi thế Tam giác (`+35/-25 - 8×dist`) hoặc tiến vào tầm công phá `DefenseStructure` (`stepOntoGoalAllowed = false`), `preferCover = true`. | Pha 1: địch gần nhất (`preferCover = false`).<br/>Pha 2: mục tiêu `!CanMeleeCounter (+30)` & thấp máu (`+40×missingRatio - 10×dist`), `preferCover = true`. |

#### c) Độ phức tạp Thời gian & Không gian
- Với $V \le 165$, $R = \lvert V_{\text{move}} \rvert \le 37$ (`MovePoints <= 3`), $U_P \le 6$, $U_E \le 9$, $S = 2$:
  - Mỗi đơn vị AI: $T_{\text{unit}} = O\bigl(V \log V + R \cdot S \cdot (U_P + U_E)\bigr)$ ($\approx 0.1\text{–}0.4\text{ ms}$).
  - Toàn bộ `EnemyPhase`: $O\bigl(U_E \cdot (V \log V + R \cdot S \cdot (U_P + U_E))\bigr)$ ($\le 3\text{ ms}$, bảo đảm 0 giật/treo UI).
  - Không gian phụ trợ: $O(V + R)$, giải phóng ngay sau mỗi lượt AI.
