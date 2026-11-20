# BƯỚC 2: PHÂN TÍCH TRÒ CHƠI & THUẬT TOÁN (`IronHex: Tactical Siege`)

> **Dự án:** `IronHex: Tactical Siege` (`HexStrategy_Nhom21_v2026`)
> **Học phần:** Bài tập lớn Lập trình hướng đối tượng (MI4090 – ĐHBK Hà Nội), nhóm 01 sinh viên
> **Tài liệu nguồn đối chiếu:** `GEMINI.md`, `docs/01_KhaoSat_GDD.md`, `docs/uml/usecase.puml`
> **Phạm vi Bước 2:** Hoàn thiện phân tích chức năng – màn chơi (`A1.2`/`3.1`), từ điển lớp thực thể & Value Object (`A1.3`/`3.2`), giả mã thuật toán cốt lõi & AI (`A1.4`/`3.3`) làm nền tảng trực tiếp cho Bước 3 (Thiết kế Kiến trúc & UML).

---

## Phần 1 — Màn chơi & Use Case (`A1.2` / `3.1`)

### 1.1. Cây phân cấp chức năng (Functional Hierarchy Tree)

Toàn bộ chức năng của `IronHex: Tactical Siege` được phân rã theo 4 phân hệ nghiệp vụ khép kín, tách biệt tuyệt đối giữa tầng trình diễn (`HexStrategy.App`), tầng dữ liệu (`HexStrategy.Data`) và lõi luật thuần C# (`HexStrategy.Core`):

```mermaid
flowchart TD
    ROOT["IronHex: Tactical Siege"]

    ROOT --> M1["1. Menu, Cài đặt & Xếp hạng"]
    ROOT --> M2["2. Chiến dịch & Lập Đội hình"]
    ROOT --> M3["3. Điều hành Chiến trường Theo lượt"]
    ROOT --> M4["4. Phiên chơi, Lưu/Nạp & Tổng kết"]

    M1 --> M1_1["1.1 Điều hướng Menu chính (UC01)"]
    M1 --> M1_2["1.2 Cài đặt Âm thanh BGM/SFX & Bảng Phím tắt (UC01a)"]
    M1 --> M1_3["1.3 Xem Bảng Xếp hạng Top 10 (UC07)"]

    M2 --> M2_1["2.1 Chọn Màn trong Chiến dịch 7 Màn (UC02)"]
    M2 --> M2_2["2.2 Nạp & Kiểm chứng Màn chơi JSON (UC02a)"]
    M2 --> M2_3["2.3 Chọn Quân theo Slot & Gán Ô Xuất quân (UC02b)"]

    M3 --> M3_1["3.1 Di chuyển & Hex Pathfinding (UC03a)"]
    M3 --> M3_2["3.2 Tấn công, Tam giác, Flanking & Phản công (UC03b)"]
    M3 --> M3_3["3.3 Kỹ năng Chủ động Push / Guard / Heal (UC03c)"]
    M3 --> M3_4["3.4 Pha Địch & Chiến thuật AI 3 Cấp (UC03d)"]
    M3 --> M3_5["3.5 Dự báo Sát thương & Tra cứu Nhanh (UC03e)"]

    M4 --> M4_1["4.1 Tạm dừng, Tiếp tục & Chơi lại Màn (UC04)"]
    M4 --> M4_2["4.2 Lưu & Nạp Trạng thái Trận JSON (UC05)"]
    M4 --> M4_3["4.3 Đánh giá Thắng/Thua, Tính Điểm & Chuyển màn (UC06)"]
```

### 1.2. Đặc tả chi tiết 7 Use Cases (`UC01`–`UC07`)

> Sơ đồ Use Case PlantUML tương ứng đặt tại `docs/uml/usecase.puml`, thể hiện đầy đủ 3 Actor (`Player`, `AI System`, `Local Storage`), 7 Use Case chính (`UC01`–`UC07`) cùng các luồng `<<include>>` và `<<extend>>`.

#### `UC01` — Điều hướng Menu chính & Cài đặt Hệ thống
- **Tác nhân:** `Player`
- **Tiền điều kiện:** Ứng dụng khởi chạy thành công trên Windows, `AudioController` và `JsonBalanceLoader` đã nạp xong dữ liệu cơ sở (`balance.json`).
- **Hậu điều kiện:** Người chơi được chuyển tới màn hình chức năng đã chọn (`Scene_SquadPrep`, `Scene_Battle` từ tệp lưu, Panel High Scores) hoặc đóng ứng dụng sạch không rò rỉ tài nguyên.
- **Luồng chính:**
  1. Hệ thống hiển thị `Scene_MainMenu` với các nút: `New Campaign`, `Continue / Load` (chỉ bật sáng nếu phát hiện `save_slot_1.json`), `High Scores`, `Settings`, `Controls`, `Exit`.
  2. `AudioController` phát nhạc nền `bgm_menu.ogg`.
  3. Người chơi chọn `New Campaign` → Hệ thống chuyển sang `Scene_SquadPrep` (`UC02`).
- **Luồng phụ:**
  - `A1 (UC01a — Cài đặt âm thanh & phím tắt)`: Người chơi mở `Settings` để kéo thanh âm lượng BGM/SFX hoặc bật/tắt `Mute`, hoặc mở `Controls` xem bảng phím tắt Windows (Mục 5.6 GDD). Thiết lập âm lượng được lưu ngay xuống cấu hình người dùng.
  - `A2 (Tiếp tục trận đã lưu)`: Người chơi chọn `Continue / Load` → kích hoạt luồng mở rộng `UC05`.
  - `A3 (Xem Bảng Xếp hạng)`: Người chơi chọn `High Scores` → kích hoạt `UC07`.
  - `A4 (Thoát game)`: Người chơi chọn `Exit` → giải phóng observer và đóng tiến trình sạch.
- **Luồng ngoại lệ:**
  - `E1 (Thiếu hoặc hỏng balance.json)`: `JsonBalanceLoader` ném `InvalidLevelDataException`; `MainMenuController` bắt ngoại lệ tường minh, khóa nút vào trận và hiển thị hộp thoại thông báo đường dẫn cấu hình lỗi.

#### `UC02` — Chọn Màn chơi & Lập Đội hình Trước trận
- **Tác nhân:** `Player`, `Local Storage`
- **Tiền điều kiện:** Người chơi đang ở `Scene_SquadPrep`; danh sách 7 màn (`level_01.json`..`level_07.json`) tồn tại trong `Assets/StreamingAssets/levels/`.
- **Hậu điều kiện:** Một phiên `BattleSession` hợp lệ được khởi tạo với bản đồ `HexGrid`, danh sách quân địch theo màn và đội hình người chơi hợp lệ trên các ô `playerSpawnTiles`, chuyển vào `Scene_Battle` ở `TurnPhase.PlayerPhase`, `Round = 1`.
- **Luồng chính:**
  1. Hệ thống hiển thị 7 màn chơi theo tiến độ mở khóa (`unlockedLevelIndex`), kèm tóm tắt kích thước bản đồ, `ObjectiveType`, `maxSquadSlots` (`3–5`) và bản xem trước bố cục địa hình/quân địch.
  2. Người chơi chọn một màn đã mở khóa → **`<<include>> UC02a`**: `JsonLevelLoader` đọc `level_XX.json` từ `Application.streamingAssetsPath` và kiểm chứng hợp lệ theo `R12`.
  3. Người chơi chọn tổ hợp từ `1` đến `maxSquadSlots` binh chủng thuộc 5 lớp (`Sword`, `Axe`, `Lance`, `Archer`, `Shield` — **không có tiền tệ mua quân**, **không có Berserker**) và gán từng quân vào các ô `playerSpawnTiles`.
  4. Người chơi nhấn `Start Battle` → **`<<include>> UC02b`**: `SquadSetupValidator` xác nhận theo `R08` (số quân $\in [1, \text{maxSquadSlots}]$, không trùng ô xuất quân, mọi ô thuộc `playerSpawnTiles` và không phải `Obstacle`).
  5. Hệ thống khởi tạo `BattleSession`, `TurnManager` và chuyển sang `Scene_Battle` (`UC03`).
- **Luồng phụ:**
  - `A1 (Đổi binh chủng / Đổi vị trí xuất quân)`: Người chơi bấm vào ô xuất quân đã đặt để gỡ hoặc thay đổi binh chủng trước khi nhấn `Start Battle`.
  - `A2 (Quay lại Menu chính)`: Người chơi nhấn `Back` để trở về `Scene_MainMenu`.
- **Luồng ngoại lệ:**
  - `E1 (Dữ liệu màn chơi lỗi)`: `JsonLevelLoader` phát hiện tọa độ ngoài lưới, quân nằm trên `Obstacle`, `maxSquadSlots <= 0` hoặc thiếu `defensePoint` ở màn `Defense` → ném `InvalidLevelDataException`; UI báo lỗi rõ ràng và không cho vào trận.
  - `E2 (Đội hình rỗng hoặc trùng ô)`: `SquadSetupValidator` ném `InvalidMoveException` (hoặc trả kết quả lỗi có thông điệp); nút `Start Battle` báo cảnh báo yêu cầu chọn ít nhất 1 đơn vị hợp lệ.

#### `UC03` — Điều khiển Chiến thuật Theo lượt
- **Tác nhân:** `Player`, `AI System`
- **Tiền điều kiện:** `BattleSession` đang ở trạng thái hoạt động (`TurnPhase.PlayerPhase` hoặc `TurnPhase.EnemyPhase`).
- **Hậu điều kiện:** Mỗi lệnh hợp lệ cập nhật nhất quán trạng thái `HexGrid`, `Unit`, `BattleMetrics`, phát sự kiện tới `IGameObserver` và chuyển pha đúng chu trình `R09`.
- **Luồng chính (Vòng lặp Turn Loop `Input → Validate → Apply → Resolve → Render`):**
  1. **Đầu `PlayerPhase`:** `TurnManager` gọi `TickTurnStart()` trên mọi quân phe `Player` còn sống (nạp `RemainingMovePoints = MovePoints`, đặt `HasMoved = false`, `HasActed = false`, giảm `CurrentCooldown` và `StatusBuff.RemainingRounds`).
  2. Người chơi chọn một quân đồng minh có `!HasActed` (chuột trái hoặc `Tab`).
  3. **`<<include>> UC03a` (Di chuyển):** `Pathfinder.GetReachableTiles()` tính tập ô hợp lệ theo `R02`/`R06` và tô xanh dương. Nếu người chơi chọn 1 ô xanh và `!HasMoved`, `MoveValidator` xác thực, `Unit.MoveTo()` cập nhật vị trí trên `HexGrid`, phát `OnUnitMoved`.
  4. **`<<include>> UC03b` (Tấn công):** Hệ thống tô đỏ các quân địch nằm trong `[MinRange, GetEffectiveMaxRange(tile.TerrainType)]`. Khi người chơi xác nhận mục tiêu, `RuleEngine.ResolveAttack()` tính sát thương theo `R03`, `R04`, `R05` (Tam giác Vũ khí, `Flanking`, `Hill`, `Guarding`) và xử lý phản công cận chiến (`isCounter = true`) nếu thỏa đủ 4 điều kiện `R04` (`ArcherUnit` bắn từ khoảng cách $\ge 2$ không bị cận chiến phản công). Đơn vị đạt `HasActed = true`.
  5. Sau mỗi hành động, `VictoryEvaluator` kiểm tra điều kiện Thắng/Thua theo thứ tự ưu tiên `R10`. Nếu kết thúc trận → kích hoạt `UC06`.
  6. Khi toàn bộ quân phe `Player` đã `HasActed == true` hoặc người chơi nhấn `End Turn` (`Enter`), `TurnManager` chuyển sang `TurnPhase.EnemyPhase`.
  7. **`<<include>> UC03d` (Pha Địch — `AI System`):** `TurnManager` gọi `TickTurnStart()` cho phe `Enemy`, sau đó duyệt tuần tự từng đơn vị địch còn sống theo `instanceId` tăng dần. Mỗi đơn vị gọi `IAIStrategy.DecideAction()` (`AggressiveAI`, `TriangleHunterAI`, hoặc `BossAI`) để di chuyển + tấn công / dùng kỹ năng / chờ. Sau mỗi đơn vị địch hành động, chạy `VictoryEvaluator`.
  8. Kết thúc `EnemyPhase`, `TurnManager` thực hiện `RoundResolution` (kiểm tra `Defense` đủ `targetTurns`, `maxTurnLimit`), tăng `CurrentRound += 1` và quay lại Bước 1.
- **Luồng phụ:**
  - `A1 (UC03c — Thi triển Kỹ năng Chủ động)`: Thay vì đánh thường ở Bước 4, người chơi nhấn phím `1` (hoặc nút Skill) để chọn `PushSkill`, `GuardSkill`, hoặc `HealSkill` khi `CurrentCooldown == 0`. Hệ thống tô tím vùng mục tiêu hợp lệ; khi xác nhận, `ISkill.Execute()` áp dụng hiệu ứng (bao gồm đẩy lùi + sát thương va chạm `8` dmg cho `PushSkill` theo `R07`), đặt `CurrentCooldown = MaxCooldown`, `HasActed = true`.
  - `A2 (UC03e — Dự báo & Tra cứu)`: Khi di chuột (`Hover`) vào địch trong tầm đánh/kỹ năng, `RuleEngine.CalculateAttackPreview()` hiển thị bảng **Combat Preview** (sát thương dự kiến, mũi tên Tam giác, huy hiệu `Flanking`, sát thương phản công) mà không làm biến đổi trạng thái trận. Nhấn `H` bật/tắt bảng tra cứu Tam giác Vũ khí & Địa hình.
  - `A3 (Chờ — Wait)`: Người chơi nhấn `Space`/`E` để đánh dấu `HasActed = true` cho đơn vị đang chọn.
  - `A4 (Hủy chọn)`: Nhấn chuột phải (`RMB`) hoặc `Esc` (khi đang chọn kỹ năng) để quay về trạng thái chờ lệnh mà không mất lượt.
- **Luồng ngoại lệ:**
  - `E1 (Thao tác chiến thuật trái luật)`: Cố gắng di chuyển lên `Obstacle`/ô đã có quân, đánh ngoài tầm, dùng kỹ năng đang `CurrentCooldown > 0`, hoặc ra lệnh khi đang `EnemyPhase` → `MoveValidator` / `TurnManager` ném `InvalidMoveException`. `BattleController` bắt lỗi, phát âm báo nhẹ và hiện thông báo lý do, bảo toàn 100% trạng thái trận.

#### `UC04` — Tạm dừng, Tiếp tục & Chơi lại Màn
- **Tác nhân:** `Player`
- **Tiền điều kiện:** Người chơi đang trong `Scene_Battle` (trận chưa kết thúc).
- **Hậu điều kiện:** Trận đấu tiếp tục bình thường (`Resume`), hoặc được tái lập sạch về lượt 1 (`Restart Level`), hoặc chuyển về `Scene_MainMenu`.
- **Luồng chính:**
  1. Người chơi nhấn `Esc` (khi không ở chế độ chọn mục tiêu kỹ năng) hoặc nhấn nút `Pause` trên HUD.
  2. `BattleController` bật **Pause Overlay**, tạm khóa luồng nhận lệnh bàn cờ từ `IInputProvider`.
  3. Người chơi chọn `Resume` → đóng Overlay và mở khóa lại thao tác chiến trường.
