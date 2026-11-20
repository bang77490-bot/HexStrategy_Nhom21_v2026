# BƯỚC 1B: KHẢO SÁT & ĐẶC TẢ TRÒ CHƠI (GAME DESIGN DOCUMENT — GDD)

> **Dự án:** `IronHex: Tactical Siege` (`HexStrategy_Nhom21_v2026`)
> **Học phần:** Bài tập lớn Lập trình hướng đối tượng (MI4090 – ĐHBK Hà Nội)
> **Quy mô nhóm:** 01 sinh viên — Phân nhánh **Chiến thuật theo lượt trên bản đồ lục giác 2D (Hex-grid Turn-based Tactical Strategy)**
> **Công nghệ & Nền tảng:** C# + Unity 2D, đóng gói thực thi độc lập trên **Windows (`.exe`)**
> **Kiến trúc mục tiêu:** 3 tầng tách biệt nghiêm ngặt (`HexStrategy.Core` thuần C# `noEngineReferences: true` ← `HexStrategy.Data` ← `HexStrategy.App`) tuân thủ tuyệt đối `GEMINI.md`.

---

## 1. Tổng quan trò chơi & Mô hình 4W + 1H

### 1.1. Định vị Trò chơi & Trải nghiệm Cốt lõi

- **Tên trò chơi:** **IronHex: Tactical Siege**
- **Thể loại:** *Turn-based Hex-grid Tactical Strategy 2D* (Chiến thuật theo lượt trên lưới lục giác 2D).
- **Bối cảnh & Chủ đề:** Chiến tranh trung cổ giữa quân đoàn phòng vệ biên cương (Phe Người chơi — *Player*) và liên quân Thiết Giáp xâm lược (Phe Địch — *Enemy*). Trò chơi tập trung 100% vào tư duy vị trí, khắc chế binh chủng, tận dụng địa hình và phối hợp kỹ năng thay vì may rủi hay cày cuốc tài nguyên.
- **Hệ tọa độ bản đồ lục giác:** Sử dụng lưới **Pointy-Top Hex** biểu diễn bằng **tọa độ Axial `(q, r)`** kèm thành phần Cube ngầm định $s = -q - r$ (thỏa bất biến $q + r + s = 0$). Bản đồ hình chữ nhật kích thước `width × height` ánh xạ từ tọa độ lưới `(col, row)` (kiểu *odd-r*) sang Axial theo quy tắc:
  $$q = \text{col} - \left\lfloor \frac{\text{row}}{2} \right\rfloor,\quad r = \text{row}$$
  Đơn vị chỉ được tồn tại trong tập ô thỏa $0 \le r < \text{height}$ và $0 \le q + \lfloor r / 2 \rfloor < \text{width}$.
- **Hệ thống Binh chủng (Chốt cố định):**
  - **Tam giác Vũ khí Trung cổ:** `Sword > Axe > Lance > Sword` (tương ứng `SwordUnit`, `AxeUnit`, `LanceUnit`).
  - **Cung thủ (`ArcherUnit`):** Tầm bắn cơ bản `2` ô, tấn công tầm xa **không bị đơn vị cận chiến phản công**, được `+1` tầm bắn tối đa (thành `2–3` ô) khi đứng trên địa hình `Hill`.
  - **Hiệp sĩ Khiên (`ShieldUnit`):** `MaxHp` và `Def` rất cao, `MovePoints` thấp (`2` ô), giữ tuyến trước và khóa nút cổ chai.
  - **Thủ lĩnh Công thành (`BossUnit`):** Xuất hiện ở màn 7 (`level_07.json`), sử dụng `BossAI` có cơ chế chuyển pha chiến thuật khi `CurrentHp <= 50% MaxHp`.
  - **Loại trừ tường minh:** **KHÔNG** có lớp Cuồng Chiến Sĩ (*Berserker*).
- **Cơ chế Đội hình trước trận (Không tiền tệ):**
  - Trước mỗi màn, người chơi được cấp số **slot chọn quân cố định** (`3–5` slot tùy màn chơi) để tự do lắp ghép đội hình từ 5 binh chủng (`SwordUnit`, `AxeUnit`, `LanceUnit`, `ArcherUnit`, `ShieldUnit`) vào các ô xuất quân (`playerSpawnTiles`).
  - **KHÔNG** có hệ thống tiền tệ, không mua bán quân và không có cửa hàng vật phẩm — toàn bộ chiều sâu nằm ở chọn đội hình phù hợp bản đồ và điều binh theo lượt.
- **Chiến dịch 7 màn chơi:** Trải dài từ `level_01.json` đến `level_07.json` (kích thước tăng dần từ `7x5` đến `11x8`), đan xen 3 dạng mục tiêu: **Tiêu diệt (`Elimination`)**, **Thủ thành (`Defense`)**, và **Công thành / Boss (`BossKill`)**, thiết kế cấu trúc địa hình – quân địch – AI sao cho không thể lặp lại một chiến thuật duy nhất để vượt qua cả 7 màn.

### 1.2. Mô hình 4W + 1H Ánh xạ Trực tiếp sang Kiến trúc Mã nguồn

| Thành phần 4W+1H | Câu hỏi khảo sát | Đặc tả cho `IronHex: Tactical Siege` | Ánh xạ trực tiếp sang Kiến trúc (A → B) |
| :--- | :--- | :--- | :--- |
| **WHO** | Ai chơi & những tác nhân nào tham gia trận đấu? | Người chơi điều khiển 3–5 đơn vị thuộc 5 lớp (`SwordUnit`, `AxeUnit`, `LanceUnit`, `ArcherUnit`, `ShieldUnit`); hệ thống AI điều khiển quân địch & `BossUnit` qua 3 chiến thuật (`AggressiveAI`, `TriangleHunterAI`, `BossAI`). | **Domain Classes (`HexStrategy.Core/Entities/`, `AI/`):** `Unit`, `SwordUnit`, `AxeUnit`, `LanceUnit`, `ArcherUnit`, `ShieldUnit`, `BossUnit`, `IAIStrategy` (`AggressiveAI`, `TriangleHunterAI`, `BossAI`), `ISkill` (`PushSkill`, `GuardSkill`, `HealSkill`). |
| **WHAT** | Luật chơi, điều kiện thắng/thua và cách tính điểm là gì? | Di chuyển theo `MovePoints` & địa hình (`Plain`, `Forest`, `Hill`, `Obstacle`), Tam giác Vũ khí, phản công cận chiến (`isCounter`), đánh kẹp đôi (`Flanking`), 3 kỹ năng có hồi chiêu, thắng/thua theo 3 mục tiêu (`Elimination`, `Defense`, `BossKill`) và công thức tính `Score`/`HighScore`. | **RuleEngine (`HexStrategy.Core/Rules/`):** `RuleEngine`, `MoveValidator`, `Pathfinder`, `VictoryEvaluator`, `ScoreCalculator`, `BattleSession`. |
| **WHERE** | Bối cảnh, luồng màn hình và bản đồ ở đâu? | Luồng 3 Scene Unity gọn sạch: Menu chính & BXH/Cài đặt → Chọn màn & Lập đội hình trước trận → Chiến trường Hex-grid 2D nạp động từ 7 tệp màn chơi (`7x5` đến `11x8`). | **Scenes & Map (`Assets/Scenes/`, `HexStrategy.Core/Entities/`):** `Scene_MainMenu`, `Scene_SquadPrep`, `Scene_Battle`; mô hình bản đồ `HexGrid` chứa tập `HexTile` với `HexCoord`. |
| **WHEN** | Sự kiện trò chơi diễn ra theo nhịp nào? | Vận hành theo chu kỳ **Vòng lượt (Round)**: `SquadPrep` → `PlayerPhase` → `EnemyPhase` → `RoundResolution` (giảm `Cooldown`, cập nhật `StatusBuff`, kiểm tra Thắng/Thua). Không dùng vật lý thời gian thực trong lõi luật. | **Turn Loop & State Machine (`HexStrategy.Core/Rules/`, `Patterns/`):** `TurnManager`, `TurnPhase`, `IGameState` / State Machine chuyển pha có Guard kiểm soát trạng thái cấm. |
| **HOW** | Người chơi tương tác, cấu hình và lưu/nạp dữ liệu như thế nào? | Thao tác chuột + phím tắt Windows được trừu tượng hóa qua `IInputProvider`; thông số cân bằng & 7 màn chơi nạp từ JSON chỉ đọc (`StreamingAssets`); lưu/nạp 100% trạng thái trận và BXH qua `ISaveStorage` (`persistentDataPath`). | **Input, Observer & Data (`HexStrategy.App/Input/`, `HexStrategy.Data/`):** `IInputProvider` (`UnityInputAdapter`), `IGameObserver` (`BattleView`, `HudView`, `AudioController`), `ISaveStorage` (`JsonSaveStorage`), `JsonLevelLoader`, `JsonBalanceLoader`, `balance.json`, `level_01..07.json`, `save_slot_1.json`, `highscores.json`. |

---

## 2. Bảng Luật chơi định danh (`R01`–`R12`) & Vòng lặp theo lượt (Output A)

> Mọi luật chơi từ `R01` đến `R12` đều được định nghĩa toán học rõ ràng, không mơ hồ, làm đầu vào trực tiếp để cài đặt tại `HexStrategy.Core` và thiết kế ca kiểm thử đơn vị NUnit độc lập (tính `expected` bằng tay).

### 2.1. Bảng Đặc tả Luật chơi Định danh (`R01`–`R12`)

| Mã luật | Tên luật | Đặc tả chi tiết & Công thức xác định | Lớp cài đặt dự kiến (`Core`) |
| :--- | :--- | :--- | :--- |
| **R01** | **Hệ tọa độ lục giác & Khoảng cách** | Lưới Pointy-Top dùng tọa độ Axial `(q, r)` với $s = -q - r$. Khoảng cách giữa hai ô $A(q_1, r_1)$ và $B(q_2, r_2)$ được tính bằng: $\text{Dist}(A, B) = \frac{\lvert q_1 - q_2 \rvert + \lvert r_1 - r_2 \rvert + \lvert s_1 - s_2 \rvert}{2}$. 6 vector hướng kề chuẩn: `E(+1,0)`, `NE(+1,-1)`, `NW(0,-1)`, `W(-1,0)`, `SW(-1,+1)`, `SE(0,+1)`. Mọi tọa độ ngoài biên lưới chữ nhật `width × height` đều bất hợp lệ. | `HexCoord`, `HexGrid` |
| **R02** | **Di chuyển & Chi phí Địa hình** | Đầu mỗi pha của phe sở hữu, mọi đơn vị còn sống được nạp đầy `RemainingMovePoints = MovePoints` ($\ge 0$) và đặt `HasMoved = false`, `HasActed = false`. Chi phí đi vào mỗi ô: `Plain = 1`, `Forest = 2`, `Hill = 2`, `Obstacle = ∞` (bất khả xâm phạm). Đơn vị có thể đi xuyên qua đồng minh nhưng **không được dừng** trên ô đã có đơn vị khác và **không được đi xuyên qua** ô có quân địch. Mỗi đơn vị di chuyển tối đa 1 lần và thực hiện tối đa 1 hành động (`Attack` / `Skill` / `Wait`) trong một lượt; sau khi hành động, `HasActed = true` (không thể di chuyển thêm). | `Pathfinder`, `MoveValidator`, `Unit` |
| **R03** | **Tam giác Vũ khí Trung cổ** | Quan hệ khắc chế vòng tròn: `Sword > Axe > Lance > Sword`. Hệ số $M_{\text{triangle}}$ áp dụng cho đòn tấn công: **Khắc chế (`Advantage`) = `1.25`** (+25%), **Bị khắc chế (`Disadvantage`) = `0.80`** (-20%), **Trung tính (`Neutral`) = `1.00`** (cùng vũ khí, hoặc khi một trong hai bên dùng `Bow`, `Shield`, `BossHeavy`). | `RuleEngine` (`GetTriangleMultiplier`) |
| **R04** | **Công thức Sát thương & Phản công cận chiến (`isCounter`)** | Sát thương công hiệu dụng: $\text{EffAtk} = \text{Atk} \times M_{\text{triangle}} \times M_{\text{flank}} \times M_{\text{hillAtk}} \times M_{\text{counter}}$. Phòng thủ hiệu dụng: $\text{EffDef} = \text{Def} + \text{TerrainDefBonus}$. Sát thương thô: $\text{RawDmg} = \max\left(1,\ \lfloor \text{EffAtk} \rfloor - \text{EffDef}\right)$. Sát thương cuối cùng: $\text{FinalDmg} = \max\left(1,\ \lfloor \text{RawDmg} \times (1 - \text{GuardReduction}) \rfloor\right)$. Trong đó: $M_{\text{counter}} = 1.00$ cho đòn chủ động (`isCounter = false`), $M_{\text{counter}} = 0.75$ cho đòn phản công (`isCounter = true`); $M_{\text{hillAtk}} = 1.10$ nếu bên tấn công đứng trên `Hill`, ngược lại `1.00`; $\text{GuardReduction} = 0.40$ nếu mục tiêu đang có buff `Guarding`, ngược lại `0.00`. HP sau đòn kẹp bất biến: $\text{CurrentHp} = \max(0, \text{CurrentHp} - \text{FinalDmg})$. **Điều kiện Phản công cận chiến:** Chỉ xảy ra khi đồng thời thỏa 4 điều kiện: (1) `isCounter == false`, (2) $\text{Dist}(\text{Attacker}, \text{Defender}) == 1$, (3) $\text{Defender.CurrentHp} > 0$ sau đòn đánh gốc, và (4) `Defender.CanMeleeCounter == true` (mọi lớp cận chiến có `MinRange == 1`; `ArcherUnit` có `CanMeleeCounter == false`). Đòn phản công không kích hoạt `Flanking` ($M_{\text{flank}} = 1.00$) và không gây phản công tiếp theo. Do đó, `ArcherUnit` bắn từ khoảng cách $\ge 2$ **không bao giờ bị cận chiến phản công**. | `RuleEngine`, `Unit`, `ArcherUnit` |
| **R05** | **Đánh kẹp đôi / Đánh sườn (`Flanking`)** | Chỉ áp dụng cho đòn tấn công cận chiến chủ động (`isCounter == false` và $\text{Dist}(\text{Attacker}, \text{Target}) == 1$). Đòn đánh được tính là **Flanking** ($M_{\text{flank}} = 1.20$, cộng +20%) khi và chỉ khi tồn tại ít nhất **01 đồng minh khác còn sống** của bên tấn công đứng tại ô $P_{\text{ally}}$ thỏa mãn đồng thời: $\text{Dist}(P_{\text{ally}}, P_{\text{target}}) == 1$ và $\text{Dist}(P_{\text{ally}}, P_{\text{attacker}}) == 2$. Về mặt hình học trên lưới lục giác, điều kiện này bao phủ đúng 3 vị trí kẹp sườn $120^\circ$ và kẹp đối diện $180^\circ$ qua mục tiêu (loại trừ đồng minh đứng kề vai $60^\circ$). | `RuleEngine`, `HexGrid` |
| **R06** | **Hiệu ứng Địa hình & Tầm bắn Cung thủ** | 4 loại địa hình (`TerrainType`): **`Plain`** (`MoveCost = 1`, `DefBonus = 0`); **`Forest`** (`MoveCost = 2`, `DefBonus = +3`); **`Hill`** (`MoveCost = 2`, `DefBonus = +2`, `AttackMultiplier = 1.10`, riêng `ArcherUnit` đứng trên `Hill` được `+1` tầm bắn tối đa: từ `2..2` thành `2..3`); **`Obstacle`** (`MoveCost = ∞`, chặn di chuyển, kích hoạt sát thương va chạm cho `PushSkill`, nhưng **không chặn** đường bắn cầu vồng tầm xa của `ArcherUnit`). | `HexTile`, `ArcherUnit`, `RuleEngine` |
| **R07** | **Kỹ năng Chủ động, Đẩy lùi Va chạm & Hồi chiêu** | Kỹ năng chỉ thi triển được khi `CurrentCooldown == 0` và `!HasActed`; sau khi dùng đặt `CurrentCooldown = MaxCooldown` và `HasActed = true`. Đầu mỗi pha của phe sở hữu, mọi kỹ năng có `CurrentCooldown > 0` giảm `1` (`Cooldown >= 0`), mọi `StatusBuff` giảm `1` vòng và xóa khi về `0`. **3 cơ chế kỹ năng riêng biệt:** (1) **`PushSkill`** (tầm `1`, CD `2`): gây sát thương bằng $85\%$ đòn đánh thường ($\lfloor \text{Atk} \times 0.85 \times M_{\text{triangle}} \times M_{\text{hillAtk}} \rfloor - \text{EffDef}$, tối thiểu `1`, không bị phản công) và đẩy mục tiêu 1 ô theo vector hướng $\vec{d} = P_{\text{target}} - P_{\text{caster}}$ đến $P_{\text{dest}} = P_{\text{target}} + \vec{d}$. Nếu $P_{\text{dest}}$ nằm ngoài biên bản đồ, là `Obstacle`, hoặc đã có đơn vị khác đứng: mục tiêu không dịch chuyển nhưng chịu thêm **sát thương va chạm `collisionDamage = 8`** (bỏ qua `Def`, vẫn áp dụng `GuardReduction`, kẹp `CurrentHp >= 0`). (2) **`GuardSkill`** (tầm `0` — bản thân, CD `2`): gắn `StatusBuff(Guarding, 0.40, 1)` giảm 40% sát thương nhận vào đến đầu pha tiếp theo của bản thân. (3) **`HealSkill`** (tầm `0–1`, mục tiêu bản thân hoặc đồng minh còn sống, CD `3`): hồi `25` HP, kẹp bất biến $\text{CurrentHp} = \min(\text{MaxHp}, \text{CurrentHp} + 25)$. | `ISkill`, `PushSkill`, `GuardSkill`, `HealSkill`, `StatusBuff` |
| **R08** | **Chuẩn bị Đội hình theo Slot cố định** | Mỗi màn chơi quy định `maxSquadSlots` (`3–5`) và đúng `maxSquadSlots` ô xuất quân `playerSpawnTiles`. Người chơi chọn từ `1` đến `maxSquadSlots` đơn vị thuộc 5 lớp (`Sword`, `Axe`, `Lance`, `Archer`, `Shield`) không giới hạn trùng lớp và không tốn tiền tệ. Không thể bắt đầu trận nếu chọn `0` đơn vị hoặc đặt 2 đơn vị cùng 1 ô xuất quân. | `SquadSetupValidator`, `BattleSession` |
| **R09** | **Trật tự Vòng lượt & Thực thi AI** | Mỗi vòng lượt (`Round` bắt đầu từ `1`) diễn ra theo trình tự: `PlayerPhase` → `EnemyPhase` → `RoundResolution`. Trong `PlayerPhase`, người chơi tự do chọn thứ tự hành động các quân của mình; pha kết thúc khi toàn bộ quân người chơi đã `HasActed == true` hoặc người chơi chọn `End Turn`. Trong `EnemyPhase`, quân địch hành động tuần tự theo thứ tự `instanceId` tăng dần thông qua `IAIStrategy` (`AggressiveAI`, `TriangleHunterAI`, `BossAI`). `BossAI` tự động chuyển sang Pha 2 ngay khi `BossUnit.CurrentHp * 2 <= BossUnit.MaxHp` ($\le 50\%$). | `TurnManager`, `IAIStrategy`, `BossUnit` |
| **R10** | **Điều kiện Thắng / Thua & Biên Đồng thời** | 3 mục tiêu (`ObjectiveType`): **`Elimination`** (thắng khi số địch sống `== 0`), **`Defense`** (thắng khi hoàn thành đủ `targetTurns` vòng mà người chơi còn sống và `defensePoint` không bị địch chiếm; hoặc diệt hết địch sớm hơn), **`BossKill`** (thắng ngay khi `BossUnit.CurrentHp == 0`). **Điều kiện Thua:** (a) Toàn bộ quân người chơi bị diệt (`AlivePlayers == 0`), (b) Ở màn `Defense`, có quân địch đứng trên `defensePoint` tại bước `Resolve`, (c) Ở màn `Elimination`/`BossKill`, kết thúc `EnemyPhase` của lượt `maxTurnLimit` mà chưa đạt mục tiêu. **Quy tắc ưu tiên trường hợp biên đồng thời (Deterministic Precedence):** Tại mỗi bước `Resolve`, kiểm tra theo thứ tự bất biến: **(1)** Nếu `AlivePlayers == 0` → **`Defeat`** (kể cả khi địch cuối hoặc Boss cùng chết trong pha phản công); **(2)** Ngược lại, nếu thỏa điều kiện Thắng của mục tiêu màn → **`Victory`**; **(3)** Ngược lại, nếu thỏa điều kiện Thua theo mục tiêu (`DefensePointCaptured` hoặc `CurrentRound >= MaxTurnLimit` sau `EnemyPhase`) → **`Defeat`**; **(4)** Ngược lại → trận đấu tiếp diễn (`Ongoing`). | `VictoryEvaluator`, `BattleSession` |
| **R11** | **Công thức Tính điểm (`Score`) & Bảng Xếp hạng (`HighScore`)** | Điểm màn khi **`Victory`** được tính hoàn toàn bằng số nguyên xác định: $$\text{LevelScore} = \text{BaseClearScore} + (\text{EnemyKills} \times 50) + (\text{SurvivingUnits} \times 150) + (\max(0, \text{ParTurns} - \text{TurnsUsed}) \times 100) + (\text{FlankCount} \times 30) + (\text{CollisionCount} \times 40)$$ Với `BaseClearScore` đọc từ `level_XX.json` (`500` cho màn 1–2, `750` cho màn 3–4, `1000` cho màn 5–6, `1500` cho màn 7 Boss). Khi **`Defeat`**, điểm màn bằng `0`. Bảng xếp hạng (`highscores.json`) lưu Top `10` bản ghi cao nhất, sắp xếp giảm dần theo `score`; nếu hòa điểm ưu tiên `turnsUsed` ít hơn, tiếp đến `achievedAt` mới hơn. | `ScoreCalculator`, `HighScoreService` |
| **R12** | **Toàn vẹn Dữ liệu, Save/Load & Cây Ngoại lệ** | Mọi chỉ số cân bằng và bố cục màn đọc từ tệp JSON ngoài (cấm hard-code). Dữ liệu JSON sai cấu trúc hoặc vi phạm bất biến (`MaxHp <= 0`, tọa độ ngoài lưới, đơn vị nằm trên `Obstacle`, `maxSquadSlots <= 0`) ném `InvalidLevelDataException`. Hành động chiến thuật trái luật ném `InvalidMoveException` mà không làm sai lệch trạng thái trận. Tệp lưu hỏng/thiếu trường/sai phiên bản ném `SaveCorruptedException`; tầng `App` bắt ngoại lệ rõ ràng (cấm `catch {}` rỗng) và hiển thị thông báo thân thiện cho người chơi. | `GameException`, `InvalidMoveException`, `InvalidLevelDataException`, `SaveCorruptedException` |

### 2.2. Sơ đồ Vòng lặp Theo lượt (Turn Loop — Tách rời Core thuần C# khỏi Engine)

Khác với game hành động thời gian thực phụ thuộc `Update(dt)`, `IronHex: Tactical Siege` vận hành theo **Turn Loop 5 giai đoạn** (`Input → Validate → Apply → Resolve → Render & Audio`), trong đó 3 giai đoạn lõi nằm hoàn toàn trong assembly `HexStrategy.Core` (`noEngineReferences: true`), hoàn toàn không phụ thuộc `UnityEngine` để chạy Unit Test headless dưới 1 giây:

```mermaid
flowchart TD
    subgraph APP_IN ["Tầng App — Input Adapter (Unity)"]
        I1["1. INPUT<br/>UnityInputAdapter : IInputProvider<br/>Nhận Mouse Click / Phím tắt Windows<br/>Chuyển thành lệnh BattleCommand thuần C#"]
    end

    subgraph CORE ["Tầng Core — Pure C# 100% (HexStrategy.Core, 0 UnityEngine)"]
        V1["2. VALIDATE<br/>MoveValidator & TurnManager<br/>Kiểm tra đúng PlayerPhase, đơn vị còn sống,<br/>MovePoints/Cooldown/Tầm đánh/Biên lưới"]
        ERR["Ném InvalidMoveException<br/>(Giữ nguyên trạng thái trận)"]
        A1["3. APPLY<br/>RuleEngine / ISkill / Unit<br/>Thực thi Move / Attack (+Flank, +Counter)<br/>hoặc Skill (Push+Collision, Guard, Heal)"]
        R1["4. RESOLVE<br/>VictoryEvaluator & TurnManager<br/>Cập nhật chết/sống, bộ đếm Score,<br/>kiểm tra Thắng/Thua (ưu tiên R10),<br/>chuyển pha PlayerPhase <-> EnemyPhase<br/>(IAIStrategy) & giảm Cooldown/Buff"]
        OBS["Phát sự kiện qua IGameObserver<br/>OnUnitMoved, OnUnitDamaged, OnSkillUsed,<br/>OnTurnChanged, OnBattleEnded"]
    end

    subgraph APP_OUT ["Tầng App — Presentation & Audio (Unity)"]
        O1["5. RENDER & AUDIO<br/>BattleView, HudView, AudioController<br/>Cập nhật Sprite vị trí, thanh HP, VFX,<br/>HUD lượt/điểm, phát SFX/BGM tương ứng"]
    end

    I1 -->|"BattleCommand"| V1
    V1 -->|"Hợp lệ"| A1
    V1 -->|"Bất hợp lệ"| ERR
    ERR -.->|"Thông báo phản hồi UI"| O1
    A1 --> R1
    R1 --> OBS
    OBS -->|"Event DTO"| O1
    O1 -->|"Chờ lượt / lệnh tiếp theo"| I1
```

**Chứng minh tách biệt Core – Engine (`A ↔ B`):**
- Nếu xóa toàn bộ thư mục `Assets/Scripts/App/`, `HexStrategy.Core` và `HexStrategy.Data` vẫn biên dịch sạch và chạy 100% EditMode Unit/Integration Tests bằng cách tiêm `FakeInputProvider`, `FakeGameObserver`, `FakeSaveStorage` qua Constructor Injection.
- Không có bất kỳ công thức sát thương, kiểm tra tầm di chuyển hay điều kiện thắng/thua nào nằm trong `MonoBehaviour.Update()`.

---

## 3. Danh mục 7 Màn chơi (`level_01.json`..`level_07.json`) & Use Cases (Output B)

### 3.1. Danh mục 7 Màn chơi Chiến dịch & Chứng minh Khả thắng 100%

| Tệp màn chơi | Tên màn chơi | Kích thước | Slot quân | Mục tiêu & Giới hạn lượt | Đặc trưng Địa hình & Quân địch (AI) | Cơ chế chống spam 1 chiến thuật | Chứng minh khả thắng 100% |
| :--- | :--- | :---: | :---: | :--- | :--- | :--- | :--- |
| **`level_01.json`** | Trận Tiền Đồn Đồng Cỏ (*Outpost Skirmish*) | `7x5` | `3` | `Elimination`<br/>Par: `6` / Max: `10` | Chủ yếu `Plain`, 2 `Forest` giữa bản đồ, 2 `Obstacle`, 1 `Hill`.<br/>**3 địch** (`statScale 0.85`): `2× AxeUnit`, `1× SwordUnit` (tất cả `AggressiveAI`). | Mở màn dạy Tam giác Vũ khí & `Flanking`. Spam toàn `LanceUnit` sẽ bị 2 `AxeUnit` khắc chế (+25% dmg) gây hao hụt nặng. | Đội `2 SwordUnit + 1 LanceUnit`: 2 `SwordUnit` khắc chế hạ 2 `AxeUnit` trong 2–3 lượt (~26 dmg/đòn, chỉ chịu ~8 dmg phản công), sau đó kẹp đôi `Flanking` diệt `SwordUnit` địch ở lượt 4–5 ($\le 10$). |
| **`level_02.json`** | Rừng Phục Kích (*Ambush in the Woods*) | `8x5` | `3` | `Elimination`<br/>Par: `8` / Max: `12` | Rừng `Forest` dày (+3 DEF, tốn 2 MP) xen `Obstacle` hẹp, 2 ô `Hill` bên sườn.<br/>**4 địch:** `2× LanceUnit` (`TriangleHunterAI`), `1× SwordUnit` (`AggressiveAI`), `1× ArcherUnit` (`AggressiveAI`). | Spam cận chiến lao thẳng vào rừng sẽ bị giảm tốc (2 MP/ô), đánh vào `Def +3` kém hiệu quả và bị `ArcherUnit` bắn tỉa không phản công được. | Đội `1 AxeUnit + 1 ShieldUnit + 1 ArcherUnit`: `ShieldUnit` giữ bìa rừng, `AxeUnit` khắc chế 2 `LanceUnit` và dùng `PushSkill` đẩy địch đập `Obstacle` (+8 dmg xuyên giáp), `ArcherUnit` lên `Hill` (tầm 3) hạ `ArcherUnit` địch; xong trong 6–7 lượt ($\le 12$). |
| **`level_03.json`** | Đỉnh Đồi Xạ Thủ (*Ridge of the Archers*) | `8x6` | `4` | `Elimination`<br/>Par: `9` / Max: `13` | Cụm 4 ô `Hill` trung tâm, 2 cánh có `Obstacle` che sườn và lối vòng `Plain`/`Forest`.<br/>**5 địch:** `2× ArcherUnit` (`AggressiveAI` giữ đồi), `2× ShieldUnit` (`TriangleHunterAI`), `1× AxeUnit` (`TriangleHunterAI`). | Chống spam `ShieldUnit` (Move 2 quá chậm, bị 2 `ArcherUnit` trên đồi tỉa chết trước khi tới nơi) và chống spam `ArcherUnit` (dễ bị `AxeUnit` áp sát tiêu diệt). | Đội `1 SwordUnit + 1 AxeUnit + 1 LanceUnit + 1 ArcherUnit`: `AxeUnit` + `LanceUnit` đi vòng cánh hất `ShieldUnit` bằng `PushSkill` rồi áp sát 2 `ArcherUnit` (không bị phản công cận chiến); `SwordUnit` khắc `AxeUnit` và hỗ trợ `HealSkill`; xong trong 7–8 lượt ($\le 13$). |
| **`level_04.json`** | Hẻm Núi Kẹp Gọng Kìm (*Pincer Canyon*) | `9x6` | `4` | `Elimination`<br/>Par: `9` / Max: `14` | Hai hành lang `Obstacle` song song + sân `Plain` trung tâm và 2 gờ `Hill`.<br/>**5 địch:** `1× SwordUnit`, `1× AxeUnit`, `1× LanceUnit`, `1× ArcherUnit` (tất cả `TriangleHunterAI`), `1× ShieldUnit` (`AggressiveAI`). | Địch đủ cả 3 đỉnh Tam giác kèm `TriangleHunterAI` tự săn mục tiêu bị khắc chế. Spam 1 binh chủng cận chiến duy nhất sẽ bị `TriangleHunterAI` khai thác triệt để. | Đội `1 ShieldUnit + 1 SwordUnit + 1 AxeUnit + 1 ArcherUnit`: `ShieldUnit` bật `GuardSkill` khóa 1 hẻm, 3 quân còn lại áp đảo hẻm còn lại bằng `Flanking` (+20%) và `PushSkill` đập vách `Obstacle` (+8 dmg), sau đó quay lại dọn hẻm kia; xong trong 8–9 lượt ($\le 14$). |
| **`level_05.json`** | Cổng Thành Phía Bắc (*Northern Gate Defense*) | `9x7` | `4` | **`Defense`**<br/>Giữ chốt `(0,3)` đủ `6` lượt (Par `6` / Max `6`) | Tường thành `Obstacle` mở cổng hẹp 2 ô `Forest` bảo vệ chốt `defensePoint (0,3)`; 2 ô `Hill` phía sau cổng.<br/>**6 địch:** `2× AxeUnit` (`AggressiveAI`), `2× LanceUnit` (`TriangleHunterAI`), `1× SwordUnit` (`AggressiveAI`), `1× ArcherUnit` (`TriangleHunterAI`). | **Đảo ngược lối chơi sang Thủ thành** trước quân số đông (6 vs 4). Spam đội hình tấn công mỏng máu lao lên sẽ vỡ trận và để địch lọt vào chốt `defensePoint`. | Đội `2 ShieldUnit + 1 SwordUnit + 1 ArcherUnit` (hoặc thay 1 Shield bằng `LanceUnit`): 2 quân tuyến đầu đứng 2 ô `Forest` cửa cổng bật `GuardSkill` (chỉ nhận ~7–10 dmg/đòn trên 140 HP), `SwordUnit` đứng ngay sau hồi `HealSkill` (+25 HP), `ArcherUnit` đứng `Hill (-1,3)` bắn tầm 3 qua cổng. Đảm bảo giữ chốt 100% hết 6 lượt. |
| **`level_06.json`** | Pháo Đài Vòng Ngoài (*Outer Bastion Siege*) | `10x7` | `5` | **`Defense`**<br/>Giữ cứ điểm `(4,3)` đủ `7` lượt (hoặc diệt hết địch sớm) | Pháo đài trung tâm có tường `Obstacle` mở **2 cửa Bắc–Nam**, 2 `Hill` bên trong và `Forest` bên ngoài.<br/>**7 địch (2 cánh):** `2× SwordUnit` (`TriangleHunterAI`), `2× AxeUnit` (`AggressiveAI`), `1× LanceUnit` (`TriangleHunterAI`), `2× ArcherUnit` (`TriangleHunterAI`). | Không thể lặp chiến thuật bịt 1 cửa như màn 5 vì địch đánh gọng kìm 2 hướng kèm 2 `ArcherUnit`. Đòi hỏi chia đội 5 slot hợp lý và phản công chủ động. | Đội `1 ShieldUnit + 1 SwordUnit + 1 AxeUnit + 1 LanceUnit + 1 ArcherUnit`: `ShieldUnit + SwordUnit` giữ cửa Bắc, `AxeUnit + LanceUnit` khóa cửa Nam kết hợp `PushSkill` hất địch va tường thành (+8 dmg), `ArcherUnit` đứng `Hill` trung tâm (tầm 3) xoay trục chi viện cả 2 cửa; giữ vững 7 lượt hoặc diệt sạch địch ở lượt 6–7. |
| **`level_07.json`** | Thành Cổ Thiết Giáp (*Iron Citadel — Boss Siege*) | `11x8` | `5` | **`BossKill`**<br/>Hạ `BossUnit` (Par: `10` / Max: `15`) | Thành 2 lớp có tường `Obstacle` mở 2 cổng, 2 `Hill` ngoài, 2 `Hill` trong, 4 `Forest` quanh sân Boss.<br/>**5 địch:** `1× BossUnit` (260 HP, `BossAI`, mang `PushSkill` + `GuardSkill`), `1× ShieldUnit` (`AggressiveAI`), `1× SwordUnit`, `1× LanceUnit`, `1× ArcherUnit` (`TriangleHunterAI`). | Tổng hợp mọi cơ chế: `BossAI` đổi pha tại `HP <= 130` (bật `GuardSkill` giảm 40% dmg và ưu tiên kết liễu mục tiêu thấp máu/`ArcherUnit`). Spam 1 kiểu quân sẽ bị cận vệ khắc chế hoặc bị Boss đẩy đập tường + phản công triệt hạ. | Đội `1 ShieldUnit + 1 SwordUnit + 1 AxeUnit + 1 LanceUnit + 1 ArcherUnit`: Lượt 1–4 phá cổng, diệt cận vệ theo Tam giác, chiếm `Hill` cho `ArcherUnit`. Lượt 5–10 `ShieldUnit` (`GuardSkill`) chắn đòn Boss (`~12 dmg/đòn`), `AxeUnit`/`LanceUnit` tạo `Flanking` (+20%) và `PushSkill` ép Boss va tường (+8 dmg không bị phản công), `SwordUnit` bơm `HealSkill`, `ArcherUnit` bắn liên tục từ `Hill` (tổng ~70–85 dmg/lượt Pha 1 và ~45–55 dmg/lượt Pha 2) → hạ Boss (260 HP) trong 8–10 lượt ($\le 15$). |

**Đường cong độ khó:** Tăng tiến mượt theo 4 trục đồng thời: kích thước bản đồ (`7x5 → 11x8`), quy mô đội hình (`3 → 5` slot), độ thông minh AI (`AggressiveAI` → `TriangleHunterAI` → `BossAI` 2 pha), và đa dạng mục tiêu (`Elimination` → `Defense` 1 hướng → `Defense` 2 hướng → `BossKill`).

### 3.2. Danh mục 7 Use Cases Cốt lõi (`UC01`–`UC07`)

| Mã UC | Tên Use Case | Tác nhân | Luồng chính & Hành vi cốt lõi | Ánh xạ Scene & Bộ điều phối |
| :--- | :--- | :--- | :--- | :--- |
| **UC01** | **Điều hướng Menu chính & Cài đặt Hệ thống** | Player | Mở game, chuyển đến Chiến dịch mới, Tiếp tục trận đã lưu (`Load`), Xem BXH (`HighScore`), mở Cài đặt chỉnh âm lượng/tắt tiếng BGM & SFX, xem bảng phím tắt, hoặc Thoát game sạch. | `Scene_MainMenu` ↔ `MainMenuController`, `AudioController` |
| **UC02** | **Chọn Màn chơi & Lập Đội hình Trước trận** | Player | Chọn 1 trong 7 màn chơi (`level_01..07.json`), xem trước mục tiêu (`Elimination`/`Defense`/`BossKill`), số slot cho phép (`3–5`) và địa hình; chọn tổ hợp binh chủng từ 5 lớp (không dùng tiền tệ) gán vào `playerSpawnTiles`, xác nhận vào trận (`Start Battle`). | `Scene_SquadPrep` ↔ `SquadPrepController`, `JsonLevelLoader`, `SquadSetupValidator` |
| **UC03** | **Điều khiển Chiến thuật Theo lượt** | Player, AI | Trong `PlayerPhase`: chọn đơn vị, xem vùng di chuyển hợp lệ (Dijkstra/BFS theo `MovePoints` & `TerrainType`), di chuyển, xem dự báo sát thương (Tam giác, `Flanking`, `Hill`, phản công), thực hiện Tấn công / Kích hoạt kỹ năng (`PushSkill`, `GuardSkill`, `HealSkill`) / Chờ (`Wait`) / Kết thúc lượt (`End Turn`). Sau đó `EnemyPhase` chạy tuần tự các `IAIStrategy`. | `Scene_Battle` ↔ `BattleController`, `TurnManager`, `RuleEngine`, `Pathfinder`, `IAIStrategy` |
| **UC04** | **Tạm dừng, Tiếp tục & Chơi lại Màn** | Player | Nhấn `Esc` hoặc nút Pause trong `Scene_Battle` để mở Pause Overlay: dừng nhận lệnh bàn cờ, cho phép chỉnh âm thanh, xem nhanh bảng Tam giác Vũ khí, chọn `Resume`, `Restart Level` (reset sạch 100% thực thể, bộ đếm, cooldown và buff), hoặc `Return to Main Menu`. | `Scene_Battle` (Pause Overlay) ↔ `BattleController`, `TurnManager` |
| **UC05** | **Lưu & Nạp Trạng thái Trận đấu (Save/Load JSON)** | Player, Storage | Từ Pause Menu hoặc phím `F5`, lưu 100% trạng thái trận hiện tại xuống `save_slot_1.json` qua `ISaveStorage`. Sau khi thoát hoàn toàn ứng dụng và mở lại, chọn `Continue / Load` để khôi phục nguyên vẹn màn, lượt, pha, điểm, vị trí `(q,r)`, HP, cooldown kỹ năng và buff tạm thời. Chặn và thông báo an toàn nếu gặp `SaveCorruptedException`. | `Scene_MainMenu`, `Scene_Battle` ↔ `SaveLoadController`, `ISaveStorage` (`JsonSaveStorage`) |
| **UC06** | **Tổng kết Thắng / Thua & Chuyển màn** | System, Player | Khi `VictoryEvaluator` phát hiện kết thúc trận (gồm kiểm tra ưu tiên biên đồng thời R10), hiển thị màn kết quả `Victory` hoặc `Defeat`, trình bày chi tiết từng hạng mục điểm (R11), tự động cập nhật `highscores.json` khi thắng, cho phép `Next Level`, `Replay`, hoặc `Main Menu`. | `Scene_Battle` (Result Overlay) ↔ `VictoryEvaluator`, `ScoreCalculator`, `HighScoreService` |
| **UC07** | **Xem Bảng Xếp hạng Điểm cao (High Scores)** | Player, Storage | Đọc danh sách Top 10 thành tích từ `highscores.json`, hiển thị thứ hạng, tên người chơi, màn đạt được, tổng điểm, số lượt và thời gian; xử lý an toàn khi tệp chưa tồn tại hoặc hỏng cấu trúc (khởi tạo bảng rỗng và cảnh báo lịch sự). | `Scene_MainMenu` (HighScore Panel) ↔ `HighScoreService`, `ISaveStorage` |

---

## 4. Danh mục Thực thể sơ bộ & Bảng Cân bằng — Balancing Table (Output C)

### 4.1. Danh mục Thực thể, Value Object, Service & Enum (16 Lớp Thực chất + 6 Enum)

> Tuân thủ **Khóa 1 của Checklist MI4090**: chỉ đếm các lớp có hành vi nghiệp vụ và bất biến miền rõ ràng; loại bỏ DTO chỉ có `get/set` và Enum $\le 2$ giá trị khỏi định mức lớp thực chất.

| STT | Tên lớp / Kiểu | Phân loại | Thuộc tính cốt lõi (`private`) | Hành vi nghiệp vụ chính | Bất biến miền (`Invariants`) & Ghi chú OOP |
| :---: | :--- | :--- | :--- | :--- | :--- |
| 1 | `HexCoord` | `readonly struct` (Value Object) | `Q`, `R` (`S => -Q - R`) | `DistanceTo()`, `GetNeighbors()`, `GetDirectionTo()`, `Add()` | $Q + R + S == 0$ luôn đúng; bất biến hoàn toàn (*immutable*). |
| 2 | `Unit` | `abstract class` (Entity) | `_id`, `_faction`, `_unitClass`, `_weaponType`, `_position`, `_maxHp`, `_currentHp`, `_atk`, `_def`, `_movePoints`, `_remainingMovePoints`, `_minRange`, `_maxRange`, `_hasMoved`, `_hasActed`, `_skills`, `_activeBuffs` | `TakeDamage(int)`, `Heal(int)`, `MoveTo(HexCoord, int)`, `GetEffectiveMaxRange(TerrainType)`, `GetGuardReduction()`, `TickTurnStart()`, `MarkActed()` | `0 <= CurrentHp <= MaxHp`, `MovePoints >= 0`, `RemainingMovePoints >= 0`. Trả về `_skills` và `_activeBuffs` dạng `IReadOnlyList<T>`. |
| 3 | `SwordUnit` | Concrete Entity (`: Unit`) | Kế thừa `Unit` (`WeaponType.Sword`) | Triển khai hành vi chuẩn cận chiến (`CanMeleeCounter => true`), mang `HealSkill`. | Thỏa LSP thay thế hoàn toàn `Unit` không cần downcast. |
| 4 | `AxeUnit` | Concrete Entity (`: Unit`) | Kế thừa `Unit` (`WeaponType.Axe`) | Hành vi cận chiến sát thương cao (`CanMeleeCounter => true`), mang `PushSkill`. | Thỏa LSP; mọi chỉ số nạp từ `balance.json`. |
| 5 | `LanceUnit` | Concrete Entity (`: Unit`) | Kế thừa `Unit` (`WeaponType.Lance`) | Hành vi cận chiến công thủ cân bằng (`CanMeleeCounter => true`), mang `PushSkill`. | Thỏa LSP; khắc chế `SwordUnit`. |
| 6 | `ArcherUnit` | Concrete Entity (`: Unit`) | Kế thừa `Unit` (`WeaponType.Bow`) | Override `GetEffectiveMaxRange(TerrainType)` (`+1` trên `Hill`) và `CanMeleeCounter => false`, mang `HealSkill`. | Đa hình thực thụ thay thế hoàn toàn `if (unit is ArcherUnit)`. |
| 7 | `ShieldUnit` | Concrete Entity (`: Unit`) | Kế thừa `Unit` (`WeaponType.Shield`) | Hành vi tiên phong phòng thủ cao (`CanMeleeCounter => true`), mang `GuardSkill`. | Bảo toàn `MaxHp` & `Def` cao, `MovePoints` thấp từ config. |
| 8 | `BossUnit` | Concrete Entity (`: Unit`) | Kế thừa `Unit` (`WeaponType.BossHeavy`), `_isEnragedPhase` | `EvaluatePhaseShift()` tự kích hoạt Pha 2 khi `CurrentHp * 2 <= MaxHp`; sở hữu cả `PushSkill` & `GuardSkill`. | Chuyển pha 1 chiều hoặc theo ngưỡng `HP <= 50%` được kiểm soát chặt. |
| 9 | `HexTile` | Concrete Entity | `_coord`, `_terrainType`, `_moveCost`, `_defenseBonus`, `_attackMultiplier`, `_isDefensePoint`, `_occupant` | `PlaceUnit(Unit)`, `RemoveUnit()`, `CanStopOn()`, `BlocksMovement()` | Không bao giờ cho phép đặt `Unit` lên `Obstacle` hoặc đè lên ô đang có `_occupant != null`. |
| 10 | `HexGrid` | Concrete Entity (Aggregate) | `_width`, `_height`, `_tiles` (`Dictionary<HexCoord, HexTile>`) | `IsInBounds(HexCoord)`, `GetTile(HexCoord)`, `GetNeighbors(HexCoord)`, `IsFlankingPosition(...)`, `GetPushDestination(...)` | Phơi bày lưới chỉ đọc (`IReadOnlyDictionary`); sở hữu vòng đời các `HexTile` (Composition). |
| 11 | `SkillBase` (`ISkill`) | `abstract class` + 3 Concrete (`PushSkill`, `GuardSkill`, `HealSkill`) | `_skillId`, `_maxCooldown`, `_currentCooldown`, `_minRange`, `_maxRange` | `CanExecute(BattleContext, Unit, HexCoord)`, `Execute(...)`, `TickCooldown()`, `ResetCooldown()` | `0 <= CurrentCooldown <= MaxCooldown`; mỗi lớp con cài đặt cơ chế khác biệt hoàn toàn. |
| 12 | `StatusBuff` | Concrete Entity | `_buffType`, `_damageReduction`, `_remainingRounds` | `TickRound()`, `IsExpired` | `RemainingRounds >= 0`, `0.0f <= DamageReduction < 1.0f`. |
| 13 | `BattleSession` | Abstract/Control Entity | `_levelId`, `_grid`, `_units`, `_currentRound`, `_currentPhase`, `_objectiveType`, `_targetTurns`, `_maxTurnLimit`, `_parTurns`, `_metrics` | `AddUnit()`, `RemoveDefeatedUnits()`, `GetAliveUnits(Faction)`, `RecordFlank()`, `RecordCollision()`, `CreateSnapshot()` | `_currentRound >= 1`; danh sách quân chỉ phơi bày `IReadOnlyList<Unit>`. |
| 14 | `RuleEngine` | Domain Service | `_balanceConfig` | `GetTriangleMultiplier()`, `IsFlanking()`, `CalculateAttackPreview()`, `ResolveAttack()`, `ResolvePushCollision()` | Không lưu trạng thái mutable phiên chơi (stateless service), dễ Unit Test độc lập. |
| 15 | `Pathfinder` | Algorithm Service | *(Không phụ thuộc Engine)* | `GetReachableTiles(HexGrid, Unit)`, `FindShortestPath(HexGrid, Unit, HexCoord)` | Thuật toán Dijkstra / A* trên lưới lục giác có trọng số địa hình, xử lý biên đường bị chặn kín. |
| 16 | `IAIStrategy` | Strategy Interface + 3 Concrete (`AggressiveAI`, `TriangleHunterAI`, `BossAI`) | Tham chiếu `RuleEngine`, `Pathfinder` (qua tham số/Constructor) | `DecideAction(BattleSession, Unit): AIAction` | Đổi hành vi AI tại Runtime (Strategy Pattern), dễ mở rộng OCP thêm AI mới không sửa `TurnManager`. |

**Danh mục Enum giàu nghĩa ($\ge 3$ giá trị):**
1. `UnitClass`: `{ Sword, Axe, Lance, Archer, Shield, Boss }`
2. `WeaponType`: `{ Sword, Axe, Lance, Bow, Shield, BossHeavy }`
3. `TerrainType`: `{ Plain, Forest, Hill, Obstacle }`
4. `ObjectiveType`: `{ Elimination, Defense, BossKill }`
5. `TurnPhase`: `{ SquadPrep, PlayerPhase, EnemyPhase, Victory, Defeat }`
6. `AIType`: `{ Aggressive, TriangleHunter, Boss }`
7. `SkillType`: `{ Push, Guard, Heal }`
*(Ngoài ra sử dụng Enum phụ trợ 2 giá trị `Faction { Player, Enemy }` cho định danh phe — không tính vào định mức lớp thực chất).*

### 4.2. Bảng Cân bằng — Balancing Table

#### Bảng 4.2.1: Chỉ số 5 Binh chủng Người chơi & `BossUnit` (Nạp từ `balance.json`)

| Lớp đơn vị (`UnitClass`) | Vũ khí (`WeaponType`) | `MaxHp` | `Atk` | `Def` | `MovePoints` | Tầm đánh (`Min..Max`) | Tầm trên `Hill` | Phản công cận chiến | Kỹ năng chủ động | Vai trò chiến thuật |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :--- | :--- |
| **`SwordUnit`** (`Sword`) | `Sword` | `100` | `26` | `8` | `3` | `1..1` | `1..1` | Có (`0.75×`) | `HealSkill` (CD `3`) | Tiên phong cân bằng, khắc `AxeUnit`, duy trì sức bền tuyến trước bằng hồi máu. |
| **`AxeUnit`** (`Axe`) | `Axe` | `110` | `30` | `6` | `3` | `1..1` | `1..1` | Có (`0.75×`) | `PushSkill` (CD `2`) | Sát thương vật lý cao nhất quân thường, khắc `LanceUnit`, phá chốt bằng đẩy lùi va chạm. |
| **`LanceUnit`** (`Lance`) | `Lance` | `105` | `27` | `9` | `3` | `1..1` | `1..1` | Có (`0.75×`) | `PushSkill` (CD `2`) | Thủ tốt hơn `AxeUnit`, khắc `SwordUnit`, khống chế vị trí và tạo thế `Flanking`. |
| **`ArcherUnit`** (`Archer`) | `Bow` | `75` | `25` | `4` | `3` | `2..2` | **`2..3`** | **Không** | `HealSkill` (CD `3`) | Hỏa lực tầm xa miễn phản công cận chiến, cực mạnh trên `Hill`, máu & giáp mỏng cần che chắn. |
| **`ShieldUnit`** (`Shield`) | `Shield` | `140` | `18` | `14` | `2` | `1..1` | `1..1` | Có (`0.75×`) | `GuardSkill` (CD `2`) | Bức tường tuyến trước, giữ cửa ải màn Thủ thành và làm mỏ neo kẹp đôi `Flanking`. |
| **`BossUnit`** (`Boss`) | `BossHeavy` | `260` | `34` | `11` | `2` | `1..1` | `1..1` | Có (`0.75×`) | `PushSkill` (CD `2`), `GuardSkill` (CD `3`) | Thủ lĩnh màn 7; áp lực sát thương lớn, `BossAI` đổi chiến thuật tại `HP <= 130` (50%). |

#### Bảng 4.2.2: Thông số 4 Loại Địa hình (`TerrainType`)

| Địa hình | `MoveCost` | `DefenseBonus` | `AttackMultiplier` | `ArcherMaxRangeBonus` | Chặn di chuyển | Gây va chạm `PushSkill` | Chặn tầm bắn `Archer` |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **`Plain`** | `1` | `+0` | `1.00` | `+0` | Không | Không | Không |
| **`Forest`** | `2` | **`+3`** | `1.00` | `+0` | Không | Không | Không |
| **`Hill`** | `2` | **`+2`** | **`1.10`** (+10%) | **`+1`** (tầm `2..3`) | Không | Không | Không |
| **`Obstacle`** | `∞` | `N/A` | `N/A` | `N/A` | **Có** | **Có** (`+8 dmg`) | Không (bắn cầu vồng) |

#### Bảng 4.2.3: Thông số 3 Kỹ năng Khác Cơ chế (`ISkill`)

| Lớp kỹ năng | Loại mục tiêu | Tầm thi triển | `MaxCooldown` | Thông số chính (`balance.json`) | Cơ chế đặc trưng & Tương tác chiến thuật |
| :--- | :--- | :---: | :---: | :--- | :--- |
| **`PushSkill`** | 1 đơn vị địch | `1..1` | `2` lượt | `damageMultiplier = 0.85`, `pushDistance = 1`, `collisionDamage = 8`, `triggersCounter = false` | Gây sát thương nhẹ không bị phản công + dịch chuyển vị trí địch lùi 1 ô theo hướng đánh; hất địch ra khỏi `Forest`/`Hill`/`defensePoint`, hoặc đập vào `Obstacle`/biên bản đồ/quân khác để gây `+8` sát thương va chạm bỏ qua giáp. |
| **`GuardSkill`** | Bản thân (`Self`) | `0..0` | `2` lượt | `damageReduction = 0.40`, `durationRounds = 1` | Gắn `StatusBuff(Guarding)` giảm 40% sát thương cuối cùng trong 1 vòng lượt (hết hạn đầu pha kế tiếp của bản thân). Khắc tinh của đòn đánh mạnh từ `AxeUnit` và `BossUnit`. |
| **`HealSkill`** | Bản thân hoặc đồng minh | `0..1` | `3` lượt | `healAmount = 25` | Hồi phục 25 HP tức thì cho đồng minh tuyến trước (kẹp `CurrentHp <= MaxHp`), đảo ngược thế thua tiêu hao trong màn Thủ thành (`level_05`, `level_06`) và trận `BossUnit` (`level_07`). |

#### Bảng 4.2.4: Đặc tả 3 Hành vi AI (`IAIStrategy`)

| Chiến thuật AI | Nguyên lý chấm điểm & Ra quyết định | Nhận thức Địa hình & Kỹ năng | Cách người chơi khắc chế |
| :--- | :--- | :--- | :--- |
| **`AggressiveAI`** | Ưu tiên áp sát mục tiêu người chơi gần nhất (theo đường đi Dijkstra) và tấn công gây sát thương tức thời lớn nhất hoặc kết liễu mục tiêu thấp máu; không né bất lợi Tam giác Vũ khí. | Chỉ dùng kỹ năng khi có thể gây sát thương/hồi phục trực tiếp; ít ưu tiên đi vòng tìm `Forest`/`Hill`. | Dễ dụ vào bẫy khắc chế Tam giác, bị `ShieldUnit` cản đường và bị kẹp đôi `Flanking`. |
| **`TriangleHunterAI`** | Đánh giá ma trận Tam giác Vũ khí (`+35` điểm ưu tiên khi có `Advantage`, `-30` khi bị `Disadvantage`), ưu tiên ô tấn công có `Flanking` (`+20`), ưu tiên chiếm `Hill` (đặc biệt với `ArcherUnit`) hoặc `Forest` (`+15` điểm vị trí). | Biết dùng `PushSkill` để hất mục tiêu đập `Obstacle` hoặc đẩy `ShieldUnit` rời chốt `defensePoint`; biết dùng `HealSkill` khi đồng minh/bản thân dưới 50% HP. | Phải bố trí đội hình đa dạng vũ khí, khóa góc tiếp cận sườn và bảo vệ quân bị khắc chế phía sau `ShieldUnit`. |
| **`BossAI`** | **Pha 1 (`HP > 50%` — Phá tuyến):** Tiến đánh đơn vị gần nhất/nguy hiểm nhất, chủ động dùng `PushSkill` phá vỡ hàng rào `ShieldUnit` và đẩy va tường `Obstacle`.<br/>**Pha 2 (`HP <= 50%` — Cố thủ & Kết liễu):** Đổi chiến thuật ngay lập tức — ưu tiên bật `GuardSkill` ngay khi hồi chiêu, di chuyển vào ô `Forest`/`Hill` gần nhất nếu trong tầm đánh, và chuyển trọng tâm săn mục tiêu có `CurrentHp` thấp nhất hoặc `ArcherUnit` trong tầm với. | Sử dụng luân phiên 2 kỹ năng (`PushSkill` chủ đạo Pha 1, `GuardSkill` ưu tiên Pha 2) kèm thay đổi trọng số đánh giá mục tiêu động tại Runtime. | Duy trì `ShieldUnit` chắn lối ngăn Boss tiếp cận `ArcherUnit` ở Pha 2; tận dụng `Flanking`, `PushSkill` va tường (xuyên giáp) và `ArcherUnit` trên `Hill` kết liễu nhanh khi Boss hết `GuardSkill`. |

---

## 5. Schema Dữ liệu JSON & Danh mục Tài nguyên (Output D)

> **Quy ước đường dẫn tương thích Windows Standalone Build (`.exe`) theo `GEMINI.md`:**
> - **Dữ liệu chỉ đọc (Config & Levels):** đặt tại `Assets/StreamingAssets/config/` và `Assets/StreamingAssets/levels/`, truy cập bằng `Path.Combine(Application.streamingAssetsPath, ...)` ở tầng `Data`/`App`.
> - **Dữ liệu ghi được (Save & HighScores):** lưu tại `Path.Combine(Application.persistentDataPath, ...)`.
> - **Cấm tuyệt đối** hard-code đường dẫn tuyệt đối (`C:\...`, `D:\...`).

### 5.1. Schema `Assets/StreamingAssets/config/balance.json`

```json
{
  "schemaVersion": "1.0",
  "combat": {
    "triangleAdvantageMultiplier": 1.25,
    "triangleDisadvantageMultiplier": 0.80,
    "flankingMultiplier": 1.20,
    "counterAttackMultiplier": 0.75,
    "minFinalDamage": 1
  },
  "scoring": {
    "killBonus": 50,
    "survivingUnitBonus": 150,
    "parTurnSavedBonus": 100,
    "flankHitBonus": 30,
    "collisionHitBonus": 40
  },
  "terrains": {
    "Plain":    { "moveCost": 1, "defenseBonus": 0, "attackMultiplier": 1.00, "archerRangeBonus": 0, "isPassable": true,  "triggersCollision": false },
    "Forest":   { "moveCost": 2, "defenseBonus": 3, "attackMultiplier": 1.00, "archerRangeBonus": 0, "isPassable": true,  "triggersCollision": false },
    "Hill":     { "moveCost": 2, "defenseBonus": 2, "attackMultiplier": 1.10, "archerRangeBonus": 1, "isPassable": true,  "triggersCollision": false },
    "Obstacle": { "moveCost": 999, "defenseBonus": 0, "attackMultiplier": 1.00, "archerRangeBonus": 0, "isPassable": false, "triggersCollision": true }
  },
  "skills": {
    "PushSkill":  { "skillType": "Push",  "minRange": 1, "maxRange": 1, "cooldown": 2, "damageMultiplier": 0.85, "pushDistance": 1, "collisionDamage": 8, "triggersCounter": false },
    "GuardSkill": { "skillType": "Guard", "minRange": 0, "maxRange": 0, "cooldown": 2, "damageReduction": 0.40, "durationRounds": 1 },
    "HealSkill":  { "skillType": "Heal",  "minRange": 0, "maxRange": 1, "cooldown": 3, "healAmount": 25 }
  },
  "units": {
    "Sword":  { "weaponType": "Sword",     "maxHp": 100, "atk": 26, "def": 8,  "movePoints": 3, "minRange": 1, "maxRange": 1, "canMeleeCounter": true,  "skills": ["HealSkill"] },
    "Axe":    { "weaponType": "Axe",       "maxHp": 110, "atk": 30, "def": 6,  "movePoints": 3, "minRange": 1, "maxRange": 1, "canMeleeCounter": true,  "skills": ["PushSkill"] },
    "Lance":  { "weaponType": "Lance",     "maxHp": 105, "atk": 27, "def": 9,  "movePoints": 3, "minRange": 1, "maxRange": 1, "canMeleeCounter": true,  "skills": ["PushSkill"] },
    "Archer": { "weaponType": "Bow",       "maxHp": 75,  "atk": 25, "def": 4,  "movePoints": 3, "minRange": 2, "maxRange": 2, "canMeleeCounter": false, "skills": ["HealSkill"] },
    "Shield": { "weaponType": "Shield",    "maxHp": 140, "atk": 18, "def": 14, "movePoints": 2, "minRange": 1, "maxRange": 1, "canMeleeCounter": true,  "skills": ["GuardSkill"] },
    "Boss":   { "weaponType": "BossHeavy", "maxHp": 260, "atk": 34, "def": 11, "movePoints": 2, "minRange": 1, "maxRange": 1, "canMeleeCounter": true,  "skills": ["PushSkill", "GuardSkill"], "enrageHpThreshold": 0.50 }
  }
}
```

### 5.2. Schema Màn chơi Mẫu (`level_01.json`, `level_05.json`, `level_07.json`)

> Mọi tọa độ `(q, r)` đều dùng hệ Axial *odd-r* thỏa $0 \le r < \text{height}$ và $0 \le q + \lfloor r / 2 \rfloor < \text{width}$. Các ô không liệt kê trong `specialTiles` mặc định mang địa hình `Plain`.

#### a) `Assets/StreamingAssets/levels/level_01.json` (Màn 1 — Tiêu diệt, `7x5`, `3` slot)

```json
{
  "schemaVersion": "1.0",
  "levelId": "level_01",
  "levelIndex": 1,
  "title": "Trận Tiền Đồn Đồng Cỏ",
  "gridWidth": 7,
  "gridHeight": 5,
  "maxSquadSlots": 3,
  "objectiveType": "Elimination",
  "targetTurns": 0,
  "parTurns": 6,
  "maxTurnLimit": 10,
  "baseClearScore": 500,
  "defensePoint": null,
  "playerSpawnTiles": [
    { "q": 0, "r": 1 },
    { "q": 0, "r": 2 },
    { "q": 0, "r": 3 }
  ],
  "specialTiles": [
    { "q": 2, "r": 2, "terrain": "Forest" },
    { "q": 3, "r": 2, "terrain": "Forest" },
    { "q": 3, "r": 1, "terrain": "Obstacle" },
    { "q": 2, "r": 3, "terrain": "Obstacle" },
    { "q": 1, "r": 4, "terrain": "Hill" }
  ],
  "enemies": [
    { "instanceId": "E01", "unitClass": "Axe",   "aiType": "Aggressive", "q": 5, "r": 1, "statMultiplier": 0.85 },
    { "instanceId": "E02", "unitClass": "Axe",   "aiType": "Aggressive", "q": 4, "r": 2, "statMultiplier": 0.85 },
    { "instanceId": "E03", "unitClass": "Sword", "aiType": "Aggressive", "q": 4, "r": 3, "statMultiplier": 0.85 }
  ]
}
```

#### b) `Assets/StreamingAssets/levels/level_05.json` (Màn 5 — Thủ thành, `9x7`, `4` slot)

```json
{
  "schemaVersion": "1.0",
  "levelId": "level_05",
  "levelIndex": 5,
  "title": "Cổng Thành Phía Bắc",
  "gridWidth": 9,
  "gridHeight": 7,
  "maxSquadSlots": 4,
  "objectiveType": "Defense",
  "targetTurns": 6,
  "parTurns": 6,
  "maxTurnLimit": 6,
  "baseClearScore": 1000,
  "defensePoint": { "q": 0, "r": 3 },
  "playerSpawnTiles": [
    { "q": 1,  "r": 2 },
    { "q": 1,  "r": 3 },
    { "q": 0,  "r": 4 },
    { "q": -1, "r": 3 }
  ],
  "specialTiles": [
    { "q": 2,  "r": 0, "terrain": "Obstacle" },
    { "q": 2,  "r": 1, "terrain": "Obstacle" },
    { "q": 1,  "r": 4, "terrain": "Obstacle" },
    { "q": 1,  "r": 5, "terrain": "Obstacle" },
    { "q": 0,  "r": 6, "terrain": "Obstacle" },
    { "q": 2,  "r": 2, "terrain": "Forest" },
    { "q": 2,  "r": 3, "terrain": "Forest" },
    { "q": 0,  "r": 2, "terrain": "Hill" },
    { "q": -1, "r": 3, "terrain": "Hill" }
  ],
  "enemies": [
    { "instanceId": "E01", "unitClass": "Axe",    "aiType": "Aggressive",     "q": 6, "r": 1, "statMultiplier": 1.00 },
    { "instanceId": "E02", "unitClass": "Axe",    "aiType": "Aggressive",     "q": 5, "r": 2, "statMultiplier": 1.00 },
    { "instanceId": "E03", "unitClass": "Lance",  "aiType": "TriangleHunter", "q": 5, "r": 3, "statMultiplier": 1.00 },
    { "instanceId": "E04", "unitClass": "Lance",  "aiType": "TriangleHunter", "q": 4, "r": 4, "statMultiplier": 1.00 },
    { "instanceId": "E05", "unitClass": "Sword",  "aiType": "Aggressive",     "q": 5, "r": 4, "statMultiplier": 1.00 },
    { "instanceId": "E06", "unitClass": "Archer", "aiType": "TriangleHunter", "q": 6, "r": 3, "statMultiplier": 1.00 }
  ]
}
```

#### c) `Assets/StreamingAssets/levels/level_07.json` (Màn 7 — Công thành / Boss, `11x8`, `5` slot)

```json
{
  "schemaVersion": "1.0",
  "levelId": "level_07",
  "levelIndex": 7,
  "title": "Thành Cổ Thiết Giáp",
  "gridWidth": 11,
  "gridHeight": 8,
  "maxSquadSlots": 5,
  "objectiveType": "BossKill",
  "targetTurns": 0,
  "parTurns": 10,
  "maxTurnLimit": 15,
  "baseClearScore": 1500,
  "defensePoint": null,
  "playerSpawnTiles": [
    { "q": 1,  "r": 1 },
    { "q": 0,  "r": 2 },
    { "q": 0,  "r": 3 },
    { "q": -1, "r": 4 },
    { "q": -1, "r": 5 }
  ],
  "specialTiles": [
    { "q": 4, "r": 0, "terrain": "Obstacle" },
    { "q": 4, "r": 1, "terrain": "Obstacle" },
    { "q": 3, "r": 3, "terrain": "Obstacle" },
    { "q": 2, "r": 4, "terrain": "Obstacle" },
    { "q": 1, "r": 6, "terrain": "Obstacle" },
    { "q": 1, "r": 7, "terrain": "Obstacle" },
    { "q": 2, "r": 1, "terrain": "Hill" },
    { "q": 0, "r": 6, "terrain": "Hill" },
    { "q": 6, "r": 1, "terrain": "Hill" },
    { "q": 4, "r": 6, "terrain": "Hill" },
    { "q": 5, "r": 2, "terrain": "Forest" },
    { "q": 5, "r": 3, "terrain": "Forest" },
    { "q": 4, "r": 4, "terrain": "Forest" },
    { "q": 4, "r": 5, "terrain": "Forest" }
  ],
  "enemies": [
    { "instanceId": "B01", "unitClass": "Boss",   "aiType": "Boss",           "q": 7, "r": 3, "statMultiplier": 1.00 },
    { "instanceId": "E01", "unitClass": "Shield", "aiType": "Aggressive",     "q": 6, "r": 3, "statMultiplier": 1.00 },
    { "instanceId": "E02", "unitClass": "Sword",  "aiType": "TriangleHunter", "q": 6, "r": 2, "statMultiplier": 1.00 },
    { "instanceId": "E03", "unitClass": "Lance",  "aiType": "TriangleHunter", "q": 5, "r": 5, "statMultiplier": 1.00 },
    { "instanceId": "E04", "unitClass": "Archer", "aiType": "TriangleHunter", "q": 6, "r": 1, "statMultiplier": 1.00 }
  ]
}
```

### 5.3. Schema `<persistentDataPath>/saves/save_slot_1.json` (Khôi phục 100% Trạng thái Trận)

```json
{
  "schemaVersion": "1.0",
  "savedAt": "2026-11-20T14:30:00Z",
  "levelId": "level_07",
  "unlockedLevelIndex": 7,
  "campaignTotalScore": 7420,
  "currentRound": 6,
  "currentPhase": "PlayerPhase",
  "battleMetrics": {
    "enemyKills": 3,
    "flankCount": 4,
    "collisionCount": 2
  },
  "units": [
    {
      "instanceId": "P01",
      "faction": "Player",
      "unitClass": "Shield",
      "aiType": null,
      "position": { "q": 6, "r": 3 },
      "maxHp": 140,
      "currentHp": 102,
      "atk": 18,
      "def": 14,
      "movePoints": 2,
      "remainingMovePoints": 2,
      "hasMoved": false,
      "hasActed": false,
      "isEnragedPhase": false,
      "skillStates": [
        { "skillId": "GuardSkill", "currentCooldown": 1 }
      ],
      "activeBuffs": [
        { "buffType": "Guarding", "damageReduction": 0.40, "remainingRounds": 1 }
      ]
    },
    {
      "instanceId": "P02",
      "faction": "Player",
      "unitClass": "Axe",
      "aiType": null,
      "position": { "q": 7, "r": 2 },
      "maxHp": 110,
      "currentHp": 78,
      "atk": 30,
      "def": 6,
      "movePoints": 3,
      "remainingMovePoints": 0,
      "hasMoved": true,
      "hasActed": true,
      "isEnragedPhase": false,
      "skillStates": [
        { "skillId": "PushSkill", "currentCooldown": 2 }
      ],
      "activeBuffs": []
    },
    {
      "instanceId": "P03",
      "faction": "Player",
      "unitClass": "Archer",
      "aiType": null,
      "position": { "q": 6, "r": 1 },
      "maxHp": 75,
      "currentHp": 75,
      "atk": 25,
      "def": 4,
      "movePoints": 3,
      "remainingMovePoints": 3,
      "hasMoved": false,
      "hasActed": false,
      "isEnragedPhase": false,
      "skillStates": [
        { "skillId": "HealSkill", "currentCooldown": 0 }
      ],
      "activeBuffs": []
    },
    {
      "instanceId": "B01",
      "faction": "Enemy",
      "unitClass": "Boss",
      "aiType": "Boss",
      "position": { "q": 7, "r": 3 },
      "maxHp": 260,
      "currentHp": 118,
      "atk": 34,
      "def": 11,
      "movePoints": 2,
      "remainingMovePoints": 2,
      "hasMoved": false,
      "hasActed": false,
      "isEnragedPhase": true,
      "skillStates": [
        { "skillId": "PushSkill", "currentCooldown": 0 },
        { "skillId": "GuardSkill", "currentCooldown": 2 }
      ],
      "activeBuffs": [
        { "buffType": "Guarding", "damageReduction": 0.40, "remainingRounds": 1 }
      ]
    }
  ]
}
```

### 5.4. Schema `<persistentDataPath>/highscores.json`

```json
{
  "schemaVersion": "1.0",
  "maxEntries": 10,
  "entries": [
    {
      "playerName": "Commander_01",
      "levelId": "level_07",
      "score": 2740,
      "turnsUsed": 8,
      "survivingUnits": 5,
      "achievedAt": "2026-11-20T15:10:00Z"
    },
    {
      "playerName": "Commander_01",
      "levelId": "level_05",
      "score": 1910,
      "turnsUsed": 6,
      "survivingUnits": 4,
      "achievedAt": "2026-11-20T14:05:00Z"
    }
  ]
}
```

### 5.5. Danh mục Tài nguyên 2D & Âm thanh

| Nhóm tài nguyên | Thư mục tương đối (`Assets/`) | Danh mục thành phần cụ thể | Ghi chú kỹ thuật |
| :--- | :--- | :--- | :--- |
| **Hex Terrain Tiles (2D)** | `Assets/Art/Tiles/` | `tile_plain.png`, `tile_forest.png`, `tile_hill.png`, `tile_obstacle.png`, `tile_defense_flag.png` | Sprite lục giác Pointy-Top chuẩn tỉ lệ thống nhất (128×148 px hoặc 256×296 px), không răng cưa. |
| **Grid Highlight Overlays** | `Assets/Art/Overlays/` | `hl_selected.png` (Vàng), `hl_move.png` (Xanh dương), `hl_attack.png` (Đỏ), `hl_skill.png` (Tím), `hl_flank_indicator.png` (Cam) | Tách lớp Sorting Layer trên Tile, dưới Unit để dễ đọc chiến trường. |
| **Unit & Boss Sprites / Icons** | `Assets/Art/Units/` | 6 bộ biểu tượng rõ hình dáng: `unit_sword.png`, `unit_axe.png`, `unit_lance.png`, `unit_archer.png`, `unit_shield.png`, `unit_boss.png` (kèm phiên bản phân biệt viền/màu phe Player Xanh lam vs Enemy Đỏ thẫm + hiệu ứng làm mờ khi `HasActed`). | Có thanh HP thu gọn + huy hiệu buff `Guarding` + dấu pha `Boss Phase 2` hiển thị ngay trên đầu đơn vị. |
| **UI & Skill Icons** | `Assets/Art/UI/` | Biểu tượng 3 kỹ năng (`icon_push.png`, `icon_guard.png`, `icon_heal.png`), biểu đồ Tam giác Vũ khí (`icon_triangle.png`), khung HUD & Popup Victory/Defeat/Pause. | Phông chữ hỗ trợ tiếng Việt có dấu (TextMeshPro SDF). |
| **VFX Phản hồi Trận đấu** | `Assets/Art/VFX/` | `vfx_slash.png`, `vfx_arrow.png`, `vfx_push_impact.png`, `vfx_guard_shield.png`, `vfx_heal_plus.png`, số sát thương bay nổi (*Floating Damage Text*). | Kích hoạt 100% qua sự kiện `IGameObserver` (tách khỏi Core). |
| **Nhạc nền (BGM)** | `Assets/Audio/BGM/` | `bgm_menu.ogg` (Menu & Chuẩn bị đội hình), `bgm_battle.ogg` (Màn 1–6), `bgm_boss.ogg` (Màn 7 Boss). | Hỗ trợ lặp liền mạch, thanh chỉnh âm lượng & nút Mute lưu bền vững. |
| **Hiệu ứng âm thanh (SFX — 8 hiệu ứng $\ge 3$)** | `Assets/Audio/SFX/` | `sfx_ui_click.wav`, `sfx_move.wav`, `sfx_attack_melee.wav`, `sfx_attack_bow.wav`, `sfx_skill_push.wav`, `sfx_skill_guard.wav`, `sfx_skill_heal.wav`, `sfx_victory.wav`, `sfx_defeat.wav`. | Tách kênh AudioSource riêng với BGM; kích hoạt qua `AudioController : IGameObserver`. |

### 5.6. Bảng Phím Điều khiển trên Windows

| Thao tác / Phím | Chức năng trong `IronHex: Tactical Siege` | Ghi chú |
| :--- | :--- | :--- |
| **Chuột trái (`LMB`)** | Chọn đơn vị đồng minh / Di chuyển tới ô xanh / Tấn công ô đỏ / Thi triển kỹ năng lên ô tím / Nhấn nút UI | Di chuột (*Hover*) vào địch trong tầm sẽ hiện bảng **Combat Preview** (dự báo sát thương, Tam giác, `Flanking`, phản công). |
| **Chuột phải (`RMB`)** | Hủy chọn đơn vị hiện tại hoặc hủy chế độ chọn mục tiêu kỹ năng | Không tiêu tốn lượt. |
| **`1` / `2`** | Kích hoạt kỹ năng chủ động 1 (hoặc 2 với `Boss` trong chế độ thử nghiệm) của đơn vị đang chọn | Báo rõ nếu kỹ năng đang hồi chiêu (`Cooldown > 0`). |
| **`Space` hoặc `E`** | Chờ (`Wait`) — kết thúc hành động cho đơn vị đang chọn | Chuyển trạng thái `HasActed = true`. |
| **`Tab`** | Chuyển nhanh lựa chọn sang đơn vị đồng minh kế tiếp chưa hành động (`!HasActed`) | Hỗ trợ điều khiển nhanh trên bản đồ lớn (`10x7`, `11x8`). |
| **`Enter`** | Kết thúc pha người chơi (`End Turn`) và chuyển sang `EnemyPhase` | Có xác nhận nhẹ nếu còn đơn vị chưa hành động. |
| **`WASD` / Phím mũi tên** | Di chuyển camera quan sát bản đồ | Giới hạn trong khung biên bản đồ, không trôi khỏi map. |
| **Cuộn chuột (`Scroll`)** | Phóng to / thu nhỏ bản đồ (`Zoom`) | Hữu ích ở màn `level_05..07`. |
| **`Esc`** | Hủy chế độ kỹ năng đang chọn; nếu không chọn gì thì mở/đóng **Pause Menu** | Dừng tương tác bàn cờ khi Pause. |
| **`F5` / `F9`** | Lưu nhanh (`Save → save_slot_1.json`) / Nạp nhanh (`Load ← save_slot_1.json`) | Chỉ hoạt động ở trạng thái hợp lệ (`PlayerPhase`). |
| **`H`** | Bật / tắt bảng tra cứu nhanh Tam giác Vũ khí & Địa hình | Không làm gián đoạn trạng thái trận. |

---

## 6. Bảng Tự kiểm đối chiếu Bước 1 với Checklist MI4090 (Nhóm 01 người)

| Mã Checklist | Yêu cầu Tiêu chí MI4090 (Nhóm 01 người) | Mức đáp ứng trong `01_KhaoSat_GDD.md` | Vị trí minh chứng trong GDD | Trạng thái Bước 1 |
| :---: | :--- | :--- | :--- | :---: |
| **`1.1`** | **Quy mô nội dung chơi (`≥5` PCU) & Use Case cốt lõi (`≥5` UC):** đạt `≥4` màn JSON + `≥1` Boss/chế độ, khác biệt cơ chế (không copy-paste đổi HP/màu), đủ `≥5` UC chạy trọn vòng đời game. | **Vượt định mức:** Chốt đủ **7 màn chơi JSON** (`level_01..07.json`, `7x5` đến `11x8`) kết hợp 3 mục tiêu khác biệt (`4 Elimination`, `2 Defense`, `1 BossKill`) và **7 Use Cases** (`UC01`–`UC07`) khép kín toàn bộ vòng đời game. | Mục **3.1** (Bảng 7 màn chơi), Mục **3.2** (`UC01`–`UC07`) | **Đạt (100%)** |
| **`1.2`** | **Save/Load đủ trạng thái, dữ liệu hóa màn chơi & bảng điểm:** thông số cân bằng & màn nạp từ tệp ngoài; Save/Load khôi phục 100% trạng thái trận sau tắt mở app + Bảng điểm cao. | **Đạt đầy đủ:** Đặc tả rõ schema JSON cho `balance.json`, `level_01/05/07.json`, `save_slot_1.json` (lưu đủ màn, lượt, pha, điểm, tọa độ `(q,r)`, HP, `hasMoved/hasActed`, cooldown kỹ năng, buff tạm thời, pha Boss) và `highscores.json`. | Mục **2.1** (`R11`, `R12`), Mục **5.1–5.4** | **Đạt (100%)** |
| **`1.3`** | **Chiều sâu nội dung & Cân bằng độ khó (Balancing):** `≥2` hành vi AI và `≥2` kỹ năng khác cơ chế; có Balancing Table rõ ràng; mọi màn khả thắng 100%, không bế tắc. | **Vượt định mức:** Đặc tả **3 hành vi AI** (`AggressiveAI`, `TriangleHunterAI`, `BossAI` đổi pha tại `HP <= 50%`), **3 kỹ năng khác cơ chế** (`PushSkill` + va chạm, `GuardSkill`, `HealSkill`), Tam giác Vũ khí, Phản công, `Flanking`, 4 địa hình; đầy đủ 4 bảng Balancing và chứng minh khả thắng 100% cho cả 7 màn. | Mục **3.1** (chống spam & chứng minh khả thắng), Mục **4.2** (Bảng 4.2.1–4.2.4) | **Đạt (100%)** |
| **`2.3`** | **Hiệu năng theo nhánh (Turn-based) & Config ngoài:** đường dẫn tương đối (0 hard-code `C:\...`), nạp cấu hình ngoài, AI mượt không treo UI, 0 rò rỉ Event. | **Đạt đầy đủ:** Quy chuẩn đường dẫn tương đối (`Application.streamingAssetsPath` cho tệp chỉ đọc, `Application.persistentDataPath` cho Save/HighScore), vòng lặp theo lượt tách biệt không ép `deltaTime` vào lõi luật, xác định rõ quản lý `IGameObserver` và giới hạn độ phức tạp AI theo lưới `≤ 11×8`. | Mục **1.2**, Mục **2.2**, Mục **5** (quy ước đường dẫn) | **Đạt (100%)** |
| **`2.4`** | **Chất lượng mã nguồn, Clean Code & Quy ước tổ chức:** nhất quán Naming/Folder Convention C#/Unity, DRY, không dead code. | **Đạt đầy đủ:** Thống nhất toàn bộ tên lớp (`PascalCase`), interface tiền tố `I`, sự kiện tiền tố `On...`, tên tệp màn/tài nguyên chuẩn hóa và phân tầng thư mục 3 assembly (`Core`/`Data`/`App`) ngay từ GDD để đồng bộ 1-1 với UML và mã nguồn. | Phần đầu tài liệu, Mục **1.2**, Mục **4.1**, Mục **5.5** | **Đạt (100%)** |
| **`3.1`** | **Phân rã Luật chơi, Use Case & Vòng lặp Turn Loop ↔ Code:** bảng luật rõ ràng, `≥5` UC, sơ đồ Turn Loop (`Validate → Apply → Resolve`) ánh xạ thẳng vào `RuleEngine`/`TurnManager`, không luật ẩn trong đồ họa. | **Đạt đầy đủ:** 12 luật chơi định danh `R01`–`R12` kèm công thức toán học và quy tắc biên Thắng/Thua đồng thời; 7 UC ánh xạ rõ sang Scene & Controller; sơ đồ Mermaid Turn Loop 5 giai đoạn phân ranh giới tuyệt đối `App` ↔ `Core` (`0 UnityEngine`). | Mục **2.1** (`R01`–`R12`), Mục **2.2** (Sơ đồ Turn Loop), Mục **3.2** | **Đạt (100%)** |
| **`3.2`** | **Mô hình Miền, Thực thể Game (`≥8` lớp thực chất) & Dữ liệu hóa:** danh từ miền ánh xạ thành lớp Entity/VO/Enum có hành vi & bất biến (loại bỏ DTO rỗng và Enum ≤2 giá trị theo Khóa 1) + dữ liệu hóa JSON. | **Vượt định mức:** Xác định **16 lớp/VO/Service thực chất** (kèm thuộc tính `private`, hành vi và bất biến miền cụ thể) + **7 Enum giàu nghĩa** (loại `Faction` 2 giá trị khỏi định mức đếm), toàn bộ thông số đơn vị/địa hình/màn dữ liệu hóa hoàn toàn sang JSON. | Mục **4.1** (Danh mục Thực thể), Mục **5.1–5.2** | **Đạt (100%)** |