- **Luồng phụ:**
  - `A1 (Restart Level)`: Người chơi chọn `Restart Level` và xác nhận → hệ thống hủy phiên hiện tại, nạp lại cấu hình màn và giữ nguyên đội hình xuất phát đã chọn ở `UC02` (reset `CurrentRound = 1`, đầy HP, `Cooldown = 0`, xóa toàn bộ `StatusBuff` và `BattleMetrics`).
  - `A2 (Lưu trận từ Pause Menu)`: Người chơi chọn `Save Game` → kích hoạt `UC05`.
  - `A3 (Chỉnh âm lượng / Về Menu)`: Người chơi chỉnh BGM/SFX ngay trong Pause Overlay hoặc chọn `Return to Main Menu`.
- **Luồng ngoại lệ:**
  - `E1 (Pause đúng lúc AI đang diễn hoạt)`: `BattleController` cho phép bật Overlay nhưng chỉ cho phép kích hoạt `Save Game` (`UC05`) khi `CurrentPhase == TurnPhase.PlayerPhase` (đảm bảo snapshot nhất quán theo `R12`).

#### `UC05` — Lưu & Nạp Trạng thái Trận đấu (Save/Load JSON)
- **Tác nhân:** `Player`, `Local Storage`
- **Tiền điều kiện:**
  - *Khi Lưu:* Đang ở `Scene_Battle` trong `TurnPhase.PlayerPhase`.
  - *Khi Nạp:* Tệp `save_slot_1.json` tồn tại tại `Path.Combine(Application.persistentDataPath, "saves", "save_slot_1.json")`.
- **Hậu điều kiện:**
  - *Khi Lưu:* Ghi trọn vẹn `BattleSnapshot` (màn, tiến độ mở khóa, lượt, pha, `BattleMetrics`, toàn bộ `Unit` kèm `(q, r)`, HP, `hasMoved/hasActed`, `isEnragedPhase`, `skillStates`, `activeBuffs`) thành JSON chuẩn schema 5.3 GDD.
  - *Khi Nạp:* Khôi phục 100% trạng thái trận giống hệt trước khi tắt ứng dụng.
- **Luồng chính (Lưu & Nạp chuẩn):**
  1. Người chơi nhấn `Save Game` trong Pause Menu hoặc phím `F5` ở `PlayerPhase`.
  2. `BattleSession.CreateSnapshot()` đóng gói toàn bộ trạng thái thuần C#; `SaveLoadController` truyền xuống `ISaveStorage.Save(snapshot)` (`JsonSaveStorage`).
  3. Hệ thống ghi tệp an toàn (ghi tạm rồi thay thế để tránh hỏng file giữa chừng) và hiển thị thông báo `Saved Successfully`.
  4. Ở phiên chạy sau (kể cả sau khi thoát hẳn `.exe`), người chơi chọn `Continue / Load` từ `UC01` (hoặc nhấn `F9` trong trận).
  5. `JsonSaveStorage.Load()` đọc & kiểm chứng `schemaVersion`, tọa độ, bất biến `0 <= CurrentHp <= MaxHp`, `Cooldown >= 0`, kết hợp nạp bản đồ nền từ `level_XX.json` qua `JsonLevelLoader`.
  6. `BattleSession.RestoreFromSnapshot()` tái dựng toàn bộ thực thể và mở `Scene_Battle` đúng lượt, pha và trạng thái đã lưu.
- **Luồng phụ:**
  - `A1 (Ghi đè slot cũ)`: Lưu đè trực tiếp lên `save_slot_1.json` sau khi xác thực trạng thái hiện tại hợp lệ.
- **Luồng ngoại lệ:**
  - `E1 (UC05a — Tệp lưu hỏng / bị sửa sai / sai schemaVersion)`: `JsonSaveStorage` ném `SaveCorruptedException` (cấm `catch {}` rỗng). `SaveLoadController` bắt ngoại lệ tường minh, giữ người chơi ở trạng thái an toàn (Menu hoặc trận hiện tại), hiển thị hộp thoại cảnh báo tệp lưu bị hỏng và đề xuất chơi màn mới.
  - `E2 (Lưu khi đang EnemyPhase)`: Hệ thống từ chối lưu và hiển thị thông báo ngắn `"Chỉ có thể lưu trận trong lượt của bạn"`.

#### `UC06` — Tổng kết Thắng / Thua & Chuyển màn
- **Tác nhân:** `Player`, `Local Storage` (kích hoạt tự động từ `UC03` qua `VictoryEvaluator`)
- **Tiền điều kiện:** `VictoryEvaluator.Evaluate(session)` trả về `BattleOutcome.Victory` hoặc `BattleOutcome.Defeat` theo thứ tự ưu tiên biên đồng thời `R10`.
- **Hậu điều kiện:** Hiển thị kết quả trận đấu, bảng phân rã điểm số (`ScoreBreakdown`), cập nhật tiến độ mở khóa màn tiếp theo & `highscores.json` (nếu `Victory`), và điều hướng theo lựa chọn người chơi.
- **Luồng chính:**
  1. `TurnManager` chuyển `CurrentPhase` sang `TurnPhase.Victory` hoặc `TurnPhase.Defeat`, phát sự kiện `OnBattleEnded` tới `IGameObserver` (`HudView`, `AudioController` phát `sfx_victory.wav` / `sfx_defeat.wav`).
  2. **`<<include>> UC06a`:** `ScoreCalculator.Calculate(session, outcome)` tính điểm theo công thức `R11` (`0` nếu `Defeat`; tổng `BaseClearScore + Kills*50 + Survivors*150 + ParSaved*100 + Flanks*30 + Collisions*40` nếu `Victory`).
  3. Hệ thống hiển thị **Result Overlay** với chi tiết từng hạng mục điểm.
  4. Nếu `Victory` → **`<<extend>> UC06b`**: Mở khóa `levelIndex + 1` (nếu `< 7`), gọi `HighScoreService.SubmitScore()` cập nhật Top 10 xuống `highscores.json`.
  5. Người chơi chọn `Next Level` (sang `UC02` màn kế tiếp), `Replay Level` (chơi lại), hoặc `Main Menu` (`UC01`).
- **Luồng phụ:**
  - `A1 (Hoàn thành Màn 7 — BossKill)`: Thay nút `Next Level` bằng thông điệp **Chiến thắng Chiến dịch (Campaign Cleared!)** cùng tổng điểm chiến dịch và nút mở thẳng `High Scores` (`UC07`).
  - `A2 (Thất bại — Defeat)`: Hiển thị nguyên nhân thua cụ thể (`Toàn quân bị tiêu diệt` / `Chốt phòng thủ bị chiếm` / `Vượt quá giới hạn lượt`) và nút `Retry Level` / `Change Squad` (`UC02`).
- **Luồng ngoại lệ:**
  - `E1 (Tệp highscores.json cũ bị hỏng khi ghi kết quả mới)`: `HighScoreService` bắt `SaveCorruptedException`, thông báo cảnh báo cho người chơi và tái khởi tạo danh sách BXH mới chứa bản ghi vừa đạt được mà không làm mất màn kết quả.

#### `UC07` — Xem Bảng Xếp hạng Điểm cao (High Scores)
- **Tác nhân:** `Player`, `Local Storage`
- **Tiền điều kiện:** Người chơi chọn `High Scores` từ `Scene_MainMenu` (`UC01`) hoặc màn tổng kết (`UC06`).
- **Hậu điều kiện:** Hiển thị chính xác tối đa 10 bản ghi điểm cao đã sắp xếp chuẩn theo `R11`.
- **Luồng chính:**
  1. `HighScoreService.GetTopScores()` đọc `highscores.json` từ `Application.persistentDataPath` thông qua `ISaveStorage`.
  2. Dữ liệu được sắp xếp xác định: `score` giảm dần → hòa thì `turnsUsed` tăng dần → hòa nữa thì `achievedAt` mới hơn.
  3. UI hiển thị bảng Top 10 gồm: Thứ hạng (`#1`–`#10`), Tên người chơi, Màn đạt được, Điểm số, Số lượt và Thời gian.
  4. Người chơi nhấn `Close` để quay lại `Scene_MainMenu`.
- **Luồng phụ:**
  - `A1 (Chưa có bản ghi nào / lần đầu chạy game)`: Tệp `highscores.json` chưa tồn tại → hiển thị trạng thái rỗng thân thiện `"Chưa có kỷ lục nào — Hãy hoàn thành màn đầu tiên!"`.
- **Luồng ngoại lệ:**
  - `E1 (Tệp highscores.json bị sửa sai/hỏng cấu trúc)`: `JsonSaveStorage` ném `SaveCorruptedException`; UI hiển thị cảnh báo tệp BXH bị hỏng và đề nghị người chơi xác nhận đặt lại BXH sạch.

---

### 1.3. Bảng ánh xạ 1-1 Use Case & 7 Màn chơi ↔ Scene và Bộ điều phối

#### a) Ánh xạ 1-1 Use Case ↔ Scene & Bộ điều phối (3 Tầng `App` / `Data` / `Core`)

| Mã UC | Unity Scene / UI Overlay | Bộ điều phối tầng `App` (`MonoBehaviour` Adapter) | Bộ nạp/lưu tầng `Data` | Dịch vụ & Thực thể tầng `Core` (Pure C#) |
| :--- | :--- | :--- | :--- | :--- |
| **UC01** | `Scene_MainMenu` (+ Settings/Controls Popup) | `MainMenuController`, `AudioController` | `JsonBalanceLoader` | `BalanceConfig` |
| **UC02** | `Scene_SquadPrep` | `SquadPrepController`, `SquadPreviewView` | `JsonLevelLoader`, `JsonBalanceLoader` | `LevelDefinition`, `SquadSetupValidator`, `UnitFactory`, `BattleSession` |
| **UC03** | `Scene_Battle` (Hex Board + Battle HUD + Combat Preview) | `BattleController`, `UnityInputAdapter` (`IInputProvider`), `BattleView`, `HudView`, `AudioController` (`IGameObserver`) | *(Không gọi I/O trực tiếp trong trận)* | `TurnManager`, `BattleSession`, `HexGrid`, `Unit` (6 lớp con), `RuleEngine`, `Pathfinder`, `MoveValidator`, `ISkill` (3 lớp), `IAIStrategy` (3 lớp) |
| **UC04** | `Scene_Battle` (Pause Overlay) | `BattleController`, `PauseMenuView`, `AudioController` | `JsonLevelLoader` (khi `Restart`) | `TurnManager`, `BattleSession` |
| **UC05** | `Scene_MainMenu` & `Scene_Battle` (Save/Load Dialog) | `SaveLoadController`, `MainMenuController`, `BattleController` | `JsonSaveStorage` (`ISaveStorage`), `JsonLevelLoader` | `BattleSnapshot`, `BattleSession`, `SaveCorruptedException` |
| **UC06** | `Scene_Battle` (Result Overlay) | `BattleController`, `ResultOverlayView`, `AudioController` | `JsonSaveStorage` (`ISaveStorage`) | `VictoryEvaluator`, `ScoreCalculator`, `HighScoreService`, `ScoreBreakdown` |
| **UC07** | `Scene_MainMenu` (HighScore Panel) | `MainMenuController`, `HighScorePanelView` | `JsonSaveStorage` (`ISaveStorage`) | `HighScoreService`, `HighScoreEntry` |

#### b) Ánh xạ 1-1 Màn chơi (`level_01.json`..`level_07.json`) ↔ Scene, Mục tiêu & Bộ điều phối Chiến thuật

| Tệp Màn chơi | Scene Chuẩn bị & Chiến đấu | Bộ nạp Dữ liệu | Mục tiêu (`ObjectiveType`) & Bộ đánh giá | Các `IAIStrategy` kích hoạt trong màn | Điểm nhấn Địa hình & Kỹ năng cốt lõi |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `level_01.json` | `Scene_SquadPrep` → `Scene_Battle` | `JsonLevelLoader` | `Elimination` (`VictoryEvaluator`) | `AggressiveAI` (3 địch) | Đồng cỏ `Plain` mở, làm quen Tam giác Vũ khí & `Flanking`. |
| `level_02.json` | `Scene_SquadPrep` → `Scene_Battle` | `JsonLevelLoader` | `Elimination` (`VictoryEvaluator`) | `AggressiveAI` (2) + `TriangleHunterAI` (2) | Rừng `Forest` (`Def +3`, `2 MP`) + `Obstacle` + `Hill` cho `ArcherUnit` & `PushSkill`. |
| `level_03.json` | `Scene_SquadPrep` → `Scene_Battle` | `JsonLevelLoader` | `Elimination` (`VictoryEvaluator`) | `AggressiveAI` (2) + `TriangleHunterAI` (3) | Cụm `Hill` trung tâm (tầm 3 cho Cung thủ địch) buộc đi cánh phá tuyến. |
| `level_04.json` | `Scene_SquadPrep` → `Scene_Battle` | `JsonLevelLoader` | `Elimination` (`VictoryEvaluator`) | `AggressiveAI` (1) + `TriangleHunterAI` (4) | Hai hẻm `Obstacle` song song + địch đủ 3 đỉnh Tam giác Vũ khí. |
| `level_05.json` | `Scene_SquadPrep` → `Scene_Battle` | `JsonLevelLoader` | `Defense` — giữ `(0,3)` 6 lượt (`VictoryEvaluator`) | `AggressiveAI` (3) + `TriangleHunterAI` (3) | Cổng thành 2 ô `Forest`, `Hill` sau lưng cho Cung thủ, trọng tâm `ShieldUnit` + `GuardSkill` + `HealSkill`. |
| `level_06.json` | `Scene_SquadPrep` → `Scene_Battle` | `JsonLevelLoader` | `Defense` — giữ `(4,3)` 7 lượt (`VictoryEvaluator`) | `AggressiveAI` (2) + `TriangleHunterAI` (5) | Pháo đài 2 cửa Bắc–Nam (7 địch gọng kìm), ép chia đội 5 slot & xoay trục Cung thủ trên `Hill`. |
| `level_07.json` | `Scene_SquadPrep` → `Scene_Battle` | `JsonLevelLoader` | `BossKill` — hạ `BossUnit` (`VictoryEvaluator`) | `AggressiveAI` (1) + `TriangleHunterAI` (3) + **`BossAI`** (1) | Thành 2 lớp, tổng hợp mọi cơ chế + `BossAI` chuyển Pha 2 tại `HP <= 50%` (`130/260`). |

---

### 1.4. Phân tích Đường cong Độ khó qua 7 Màn & Cơ chế Chống Spam 1 Chiến thuật

#### a) Đường cong tăng tiến độ khó theo 4 trục định lượng

```mermaid
flowchart LR
    L1["Màn 1: 7x5 | 3 slot<br/>Elimination | 3 Aggressive<br/>(Học Tam giác & Flank)"]
    L2["Màn 2: 8x5 | 3 slot<br/>Elimination | 4 địch<br/>(+TriangleHunter, Forest, Archer)"]
    L3["Màn 3: 8x6 | 4 slot<br/>Elimination | 5 địch<br/>(Chiếm đồi Hill, phá Shield)"]
    L4["Màn 4: 9x6 | 4 slot<br/>Elimination | 5 địch<br/>(Gọng kìm đủ 3 Vũ khí)"]
    L5["Màn 5: 9x7 | 4 slot<br/>Defense 1 cửa | 6 địch<br/>(Đảo lối chơi sang Thủ thành)"]
    L6["Màn 6: 10x7 | 5 slot<br/>Defense 2 cửa | 7 địch<br/>(Thủ 2 cánh + 2 Archer)"]
    L7["Màn 7: 11x8 | 5 slot<br/>BossKill | Boss + 4 cận vệ<br/>(BossAI đổi pha HP <= 50%)"]

    L1 --> L2 --> L3 --> L4 --> L5 --> L6 --> L7
```

| Màn chơi | Kích thước (Số ô) | Tỉ lệ Quân (Player : Enemy) | Tỉ lệ AI Nâng cao (`TriangleHunter`/`Boss`) | Áp lực Lượt (`Par / Max`) | Trọng tâm Kỹ năng & Chiến thuật bắt buộc |
| :---: | :---: | :---: | :---: | :---: | :--- |
| **Màn 1** | `7×5` (`35` ô) | `3 : 3` (`statScale 0.85`) | `0%` (`0/3`) | `6 / 10` | Khắc chế Tam giác (`Sword > Axe`), kẹp đôi `Flanking`. |
| **Màn 2** | `8×5` (`40` ô) | `3 : 4` | `50%` (`2/4`) | `8 / 12` | Chi phí `Forest` (`2 MP`), tầm xa `ArcherUnit`, `PushSkill` đập `Obstacle`. |
| **Màn 3** | `8×6` (`48` ô) | `4 : 5` | `60%` (`3/5`) | `9 / 13` | Tranh chấp `Hill` (`+1` tầm bắn), đánh vòng cánh khắc chế bộ đôi `Shield + Archer`. |
| **Màn 4** | `9×6` (`54` ô) | `4 : 5` | `80%` (`4/5`) | `9 / 14` | Khóa hẻm một bên, dồn sát thương `Flanking` bên kia trước khi `TriangleHunterAI` hội quân. |
| **Màn 5** | `9×7` (`63` ô) | `4 : 6` | `50%` (`3/6`) | `6 / 6` | Thủ nút cổ chai `Forest`, luân phiên `GuardSkill` + `HealSkill` + `ArcherUnit` trên `Hill`. |
| **Màn 6** | `10×7` (`70` ô) | `5 : 7` | `71%` (`5/7`) | `7 / 7` | Phân tách đội hình 2 hướng, đẩy lùi địch khỏi cứ điểm, xoay trục hỏa lực từ đồi trung tâm. |
| **Màn 7** | `11×8` (`88` ô) | `5 : 5` (`Boss = 260 HP`) | `80%` (`3 TH + 1 Boss`) | `10 / 15` | Công thành 2 lớp, giữ tuyến ngăn `BossAI` Pha 2 săn `ArcherUnit`, tận dụng `PushSkill` xuyên giáp khi Boss bật `GuardSkill`. |

#### b) Ma trận Chống Spam 1 Chiến thuật (Anti-Spam Analysis)

Thiết kế 7 màn chơi bảo đảm **không tồn tại một đội hình đơn điệu (mono-class) hay một chiến thuật cố định duy nhất** nào có thể vượt qua trọn vẹn chiến dịch:

| Chiến thuật "Spam" người chơi có thể thử | Màn chơi bẻ gãy trực tiếp | Cơ chế toán học / AI khắc chế trong `HexStrategy.Core` | Điều chỉnh chiến thuật buộc người chơi phải thực hiện |
| :--- | :--- | :--- | :--- |
| **Spam toàn 1 binh chủng Tam giác** (vd: toàn `SwordUnit` hoặc toàn `LanceUnit`) | **Màn 1, Màn 2, Màn 4, Màn 6** | `TriangleHunterAI` được thưởng `+35` điểm khi săn mục tiêu bị khắc chế (`1.25×` ATK địch, `0.80×` ATK mình — chênh lệch hiệu dụng `1.56×`). Ở Màn 4 & 6 địch có đủ cả 3 đỉnh Tam giác. | Phối hợp đa dạng tối thiểu 2–3 binh chủng để luôn giữ kèo `Advantage` hoặc `Neutral`. |
| **Spam toàn `ShieldUnit` (rùa phòng thủ)** | **Màn 3, Màn 4, Màn 7** | `ShieldUnit` chỉ có `MovePoints = 2` và `Atk = 18`. Tại Màn 3 (`Max = 13`) bị 2 `ArcherUnit` trên `Hill` (tầm 3) bắn miễn phản công trước khi kịp áp sát; tại Màn 7 (`Max = 15`) không đủ DPS xuyên `BossUnit` 260 HP (`Def 11` + `GuardSkill` `-40%`). | Chỉ dùng `1–2 ShieldUnit` làm mỏ neo, kết hợp `AxeUnit`/`LanceUnit`/`ArcherUnit` để tạo sát thương chủ lực. |
| **Spam toàn `ArcherUnit` (thả diều tầm xa)** | **Màn 2, Màn 5, Màn 6, Màn 7** | `ArcherUnit` chỉ có `75 HP`, `Def = 4`, `MinRange = 2` và `CanMeleeCounter = false`. Ở Màn 5–6 (`Defense`), địch tràn qua cổng áp sát tầm `1` khiến Cung thủ không bắn trả được và bị hạ trong 2 đòn; ở Màn 7, `BossAI` Pha 2 thưởng `+35` điểm săn mục tiêu `!CanMeleeCounter`. | Luôn giữ tuyến chắn cận chiến (`ShieldUnit`/`SwordUnit`) che sườn và dùng `Hill` tối ưu tầm bắn `2..3`. |
| **Spam lao thẳng tấn công (Full-Aggro không phòng thủ/hồi máu)** | **Màn 5, Màn 6, Màn 7** | Quân số chênh lệch (`4 vs 6` ở Màn 5, `5 vs 7` ở Màn 6) và `BossUnit` `Atk = 34` phản công `0.75×` rất đau. Lao lên đồng bằng không dùng `Forest`/`GuardSkill`/`HealSkill` dẫn tới vỡ trận hoặc hở chốt `defensePoint`. | Chuyển sang đội hình giữ cửa ở Màn 5–6, dùng `GuardSkill`, `HealSkill` và `PushSkill` kiểm soát không gian. |
| **Đứng thủ bị động tại chỗ chờ địch vào** | **Màn 3, Màn 4, Màn 7** | Giới hạn lượt `MaxTurnLimit` (`13–15`) kết hợp vị trí `Hill` của `ArcherUnit` địch và `BossUnit` cố thủ trong sân thành buộc người chơi phải chủ động tiến công, kẹp đôi `Flanking` và đoạt điểm cao. | Kết hợp nhịp tiến công linh hoạt giữa các màn `Elimination`/`BossKill` và nhịp giữ chốt ở các màn `Defense`. |

---

## Phần 2 — Từ điển Lớp Thực thể & Value Object (`A1.3` / `3.2`)

> **Tuân thủ tuyệt đối `GEMINI.md`:**
> - Toàn bộ các lớp/VO/Enum dưới đây nằm trong assembly **`HexStrategy.Core`** (`noEngineReferences: true`, **0** tham chiếu `UnityEngine`, `System.IO`, JSON hay Audio).
> - **Không Anemic Domain Model:** Mọi thực thể đều sở hữu hành vi nghiệp vụ bảo vệ bất biến miền ngay trong constructor và phương thức.
> - **Không mảng rời rạc song song** thay cho lớp thực thể; mọi tập hợp nội bộ chỉ phơi bày qua `IReadOnlyList<T>` / `IReadOnlyDictionary<TKey, TValue>`.
> - **Không có** class Cuồng Chiến Sĩ (*Berserker*) và **không có** lớp tiền tệ / cửa hàng mua quân.
> - **Không dùng `is`/`as` + downcast** và **không dùng `override` rỗng** — hành vi đặc thù của từng binh chủng, kỹ năng và AI triển khai bằng đa hình thực thụ.

### 2.1. Value Objects (Bất biến — Immutable)

| Tên kiểu | Phân loại | Thuộc tính `private` (C# chuẩn) | Hành vi chính | Bất biến miền (`Invariants`) | Lý do tách lớp (SRP) & Quan hệ sở hữu |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **`HexCoord`** | `ValueObject` (`readonly struct`) | `private readonly int _q;`<br/>`private readonly int _r;` *(cùng property dẫn xuất `S => -_q - _r`)* | `int DistanceTo(HexCoord other)`<br/>`HexCoord Add(HexCoord offset)`<br/>`HexCoord Subtract(HexCoord other)`<br/>`IReadOnlyList<HexCoord> GetNeighbors()`<br/>`HexCoord GetUnitDirectionTo(HexCoord adjacent)`<br/>`bool Equals(HexCoord other)` | Luôn bảo toàn $Q + R + S == 0$; bất biến hoàn toàn (*immutable value semantics*). | **SRP:** Đóng gói toàn bộ toán học tọa độ lục giác Axial/Cube (`R01`), tránh lặp công thức khoảng cách ở `HexGrid`, `Pathfinder`, `RuleEngine`.<br/>**Quan hệ:** Được sở hữu theo giá trị (*Value-typed member*) bởi `HexTile`, `Unit`, `AIAction`. |
| **`CombatPreview`** | `ValueObject` (`readonly struct`) | `private readonly int _expectedDamage;`<br/>`private readonly int _expectedCounterDamage;`<br/>`private readonly TriangleRelation _triangleRelation;`<br/>`private readonly bool _isFlanking;`<br/>`private readonly bool _hasHillAttackBonus;`<br/>`private readonly bool _willTriggerCounter;`<br/>`private readonly bool _isLethal;` | `int ExpectedDamage { get; }`<br/>`int ExpectedCounterDamage { get; }`<br/>`bool WillTriggerCounter { get; }`<br/>`int NetDamageTrade()` | `_expectedDamage >= 1` (khi hợp lệ); `_expectedCounterDamage >= 0`; nếu `!_willTriggerCounter` thì `_expectedCounterDamage == 0`. | **SRP:** Truyền kết quả dự tính giao tranh bất biến từ `RuleEngine` sang `IAIStrategy` và `HudView` (Combat Preview) mà không làm biến đổi trạng thái `Unit`.<br/>**Quan hệ:** Được tạo ngắn hạn (*Dependency*) bởi `RuleEngine`. |
| **`SkillPreview`** | `ValueObject` (`readonly struct`) | `private readonly SkillType _skillType;`<br/>`private readonly int _estimatedDamage;`<br/>`private readonly int _estimatedHeal;`<br/>`private readonly bool _causesCollision;`<br/>`private readonly bool _displacesTarget;`<br/>`private readonly bool _displacesFromDefensePoint;`<br/>`private readonly bool _displacesFromDefensiveTerrain;`<br/>`private readonly float _grantedDamageReduction;` | Các thuộc tính chỉ đọc mô tả kết quả chiến thuật dự kiến của kỹ năng trên một ô mục tiêu cụ thể. | `_estimatedDamage >= 0`, `_estimatedHeal >= 0`, `0.0f <= _grantedDamageReduction < 1.0f`. | **SRP:** Cho phép `IAIStrategy` chấm điểm mọi kỹ năng hoàn toàn đa hình mà **không cần `is`/`as` downcast** sang `PushSkill`/`GuardSkill`/`HealSkill` và không trộn trọng số AI vào lớp `SkillBase`.<br/>**Quan hệ:** Được sinh bởi `ISkill.PreviewEffect(...)`. |
| **`AIAction`** | `ValueObject` (`readonly struct`) | `private readonly AIActionType _actionType;`<br/>`private readonly HexCoord _moveDestination;`<br/>`private readonly IReadOnlyList<HexCoord> _movePath;`<br/>`private readonly string _skillId;`<br/>`private readonly HexCoord? _targetCoord;`<br/>`private readonly float _evaluationScore;` | Factory tĩnh: `AIAction.CreateWait(...)`, `AIAction.CreateAttack(...)`, `AIAction.CreateSkill(...)` | Nếu `_actionType == Attack` hoặc `UseSkill` thì `_targetCoord.HasValue == true`; nếu `UseSkill` thì `!string.IsNullOrWhiteSpace(_skillId)`. | **SRP:** Tách biệt quyết định của AI khỏi việc thực thi lệnh trên `BattleSession` (AI chỉ *đề xuất* `AIAction`, `TurnManager` mới *xác thực & thực thi*).<br/>**Quan hệ:** Sản phẩm trả về của `IAIStrategy.DecideAction(...)`. |
| **`ScoreBreakdown`** | `ValueObject` (`readonly struct`) | `private readonly int _baseClearScore;`<br/>`private readonly int _killScore;`<br/>`private readonly int _survivalScore;`<br/>`private readonly int _parTurnScore;`<br/>`private readonly int _flankScore;`<br/>`private readonly int _collisionScore;` | `int TotalScore => ...` (tổng 6 hạng mục hoặc `0` khi `Defeat`). | Mọi thành phần điểm $\ge 0$; `TotalScore >= 0`. | **SRP:** Biểu diễn minh bạch kết quả công thức điểm `R11` cho `ResultOverlayView` và `HighScoreService`.<br/>**Quan hệ:** Sản phẩm trả về của `ScoreCalculator.Calculate(...)`. |
| **`HighScoreEntry`** | `ValueObject` (`sealed class`, immutable) | `private readonly string _playerName;`<br/>`private readonly string _levelId;`<br/>`private readonly int _score;`<br/>`private readonly int _turnsUsed;`<br/>`private readonly int _survivingUnits;`<br/>`private readonly DateTime _achievedAtUtc;` | `int CompareTo(HighScoreEntry other)` (so sánh theo quy tắc hòa điểm `R11`: `score` giảm dần → `turnsUsed` tăng dần → `achievedAtUtc` mới hơn). | `!string.IsNullOrWhiteSpace(_playerName)`, `_score >= 0`, `_turnsUsed >= 1`, `_survivingUnits >= 0`. | **SRP:** Đóng gói luật sắp xếp và bất biến bản ghi BXH tách khỏi cơ chế tuần tự hóa JSON ở tầng `Data`.<br/>**Quan hệ:** Tập hợp trong `HighScoreService`. |

### 2.2. Thực thể Miền (`Entities` — Abstract & Concrete)

| Tên lớp | Phân loại | Thuộc tính `private` (C# chuẩn) | Hành vi chính | Bất biến miền (`Invariants`) | Lý do tách lớp (SRP) & Quan hệ sở hữu |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **`Unit`** | `Abstract` (`abstract class`) | `private readonly string _id;`<br/>`private readonly Faction _faction;`<br/>`private readonly UnitClass _unitClass;`<br/>`private readonly WeaponType _weaponType;`<br/>`private HexCoord _position;`<br/>`private readonly int _maxHp;`<br/>`private int _currentHp;`<br/>`private readonly int _atk;`<br/>`private readonly int _def;`<br/>`private readonly int _movePoints;`<br/>`private int _remainingMovePoints;`<br/>`private readonly int _minRange;`<br/>`private readonly int _maxRange;`<br/>`private bool _hasMoved;`<br/>`private bool _hasActed;`<br/>`private readonly AIType? _aiType;`<br/>`private readonly List<ISkill> _skills;`<br/>`private readonly List<StatusBuff> _activeBuffs;` | `public virtual void TakeDamage(int amount)`<br/>`public int Heal(int amount)`<br/>`public void MoveTo(HexCoord destination, int moveCost)`<br/>`public void ForceDisplaceTo(HexCoord destination)`<br/>`public virtual int GetEffectiveMaxRange(TerrainType terrain)`<br/>`public virtual bool CanMeleeCounter => true;`<br/>`public virtual bool IsEnragedPhase => false;`<br/>`public void ApplyBuff(StatusBuff buff)`<br/>`public float GetTotalDamageReduction()`<br/>`public void TickTurnStart()`<br/>`public void MarkActed()`<br/>`public bool IsAlive => _currentHp > 0;`<br/>`public IReadOnlyList<ISkill> Skills`<br/>`public IReadOnlyList<StatusBuff> ActiveBuffs` | `0 <= _currentHp <= _maxHp`, `_maxHp > 0`, `_atk > 0`, `_def >= 0`, `_movePoints >= 0`, `0 <= _remainingMovePoints <= _movePoints`, `1 <= _minRange <= _maxRange`. Không bao giờ trả về `List<T>` có thể bị sửa ngoài lớp. | **SRP:** Đóng gói trạng thái sống/chết, di chuyển, hồi chiêu, buff và hợp đồng đa hình chung cho mọi binh chủng.<br/>**Quan hệ:** **Composition** sở hữu `_skills` và `_activeBuffs`; được sở hữu (*Aggregation/Composition*) bởi `BattleSession`. |
| **`SwordUnit`** | `Concrete` (`sealed class : Unit`) | Kế thừa toàn bộ trường từ `Unit` (`UnitClass.Sword`, `WeaponType.Sword`, mang `HealSkill`). | Thừa kế hành vi cận chiến chuẩn (`CanMeleeCounter => true`, tầm `1..1`); chỉ số nạp từ `balance.json` qua `UnitFactory`. | Kế thừa trọn vẹn bất biến `Unit`; `WeaponType == WeaponType.Sword`. | **SRP:** Định danh thực thể Kiếm sĩ trong Tam giác Vũ khí (`Sword > Axe`), tách rõ kiểu binh chủng mà không hard-code số liệu.<br/>**Quan hệ:** Kế thừa (`: Unit`), thỏa LSP 100%. |
| **`AxeUnit`** | `Concrete` (`sealed class : Unit`) | Kế thừa từ `Unit` (`UnitClass.Axe`, `WeaponType.Axe`, mang `PushSkill`). | Thừa kế hành vi cận chiến chuẩn (`CanMeleeCounter => true`); phối hợp `PushSkill` để phá chốt & va chạm. | `WeaponType == WeaponType.Axe`; bất biến `Unit`. | **SRP:** Định danh thực thể Chiến binh Rìu (`Axe > Lance`) sát thương cao, chuyên phá phòng tuyến.<br/>**Quan hệ:** Kế thừa (`: Unit`), thỏa LSP 100%. |
| **`LanceUnit`** | `Concrete` (`sealed class : Unit`) | Kế thừa từ `Unit` (`UnitClass.Lance`, `WeaponType.Lance`, mang `PushSkill`). | Thừa kế hành vi cận chiến chuẩn (`CanMeleeCounter => true`); khắc chế `SwordUnit` và tạo thế `Flanking`. | `WeaponType == WeaponType.Lance`; bất biến `Unit`. | **SRP:** Định danh thực thể Thương thủ (`Lance > Sword`) cân bằng công thủ.<br/>**Quan hệ:** Kế thừa (`: Unit`), thỏa LSP 100%. |
| **`ArcherUnit`** | `Concrete` (`sealed class : Unit`) | Kế thừa từ `Unit` (`UnitClass.Archer`, `WeaponType.Bow`, mang `HealSkill`) + `private readonly int _hillRangeBonus;`. | `public override bool CanMeleeCounter => false;`<br/>`public override int GetEffectiveMaxRange(TerrainType terrain)` (cộng `_hillRangeBonus` khi đứng trên `TerrainType.Hill`). | `_minRange >= 2`, `_hillRangeBonus >= 0`, `CanMeleeCounter == false`. | **SRP:** Cài đặt hành vi đa hình tầm xa của Cung thủ (`R04`, `R06`) mà không cần bất kỳ lệnh `if (unit is ArcherUnit)` nào trong `RuleEngine` hay `IAIStrategy`.<br/>**Quan hệ:** Kế thừa (`: Unit`), thỏa LSP 100%. |
| **`ShieldUnit`** | `Concrete` (`sealed class : Unit`) | Kế thừa từ `Unit` (`UnitClass.Shield`, `WeaponType.Shield`, mang `GuardSkill`). | Hành vi tiên phong cận chiến chịu đòn (`CanMeleeCounter => true`); phối hợp `GuardSkill` khóa cửa ải. | `WeaponType == WeaponType.Shield`; bất biến `Unit`. | **SRP:** Định danh thực thể Hiệp sĩ Khiên chuyên giữ tuyến trước và làm mỏ neo kẹp đôi.<br/>**Quan hệ:** Kế thừa (`: Unit`), thỏa LSP 100%. |
| **`BossUnit`** | `Concrete` (`sealed class : Unit`) | Kế thừa từ `Unit` (`UnitClass.Boss`, `WeaponType.BossHeavy`, mang `PushSkill` + `GuardSkill`) + `private bool _isEnragedPhase;` + `private readonly float _enrageThreshold;`. | `public override bool IsEnragedPhase => _isEnragedPhase;`<br/>`public override void TakeDamage(int amount)` (gọi `base.TakeDamage(amount)` và kích hoạt `_isEnragedPhase = true` ngay khi `CurrentHp > 0 && CurrentHp * 2 <= MaxHp`).<br/>`public void RestoreEnragedState(bool isEnraged)` (chỉ dùng cho khôi phục `Save/Load`). | `_isEnragedPhase` chuyển 1 chiều (`false → true`) tại ngưỡng `HP <= 50%` (kiểm tra số nguyên tránh sai số `float`); `0 < _enrageThreshold < 1`. | **SRP:** Đóng gói trạng thái 2 pha của Thủ lĩnh Công thành ngay trên thực thể miền, cho phép `BossAI` đọc đa hình `unit.IsEnragedPhase` mà không downcast.<br/>**Quan hệ:** Kế thừa (`: Unit`), thỏa LSP 100%. |
| **`HexTile`** | `Concrete` (`sealed class`) | `private readonly HexCoord _coord;`<br/>`private readonly TerrainType _terrainType;`<br/>`private readonly int _moveCost;`<br/>`private readonly int _defenseBonus;`<br/>`private readonly float _attackMultiplier;`<br/>`private readonly bool _isPassable;`<br/>`private readonly bool _triggersCollision;`<br/>`private readonly bool _isDefensePoint;`<br/>`private Unit _occupant;` | `public bool IsOccupied => _occupant != null;`<br/>`public bool CanPassThrough(Faction moverFaction)`<br/>`public bool CanStopOn()`<br/>`public void PlaceUnit(Unit unit)`<br/>`public void RemoveUnit()` | Không bao giờ cho phép `PlaceUnit` lên ô `!_isPassable` (`Obstacle`) hoặc ô đang có `_occupant != null`; `_moveCost >= 1`; `_defenseBonus >= 0`; `_attackMultiplier > 0`. | **SRP:** Đóng gói luật chiếm chỗ và hiệu ứng địa hình của từng ô lục giác (`R02`, `R06`).<br/>**Quan hệ:** Được sở hữu vòng đời (**Composition**) bởi `HexGrid`; giữ tham chiếu không sở hữu (**Association**) tới `_occupant`. |
| **`HexGrid`** | `Concrete` (`sealed class`) | `private readonly int _width;`<br/>`private readonly int _height;`<br/>`private readonly Dictionary<HexCoord, HexTile> _tiles;`<br/>`private readonly HexCoord? _defensePoint;` | `public bool IsInBounds(HexCoord coord)`<br/>`public HexTile GetTile(HexCoord coord)`<br/>`public IReadOnlyList<HexTile> GetNeighborTiles(HexCoord coord)`<br/>`public void PlaceUnit(Unit unit, HexCoord coord)`<br/>`public void MoveUnit(Unit unit, HexCoord to)`<br/>`public void RemoveUnit(Unit unit)`<br/>`public bool IsFlanking(Unit attacker, HexCoord attackerPos, Unit target)`<br/>`public HexCoord GetPushDestination(HexCoord casterPos, HexCoord targetPos)`<br/>`public IReadOnlyDictionary<HexCoord, HexTile> Tiles` | `_width > 0`, `_height > 0`; mọi `HexCoord` hợp lệ theo công thức *odd-r* `0 <= r < _height` và `0 <= q + floor(r/2) < _width` đều tồn tại đúng 1 `HexTile`; mỗi `Unit` chiếm tối đa 1 ô trên lưới. | **SRP:** Quản lý toàn vẹn không gian 2D lục giác, phép truy vấn hình học (`Flanking`, hướng đẩy `PushSkill`) và đồng bộ vị trí `Unit ↔ HexTile`.<br/>**Quan hệ:** **Composition** sở hữu toàn bộ `HexTile`; được sở hữu (**Composition**) bởi `BattleSession`. |
| **`StatusBuff`** | `Concrete` (`sealed class`) | `private readonly BuffType _buffType;`<br/>`private readonly float _damageReduction;`<br/>`private int _remainingRounds;` | `public void TickRound()`<br/>`public bool IsExpired => _remainingRounds <= 0;` | `_remainingRounds >= 0`, `0.0f <= _damageReduction < 1.0f`. | **SRP:** Đóng gói vòng đời và hiệu ứng của trạng thái tạm thời (`Guarding`), dễ mở rộng thêm buff mới theo OCP mà không sửa `Unit`.<br/>**Quan hệ:** Được sở hữu vòng đời (**Composition**) bởi `Unit`. |
| **`SkillBase`** | `Abstract` (`abstract class : ISkill`) | `private readonly string _skillId;`<br/>`private readonly SkillType _skillType;`<br/>`private readonly int _maxCooldown;`<br/>`private int _currentCooldown;`<br/>`private readonly int _minRange;`<br/>`private readonly int _maxRange;` | `public bool IsReady => _currentCooldown == 0;`<br/>`public virtual bool CanExecute(BattleSession session, Unit caster, HexCoord targetCoord)`<br/>`public abstract SkillPreview PreviewEffect(BattleSession session, Unit caster, HexCoord castPos, HexCoord targetCoord);`<br/>`public abstract SkillExecutionResult Execute(BattleSession session, Unit caster, HexCoord targetCoord);`<br/>`public void TickCooldown()`<br/>`public void RestoreCooldown(int cooldown)`<br/>`protected void TriggerCooldown()` | `0 <= _currentCooldown <= _maxCooldown`; `_maxCooldown >= 0`; `0 <= _minRange <= _maxRange`. | **SRP:** Quản lý chung chu kỳ hồi chiêu (`Cooldown`) và kiểm tra tầm thi triển (`R07`); giao phần cơ chế hiệu ứng cho 3 lớp con bằng Template Method / Polymorphism.<br/>**Quan hệ:** Được sở hữu (**Composition**) bởi `Unit`. |
| **`PushSkill`** | `Concrete` (`sealed class : SkillBase`) | `private readonly float _damageMultiplier;`<br/>`private readonly int _pushDistance;`<br/>`private readonly int _collisionDamage;`<br/>`private readonly RuleEngine _ruleEngine;` | Override `CanExecute`, `PreviewEffect`, `Execute`: gây sát thương `85%` không phản công, tính ô đẩy `GetPushDestination()`, dịch chuyển mục tiêu hoặc kích hoạt sát thương va chạm `+8` xuyên giáp (`R07`). | `_damageMultiplier > 0`, `_pushDistance >= 1`, `_collisionDamage >= 0`. | **SRP:** Đóng gói trọn vẹn cơ chế đẩy lùi & va chạm địa hình/đơn vị khác. |
| **`GuardSkill`** | `Concrete` (`sealed class : SkillBase`) | `private readonly float _damageReduction;`<br/>`private readonly int _durationRounds;` | Override `CanExecute` (chỉ mục tiêu bản thân `targetCoord == caster.Position`), `PreviewEffect`, `Execute`: gắn `StatusBuff(BuffType.Guarding, 0.40f, 1)` lên `caster`. | `0.0f < _damageReduction < 1.0f`, `_durationRounds >= 1`. | **SRP:** Đóng gói cơ chế phòng thủ giảm sát thương có thời hạn. |
| **`HealSkill`** | `Concrete` (`sealed class : SkillBase`) | `private readonly int _healAmount;` | Override `CanExecute` (bản thân hoặc đồng minh sống trong tầm `0..1` và `CurrentHp < MaxHp`), `PreviewEffect`, `Execute`: gọi `target.Heal(_healAmount)` kẹp `CurrentHp <= MaxHp`. | `_healAmount > 0`. | **SRP:** Đóng gói cơ chế hồi phục HP cho bản thân/đồng minh. |
| **`BattleMetrics`** | `Concrete` (`sealed class`) | `private int _enemyKills;`<br/>`private int _flankCount;`<br/>`private int _collisionCount;` | `public void RecordKill()`<br/>`public void RecordFlank()`<br/>`public void RecordCollision()`<br/>`public void Restore(int kills, int flanks, int collisions)` | `_enemyKills >= 0`, `_flankCount >= 0`, `_collisionCount >= 0`. | **SRP:** Tách bộ đếm chỉ số chiến thuật phục vụ `ScoreCalculator` (`R11`) và `BattleSnapshot` (`R12`) khỏi logic chiến đấu của `BattleSession`.<br/>**Quan hệ:** Được sở hữu (**Composition**) bởi `BattleSession`. |
| **`BattleSession`** | `Concrete` (`sealed class` — Aggregate Root) | `private readonly string _levelId;`<br/>`private readonly int _levelIndex;`<br/>`private readonly HexGrid _grid;`<br/>`private readonly List<Unit> _units;`<br/>`private readonly ObjectiveType _objectiveType;`<br/>`private readonly int _targetTurns;`<br/>`private readonly int _parTurns;`<br/>`private readonly int _maxTurnLimit;`<br/>`private readonly int _baseClearScore;`<br/>`private int _currentRound;`<br/>`private TurnPhase _currentPhase;`<br/>`private readonly BattleMetrics _metrics;` | `public void RegisterUnit(Unit unit)`<br/>`public IReadOnlyList<Unit> GetAliveUnits(Faction faction)`<br/>`public Unit GetUnitById(string id)`<br/>`public Unit GetBossUnit()`<br/>`public void RemoveDefeatedFromGrid()`<br/>`public void SetPhase(TurnPhase nextPhase)`<br/>`public void AdvanceRound()`<br/>`public BattleSnapshot CreateSnapshot(int unlockedLevel, int campaignScore)` | `_currentRound >= 1`; `_maxTurnLimit >= 1`; mọi `Unit` còn sống đều đứng trên đúng 1 ô hợp lệ của `_grid`; `_units` chỉ phơi bày `IReadOnlyList<Unit>`. | **SRP:** Là gốc tổng hợp (*Aggregate Root*) giữ toàn vẹn trạng thái một trận đấu để `TurnManager`, `VictoryEvaluator`, `ScoreCalculator` và `Save/Load` thao tác nhất quán.<br/>**Quan hệ:** **Composition** sở hữu `HexGrid`, `BattleMetrics` và tập `Unit`. |

### 2.3. Dịch vụ Miền & Chiến thuật (`Domain Services` & `AI Strategies`)

| Tên lớp / Interface | Phân loại | Phụ thuộc tiêm qua Constructor (`private readonly`) | Hành vi chính | Bất biến / Nguyên tắc thiết kế | Lý do tách lớp (SRP) & Quan hệ |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **`RuleEngine`** | `Concrete` (Domain Service) | `private readonly BalanceConfig _balance;` | `TriangleRelation GetTriangleRelation(WeaponType atk, WeaponType def)`<br/>`float GetTriangleMultiplier(WeaponType atk, WeaponType def)`<br/>`CombatPreview CalculateAttackPreview(BattleSession session, Unit attacker, HexCoord attackerPos, Unit defender)`<br/>`CombatResolution ResolveAttack(BattleSession session, Unit attacker, Unit defender)`<br/>`int CalculateSkillDamage(BattleSession session, Unit caster, Unit target, float multiplier)`<br/>`int ApplyCollisionDamage(Unit target, int rawCollisionDmg)` | Hoàn toàn không lưu trạng thái trận (*Stateless*), mọi hệ số đọc từ `_balance` (`balance.json`, cấm hard-code). | **SRP:** Tập trung toàn bộ luật tính toán chiến đấu (`R03`, `R04`, `R05`, `R06`, `R07`) tại một điểm duy nhất, loại bỏ hoàn toàn trùng lặp công thức giữa Combat thật, Preview và AI. |
| **`Pathfinder`** | `Concrete` (Algorithm Service) | *(Không lưu trạng thái; nhận `HexGrid`, `Unit` qua tham số)* | `IReadOnlyDictionary<HexCoord, int> GetReachableTiles(HexGrid grid, Unit unit)`<br/>`IReadOnlyList<HexCoord> FindShortestPath(HexGrid grid, Unit unit, HexCoord goal, bool ignoreMoveLimit)` | Luôn tất định (*deterministic tie-breaking*), không bao giờ sửa trạng thái `HexGrid` hay `Unit`. | **SRP:** Cô lập hoàn toàn thuật toán đồ thị lục giác (Bounded Dijkstra & Hex A*) để dùng chung cho cả UI vùng di chuyển của người chơi lẫn AI. |
| **`MoveValidator`** | `Concrete` (Domain Service) | `private readonly Pathfinder _pathfinder;` | `void ValidateMove(BattleSession session, Unit unit, HexCoord destination)`<br/>`void ValidateAttack(BattleSession session, Unit attacker, Unit target)`<br/>`void ValidateSkill(BattleSession session, Unit caster, string skillId, HexCoord targetCoord)` | Ném `InvalidMoveException` với thông điệp rõ ràng ngay khi vi phạm `R02`/`R04`/`R07`/`R09`; không thay đổi trạng thái phiên khi ném lỗi. | **SRP:** Tách riêng bước `2. VALIDATE` khỏi bước `3. APPLY` trong vòng lặp Turn Loop (`R12`). |
| **`SquadSetupValidator`** | `Concrete` (Domain Service) | *(Stateless)* | `void ValidateSquad(LevelDefinition level, IReadOnlyList<SquadSlotSelection> selections)` | Đảm bảo `1 <= selections.Count <= level.MaxSquadSlots`, mọi ô thuộc `playerSpawnTiles`, không trùng ô, không thuộc `Obstacle`. | **SRP:** Đóng gói quy tắc `R08` cho màn hình chuẩn bị đội hình (`UC02`). |
| **`VictoryEvaluator`** | `Concrete` (Domain Service) | *(Stateless)* | `BattleOutcome Evaluate(BattleSession session, bool isEndOfEnemyPhase)` | Luôn thực thi đúng thứ tự ưu tiên biên đồng thời `R10`: (1) `AlivePlayers == 0 → Defeat` → (2) Thỏa mục tiêu Thắng → `Victory` → (3) Thua theo mục tiêu (`Defense` bị chiếm / hết `MaxTurnLimit`) → `Defeat` → (4) `Ongoing`. | **SRP:** Tách biệt hoàn toàn luật kết thúc trận cho 3 mục tiêu (`Elimination`, `Defense`, `BossKill`). |
| **`ScoreCalculator`** | `Concrete` (Domain Service) | `private readonly BalanceConfig _balance;` | `ScoreBreakdown Calculate(BattleSession session, BattleOutcome outcome)` | Trả `0` khi `Defeat`; tính chính xác số nguyên theo `R11` khi `Victory`. | **SRP:** Đóng gói riêng công thức điểm, tách khỏi `VictoryEvaluator` và `HighScoreService`. |
| **`HighScoreService`** | `Concrete` (Domain Service) | `private readonly ISaveStorage _storage;` | `IReadOnlyList<HighScoreEntry> GetTopScores()`<br/>`IReadOnlyList<HighScoreEntry> SubmitScore(HighScoreEntry entry)` | Giới hạn tối đa `10` bản ghi, sắp xếp chuẩn `R11`; lan truyền hoặc xử lý tường minh `SaveCorruptedException`. | **SRP:** Quản lý nghiệp vụ Bảng Xếp hạng độc lập với định dạng lưu JSON cụ thể (thông qua `ISaveStorage`). |
| **`TurnManager`** | `Concrete` (Orchestrator Service) | `private readonly BattleSession _session;`<br/>`private readonly MoveValidator _validator;`<br/>`private readonly RuleEngine _ruleEngine;`<br/>`private readonly Pathfinder _pathfinder;`<br/>`private readonly VictoryEvaluator _victoryEvaluator;`<br/>`private readonly IReadOnlyDictionary<AIType, IAIStrategy> _aiStrategies;`<br/>`private readonly List<IGameObserver> _observers;` | `void ExecutePlayerMove(string unitId, HexCoord dest)`<br/>`void ExecutePlayerAttack(string attackerId, string targetId)`<br/>`void ExecutePlayerSkill(string casterId, string skillId, HexCoord targetCoord)`<br/>`void ExecutePlayerWait(string unitId)`<br/>`void EndPlayerTurn()`<br/>`void ExecuteEnemyPhase()` | Chỉ nhận lệnh người chơi khi `CurrentPhase == TurnPhase.PlayerPhase`; bảo đảm thứ tự tuần tự `instanceId` trong `EnemyPhase`; quản lý đăng ký/hủy đăng ký `IGameObserver` sạch sẽ (0 rò rỉ Event). | **SRP:** Điều phối vòng đời Turn Loop `Validate → Apply → Resolve → Notify` (`R09`) mà không ôm công thức chiến đấu hay thuật toán tìm đường. |
| **`IAIStrategy`** | `Interface` | *(Hợp đồng Strategy Pattern)* | `AIAction DecideAction(BattleSession session, Unit actingUnit);` | Không tự thay đổi trạng thái `BattleSession`; chỉ trả về `AIAction` hợp lệ. | **SRP / OCP:** Cho phép thay đổi/bổ sung thuật toán AI mới tại Runtime mà không sửa `TurnManager`. |
| **`AIStrategyBase`** | `Abstract` (`abstract class : IAIStrategy`) | `protected readonly RuleEngine RuleEngine;`<br/>`protected readonly Pathfinder Pathfinder;` | `public AIAction DecideAction(BattleSession session, Unit unit)` (Template Method chung)<br/>`protected abstract float ScoreAttack(...)`<br/>`protected abstract float ScoreSkill(...)`<br/>`protected abstract float ScorePosition(...)`<br/>`protected abstract AIAction DecideFallbackMove(...)` | Loại bỏ mã lặp (DRY) giữa 3 AI trong việc duyệt `V_move`, tie-breaking tất định và tạo `AIAction`. | **SRP / DRY:** Tách khung tìm kiếm ứng viên chung khỏi bộ trọng số quyết định riêng của từng chiến thuật. |
| **`AggressiveAI`** | `Concrete` (`sealed class : AIStrategyBase`) | Kế thừa `RuleEngine`, `Pathfinder`. | Override các hàm chấm điểm theo xu hướng áp sát nhanh, tối đa sát thương tức thời, bỏ qua bất lợi Tam giác Vũ khí. | Trọng số tấn công trực diện & khoảng cách ngắn nhất. | **SRP:** Hiện thực chiến thuật AI cấp 1 (trực diện, dễ bị khai thác bởi Tam giác & `Flanking`). |
| **`TriangleHunterAI`** | `Concrete` (`sealed class : AIStrategyBase`) | Kế thừa `RuleEngine`, `Pathfinder`. | Override chấm điểm có nhận thức sâu về Tam giác Vũ khí (`+35/-30`), `Flanking` (`+20`), `Hill`/`Forest` (`+15..+25`), né phản công, `PushSkill` đập tường/đẩy chốt và `HealSkill`. | Không dùng `is`/`as`; đánh giá tầm đồi và kỹ năng qua `GetEffectiveMaxRange` và `SkillPreview`. | **SRP:** Hiện thực chiến thuật AI cấp 2 (chiến thuật toàn diện, chống spam đơn binh chủng). |
| **`BossAI`** | `Concrete` (`sealed class : AIStrategyBase`) | Kế thừa `RuleEngine`, `Pathfinder`. | Đọc đa hình `unit.IsEnragedPhase` (`HP <= 50%`): Pha 1 ưu tiên phá tuyến & `PushSkill`; Pha 2 ưu tiên giữ `GuardSkill`, chiếm `Forest`/`Hill` và săn mục tiêu thấp máu / `!target.CanMeleeCounter`. | Chuyển pha tức thì tại `CurrentHp * 2 <= MaxHp`, không phụ thuộc ép kiểu sang `BossUnit`. | **SRP:** Hiện thực chiến thuật Thủ lĩnh 2 pha cho Màn 7 (`level_07.json`). |

### 2.4. Danh mục Enum & Cây Ngoại lệ Nghiệp vụ

#### a) Enum giàu nghĩa ($\ge 3$ giá trị — tính vào mô hình miền)

| Tên Enum | Các giá trị chuẩn C# | Vai trò nghiệp vụ |
| :--- | :--- | :--- |
| **`UnitClass`** | `Sword`, `Axe`, `Lance`, `Archer`, `Shield`, `Boss` | Phân loại 5 binh chủng người chơi + Boss (tuyệt đối không có `Berserker`). |
| **`WeaponType`** | `Sword`, `Axe`, `Lance`, `Bow`, `Shield`, `BossHeavy` | Đầu vào ma trận khắc chế Tam giác Vũ khí (`R03`). |
| **`TerrainType`** | `Plain`, `Forest`, `Hill`, `Obstacle` | Xác định chi phí di chuyển, cộng thủ, nhân công, cộng tầm bắn Cung thủ và va chạm (`R06`). |
| **`ObjectiveType`** | `Elimination`, `Defense`, `BossKill` | Phân biệt 3 dạng mục tiêu màn chơi cho `VictoryEvaluator` (`R10`). |
| **`TurnPhase`** | `SquadPrep`, `PlayerPhase`, `EnemyPhase`, `Victory`, `Defeat` | Trạng thái pha của State Machine / `TurnManager` (`R09`). |
| **`AIType`** | `Aggressive`, `TriangleHunter`, `Boss` | Khóa ánh xạ từ dữ liệu JSON màn chơi sang thực thể `IAIStrategy`. |
| **`SkillType`** | `Push`, `Guard`, `Heal` | Phân loại 3 cơ chế kỹ năng chủ động (`R07`). |
| **`TriangleRelation`** | `Advantage`, `Neutral`, `Disadvantage` | Kết quả so sánh Tam giác Vũ khí cho `RuleEngine`, `IAIStrategy` và biểu tượng UI. |
| **`AIActionType`** | `Wait`, `Attack`, `UseSkill` | Phân loại hành động trong Value Object `AIAction`. |
| **`BattleOutcome`** | `Ongoing`, `Victory`, `Defeat` | Kết quả đánh giá điều kiện Thắng/Thua tại bước `Resolve` (`R10`). |

*(Ghi chú: Hai Enum phụ trợ `Faction { Player, Enemy }` và `BuffType { Guarding }` dùng cho phân biệt phe & định danh buff mở rộng; không đưa vào thống kê lớp/Enum giàu nghĩa theo Khóa 1 Checklist MI4090).*

#### b) Cây Ngoại lệ Riêng (`Assets/Scripts/Core/Exceptions/`)

| Tên Ngoại lệ | Kế thừa | Tình huống ném ra (`R12`) |
| :--- | :--- | :--- |
| **`GameException`** | `System.Exception` | Lớp gốc trừu tượng cho mọi ngoại lệ nghiệp vụ trong `HexStrategy.Core`. |
| **`InvalidMoveException`** | `GameException` | Di chuyển sai ô / hết `MovePoints`, tấn công ngoài tầm, dùng kỹ năng đang hồi chiêu, ra lệnh sai pha, hoặc đội hình `UC02` vi phạm slot/trùng ô. |
| **`InvalidLevelDataException`** | `GameException` | Tệp `balance.json` hoặc `level_XX.json` thiếu trường, sai `schemaVersion`, tọa độ ngoài lưới, quân nằm trên `Obstacle`, hoặc vi phạm bất biến chỉ số (`MaxHp <= 0`, `maxSquadSlots <= 0`). |
| **`SaveCorruptedException`** | `GameException` | Tệp `save_slot_1.json` hoặc `highscores.json` sai định dạng JSON, bị chỉnh sửa sai bất biến (`CurrentHp > MaxHp`, `Cooldown < 0`, tham chiếu `levelId` không tồn tại). |

### 2.5. Tóm tắt Quan hệ Sở hữu (Ownership & Lifecycle)

- **Composition (Sở hữu vòng đời chặt — hủy cha sẽ hủy con):**
  - `BattleSession` ◆── `1` `HexGrid`
  - `BattleSession` ◆── `1` `BattleMetrics`
  - `BattleSession` ◆── `1..*` `Unit`
  - `HexGrid` ◆── `W×H` `HexTile`
  - `Unit` ◆── `1..2` `SkillBase` (`ISkill`)
  - `Unit` ◆── `0..*` `StatusBuff`
- **Association (Liên kết không sở hữu vòng đời):**
  - `HexTile` ── `0..1` `Unit` (`_occupant`: khi `Unit` chết hoặc di chuyển, `HexTile` chỉ gỡ tham chiếu, không quản lý vòng đời `Unit`).
  - `TurnManager` ── `0..*` `IGameObserver` (đăng ký/hủy đăng ký tường minh).
- **Dependency / Strategy Injection (Tiêm qua Constructor tại Composition Root):**
  - `TurnManager` ──▶ `BattleSession`, `MoveValidator`, `RuleEngine`, `Pathfinder`, `VictoryEvaluator`, `IAIStrategy`.
  - `AIStrategyBase` ──▶ `RuleEngine`, `Pathfinder`.
  - `PushSkill` ──▶ `RuleEngine`.

---

## Phần 3 — Giả mã Thuật toán Chơi & AI (`A1.4` / `3.3`)

---

### 3.1. Thuật toán 1: Hex A* / Dijkstra Pathfinding trên Lưới Lục giác Axial `(q, r)` / Cube

Thuật toán tìm đường trong `Pathfinder` phục vụ 2 bài toán cốt lõi trên lưới Pointy-Top Hex tọa độ Axial `(q, r)` (với thành phần Cube ngầm định $s = -q - r$):
- **Bài toán 1A (`ComputeReachableTiles` — Bounded Dijkstra):** Xác định toàn bộ tập ô đơn vị có thể **dừng** trong lượt hiện tại với ngân sách `unit.RemainingMovePoints` (tính trọng số địa hình `Plain = 1`, `Forest = 2`, `Hill = 2`, `Obstacle = ∞`, đi xuyên đồng minh nhưng không dừng đè, không đi xuyên quân địch).
- **Bài toán 1B (`FindShortestPath` — Hex A\*):** Tìm đường đi tối ưu chi phí thấp nhất từ `start` đến `goal` (dùng khi người chơi di chuyển đến một ô cụ thể và khi AI tiến quân tiếp cận mục tiêu trên toàn bản đồ).

#### a) Định nghĩa hàm Heuristic & Tính chất Tối ưu

Hàm khoảng cách lục giác trên tọa độ Cube $(q, r, s)$ với $s = -q - r$:
$$h(A, B) = \frac{\lvert q_A - q_B \rvert + \lvert r_A - r_B \rvert + \lvert s_A - s_B \rvert}{2} \times c_{\min}$$
Trong đó $c_{\min} = \min(\text{MoveCost của mọi địa hình đi qua được}) = 1$ (địa hình `Plain`).
- **Tính chấp nhận được (*Admissible*):** Mọi bước đi giữa 2 ô kề nhau đều tốn ít nhất $1$ điểm di chuyển ($\ge c_{\min}$), nên $h(A, B) \le h^*(A, B)$ luôn đúng.
- **Tính nhất quán (*Consistent*):** Với mọi cặp ô kề $(u, v)$, $\lvert h(u, B) - h(v, B) \rvert \le 1 \le w(u, v)$, do đó A* đảm bảo tìm được đường đi chi phí nhỏ nhất ngay lần đầu rút `goal` ra khỏi hàng đợi ưu tiên.

#### b) Giả mã chi tiết từng bước

```text
// Hằng số 6 vector hướng kề chuẩn trên lưới Axial (Pointy-Top)
CONST HEX_DIRECTIONS = [(+1,0), (+1,-1), (0,-1), (-1,0), (-1,+1), (0,+1)]

// ============================================================================
// THUẬT TOÁN 1A: TÍNH TẬP Ô CÓ THỂ DỪNG TRONG LƯỢT (BOUNDED DIJKSTRA)
// ============================================================================
FUNCTION ComputeReachableTiles(grid: HexGrid, unit: Unit) -> Map<HexCoord, int>:
    // Bước 1.1: Kiểm tra đầu vào & điều kiện biên hết điểm di chuyển
    result <- EmptyMap<HexCoord, int>()
    IF unit == null OR NOT unit.IsAlive OR unit.RemainingMovePoints <= 0:
        RETURN result

    start <- unit.Position
    maxBudget <- unit.RemainingMovePoints

    // Bước 1.2: Khởi tạo tập chi phí tốt nhất & hàng đợi ưu tiên (Min-Heap)
    // Khóa sắp xếp tất định: (cost, coord.R, coord.Q)
    bestCost <- EmptyMap<HexCoord, int>()
    bestCost[start] <- 0
    openSet <- MinPriorityQueue<(cost: int, r: int, q: int), HexCoord>()
    openSet.Enqueue((0, start.R, start.Q), start)

    // Bước 1.3: Duyệt Dijkstra mở rộng trong giới hạn maxBudget
    WHILE NOT openSet.IsEmpty():
        (currentCost, current) <- openSet.Dequeue()

        // Bỏ qua bản ghi cũ đã bị thay bằng chi phí nhỏ hơn
        IF currentCost > bestCost[current]:
            CONTINUE

        // Bước 1.4: Duyệt 6 ô kề lục giác
        FOR EACH dir IN HEX_DIRECTIONS:
            nextCoord <- current.Add(dir)

            // Kiểm tra biên lưới chữ nhật odd-r
            IF NOT grid.IsInBounds(nextCoord):
                CONTINUE

            nextTile <- grid.GetTile(nextCoord)

            // Bước 1.5: Kiểm tra vật cản & đơn vị chiếm chỗ (R02, R06)
            // - Obstacle -> chặn tuyệt đối
            // - Ô có Enemy -> chặn tuyệt đối (không đi xuyên, không dừng)
            // - Ô có Ally -> được phép đi xuyên (vẫn đưa vào openSet), nhưng KHÔNG được dừng
            IF NOT nextTile.CanPassThrough(unit.Faction):
                CONTINUE

            newCost <- currentCost + nextTile.MoveCost
            IF newCost > maxBudget:
                CONTINUE

            IF (nextCoord NOT IN bestCost) OR (newCost < bestCost[nextCoord]):
                bestCost[nextCoord] <- newCost
                openSet.Enqueue((newCost, nextCoord.R, nextCoord.Q), nextCoord)

                // Chỉ đưa vào tập đích có thể dừng nếu ô trống hoàn toàn (CanStopOn)
                IF nextTile.CanStopOn():
                    result[nextCoord] <- newCost

    RETURN result


// ============================================================================
// THUẬT TOÁN 1B: TÌM ĐƯỜNG ĐI NGẮN NHẤT CÓ TRỌNG SỐ ĐỊA HÌNH (HEX A*)
// ============================================================================
FUNCTION FindShortestPath(grid: HexGrid, unit: Unit, goal: HexCoord, ignoreMoveLimit: bool) -> List<HexCoord>:
    // Bước 1.6: Kiểm tra biên đầu vào
    start <- unit.Position
    IF NOT grid.IsInBounds(start) OR NOT grid.IsInBounds(goal):
        RETURN EmptyList()

    IF start == goal:
        RETURN [start]

    goalTile <- grid.GetTile(goal)
    // Không thể dừng trên Obstacle hoặc ô đã có đơn vị khác (đồng minh hay địch)
    IF NOT goalTile.CanStopOn():
        RETURN EmptyList()

    maxBudget <- ignoreMoveLimit ? INT_MAX : unit.RemainingMovePoints
    IF maxBudget <= 0:
        RETURN EmptyList()

    // Bước 1.7: Khởi tạo bảng gScore, cameFrom, closedSet & Min-Heap cho A*
    // Khóa ưu tiên tất định: (fScore, hScore, coord.R, coord.Q)
    gScore <- EmptyMap<HexCoord, int>()
    cameFrom <- EmptyMap<HexCoord, HexCoord>()
    closedSet <- EmptySet<HexCoord>()
    openSet <- MinPriorityQueue<(f: int, h: int, r: int, q: int), HexCoord>()

    hStart <- start.DistanceTo(goal)
    gScore[start] <- 0
    openSet.Enqueue((hStart, hStart, start.R, start.Q), start)

    // Bước 1.8: Vòng lặp chính A*
    WHILE NOT openSet.IsEmpty():
        current <- openSet.Dequeue()

        IF current IN closedSet:
            CONTINUE

        // Đã tới đích với chi phí tối ưu (do heuristic nhất quán)
        IF current == goal:
            RETURN ReconstructPath(cameFrom, start, goal)

        closedSet.Add(current)
        currentG <- gScore[current]

        FOR EACH dir IN HEX_DIRECTIONS:
            neighbor <- current.Add(dir)

            IF NOT grid.IsInBounds(neighbor) OR (neighbor IN closedSet):
                CONTINUE

            neighborTile <- grid.GetTile(neighbor)

            // Không được đi xuyên Obstacle hoặc đơn vị phe địch
            IF NOT neighborTile.CanPassThrough(unit.Faction):
                CONTINUE

            tentativeG <- currentG + neighborTile.MoveCost
            IF tentativeG > maxBudget:
                CONTINUE

            IF (neighbor NOT IN gScore) OR (tentativeG < gScore[neighbor]):
                cameFrom[neighbor] <- current
                gScore[neighbor] <- tentativeG
                h <- neighbor.DistanceTo(goal)
                f <- tentativeG + h
                openSet.Enqueue((f, h, neighbor.R, neighbor.Q), neighbor)

    // Bước 1.9: Không tồn tại đường đi hợp lệ (bị cô lập hoặc vượt maxBudget)
    RETURN EmptyList()


FUNCTION ReconstructPath(cameFrom: Map<HexCoord, HexCoord>, start: HexCoord, goal: HexCoord) -> List<HexCoord>:
    path <- EmptyList<HexCoord>()
    cursor <- goal
    WHILE cursor != start:
        path.Add(cursor)
        cursor <- cameFrom[cursor]
    path.Add(start)
    path.Reverse()
    RETURN path
```

#### c) Phân tích Độ phức tạp Thời gian & Không gian

Đặt $V = W \times H$ là tổng số ô lục giác trên bản đồ ($V \le 11 \times 8 = 88$ ở Màn 7), mỗi ô có bậc tối đa $6$ nên số cạnh $E \le 6V$.
- **Độ phức tạp thời gian:**
  - `FindShortestPath` (Hex A* với Binary Min-Heap): Trường hợp xấu nhất $O((V + E) \log V) = O(V \log V)$. Với $V \le 88$, $V \log_2 V \approx 570$ phép toán heap — thực thi dưới $0.05\text{ ms}$.
  - `ComputeReachableTiles` (Bounded Dijkstra với ngân sách $M = \text{RemainingMovePoints} \le 3$): Số ô tối đa trong bán kính lục giác $M$ là $V_M = 1 + 3M(M+1)$ (với $M = 3$, $V_M \le 37$ ô). Độ phức tạp thực tế là $O(V_M \log V_M)$ (bị chặn trên bởi $O(V \log V)$).
- **Độ phức tạp không gian:**
  - `gScore` / `bestCost`, `cameFrom`, `closedSet`, `openSet`: $O(V)$ cho A* và $O(V_M)$ cho Bounded Dijkstra (chỉ vài kilobyte, không gây áp lực GC).

#### d) Danh sách Trường hợp biên (Edge Cases)

| STT | Trường hợp biên | Hành vi chuẩn theo đặc tả |
| :---: | :--- | :--- |
| 1 | `goal == start` | Trả về ngay danh sách 1 phần tử `[start]`, chi phí `0`, không chạy vòng lặp mở rộng. |
| 2 | `goal` nằm ngoài biên bản đồ hoặc có `TerrainType.Obstacle` | Trả về danh sách rỗng `[]` (khi gọi qua `MoveValidator` sẽ ném `InvalidMoveException`). |
| 3 | `goal` đang có đơn vị khác chiếm chỗ (kể cả đồng minh hay địch) | `goalTile.CanStopOn()` trả `false` → trả về `[]`, ngăn tuyệt đối lỗi 2 quân đứng chồng lên 1 ô. |
| 4 | Đường đi bị cô lập hoàn toàn bởi `Obstacle` và/hoặc hàng rào quân địch | `openSet` cạn mà không gặp `goal` → thoát vòng lặp an toàn, trả về `[]` (không treo lặp vô hạn). |
| 5 | Đơn vị hết điểm di chuyển (`RemainingMovePoints == 0`) hoặc đã chết | `ComputeReachableTiles` trả map rỗng `{}`; `FindShortestPath(..., ignoreMoveLimit: false)` trả `[]` (trừ khi `goal == start`). |
| 6 | Đồng minh đứng chặn giữa hành lang hẹp 1 ô | `CanPassThrough(unit.Faction)` trả `true` nên thuật toán vẫn mở rộng xuyên qua ô đồng minh; nếu đủ `MovePoints` đi tới ô trống phía sau thì ô sau hợp lệ, còn chính ô đồng minh bị loại khỏi `result` vì `CanStopOn() == false`. |
| 7 | Chi phí địa hình không đồng nhất (`Forest`/`Hill = 2 MP`) khi đơn vị chỉ còn `1 MP` | `newCost > maxBudget` loại ô rừng/đồi dù khoảng cách hình học bằng `1`. |
| 8 | Hai đường đi cùng tổng chi phí `f` và `g` | Khóa ưu tiên tất định `(f, h, r, q)` bảo đảm luôn chọn đúng 1 đường duy nhất giữa các lần chạy Unit Test. |

#### e) Bảng ánh xạ 1-1 Giả mã Thuật toán 1 → Lớp & Phương thức trong `HexStrategy.Core`

| Bước giả mã | Mô tả bước | Lớp trong `HexStrategy.Core` | Phương thức / Thuộc tính tương ứng |
| :--- | :--- | :--- | :--- |
| `HEX_DIRECTIONS`, `Add`, `DistanceTo` | 6 hướng kề lục giác & khoảng cách Cube | `HexCoord` (`Entities/`) | `HexCoord.Directions`, `HexCoord.Add(HexCoord)`, `HexCoord.DistanceTo(HexCoord)` |
| `1.1` – `1.5` | Bounded Dijkstra tính tập ô có thể dừng | `Pathfinder` (`Rules/`) | `Pathfinder.GetReachableTiles(HexGrid grid, Unit unit)` |
| `IsInBounds`, `GetTile` | Kiểm tra biên *odd-r* & lấy ô | `HexGrid` (`Entities/`) | `HexGrid.IsInBounds(HexCoord)`, `HexGrid.GetTile(HexCoord)` |
| `CanPassThrough`, `CanStopOn`, `MoveCost` | Luật xuyên đồng minh / chặn địch & `Obstacle` | `HexTile` (`Entities/`) | `HexTile.CanPassThrough(Faction)`, `HexTile.CanStopOn()`, `HexTile.MoveCost` |
| `1.6` – `1.9` | Hex A* tìm đường ngắn nhất có trọng số | `Pathfinder` (`Rules/`) | `Pathfinder.FindShortestPath(HexGrid grid, Unit unit, HexCoord goal, bool ignoreMoveLimit)` |
| `ReconstructPath` | Truy vết danh sách tọa độ đường đi | `Pathfinder` (`Rules/`) | `private static IReadOnlyList<HexCoord> ReconstructPath(...)` |
| Xác thực lệnh di chuyển Player | Kiểm tra đường đi & ném `InvalidMoveException` | `MoveValidator` (`Rules/`) | `MoveValidator.ValidateMove(BattleSession session, Unit unit, HexCoord destination)` |

---

### 3.2. Thuật toán 2: Tactical AI Decision & Target Scoring (`AggressiveAI`, `TriangleHunterAI`, `BossAI`)

Thuật toán ra quyết định AI hoạt động theo mô hình **Strategy Pattern + Template Method** (`AIStrategyBase : IAIStrategy`) gồm 3 chiến thuật cụ thể: `AggressiveAI`, `TriangleHunterAI`, và `BossAI` (tự chuyển Pha 2 khi `HP <= 50%`).

Mọi đánh giá chiến thuật đều **thuần đa hình (0 `is`/`as` downcast)**:
- Lợi thế Tam giác Vũ khí (`Sword > Axe > Lance > Sword`) gọi qua `RuleEngine.CalculateAttackPreview(...)`.
- Tầm bắn `ArcherUnit` trên `Hill` (`2..3`) gọi qua `unit.GetEffectiveMaxRange(tile.TerrainType)`.
- Miễn phản công tầm xa (`Dist >= 2`) và đặc trưng mục tiêu tầm xa (`!target.CanMeleeCounter`) đọc trực tiếp từ `CombatPreview.WillTriggerCounter` và `Unit.CanMeleeCounter`.
- Hiệu ứng 3 kỹ năng (`PushSkill` đẩy va chạm/rời chốt, `GuardSkill` giảm 40% sát thương, `HealSkill` hồi 25 HP) đọc đa hình qua `ISkill.PreviewEffect(...) → SkillPreview`.
- Trạng thái Pha 2 của Boss đọc đa hình qua `unit.IsEnragedPhase` (bảo toàn bất biến nguyên `CurrentHp * 2 <= MaxHp`).

#### a) Giả mã Khung điều phối chung (`AIStrategyBase.DecideAction`)

```text
// ============================================================================
// THUẬT TOÁN 2A: KHUNG RA QUYẾT ĐỊNH CHUNG CHO MỌI CHIẾN THUẬT AI
// ============================================================================
FUNCTION DecideAction(session: BattleSession, actingUnit: Unit) -> AIAction:
    // Bước 2.1: Bảo vệ trường hợp biên (đơn vị chết, đã hành động, hoặc hết địch/người chơi)
    IF actingUnit == null OR NOT actingUnit.IsAlive OR actingUnit.HasActed:
        RETURN AIAction.CreateWait(actingUnit.Position, 0)

    enemyTargets <- session.GetAliveUnits(Faction.Player)
    IF enemyTargets.Count == 0:
        RETURN AIAction.CreateWait(actingUnit.Position, 0)

    allies <- session.GetAliveUnits(actingUnit.Faction)
    grid <- session.Grid

    // Bước 2.2: Sinh tập ô ứng viên có thể đứng để hành động V_move = {vị trí hiện tại} U Reachable
    reachableMap <- Pathfinder.GetReachableTiles(grid, actingUnit)
    candidatePositions <- [actingUnit.Position] + SortDeterministic(reachableMap.Keys)

    bestAction <- null
    bestScore <- -INFINITY

    // Bước 2.3: Duyệt tổ hợp (Vị trí ứng viên pos ∈ V_move) × (Tấn công thường & Kỹ năng sẵn sàng)
    FOR EACH pos IN candidatePositions:
        tile <- grid.GetTile(pos)
        effectiveMaxRange <- actingUnit.GetEffectiveMaxRange(tile.TerrainType)
        posScore <- ScorePosition(session, actingUnit, pos, tile, enemyTargets)

        // --- Nhánh 2.3a: Đánh giá Tấn công thường lên từng đơn vị người chơi trong tầm ---
        FOR EACH target IN SortById(enemyTargets):
            dist <- pos.DistanceTo(target.Position)
            IF dist < actingUnit.MinRange OR dist > effectiveMaxRange:
                CONTINUE

            // RuleEngine tự tính đủ: Tam giác Vũ khí, Flanking tại pos, Hill (+10% ATK),
            // Forest/Hill (+DEF mục tiêu), Guarding (-40%), và Phản công (0 nếu dist >= 2 hoặc !CanMeleeCounter)
            preview <- RuleEngine.CalculateAttackPreview(session, actingUnit, pos, target)
            totalScore <- posScore + ScoreAttack(session, actingUnit, pos, target, preview)

            IF IsBetterAction(totalScore, AIActionType.Attack, target.Position, pos, bestScore, bestAction):
                bestScore <- totalScore
                path <- BuildMovePath(grid, actingUnit, pos)
                bestAction <- AIAction.CreateAttack(pos, path, target.Position, totalScore)

        // --- Nhánh 2.3b: Đánh giá các Kỹ năng Chủ động đã hết hồi chiêu ---
        FOR EACH skill IN actingUnit.Skills:
            IF NOT skill.IsReady:
                CONTINUE

            // Lấy các tọa độ mục tiêu hợp lệ theo loại kỹ năng (Self / Ally / Enemy trong tầm từ pos)
            skillTargets <- CollectCandidateSkillTargets(session, actingUnit, pos, skill, enemyTargets, allies)

            FOR EACH targetCoord IN SortDeterministic(skillTargets):
                skillPreview <- skill.PreviewEffect(session, actingUnit, pos, targetCoord)
                skillScore <- ScoreSkill(session, actingUnit, pos, targetCoord, skillPreview)

                IF skillScore <= 0:
                    CONTINUE // Không phí kỹ năng nếu không mang lại giá trị chiến thuật dương

                totalScore <- posScore + skillScore
                IF IsBetterAction(totalScore, AIActionType.UseSkill, targetCoord, pos, bestScore, bestAction):
                    bestScore <- totalScore
                    path <- BuildMovePath(grid, actingUnit, pos)
                    bestAction <- AIAction.CreateSkill(pos, path, skill.SkillId, targetCoord, totalScore)

    // Bước 2.4: Nếu tìm được ít nhất 1 hành động Tấn công hoặc Kỹ năng có ích -> thực thi
    IF bestAction != null:
        RETURN bestAction

    // Bước 2.5: Nhánh Fallback — Không có mục tiêu trong tầm -> Di chuyển tiếp cận mục tiêu tối ưu
    RETURN DecideFallbackMove(session, actingUnit, candidatePositions, enemyTargets)
```

#### b) Giả mã Hàm Chấm điểm & Fallback cho 3 Chiến thuật Cụ thể

```text
// ============================================================================
// THUẬT TOÁN 2B: CHIẾN THUẬT 1 — AggressiveAI (Trực diện, tối đa sát thương)
// ============================================================================
METHOD AggressiveAI.ScorePosition(session, unit, pos, tile, enemies) -> float:
    // Ít quan tâm địa hình phòng thủ; chỉ thưởng nhỏ (+3) nếu ô là Hill hoặc DefensePoint
    score <- 0.0
    IF tile.IsDefensePoint AND session.ObjectiveType == ObjectiveType.Defense:
        score <- score + 40.0
    ELSE IF tile.TerrainType == TerrainType.Hill:
        score <- score + 3.0
    RETURN score

METHOD AggressiveAI.ScoreAttack(session, unit, pos, target, preview) -> float:
    // Ưu tiên sát thương thô lớn nhất & kết liễu, PHỚT LỜ bất lợi Tam giác Vũ khí
    score <- preview.ExpectedDamage * 1.5
    IF preview.IsLethal:
        score <- score + 100.0
    IF preview.IsFlanking:
        score <- score + 10.0
    // Phạt nhẹ khi chịu phản công (không quá e ngại đổi máu)
    score <- score - preview.ExpectedCounterDamage * 0.25
    RETURN score

METHOD AggressiveAI.ScoreSkill(session, unit, pos, targetCoord, sp: SkillPreview) -> float:
    IF sp.SkillType == SkillType.Push:
        RETURN sp.EstimatedDamage * 1.4 + (sp.CausesCollision ? 25.0 : 0.0)
    IF sp.SkillType == SkillType.Heal:
        // Chỉ tự hồi khi máu bản thân nguy kịch (< 35%)
        RETURN (targetCoord == unit.Position AND unit.CurrentHp * 100 < unit.MaxHp * 35) ? 50.0 : -1.0
    IF sp.SkillType == SkillType.Guard:
        RETURN (unit.CurrentHp * 100 < unit.MaxHp * 40) ? 35.0 : -1.0
    RETURN -1.0

METHOD AggressiveAI.DecideFallbackMove(session, unit, candidatePositions, enemies) -> AIAction:
    // Chọn mục tiêu gần nhất theo A* (hoặc DefensePoint nếu màn Defense và gần hơn)
    focusGoal <- FindNearestReachableObjectiveOrEnemy(session, unit, enemies)
    RETURN PickMoveReducingDistance(session, unit, candidatePositions, focusGoal, preferCover: false)


// ============================================================================
// THUẬT TOÁN 2C: CHIẾN THUẬT 2 — TriangleHunterAI (Săn khắc chế & Địa hình)
// ============================================================================
METHOD TriangleHunterAI.ScorePosition(session, unit, pos, tile, enemies) -> float:
    score <- 0.0

    // Thưởng chiếm chốt mục tiêu ở màn Defense
    IF tile.IsDefensePoint AND session.ObjectiveType == ObjectiveType.Defense:
        score <- score + 60.0

    // Thưởng địa hình chiến thuật (đa hình: kiểm tra đơn vị có hưởng tầm xa trên Hill hay không)
    gainsRangeOnHill <- unit.GetEffectiveMaxRange(TerrainType.Hill) > unit.GetEffectiveMaxRange(TerrainType.Plain)
    IF tile.TerrainType == TerrainType.Hill:
        score <- score + (gainsRangeOnHill ? 25.0 : 15.0)
    ELSE IF tile.TerrainType == TerrainType.Forest:
        score <- score + 15.0

    // Nếu là đơn vị không phản công cận chiến (ArcherUnit), phạt đứng kề địch (dist == 1)
    IF NOT unit.CanMeleeCounter:
        adjacentEnemies <- Count(e IN enemies WHERE pos.DistanceTo(e.Position) == 1)
        score <- score - adjacentEnemies * 25.0

    RETURN score

METHOD TriangleHunterAI.ScoreAttack(session, unit, pos, target, preview) -> float:
    score <- preview.ExpectedDamage * 1.5

    // Trọng số Tam giác Vũ khí (khớp Mục 4.2.4 GDD)
    IF preview.TriangleRelation == TriangleRelation.Advantage:
        score <- score + 35.0
    ELSE IF preview.TriangleRelation == TriangleRelation.Disadvantage:
        score <- score - 30.0

    // Thưởng đánh kẹp đôi Flanking (+20) và kết liễu (+120)
    IF preview.IsFlanking:
        score <- score + 20.0
    IF preview.IsLethal:
        score <- score + 120.0

    // Phạt mạnh sát thương phản công; Archer bắn từ dist >= 2 có ExpectedCounterDamage == 0 -> lợi thế lớn
    score <- score - preview.ExpectedCounterDamage * 0.80
    RETURN score

METHOD TriangleHunterAI.ScoreSkill(session, unit, pos, targetCoord, sp: SkillPreview) -> float:
    IF sp.SkillType == SkillType.Push:
        score <- sp.EstimatedDamage * 1.3
        IF sp.CausesCollision:
            score <- score + 40.0   // Thưởng lớn khi đẩy đập tường Obstacle/biên/đồng minh (+8 dmg xuyên giáp)
        IF sp.DisplacesFromDefensePoint:
            score <- score + 35.0   // Phá chốt phòng thủ của ShieldUnit người chơi
        IF sp.DisplacesFromDefensiveTerrain:
            score <- score + 15.0   // Hất địch khỏi Forest/Hill
        RETURN score

    IF sp.SkillType == SkillType.Heal:
        ally <- session.Grid.GetTile(targetCoord).Occupant
        IF ally != null AND ally.CurrentHp * 2 <= ally.MaxHp:
            missingRatio <- 1.0 - (float)ally.CurrentHp / ally.MaxHp
            RETURN 65.0 + missingRatio * 40.0
        RETURN -1.0

    IF sp.SkillType == SkillType.Guard:
        inDanger <- AnyEnemyCanReach(session, pos)
        IF inDanger AND unit.CurrentHp * 100 <= unit.MaxHp * 70:
            RETURN 45.0
        RETURN -1.0

    RETURN -1.0

METHOD TriangleHunterAI.DecideFallbackMove(session, unit, candidatePositions, enemies) -> AIAction:
    // Ưu tiên tiến về mục tiêu mà mình khắc chế Tam giác (Advantage) trước, sau đó xét gần nhất
    bestTarget <- ArgMax(e IN enemies : TrianglePriority(unit, e) - AStarDistance(unit, e) * 8)
    RETURN PickMoveReducingDistance(session, unit, candidatePositions, bestTarget.Position, preferCover: true)


// ============================================================================
// THUẬT TOÁN 2D: CHIẾN THUẬT 3 — BossAI (Chuyển Pha 2 tại HP <= 50%)
// ============================================================================
METHOD BossAI.ScorePosition(session, unit, pos, tile, enemies) -> float:
    // Đọc đa hình trạng thái pha (BossUnit.IsEnragedPhase == true khi CurrentHp * 2 <= MaxHp)
    isPhase2 <- unit.IsEnragedPhase OR (unit.CurrentHp * 2 <= unit.MaxHp)
    score <- 0.0

    IF isPhase2:
        // Pha 2 (Cố thủ & Kết liễu): ưu tiên mạnh ô có thủ cao (Forest +3 DEF / Hill +2 DEF)
        IF tile.TerrainType == TerrainType.Forest:
            score <- score + 25.0
        ELSE IF tile.TerrainType == TerrainType.Hill:
            score <- score + 20.0
    ELSE:
        // Pha 1 (Phá tuyến): ưu tiên nhẹ Hill (+10% ATK)
        IF tile.TerrainType == TerrainType.Hill:
            score <- score + 10.0

    RETURN score

METHOD BossAI.ScoreAttack(session, unit, pos, target, preview) -> float:
    isPhase2 <- unit.IsEnragedPhase OR (unit.CurrentHp * 2 <= unit.MaxHp)
    score <- preview.ExpectedDamage * 1.5

    IF preview.IsFlanking:
        score <- score + 20.0

    IF NOT isPhase2:
        // Pha 1 (HP > 50%): Tập trung phá tuyến trước, đổi máu mạnh tay
        IF preview.IsLethal:
            score <- score + 110.0
        score <- score - preview.ExpectedCounterDamage * 0.35
    ELSE:
        // Pha 2 (HP <= 50%): Ưu tiên KẾT LIỄU mục tiêu thấp máu & săn tuyến sau (ArcherUnit)
        IF preview.IsLethal:
            score <- score + 160.0
        missingRatio <- 1.0 - (float)target.CurrentHp / target.MaxHp
        score <- score + missingRatio * 45.0
        IF NOT target.CanMeleeCounter:
            score <- score + 35.0   // Săn đơn vị tầm xa mỏng máu (đa hình, không downcast ArcherUnit)
        score <- score - preview.ExpectedCounterDamage * 0.70

    RETURN score

METHOD BossAI.ScoreSkill(session, unit, pos, targetCoord, sp: SkillPreview) -> float:
    isPhase2 <- unit.IsEnragedPhase OR (unit.CurrentHp * 2 <= unit.MaxHp)

    IF sp.SkillType == SkillType.Guard:
        // Pha 2: ưu tiên cực cao (+140) để bật GuardSkill (-40% dmg) ngay khi hết hồi chiêu và chưa có buff
        IF isPhase2 AND unit.GetTotalDamageReduction() <= 0.0:
            RETURN 140.0
        RETURN -1.0

    IF sp.SkillType == SkillType.Push:
        score <- sp.EstimatedDamage * 1.4
        IF sp.CausesCollision:
            score <- score + 45.0   // Đẩy va tường Obstacle (+8 dmg xuyên giáp)
        IF NOT isPhase2:
            score <- score + 25.0   // Pha 1 chủ động dùng PushSkill phá vỡ đội hình ShieldUnit
        IF sp.DisplacesFromDefensiveTerrain:
            score <- score + 15.0
        RETURN score

    RETURN -1.0

METHOD BossAI.DecideFallbackMove(session, unit, candidatePositions, enemies) -> AIAction:
    isPhase2 <- unit.IsEnragedPhase OR (unit.CurrentHp * 2 <= unit.MaxHp)
    IF isPhase2:
        // Pha 2: tiến về mục tiêu thấp máu nhất hoặc tầm xa (!CanMeleeCounter), ưu tiên đi qua Forest/Hill
        bestTarget <- ArgMax(e IN enemies : (NOT e.CanMeleeCounter ? 30 : 0) + (1.0 - e.CurrentHp/e.MaxHp)*40 - AStarDistance(unit, e)*10)
        RETURN PickMoveReducingDistance(session, unit, candidatePositions, bestTarget.Position, preferCover: true)
    ELSE:
        // Pha 1: tiến thẳng áp sát mục tiêu gần nhất
        nearest <- FindNearestEnemy(session, unit, enemies)
        RETURN PickMoveReducingDistance(session, unit, candidatePositions, nearest.Position, preferCover: false)


// ============================================================================
// HÀM PHỤ TRỢ FALLBACK & TIE-BREAKING TẤT ĐỊNH
// ============================================================================
FUNCTION PickMoveReducingDistance(session, unit, candidatePositions, goalCoord, preferCover: bool) -> AIAction:
    // Tìm bước tiến tốt nhất trong candidatePositions bằng khoảng cách A* (hoặc Hex Distance nếu bị chặn kín)
    bestPos <- unit.Position
    bestHeuristic <- -INFINITY

    FOR EACH pos IN candidatePositions:
        // Tính đường A* bỏ giới hạn MovePoints từ pos đến lân cận trống của goalCoord
        pathDist <- ComputeMinPathCostToAdjacent(session.Grid, unit, pos, goalCoord)
        tile <- session.Grid.GetTile(pos)
        coverBonus <- (preferCover AND (tile.TerrainType == Forest OR tile.TerrainType == Hill)) ? 1.5 : 0.0

        IF pathDist < INT_MAX:
            score <- -pathDist * 10.0 + coverBonus
        ELSE:
            // Fallback cấp 2 khi bị chặn đường hoàn toàn: giảm khoảng cách Euclid/Hex hoặc đứng thủ
            score <- -pos.DistanceTo(goalCoord) * 2.0 + coverBonus

        IF score > bestHeuristic:
            bestHeuristic <- score
            bestPos <- pos

    path <- BuildMovePath(session.Grid, unit, bestPos)
    RETURN AIAction.CreateWait(bestPos, path, bestHeuristic)
```

#### c) Phân tích Độ phức tạp Thời gian & Không gian

Đặt:
- $V = W \times H \le 88$ (tổng ô bản đồ tối đa ở Màn 7),
- $R = \lvert V_{\text{move}} \rvert \le 1 + 3M(M+1) \le 37$ (số ô đi được trong 1 lượt với $M \le 3$),
- $U_P \le 5$ (số đơn vị người chơi còn sống), $U_E \le 7$ (số đơn vị địch còn sống),
- $S \le 2$ (số kỹ năng mỗi đơn vị).

- **Độ phức tạp thời gian cho 01 đơn vị AI:**
  1. Bước 2.2 (`GetReachableTiles`): $O(R \log R) \subseteq O(V \log V)$.
  2. Bước 2.3 (Chấm điểm tấn công & kỹ năng trên mọi $pos \in V_{\text{move}}$):
     - Mỗi cặp `(pos, target)` gọi `CalculateAttackPreview` (trong đó kiểm tra `IsFlanking` chỉ duyệt tối đa 6 ô kề của `target` $\Rightarrow O(1)$) và `PreviewEffect` ($O(1)$).
     - Tổng bước 2.3: $O\bigl(R \cdot (U_P + S \cdot (U_P + U_E))\bigr)$.
  3. Bước 2.5 (Fallback nếu không đánh/dùng kỹ năng được): tối đa chạy A* đến các mục tiêu $O(U_P \cdot V \log V)$ (hoặc $O(V \log V)$ nếu chạy 1 lần Dijkstra ngược từ mục tiêu).
  - **Tổng độ phức tạp mỗi đơn vị AI:**
    $$T_{\text{unit}} = O\bigl(V \log V + R \cdot S \cdot (U_P + U_E)\bigr)$$
  - **Tổng cho cả `EnemyPhase` ($U_E$ đơn vị):** $O\bigl(U_E \cdot (V \log V + R \cdot S \cdot (U_P + U_E))\bigr)$.
  - **Định lượng thực tế trên Màn 7 (`11×8`, 5 địch):** $R \le 37, U_P \le 5, S \le 2 \Rightarrow$ dưới $2{,}500$ phép tính cơ bản mỗi đơn vị địch ($\approx 0.1\text{–}0.3\text{ ms}$ trên CPU phổ thông), đảm bảo **`EnemyPhase` phản hồi tức thì, 0 giật/treo khung hình UI**.
- **Độ phức tạp không gian:**
  - Lưu tập ứng viên `candidatePositions`, bản đồ `reachableMap` và bảng nội bộ A*: $O(V + R)$ — giải phóng ngay sau khi `DecideAction` trả về `AIAction`.

#### d) Danh sách Trường hợp biên (Edge Cases)

| STT | Trường hợp biên | Hành vi chuẩn theo đặc tả |
| :---: | :--- | :--- |
| 1 | Không có đơn vị người chơi nào trong tầm đánh hoặc tầm kỹ năng từ mọi $pos \in V_{\text{move}}$ | `bestAction == null` → chuyển sang Bước 2.5 (`DecideFallbackMove`) di chuyển tiến sát mục tiêu ưu tiên nhất theo chiến thuật AI. |
| 2 | Mọi đường tiếp cận đều bị chặn kín (tường `Obstacle` + hàng rào `ShieldUnit` khóa cửa) | `ComputeMinPathCostToAdjacent` trả `INT_MAX` → kích hoạt Fallback cấp 2 (tiến lại gần nhất theo `HexCoord.DistanceTo` và ưu tiên chiếm `Forest`/`Hill`) hoặc trả `AIAction.CreateWait(unit.Position)`, không văng ngoại lệ. |
| 3 | Đơn vị AI bị bao vây kín (`GetReachableTiles` trả rỗng) nhưng có mục tiêu trong tầm ngay tại chỗ | `candidatePositions` luôn chứa `unit.Position` ở đầu danh sách → AI vẫn đánh giá tấn công / dùng kỹ năng tại chỗ bình thường. |
| 4 | `ArcherUnit` địch bị cận chiến người chơi áp sát khoảng cách `1` (`dist < MinRange = 2`) | Không thể bắn tại vị trí hiện tại; vòng lặp Bước 2.3 tự động ưu tiên các ô rút lui ra khoảng cách `2..3` (ưu tiên `Hill` `+25` điểm, thoát phạt `-25` đứng kề địch) để bắn miễn phản công. Nếu bị bao vây không rút được, cân nhắc `HealSkill` hoặc `Wait`. |
| 5 | `BossUnit` tụt xuống đúng biên `50%` HP (`130 / 260`) | Kiểm tra bằng số nguyên `CurrentHp * 2 <= MaxHp` (tránh sai số `float`) → kích hoạt Pha 2 chính xác, ưu tiên bật `GuardSkill` (`+140`) và đổi mục tiêu sang săn thấp máu / `!CanMeleeCounter`. |
| 6 | Toàn bộ kỹ năng của đơn vị đang hồi chiêu (`CurrentCooldown > 0`) | `if (!skill.IsReady) continue;` bỏ qua nhánh kỹ năng gọn gàng, không sinh lệnh bất hợp lệ. |
| 7 | Hai tổ hợp `(pos, action, target)` đạt đúng bằng điểm nhau (`totalScore == bestScore`) | Hàm `IsBetterAction` phá hòa tất định theo thứ tự: `AIActionType` (`Attack > UseSkill > Wait`) → `targetCoord (R, Q)` → `pos (R, Q)`, đảm bảo 100% tái lập trong Unit Test. |
| 8 | Toàn bộ quân người chơi đã chết (`enemyTargets.Count == 0`) | Thoát sớm ở Bước 2.1 trả `AIAction.CreateWait(unit.Position)`, bảo vệ phòng thủ dù `VictoryEvaluator` đã chặn trước. |

#### e) Bảng ánh xạ 1-1 Giả mã Thuật toán 2 → Lớp & Phương thức trong `HexStrategy.Core`

| Bước giả mã | Mô tả bước | Lớp / Interface trong `HexStrategy.Core` | Phương thức / Thuộc tính tương ứng |
| :--- | :--- | :--- | :--- |
| Hợp đồng chiến thuật AI | Giao diện quyết định hành động | `IAIStrategy` (`AI/`) | `AIAction DecideAction(BattleSession session, Unit actingUnit)` |
| `2.1` – `2.5` | Khung duyệt `V_move`, kỹ năng, tie-break & fallback | `AIStrategyBase` (`AI/`) | `DecideAction(...)`, `CollectCandidateSkillTargets(...)`, `IsBetterAction(...)`, `PickMoveReducingDistance(...)` |
| `CalculateAttackPreview` | Dự báo sát thương, Tam giác, `Flanking`, `Hill`, phản công | `RuleEngine` (`Rules/`) | `RuleEngine.CalculateAttackPreview(BattleSession, Unit, HexCoord, Unit)` |
| `GetEffectiveMaxRange`, `CanMeleeCounter`, `IsEnragedPhase` | Đa hình đặc trưng `ArcherUnit` & `BossUnit` (0 downcast) | `Unit`, `ArcherUnit`, `BossUnit` (`Entities/`) | `Unit.GetEffectiveMaxRange(TerrainType)`, `Unit.CanMeleeCounter`, `Unit.IsEnragedPhase` |
| `skill.PreviewEffect` | Dự báo hiệu ứng kỹ năng không biến đổi trạng thái | `ISkill`, `PushSkill`, `GuardSkill`, `HealSkill` (`Entities/`) | `ISkill.PreviewEffect(BattleSession, Unit, HexCoord, HexCoord)` |
| `2B` (`AggressiveAI`) | Chấm điểm trực diện & fallback gần nhất | `AggressiveAI` (`AI/`) | `ScorePosition(...)`, `ScoreAttack(...)`, `ScoreSkill(...)`, `DecideFallbackMove(...)` |
| `2C` (`TriangleHunterAI`) | Chấm điểm Tam giác, `Flanking`, `Hill`/`Forest`, `Push`/`Heal` | `TriangleHunterAI` (`AI/`) | `ScorePosition(...)`, `ScoreAttack(...)`, `ScoreSkill(...)`, `DecideFallbackMove(...)` |
| `2D` (`BossAI`) | Chấm điểm 2 pha động tại `HP <= 50%` | `BossAI` (`AI/`) | `ScorePosition(...)`, `ScoreAttack(...)`, `ScoreSkill(...)`, `DecideFallbackMove(...)` |
| Thực thi `AIAction` tuần tự | Duyệt địch theo `instanceId`, áp dụng `Move` + `Attack`/`Skill` | `TurnManager` (`Rules/`) | `TurnManager.ExecuteEnemyPhase()`, `private void ApplyAIAction(Unit, AIAction)` |

---

## Phần 4 — Bảng Tự kiểm đối chiếu Bước 2 với Checklist MI4090

| Mã Checklist | Yêu cầu Tiêu chí MI4090 | Mức đáp ứng trong Bước 2 | Vị trí minh chứng cụ thể | Trạng thái |
| :---: | :--- | :--- | :--- | :---: |
| **`A1.2`** | **Phân tích Màn chơi, Cây chức năng & Sơ đồ Use Case:** có PlantUML Use Case đầy đủ Actor & `<<include>>`/`<<extend>>`, đặc tả luồng chính/phụ/ngoại lệ và ánh xạ 1-1 với Scene/Controller. | **Đạt đầy đủ:** Đã tạo sơ đồ PlantUML chuẩn tại `docs/uml/usecase.puml` (3 Actor, đủ `UC01`–`UC07` + 9 sub-UC với `<<include>>`/`<<extend>>` đúng chiều UML); đặc tả đầy đủ luồng chính/phụ/ngoại lệ kèm Custom Exception, cây phân cấp chức năng và 2 bảng ánh xạ 1-1 UC & 7 màn ↔ Scene/Controller. | `docs/uml/usecase.puml`; `docs/02_PhanTich.md` — **Phần 1** (`1.1`, `1.2`, `1.3`, `1.4`) | **Đạt (100%)** |
| **`A1.3`** | **Từ điển Lớp Thực thể & Value Object:** đầy đủ phân loại, thuộc tính `private` chuẩn C#, hành vi nghiệp vụ (không Anemic), bất biến miền, lý do SRP và quan hệ sở hữu (Composition/Aggregation/Association). | **Đạt đầy đủ:** Từ điển chi tiết gồm **6 Value Objects**, **15 Thực thể Abstract/Concrete**, **13 Dịch vụ Miền/Chiến thuật AI**, **10 Enum giàu nghĩa** ($\ge 3$ giá trị) và **4 lớp Ngoại lệ** — mọi trường đều `private _camelCase`, kiểm soát bất biến miền, không mảng rời rạc, không Berserker, không tiền tệ mua quân, nêu rõ SRP và quan hệ sở hữu. | `docs/02_PhanTich.md` — **Phần 2** (`2.1`, `2.2`, `2.3`, `2.4`, `2.5`) | **Đạt (100%)** |
| **`A1.4`** | **Giả mã Thuật toán Chơi & AI:** giả mã chi tiết từng bước, phân tích độ phức tạp $O(\dots)$ thời gian & không gian, xử lý trường hợp biên và ánh xạ 1-1 sang lớp/phương thức trong `Core`. | **Đạt đầy đủ:** Trình bày hoàn chỉnh giả mã **Thuật toán 1** (Bounded Dijkstra + Hex A* Axial/Cube có chứng minh Heuristic admissible/consistent) và **Thuật toán 2** (Tactical AI Decision & Scoring cho `AggressiveAI`, `TriangleHunterAI`, `BossAI` 2 pha tại `HP <= 50%`, tích hợp Tam giác Vũ khí, `ArcherUnit` trên `Hill`, `Forest`, `Flanking`, 3 kỹ năng không downcast), kèm phân tích $O(\dots)$, 16 trường hợp biên (8 + 8) và 2 bảng ánh xạ 1-1 sang `HexStrategy.Core`. | `docs/02_PhanTich.md` — **Phần 3** (`3.1`, `3.2`) | **Đạt (100%)** |
| **`3.1`** | **Phân rã Luật chơi, Use Case & Vòng lặp theo lượt ↔ Code:** kết nối chặt chẽ `UC01`–`UC07` và 7 màn với Turn Loop (`Validate → Apply → Resolve`) và bộ điều phối 3 tầng, không luật ẩn trong UI. | **Đạt đầy đủ:** Đặc tả `UC03` bám sát Turn Loop 5 giai đoạn; bảng ánh xạ 1-1 phân rạch rõ vai trò Adapter mỏng ở `App`, bộ nạp/lưu ở `Data`, và dịch vụ thuần C# ở `Core`; đường cong độ khó và ma trận chống spam chứng minh chiều sâu chiến thuật xuyên suốt 7 màn. | `docs/02_PhanTich.md` — **Phần 1** (`1.2`, `1.3`, `1.4`) | **Đạt (100%)** |
| **`3.2`** | **Mô hình Miền, Thực thể Game (`≥8` lớp thực chất) & Không Anemic Model:** chỉ tính lớp giàu hành vi & bất biến, loại bỏ DTO rỗng và Enum $\le 2$ giá trị theo Khóa 1, tuân thủ SRP & LSP. | **Vượt định mức:** Xác định rõ hơn **20 lớp/VO thực chất** có hành vi & bất biến miền (riêng nhóm Entity/VO cốt lõi đã vượt xa mức $\ge 8$), loại trừ tường minh Enum 2 giá trị khỏi định mức đếm, loại bỏ hoàn toàn `is`/`as` downcast và `override` rỗng. | `docs/02_PhanTich.md` — **Phần 2** (`2.1`–`2.5`) | **Đạt (100%)** |
| **`3.3`** | **Thuật toán Cốt lõi & AI Chiến thuật Minh bạch, Tất định, Hiệu năng cao:** thuật toán rõ ràng, có độ phức tạp phù hợp nhánh Turn-based (không treo UI), tie-breaking tất định phục vụ kiểm thử NUnit. | **Đạt đầy đủ:** Cả Hex A*/Dijkstra và AI Scoring đều dùng tie-breaking tất định theo tọa độ/ID, tổng chi phí tính toán mỗi `EnemyPhase` dưới $1\text{ ms}$ trên lưới tối đa `11×8`, và mọi bước giả mã ánh xạ 1-1 sang phương thức có thể viết Unit Test AAA độc lập trong `HexStrategy.Core`. | `docs/02_PhanTich.md` — **Phần 3** (`3.1c–e`, `3.2c–e`) | **Đạt (100%)** |
