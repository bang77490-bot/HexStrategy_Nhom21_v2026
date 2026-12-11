# BƯỚC 1: KHẢO SÁT & ĐẶC TẢ TRÒ CHƠI (GAME DESIGN DOCUMENT — GDD)

> **Dự án:** `IronHex: Tactical Siege` (`HexStrategy_Nhom21_v2026`)
> **Học phần:** Bài tập lớn Lập trình hướng đối tượng (MI4090 – ĐHBK Hà Nội)
> **Quy mô nhóm:** 01 sinh viên — Phân nhánh **Chiến thuật theo lượt trên bản đồ lục giác 2D (Hex-grid Turn-based Tactical Strategy)**
> **Công nghệ & Nền tảng:** C# + Unity 2D, đóng gói thực thi độc lập trên **Windows (`.exe`)**
> **Kiến trúc mục tiêu:** 3 tầng tách biệt nghiêm ngặt (`HexStrategy.Core` thuần C# `noEngineReferences: true` ← `HexStrategy.Data` thuần C# `noEngineReferences: true` ← `HexStrategy.App`) tuân thủ tuyệt đối `GEMINI.md`.
> **Trạng thái đồng bộ:** Khớp 100% với mã nguồn hiện tại, `Assets/StreamingAssets/config/balance.json` và `Assets/StreamingAssets/levels/level_01.json`..`level_07.json`.

---

## 1. Tổng quan trò chơi & Mô hình 4W + 1H

### 1.1. Định vị Trò chơi & Trải nghiệm Cốt lõi

- **Tên trò chơi:** **IronHex: Tactical Siege**
- **Thể loại:** *Turn-based Hex-grid Tactical Strategy 2D* (Chiến thuật theo lượt trên lưới lục giác 2D).
- **Bối cảnh & Chủ đề:** Chiến tranh trung cổ giữa quân đoàn phòng vệ biên cương (Phe Người chơi — *Player*) và liên quân Thiết Giáp xâm lược (Phe Địch — *Enemy*). Trò chơi tập trung 100% vào tư duy vị trí, khắc chế binh chủng, tận dụng địa hình và phối hợp kỹ năng thay vì may rủi hay cày cuốc tài nguyên.
- **Hệ tọa độ bản đồ lục giác:** Sử dụng lưới **Pointy-Top Hex** biểu diễn bằng **tọa độ Axial `(q, r)`** kèm thành phần Cube ngầm định $s = -q - r$ (thỏa bất biến $q + r + s = 0$). Bản đồ hình chữ nhật kích thước `width × height` ánh xạ từ tọa độ lưới `(col, row)` (kiểu *odd-r*) sang Axial theo quy tắc:
  $$q = \text{col} - \left\lfloor \frac{\text{row}}{2} \right\rfloor,\quad r = \text{row}$$
  Đơn vị chỉ được tồn tại trong tập ô thỏa $0 \le r < \text{height}$ và $0 \le q + \lfloor r / 2 \rfloor < \text{width}$.
- **Hệ thống Binh chủng (Chốt cố định — 0 Berserker):**
  - **Tam giác Vũ khí Trung cổ:** `Sword > Axe > Lance > Sword` (tương ứng `SwordUnit`, `AxeUnit`, `LanceUnit`).
  - **Cung thủ (`ArcherUnit`):** Tầm bắn cơ bản `2` ô, tấn công tầm xa **không bị đơn vị cận chiến phản công**, được `+1` tầm bắn tối đa (thành `2–3` ô) khi đứng trên địa hình `Hill`.
  - **Hiệp sĩ Khiên (`ShieldUnit`):** `MaxHp = 135` và `Def = 14` rất cao, giữ tuyến trước, khóa nút cổ chai và bảo vệ đồng minh lân cận bằng khiên chặn 1 đòn (`GuardSkill`).
  - **Thủ lĩnh Công thành (`BossUnit`):** Xuất hiện ở màn 7 (`level_07.json`, `280 HP` gốc / `294 HP` với `statMultiplier 1.05`, `33 ATK` gốc / `35 ATK`, `12 DEF` gốc / `13 DEF`), sử dụng `BossAI` có cơ chế chuyển pha chiến thuật 1 chiều khi `CurrentHp <= 50% MaxHp` (`<= 140 HP` gốc / `<= 147 HP` Màn 7).
  - **Loại trừ tường minh:** **KHÔNG** có lớp Cuồng Chiến Sĩ (*Berserker*).
- **Cơ chế Đội hình trước trận & Dàn quân 2 cột đầu (Không tiền tệ):**
  - Trước mỗi màn, người chơi được cấp số **slot chọn quân cố định** (`4–6` slot tùy màn chơi) để tự do lắp ghép đội hình từ 5 binh chủng (`Sword`, `Axe`, `Lance`, `Archer`, `Shield`).
  - Ở pha **`SquadPrep` (Deployment Phase)** ngay trước Lượt 1, người chơi có thể **di chuyển / hoán đổi vị trí** từng đơn vị trong **2 cột xuất quân đầu tiên** (`0 <= col < 2`, không phải `Obstacle`), sau đó nhấn bắt đầu trận (`Start Battle`) để chuyển sang `PlayerPhase`.
  - **KHÔNG** có hệ thống tiền tệ, không mua bán quân và không có cửa hàng vật phẩm — toàn bộ chiều sâu nằm ở chọn đội hình phù hợp bản đồ, dàn thế trận và điều binh theo lượt.
- **Chiến dịch 7 màn chơi Mở khóa Tuần tự, Độ khó & Định danh Chỉ huy:** Trải dài từ `level_01.json` đến `level_07.json` (kích thước tăng dần từ `11×8` đến `15×11`, số slot `4–6`), đan xen 3 dạng mục tiêu: **Tiêu diệt (`Elimination`)**, **Thủ thành có Thành trì/Cổng thành cố định HP/DEF (`Defense`)**, và **Công thành / Boss (`BossKill`)**. Ban đầu mở khóa **Màn 1**; thắng Màn N mở khóa Màn N+1 (lưu bền vững trong `campaign_profile.json`). Nút **"Tiếp tục (Màn X)"** tại Menu chính vào thẳng `SquadPrep` của màn cao nhất đã mở (khởi đầu trống `0/N` slot), phân biệt với nút **"Tải trận đã lưu"** (5 ô lưu). Khi ấn **"Chiến dịch mới"**, người chơi đặt tên chỉ huy (`"Tên của ngài là:"`, `1–20` ký tự sau trim); mục **Cài đặt (`SettingsPanel`)** cung cấp chọn **3 mức độ khó (`Dễ`, `Trung bình`, `Khó`)**, thanh trượt `BGM`/`SFX` và ô nhập mã mở khóa toàn bộ 7 màn **`202418848`**.

### 1.2. Mô hình 4W + 1H Ánh xạ Trực tiếp sang Kiến trúc Mã nguồn

| Thành phần 4W+1H | Câu hỏi khảo sát | Đặc tả cho `IronHex: Tactical Siege` | Ánh xạ trực tiếp sang Kiến trúc (A → B) |
| :--- | :--- | :--- | :--- |
| **WHO** | Ai chơi & những tác nhân nào tham gia trận đấu? | Người chơi điều khiển `4–6` đơn vị thuộc 5 lớp (`SwordUnit`, `AxeUnit`, `LanceUnit`, `ArcherUnit`, `ShieldUnit`), bảo vệ `DefenseStructure` ở màn Thủ thành, cùng 2 kỹ năng chiến thuật toàn bàn cờ; hệ thống AI điều khiển quân địch & `BossUnit` theo **Độ khó** (`Dễ`/`Trung bình`/`Khó`) qua 3 chiến thuật (`AggressiveAI`, `TriangleHunterAI`, `BossAI`). | **Domain Classes (`HexStrategy.Core/Entities/`, `AI/`):** `Unit`, `SwordUnit`, `AxeUnit`, `LanceUnit`, `ArcherUnit`, `ShieldUnit`, `BossUnit`, `DefenseStructure`, `DifficultyLevel`/`DifficultyConfig`, `IAIStrategy` (`AggressiveAI`, `TriangleHunterAI`, `BossAI`), `ISkill` / `SkillBase` / `TacticalAoESkillBase` (9 kỹ năng cụ thể). |
| **WHAT** | Luật chơi, điều kiện thắng/thua và cách tính điểm là gì? | Di chuyển phân hóa `MP` (`3 MP` cho `Sword/Lance/Archer`, `2 MP` cho `Axe/Shield/Boss`, hỗ trợ đi nhiều bước khi còn MP) & chi phí địa hình (`Plain = 1`, `Forest = 2`, `Hill = 2`, `Obstacle = ∞`), Tam giác Vũ khí, phản công cận chiến (`isCounter`), đánh kẹp đôi (`Flanking`), 9 kỹ năng (7 kỹ năng đơn vị + 2 kỹ năng chiến thuật AoE, highlight & chime khi hồi chiêu xong), thắng/thua theo 3 mục tiêu (`Elimination`, `Defense` Thành trì HP/DEF, `BossKill`) và công thức tính `Score`/`HighScore` Top 10 riêng cho từng màn. | **RuleEngine (`HexStrategy.Core/Rules/`, `Patterns/`):** `RuleEngine`, `IDamageCalculator` (7 Decorators), `MoveValidator` (`EvaluateMove -> MovePreview`), `Pathfinder`, `SquadSetupValidator`, `VictoryEvaluator`, `ScoreCalculator`, `HighScoreService`, `BattleSession`. |
| **WHERE** | Bối cảnh, luồng màn hình và bản đồ ở đâu? | Luồng màn hình thống nhất gọn sạch: `MainMenu` (Logo trò chơi, Tiếp tục màn cao nhất, Tải 5 ô lưu / BXH 7 tab kiểu Chrome / Cài đặt Độ khó + Âm thanh / Hướng dẫn) → `SquadPrep` (Chọn màn 1–7, xem đội hình địch, hàng chờ bắt đầu trống `0/N` slot & dàn quân 2 hàng đầu) → `Battle` (Chiến trường Hex-grid 2D nạp động từ 7 tệp màn `11×8` đến `15×11`, kèm Thành trì Thủ thành ở Màn 5–6 và Hướng dẫn lần đầu Màn 1 + nút `? Hướng dẫn`/`? HD`). | **View & Map (`HexStrategy.App/View/`, `HexStrategy.Core/Entities/`):** `BattleView`, `HudView`, `Level1TutorialView`, `HexCoordinateMapper`, `ProceduralHexSpriteFactory` (gồm GameLogo & Keep), `ProceduralUiSpriteFactory` (gồm `ChromeTab`); mô hình bản đồ `HexGrid` chứa tập `HexTile` với `HexCoord` & `DefenseStructure`. |
| **WHEN** | Sự kiện trò chơi diễn ra theo nhịp nào? | Vận hành theo chu kỳ **Vòng lượt (Round)**: `SquadPrep` → `PlayerPhase` → `EnemyPhase` → `RoundResolution` (giảm `Cooldown`, thu thập kỹ năng vừa hồi chiêu xong `RecentlyReadySkills`, cập nhật `StatusBuff`, kiểm tra Thắng/Thua) → `Victory` / `Defeat`. Không dùng vật lý thời gian thực trong lõi luật. | **Turn Loop & State Machine (`HexStrategy.Core/Rules/`):** `TurnManager`, `TurnPhase`, kiểm soát Guard nghiêm ngặt tại `MoveValidator` & `TurnManager`. |
| **HOW** | Người chơi tương tác, cấu hình và lưu/nạp dữ liệu như thế nào? | Thao tác chuột + phím tắt Windows được trừu tượng hóa qua `IInputProvider`; thông số cân bằng, 3 mức độ khó & 7 màn chơi nạp từ JSON chỉ đọc (`StreamingAssets`); lưu/nạp 100% trạng thái trận (kể cả HP Thành trì & Độ khó) qua **5 ô lưu độc lập đặt tên tự do** và BXH Top 10 riêng 7 màn (`schemaVersion: "2.0"`) qua `ISaveStorage` / `ISaveSlotStorage` (`persistentDataPath`). | **Input, Observer & Data (`HexStrategy.App/`, `HexStrategy.Data/`):** `IInputProvider` (`UnityInputAdapter`), `IGameObserver` (`BattleView`, `HudView`, `AudioController`, `GameBootstrap`), `ISaveStorage` / `ISaveSlotStorage` (`JsonSaveStorage`), `JsonLevelLoader`, `JsonBalanceLoader`, `balance.json`, `level_01..07.json`, `save_slot_1..5.json`, `campaign_profile.json`, `highscores.json`. |

---

## 2. Bảng Luật chơi định danh (`R01`–`R12`) & Vòng lặp theo lượt (Output A)

> Mọi luật chơi từ `R01` đến `R12` đều được định nghĩa toán học rõ ràng, không mơ hồ, khớp 100% với `HexStrategy.Core` và được xác minh bằng **121 ca kiểm thử NUnit EditMode** độc lập (tính `expected` bằng tay).

### 2.1. Bảng Đặc tả Luật chơi Định danh (`R01`–`R12`)

| Mã luật | Tên luật | Đặc tả chi tiết & Công thức xác định | Lớp cài đặt (`Core`) |
| :--- | :--- | :--- | :--- |
| **R01** | **Hệ tọa độ lục giác & Khoảng cách** | Lưới Pointy-Top dùng tọa độ Axial `(q, r)` với $s = -q - r$. Khoảng cách giữa hai ô $A(q_1, r_1)$ và $B(q_2, r_2)$ được tính bằng: $\text{Dist}(A, B) = \frac{\lvert q_1 - q_2 \rvert + \lvert r_1 - r_2 \rvert + \lvert s_1 - s_2 \rvert}{2}$. 6 vector hướng kề chuẩn: `E(+1,0)`, `NE(+1,-1)`, `NW(0,-1)`, `W(-1,0)`, `SW(-1,+1)`, `SE(0,+1)`. Mọi tọa độ ngoài biên lưới chữ nhật *odd-r* `width × height` đều bất hợp lệ. | `HexCoord`, `HexGrid` |
| **R02** | **Di chuyển theo `MP`, Nhiều bước trong lượt & Chi phí Địa hình** | Điểm di chuyển (`MovePoints`) nạp từ `balance.json` theo vai trò chiến thuật: **cơ động cao `3 MP`** (`Sword`, `Lance`, `Archer`) và **hạng nặng `2 MP`** (`Axe`, `Shield`, `Boss`). Đầu mỗi pha của phe sở hữu, mọi đơn vị còn sống được nạp đầy `RemainingMovePoints = MovePoints` ($\ge 0$) và đặt `HasMoved = false`, `HasActed = false`. Chi phí đi vào mỗi ô: `Plain = 1 MP`, `Forest = 2 MP`, `Hill = 2 MP`, `Obstacle = 999` (bất khả xâm phạm). Đơn vị **không được đi xuyên qua hoặc dừng** trên bất kỳ ô nào đã có đơn vị khác hoặc **Thành trì Thủ thành còn sống (`HasAliveDefenseStructure`)**. Chừng nào `CanMoveMore == true` (`IsAlive && !HasActed && RemainingMovePoints > 0`), đơn vị có thể **di chuyển nhiều bước liên tiếp** tiêu hao dần `RemainingMovePoints`; di chuyển bị chặn ngay khi `RemainingMovePoints == 0`, khi chi phí đường đi vượt `RemainingMovePoints`, hoặc sau khi đơn vị thực hiện hành động kết thúc lượt (`Attack` / `Skill` có `EndsCasterTurn == true` / `Wait`). `MoveValidator.EvaluateMove` trả về `MovePreview` nêu rõ chi phí đường đi hoặc lý do bị chặn (`MoveBlockReason`). Riêng `AttackBuffSkill` (`BladeFocusSkill`) có `EndsCasterTurn == false` cho phép tiếp tục di chuyển (nếu còn MP) và đánh ngay trong cùng lượt. | `Pathfinder`, `MoveValidator`, `MovePreview`, `HexTile`, `Unit` |
| **R03** | **Tam giác Vũ khí Trung cổ** | Quan hệ khắc chế vòng tròn: `Sword > Axe > Lance > Sword`. Hệ số $M_{\text{triangle}}$ áp dụng cho đòn tấn công: **Khắc chế (`Advantage`) = `1.25`** (+25%), **Bị khắc chế (`Disadvantage`) = `0.80`** (-20%), **Trung tính (`Neutral`) = `1.00`** (cùng vũ khí, hoặc khi một trong hai bên dùng `Bow`, `Shield`, `BossHeavy`). | `RuleEngine`, `TriangleModifierDecorator` |
| **R04** | **Công thức Sát thương, MP Tỉ lệ thuận Sức tấn công, Khiên Chặn Đòn & Phản công (`isCounter`)** | Chuỗi **7 Decorator** tính toán xác định: $\text{EffAtk} = \text{Atk} \times M_{\text{triangle}} \times M_{\text{mpAtk}} \times M_{\text{hillAtk}} \times M_{\text{flank}} \times M_{\text{atkBuff}} \times M_{\text{counter}}$, trong đó **$M_{\text{mpAtk}} = 1 + 0.08 \times \text{RemainingMovePoints}$** áp dụng cho mọi đòn đánh & kỹ năng chủ động (`isCounter == false` — đứng yên `3 MP`: `+24%`, `2 MP`: `+16%`, `1 MP`: `+8%`, hết `0 MP`: `+0%`; phản công dùng `1.00`), $M_{\text{atkBuff}} = 1.35$ khi có buff `AttackBoost` từ `BladeFocusSkill`; $\text{EffDef} = \text{Def} + \text{TerrainDefBonus} + \text{UnitDefBonus}$. Sát thương thô: $\text{RawDmg} = \max\left(1,\ \lfloor \text{EffAtk} \rfloor - \text{EffDef}\right)$. Nếu mục tiêu có **Khiên chặn 1 đòn (`RemainingBlocks > 0` từ `GuardSkill`)**, sát thương cuối cùng bằng **`0`** (`DamageBlocked`) và tiêu hao 1 lượt chặn; ngược lại $\text{FinalDmg} = \max\left(1,\ \lfloor \text{RawDmg} \times (1 - \text{GuardReduction}) \rfloor\right)$ (ví dụ `SiegeQuake` giảm `35%`). HP luôn kẹp bất biến $0 \le \text{CurrentHp} \le \text{MaxHp}$. **Điều kiện Phản công cận chiến:** Chỉ xảy ra khi đồng thời thỏa 4 điều kiện: (1) `isCounter == false`, (2) $\text{Dist}(\text{Attacker}, \text{Defender}) == 1$, (3) $\text{Defender.CurrentHp} > 0$ sau đòn đánh gốc, và (4) `Defender.CanMeleeCounter == true` (đọc từ `balance.json`; riêng `ArcherUnit` luôn có `CanMeleeCounter == false`). Đòn phản công dùng $M_{\text{counter}} = 0.75$, không nhận bonus MP, không kích hoạt `Flanking` và không gây phản công tiếp theo. | `RuleEngine`, `IDamageCalculator` (7 Decorators, gồm `RemainingMpAttackDecorator`), `Unit`, `ArcherUnit` |
| **R05** | **Đánh kẹp đôi / Đánh sườn (`Flanking`)** | Chỉ áp dụng cho đòn tấn công cận chiến chủ động (`isCounter == false` và $\text{Dist}(\text{Attacker}, \text{Target}) == 1$). Đòn đánh được tính là **Flanking** ($M_{\text{flank}} = 1.20$, cộng +20%) khi và chỉ khi tồn tại ít nhất **01 đồng minh khác còn sống** của bên tấn công đứng tại ô $P_{\text{ally}}$ thỏa mãn đồng thời: $\text{Dist}(P_{\text{ally}}, P_{\text{target}}) == 1$ và $\text{Dist}(P_{\text{ally}}, P_{\text{attacker}}) == 2$. Về mặt hình học trên lưới lục giác, điều kiện này bao phủ đúng 3 vị trí kẹp sườn $120^\circ$ và kẹp đối diện $180^\circ$ qua mục tiêu (loại trừ đồng minh đứng kề vai $60^\circ$). | `RuleEngine`, `FlankingModifierDecorator`, `HexGrid` |
| **R06** | **Hiệu ứng Địa hình & Tầm bắn Cung thủ** | 4 loại địa hình (`TerrainType`): **`Plain`** (`MoveCost = 1`, `DefBonus = 0`); **`Forest`** (`MoveCost = 2`, `DefBonus = +3`); **`Hill`** (`MoveCost = 2`, `DefBonus = +2`, `AttackMultiplier = 1.10`, riêng `ArcherUnit` đứng trên `Hill` được `+1` tầm bắn tối đa: từ `2..2` thành `2..3`); **`Obstacle`** (`MoveCost = 999`, `isPassable = false`, chặn di chuyển & tia xuyên `PiercingThrustSkill`, nhưng **không chặn** đường bắn cầu vồng tầm xa của `ArcherUnit` hay kỹ năng chiến thuật AoE). Các kỹ năng AoE không biến đổi địa hình bản đồ. | `HexTile`, `ArcherUnit`, `TerrainModifierDecorator` |
| **R07** | **Hệ thống 9 Kỹ năng Chủ động (7 Kỹ năng Đơn vị + 2 Kỹ năng Chiến thuật), Hồi chiêu & Cooldown Ready** | Kỹ năng chỉ thi triển khi sẵn sàng (`CurrentCooldown == 0` và chưa vượt `MaxUsesPerBattle`). Đầu mỗi pha của phe sở hữu, `TickTurnStartAndCollectReadySkills()` / `TickPlayerTacticalSkillCooldownsAndCollectReady()` giảm `CurrentCooldown` đi `1` (`>= 0`), thu thập các kỹ năng vừa hồi xong vào `RecentlyReadySkillKeys` để phát sáng viền vàng HUD, gắn huy hiệu sẵn sàng trên quân cờ và phát SFX `SkillReady`; đồng thời áp dụng và reset ngay `PendingMpPenalty` (`RemainingMovePoints = Math.Max(0, MovePoints - PendingMpPenalty)`, `PendingMpPenalty = 0`). **Kỹ năng 1 chung (mọi lớp):** `HealSkill` (tầm `0..1`, hồi `25` HP, **giới hạn đúng 1 lần/trận** `maxUsesPerBattle = 1`). **6 Kỹ năng 2 đặc trưng binh chủng:** (1) `BladeFocusSkill` (`Sword`, CD `3`, `EndsCasterTurn = false`, buff `+35% ATK` dùng ngay trong lượt); (2) `WhirlwindSkill` (`Axe`, CD `4`, AoE 6 ô kề, `0.85×`, không phản công, **hồi `+2 HP` cho mỗi mục tiêu địch trúng chiêu**, kẹp `<= MaxHp`); (3) `PiercingThrustSkill` (`Lance`, CD `4`, tia thẳng dài `2` ô, `0.90×`, dừng trước `Obstacle`, không phản công, **đặt `PendingMpPenalty = 1` để giảm `-1 MP` trong đúng 1 lượt kế tiếp cho địch trúng chiêu mà không thay đổi `MovePoints` gốc**); (4) `RetreatShotSkill` (`Archer`, CD `4`, tầm `1..2`, `0.96×` và bật lùi tối đa `2` ô theo hướng ngược lại, dừng trước vật cản/quân/biên map); (5) `GuardSkill` (`Shield`, CD `5`, AoE bán kính `1` cho bản thân + đồng minh kề, gắn khiên **chặn 100% sát thương 1 đòn kế tiếp**); (6) `SiegeQuakeSkill` (`Boss`, CD `3`, AoE 6 ô kề `0.95×` + tự buff `+4 DEF` & `-35% dmg` trong `1` vòng). **2 Kỹ năng Chiến thuật phe Người chơi** (kế thừa `TacticalAoESkillBase`, tầm toàn bàn cờ, bán kính AoE `1` = tối đa 7 ô, không phản công, không đổi địa hình): `StoneBarrageSkill` (tầm `1..6`, CD `5`, `26` base dmg) và `FireArrowVolleySkill` (tầm `1..7`, CD `4`, `21` base dmg). | `ISkill`, `SkillBase`, `TacticalAoESkillBase`, 9 lớp Skill, `StatusBuff`, `Unit`, `BattleSession` |
| **R08** | **Chuẩn bị Đội hình theo Slot cố định (khởi đầu `0/N`) & Pha Dàn quân (`SquadPrep`)** | Mỗi màn chơi quy định `maxSquadSlots` (`4–6`) và danh sách `playerSpawnTiles`. Khi mở màn Chọn quân mới, hàng chờ đội hình bắt đầu ở trạng thái **trống `0/N`** để người chơi tự thêm `1..maxSquadSlots` đơn vị thuộc 5 lớp (`Sword`, `Axe`, `Lance`, `Archer`, `Shield`). Khung tóm tắt màn ở `SquadPrepPanel` hiển thị gọn tối đa 3 dòng (`Màn X/7`, `Mục tiêu`, `Bản đồ | Lượt chuẩn`). Trong pha `SquadPrep`, người chơi được phép đặt/di chuyển/hoán đổi quân tự do trong **2 cột đầu bản đồ** (`col ∈ {0, 1}`, không phải `Obstacle` và không đè lên `DefenseStructure`); vi phạm vùng dàn quân hoặc trùng ô ném `InvalidMoveException`. | `SquadSetupValidator`, `BattleSession`, `TurnManager` |
| **R09** | **Trật tự Vòng lượt, Độ khó & Thực thi AI** | Mỗi vòng lượt (`Round` bắt đầu từ `1`, **không giới hạn số lượt tối đa**) diễn ra theo trình tự: `SquadPrep` (1 lần đầu trận) → `PlayerPhase` → `EnemyPhase` → `RoundResolution`. Trong `PlayerPhase`, người chơi tự do chọn thứ tự hành động các quân và 2 kỹ năng chiến thuật; pha kết thúc khi toàn bộ quân phe `Player` đã `HasActed == true` hoặc người chơi chọn `End Turn`. Trong `EnemyPhase`, quân địch (đã nhân chỉ số theo **Độ khó `Dễ` `0.85×` / `Trung bình` `1.00×` / `Khó` `1.15×`**) hành động tuần tự theo `instanceId` tăng dần qua `IAIStrategy` (`AggressiveAI`, `TriangleHunterAI`, `BossAI`, kết hợp tham số tập trung chiến thuật & dùng kỹ năng từ `DifficultyConfig`). `BossUnit` tự động khóa 1 chiều sang Pha 2 (`IsEnragedPhase = true`) ngay khi `CurrentHp > 0 && CurrentHp * 2 <= MaxHp`. | `TurnManager`, `DifficultyConfig`, `IAIStrategy`, `AIStrategyBase`, `BossUnit` |
| **R10** | **Điều kiện Thắng / Thua (gồm Thành trì Thủ thành HP/DEF, Không giới hạn Lượt) & Biên Đồng thời** | 3 mục tiêu (`ObjectiveType`): **`Elimination`** (thắng khi `AliveEnemies == 0`), **`Defense`** (mỗi màn Thủ thành đặt một **Thành trì / Cổng thành cố định `DefenseStructure`** đứng yên, không tấn công, có `MaxHp`/`Def` riêng từ JSON; địch có thể tấn công gây sát thương qua `RuleEngine.ResolveAttackOnDefenseStructure`; **CHỈ `Victory` khi `AliveEnemies == 0` VÀ `DefenseStructure.CurrentHp > 0`**, bỏ hoàn toàn cơ chế thắng theo kiểu trụ vững đủ X lượt), **`BossKill`** (thắng ngay khi `BossUnit.CurrentHp == 0`). **KHÔNG có điều kiện thua do hết lượt (`MaxTurns`)** — người chơi đánh thoải mái tới khi đạt mục tiêu hoặc thua trận (`ParTurns` chỉ dùng để tính điểm thưởng BXH). **Điều kiện Thua:** (a) Toàn bộ quân người chơi bị diệt (`AlivePlayers == 0`), (b) Ở màn `Defense`, **`DefenseStructure.CurrentHp <= 0` (`IsDestroyed`)**. **Quy tắc ưu tiên biên đồng thời (Deterministic Precedence):** (1) Nếu `AlivePlayers == 0` → **`Defeat`** (ưu tiên cao nhất); (2) Ngược lại nếu `ObjectiveType == Defense` và `DefenseStructure.CurrentHp <= 0` → **`Defeat`**; (3) Ngược lại nếu thỏa điều kiện Thắng của mục tiêu màn (`Elimination`: hết địch; `Defense`: hết địch & Thành trì còn HP > 0; `BossKill`: hạ Boss) → **`Victory`**; (4) Ngược lại → `Ongoing`. | `VictoryEvaluator`, `DefenseStructure`, `RuleEngine`, `BattleSession` |
| **R11** | **Công thức Tính điểm (`Score`) Theo Độ khó & Bảng Xếp hạng Top 10 Riêng Từng Màn (`HighScore`)** | Điểm gốc khi **`Victory`** được tính hoàn toàn bằng số nguyên xác định (hệ số nạp từ `balance.json`): $$\text{RawScore} = \text{BaseClearScore} + (\text{EnemyKills} \times 50) + (\text{SurvivingUnits} \times 150) + (\max(0, \text{ParTurns} - \text{TurnsUsed}) \times 100) + (\text{FlankCount} \times 30)$$ Sau đó nhân với **Hệ số Độ khó** (`DifficultyConfig.ScoreMultiplier` đọc từ `balance.json`: **`Dễ = 0.80×`**, **`Trung bình = 1.00×`**, **`Khó = 1.50×`**) và làm tròn `AwayFromZero`: $$\text{LevelScore} = \text{Round}(\text{RawScore} \times \text{DifficultyScoreMultiplier})$$ Khi **`Defeat`**, điểm màn bằng `0`. Bảng xếp hạng (`highscores.json` `schemaVersion: "2.0"`) lưu Top `10` bản ghi **độc lập cho từng màn (`level_01`..`level_07`)** gồm cả nhãn `difficulty` (tự mặc định `Normal` với bản ghi cũ chưa có trường độ khó, và tự di trú dữ liệu `v1.0` cũ), sắp xếp giảm dần theo `score` → hòa ưu tiên `turnsUsed` ít hơn → hòa tiếp ưu tiên `achievedAt` mới hơn. | `ScoreCalculator`, `HighScoreService`, `HighScoreEntry` |
| **R12** | **Toàn vẹn Dữ liệu, Save/Load & Cây Ngoại lệ** | Mọi chỉ số cân bằng và bố cục màn đọc từ tệp JSON ngoài (cấm hard-code). Dữ liệu JSON sai cấu trúc hoặc vi phạm bất biến (`MaxHp <= 0`, tọa độ ngoài lưới, đơn vị nằm trên `Obstacle`, `maxSquadSlots <= 0`) ném `InvalidLevelDataException`. Hành động chiến thuật trái luật ném `InvalidMoveException` mà không làm sai lệch trạng thái trận. Tệp lưu hỏng/thiếu trường/sai phiên bản ném `SaveCorruptedException`; tầng `App` bắt ngoại lệ tường minh (cấm `catch {}` rỗng) và hiển thị thông báo thân thiện cho người chơi. | `GameException`, `InvalidMoveException`, `InvalidLevelDataException`, `SaveCorruptedException` |

### 2.2. Sơ đồ Vòng lặp Theo lượt (Turn Loop — Tách rời Core thuần C# khỏi Engine)

`IronHex: Tactical Siege` vận hành theo **Turn Loop 5 giai đoạn** (`Input → Validate → Apply → Resolve → Render & Audio`), trong đó 3 giai đoạn lõi nằm hoàn toàn trong assembly `HexStrategy.Core` (`noEngineReferences: true`), hoàn toàn không phụ thuộc `UnityEngine`:

```mermaid
flowchart TD
    subgraph APP_IN ["Tầng App — Input Adapter (Unity)"]
        I1["1. INPUT<br/>UnityInputAdapter : IInputProvider<br/>Nhận Mouse Click / Phím tắt Windows<br/>Chuyển thành BattleCommand thuần C#"]
    end

    subgraph CORE ["Tầng Core — Pure C# 100% (HexStrategy.Core, 0 UnityEngine)"]
        V1["2. VALIDATE<br/>MoveValidator & TurnManager<br/>Kiểm tra đúng SquadPrep / PlayerPhase,<br/>đơn vị sống, MovePoints / Cooldown / Tầm đánh / Biên lưới"]
        ERR["Ném InvalidMoveException<br/>(Bảo toàn 100% trạng thái trận)"]
        A1["3. APPLY<br/>RuleEngine (7 Decorators) / ISkill (9 kỹ năng) / Unit<br/>Thực thi Reposition, Move, Attack (+Flank, +Counter),<br/>Unit Skill hoặc Player Tactical Skill (AoE)"]
        R1["4. RESOLVE<br/>VictoryEvaluator & TurnManager<br/>Cập nhật chết/sống, BattleMetrics,<br/>kiểm tra Thắng/Thua (ưu tiên R10),<br/>chuyển pha PlayerPhase <-> EnemyPhase (IAIStrategy)<br/>& Tick Cooldown / Buff"]
        OBS["Phát sự kiện qua IGameObserver<br/>OnUnitMoved, OnUnitDamaged, OnSkillUsed,<br/>OnUnitDefeated, OnBossPhaseChanged,<br/>OnTurnChanged, OnBattleEnded"]
    end

    subgraph APP_OUT ["Tầng App — Presentation & Audio (Unity)"]
        O1["5. RENDER & AUDIO<br/>BattleView, HudView, AudioController<br/>Cập nhật Sprite, thanh HP, Combat Preview,<br/>HUD lượt/điểm, phát SFX/BGM procedural"]
    end

    I1 -->|"BattleCommand"| V1
    V1 -->|"Hợp lệ"| A1
    V1 -->|"Bất hợp lệ"| ERR
    ERR -.->|"Thông báo phản hồi UI"| O1
    A1 --> R1
    R1 --> OBS
    OBS -->|"Event Payload"| O1
    O1 -->|"Chờ lượt / lệnh tiếp theo"| I1
```

**Chứng minh tách biệt Core & Data – Engine (`A ↔ B`):**
- Cả `HexStrategy.Core.asmdef` và `HexStrategy.Data.asmdef` đều bật `"noEngineReferences": true` với **0** tham chiếu `UnityEngine` / `UnityEditor`; tầng `Data` chỉ nhận chuỗi đường dẫn thư mục (`string`) qua Constructor DI từ `GameBootstrap`.
- Bộ kiểm thử NUnit EditMode gồm **121 test cases** (**84 Unit + 37 Integration & Regression**) chạy toàn bộ lõi chiến đấu, MP/địa hình, kỹ năng, 3 mức độ khó & hệ số điểm BXH, Thành trì Thủ thành HP/DEF, tiến trình mở khóa màn, AI, Tutorial, đồ họa/chuyển động đơn vị và Save/Load 5 ô bằng `FakeInputProvider`, `FakeGameObserver`, `FakeSaveStorage`, `FakeAIStrategy`, `TestDataBuilder` mà không cần dựng Unity Scene.

---

## 3. Danh mục 7 Màn chơi (`level_01.json`..`level_07.json`) & Use Cases (Output B)

### 3.1. Danh mục 7 Màn chơi Chiến dịch (Đồng bộ 100% với `Assets/StreamingAssets/levels/*.json`)

| Tệp màn chơi | Tên màn chơi | Kích thước | Slot quân | Mục tiêu & Lượt chuẩn | Đặc trưng Địa hình & Quân địch (AI, `statMultiplier`) | Cơ chế chống spam 1 chiến thuật | Chứng minh khả thắng 100% |
| :--- | :--- | :---: | :---: | :--- | :--- | :--- | :--- |
| **`level_01.json`** | Trận Tiền Đồn Đồng Cỏ | `11×8` (`88` ô) | `4` | `Elimination`<br/>Par: `12`<br/>Base: `500` | Đồng cỏ `Plain`, 6 `Forest`, 3 `Hill`, 4 `Obstacle`.<br/>**4 địch** (`0.92×`): `2× Axe` (`Aggressive`), `1× Sword` (`TriangleHunter`), `1× Lance` (`Aggressive`). | Mở màn có đủ cả 3 đỉnh Tam giác Vũ khí; spam 1 loại quân cận chiến sẽ bị đối thủ khắc chế (+25% dmg) và mất nhịp MP. | Đội `2 Sword + 1 Lance + 1 Archer`: 2 `Sword` khắc 2 `Axe` bằng `BladeFocusSkill` (+35%) + giữ MP cao (+24%), `Lance` khắc `Sword`, `Archer` chiếm `Hill` tỉa miễn phản công; kết hợp `StoneBarrage`/`FireArrowVolley` hoàn tất trong `7–10` lượt. |
| **`level_02.json`** | Rừng Phục Kích | `12×8` (`96` ô) | `4` | `Elimination`<br/>Par: `14`<br/>Base: `500` | Rừng `Forest` dày (11 ô, `+3 DEF`, `2 MP`), 4 `Obstacle`, 4 `Hill`.<br/>**5 địch** (`0.98×`): `2× Lance`, `1× Sword`, `1× Archer` (`TriangleHunter`), `1× Axe` (`Aggressive`). | Đẩy quân hạng nặng (`2 MP`) lao thẳng vào rừng tốn trọn lượt (`2 MP/ô`, mất sạch bonus MP) và dễ bị `Archer` trên đồi + `TriangleHunter` phản công. | Đội `1 Axe + 1 Shield + 1 Sword + 1 Archer`: `Shield` bật `GuardSkill` chặn đòn mở giao tranh, `Sword`/`Archer` (`3 MP`) cơ động qua `Plain + Forest/Hill`, `Axe` khắc 2 `Lance` bằng `WhirlwindSkill` (+2 HP/địch); hoàn tất `9–12` lượt. |
| **`level_03.json`** | Đỉnh Đồi Xạ Thủ | `12×9` (`108` ô) | `5` | `Elimination`<br/>Par: `16`<br/>Base: `750` | Cụm 7 `Hill` trung tâm, 6 `Obstacle`, 8 `Forest` cánh.<br/>**6 địch** (`1.00×`): `2× Archer`, `2× Shield`, `1× Axe` (`TriangleHunter`), `1× Lance` (`Aggressive`). | Chống spam `Shield` (thiếu sát thương dứt điểm trước 2 `Archer` trên `Hill`) và chống spam `Archer` (dễ bị `Axe`/`Lance` áp sát). | Đội `1 Shield + 1 Sword + 1 Axe + 1 Lance + 1 Archer`: `Lance` dùng `PiercingThrustSkill` xuyên sau lưng `Shield` & giảm `-1 MP` 1 lượt sau, `StoneBarrage` cấu rỉa cụm `Shield+Archer` trên đồi, `Sword` khắc `Axe`; hoàn tất `11–14` lượt. |
| **`level_04.json`** | Hẻm Núi Kẹp Gọng Kìm | `13×9` (`117` ô) | `5` | `Elimination`<br/>Par: `18`<br/>Base: `750` | 9 `Obstacle` chia hẻm, 8 `Forest`, 4 `Hill`.<br/>**7 địch** (`1.02×`): `2× Sword`, `1× Axe`, `1× Lance`, `2× Archer` (`TriangleHunter`), `1× Shield` (`Aggressive`). | 6/7 địch dùng `TriangleHunterAI` với đủ 3 vũ khí + 2 `Archer` trên đồi; đội hình đơn sắc sẽ bị khai thác triệt để kèo khắc chế. | Đội cân bằng 5 lớp: `Shield` + `GuardSkill` khóa hẻm chính, cụm cơ động + `FireArrowVolley`/`StoneBarrage` dọn cánh Bắc trước rồi kẹp đôi `Flanking` dọn cánh Nam trong `12–16` lượt. |
| **`level_05.json`** | Cổng Thành Phía Bắc | `13×10` (`130` ô) | `5` | **`Defense`**<br/>Bảo vệ **Cổng Thành Phía Bắc** `(0,4)` (`260 HP`, `10 DEF`) & diệt hết địch<br/>Par: `10`<br/>Base: `1000` | Tường `Obstacle` (7 ô) mở cổng hẹp có `Forest` (8 ô) và `Hill` (4 ô) quanh Thành trì `(0,4)`.<br/>**7 địch** (`1.02×`): `2× Axe`, `1× Shield` (`Aggressive`); `2× Lance`, `1× Sword`, `1× Archer` (`TriangleHunter`). | **Thủ thành Công trình:** Thành trì đứng yên có HP/DEF riêng (`260 HP / 10 DEF`), địch áp sát hoặc bắn xa phá Thành trì; `Victory` chỉ đạt khi **diệt hết địch & Thành trì còn HP > 0**, nếu `HP <= 0` → **Defeat**. | Đội `2 Shield + 1 Sword + 1 Axe + 1 Archer`: 2 `Shield` bịt đường tiếp cận + luân phiên `GuardSkill` bảo vệ cửa `Forest`, `Archer` trên `Hill` tỉa quân công thành, đẩy phản công tiêu diệt toàn bộ 7 địch trong khi giữ Cổng Thành còn máu. |
| **`level_06.json`** | Pháo Đài Vòng Ngoài | `14×10` (`140` ô) | `6` | **`Defense`**<br/>Bảo vệ **Pháo Đài Trung Tâm** `(1,5)` (`320 HP`, `12 DEF`) & diệt hết địch<br/>Par: `12`<br/>Base: `1000` | 9 `Obstacle` phân nhánh 2 cánh Bắc–Nam, 10 `Forest`, 5 `Hill` quanh Pháo đài `(1,5)`.<br/>**9 địch** (`1.05×`): `2× Sword`, `2× Lance`, `2× Archer` (`TriangleHunter`); `2× Axe`, `1× Shield` (`Aggressive`). | Không thể dồn 1 cục như màn 5 vì 9 địch ép 2 cánh kèm 2 `Archer` có thể bắn công thành từ xa; buộc chia 6 slot vừa giữ 2 cửa vừa tiêu diệt sạch quân địch. | Đội `2 Shield + 1 Sword + 1 Axe + 1 Lance + 1 Archer`: cặp `Shield` giữ 2 cửa hẹp bằng `GuardSkill`, `Lance` đâm xuyên kìm `-1 MP`, `Axe` chém quay hồi máu, `Archer` trên `Hill` dập xạ thủ địch và quét hết 9 địch khi Pháo đài còn máu. |
| **`level_07.json`** | Thành Cổ Thiết Giáp | `15×11` (`165` ô) | `6` | **`BossKill`**<br/>Hạ `BossUnit (B01)`<br/>Par: `22`<br/>Base: `1500` | Thành 2 lớp: 11 `Obstacle`, 9 `Forest`, 5 `Hill`.<br/>**7 địch**: **1 `Boss` (`B01`, `1.05×`, `294 HP`, `BossAI`)** + 6 cận vệ (`1.03×`: `2× Shield`, `1× Sword`, `1× Lance`, `1× Archer`, `1× Axe`). | Tổng hợp mọi cơ chế: `BossAI` đổi Pha 2 tại `HP <= 50%` (`<= 147 HP`, ưu tiên `HealSkill` khi `<= 45%`, `SiegeQuakeSkill` vừa AoE vừa tự buff `+4 DEF / -35% dmg`, săn mục tiêu máu thấp & `Archer`). | Đội `1–2 Shield + 1 Sword + 1 Axe + 1 Lance + 1–2 Archer`: Phá cổng dọn cận vệ theo Tam giác Vũ khí; khi giao chiến Boss dùng `GuardSkill` chắn `SiegeQuake`, đứng vững giữ tối đa MP kết hợp `BladeFocus` + `Flanking` + `Archer` trên `Hill` + `StoneBarrage`/`FireArrowVolley` hạ Boss. |

**Đường cong độ khó:** Tăng tiến đều theo 4 trục: kích thước bản đồ (`11×8 → 15×11`), quy mô đội hình (`4 → 6` slot), mật độ & cấp độ AI (`AggressiveAI` → `TriangleHunterAI` → `BossAI` 2 pha) và chuyển đổi mục tiêu (`Elimination` → `Defense` Thành trì 1 cửa → `Defense` Pháo đài 2 cửa → `BossKill`), nhân thêm với **3 mức độ khó (`Dễ`, `Trung bình`, `Khó`)** từ `balance.json`.

### 3.2. Danh mục 7 Use Cases Cốt lõi (`UC01`–`UC07`)

| Mã UC | Tên Use Case | Tác nhân | Luồng chính & Hành vi cốt lõi | Ánh xạ Bộ điều phối |
| :--- | :--- | :--- | :--- | :--- |
| **UC01** | **Điều hướng Menu chính (Logo, Tiếp tục), Hồ sơ Chỉ huy & Cài đặt** | Player, Local Storage | Mở game (Menu chính hiển thị **Logo `IronHex: Tactical Siege`**), chọn **"Tiếp tục (Màn X)"** vào thẳng chọn quân màn cao nhất đã mở, **"Chiến dịch mới"** (nhập tên Chỉ huy `1–20` ký tự ở `"Tên của ngài là:"`), **"Tải trận đã lưu"** (5 ô lưu), **Bảng Xếp hạng 7 tab**, hoặc mở **Cài đặt (`SettingsPanel`)** chọn **3 mức độ khó (`Dễ` / `Trung bình` / `Khó`)**, chỉnh `BGM`/`SFX`, nhập mã **`202418848`**. | `GameBootstrap`, `BattleController`, `HudView`, `AudioController`, `ICampaignProfileStorage` |
| **UC02** | **Chọn Màn chơi, Lập Đội hình (`0/N`) & Dàn quân (`SquadPrep`)** | Player, Local Storage | Chọn 1 trong 7 màn đã mở khóa (`level_01..07.json`); hàng chờ khởi đầu **trống `0/N` slot**, tự bấm `+ Thêm` chọn `1..maxSquadSlots` (`4–6`) binh chủng từ 5 lớp (lần đầu Màn 1 tự bật hướng dẫn **4 bước**, có nút `? Hướng dẫn` xem lại), sau đó sắp xếp/hoán đổi vị trí trong 2 cột đầu bản đồ ở pha `SquadPrep` (lần đầu Màn 1 bật hướng dẫn **8 bước** trong trận: Bước 1 đợi xác nhận trận, Bước 2 đợi di chuyển đầu tiên, Bước 3 chỉ huy hiệu MP bị trừ & +8% ATK/MP, kèm nút `? HD`). | `GameBootstrap`, `BattleController`, `JsonLevelLoader`, `SquadSetupValidator`, `UnitFactory`, `TurnManager`, `Level1TutorialView` |
| **UC03** | **Điều khiển Chiến thuật Theo lượt & Highlight Cooldown Ready** | Player, AI System | Trong `PlayerPhase`: chọn quân (kỹ năng vừa hồi chiêu ở đầu lượt phát sáng vàng + star badge + SFX `SkillReady`), xem vùng di chuyển (`Pathfinder`), di chuyển, xem **Combat Preview**, tấn công thường (Tam giác, `Flanking`, `Hill`, phản công), dùng Kỹ năng 1 (`HealSkill` 1 lần/trận), Kỹ năng 2, hoặc 2 Kỹ năng Chiến thuật AoE (`StoneBarrage`, `FireArrowVolley`), `Wait`, `End Turn`. Sau đó `EnemyPhase` chạy tuần tự `IAIStrategy` (bao gồm đánh `DefenseStructure` ở màn `Defense`). | `BattleController`, `UnityInputAdapter` (`IInputProvider`), `TurnManager`, `RuleEngine`, `Pathfinder`, `ISkill`, `IAIStrategy`, `BattleView`, `HudView`, `AudioController` |
| **UC04** | **Tạm dừng, Tiếp tục & Chơi lại Màn** | Player | Nhấn `Esc` hoặc nút Pause để bật Pause Overlay (tự động hạ nhỏ âm lượng BGM — *Pause Ducking*), khóa lệnh bàn cờ, hỗ trợ `Resume`, `Restart Level` (tái lập sạch 100% thực thể, HP Thành trì, cooldown, buff, metrics), hoặc về Menu chính. | `BattleController`, `HudView`, `AudioController` (`AudioMixState`), `TurnManager` |
| **UC05** | **Lưu & Nạp Trạng thái Trận đấu (5 Ô lưu đặt tên JSON)** | Player, Local Storage | Từ Pause Menu hoặc phím `F5` ở `PlayerPhase`, mở modal **5 ô lưu** đặt tên tự do (mặc định `"Màn X - Lượt Y"`), lưu trọn vẹn `BattleSnapshot` (gồm trạng thái từng đơn vị, `movePoints`, `remainingMovePoints`, `hasMoved`, `usesUsed`, `activeBuffs`, `playerTacticalSkillStates`, `initialSquadDeployment`, `isEnragedPhase`, **`difficulty`**, **`defenseStructure`**) xuống `save_slot_1..5.json`; khi đầy cả 5 ô cho phép chọn 1 ô cũ để xóa vĩnh viễn rồi lưu mới. Thoát hẳn `.exe`, mở lại và bấm `Tải trận đã lưu`/`F9` mở danh sách 5 ô để nạp hoặc xóa từng ô an toàn; báo lỗi thân thiện khi gặp `SaveCorruptedException`. | `GameBootstrap`, `BattleController`, `HudView`, `JsonSaveStorage` (`ISaveSlotStorage` : `ISaveStorage`), `JsonLevelLoader`, `BattleSession` |
| **UC06** | **Tổng kết Thắng / Thua & Chuyển màn** | System, Player, Local Storage | Khi `VictoryEvaluator` phát hiện kết thúc trận theo thứ tự ưu tiên biên `R10`, hiển thị màn `Victory`/`Defeat` kèm chi tiết điểm (`HudView.FormatVictorySummary`), mở khóa màn kế tiếp và ghi Top 10 riêng cho màn vừa thắng vào `highscores.json` qua `HighScoreService.SubmitScore()`, cho phép `Next Level`, `Replay`, hoặc `Main Menu`. | `TurnManager`, `VictoryEvaluator`, `ScoreCalculator`, `HighScoreService`, `HudView`, `AudioController` |
| **UC07** | **Xem Bảng Xếp hạng 7 Tab (Kiểu Chrome) Theo Từng Màn** | Player, Local Storage | Đọc Top 10 bản ghi độc lập cho từng màn `level_01..level_07` từ `highscores.json` (`schemaVersion: "2.0"`, tự tương thích dữ liệu cũ `"1.0"`) qua `HighScoreService`, hiển thị thanh **7 Tab `Màn 1`..`Màn 7` kiểu trình duyệt Chrome** nối liền khung danh sách; sắp xếp chuẩn `R11` và hỗ trợ đặt lại điểm từng màn. | `BattleController`, `HudView`, `HighScoreService`, `JsonSaveStorage` |

---

## 4. Danh mục Thực thể sơ bộ & Bảng Cân bằng — Balancing Table (Output C)

### 4.1. Danh mục Thực thể, Value Object, Service & Enum Thực chất

> Tuân thủ **Khóa 1 của Checklist MI4090**: chỉ đếm các lớp có hành vi nghiệp vụ và bất biến miền rõ ràng; loại bỏ DTO rỗng chỉ có `get/set` và Enum $\le 2$ giá trị (`Faction`). Dự án đạt **44+ lớp thực chất trong `Core`** (vượt xa yêu cầu $\ge 8$ ở mức phân tích và $\ge 15$ ở mức thiết kế).

| Nhóm | Các lớp thực chất tiêu biểu trong `HexStrategy.Core` | Bất biến miền & Ghi chú OOP |
| :--- | :--- | :--- |
| **Value Objects (`readonly struct` / immutable)** | `HexCoord`, `CombatPreview`, `MovePreview`, `SkillPreview`, `AIAction`, `ScoreBreakdown`, `HighScoreEntry`, `SquadSlotSelection`, `BattleCommand`, `DamageRequest`, `DamageCalculation`, `DifficultyConfig`, `DefenseObjectiveDefinition` | Bất biến hoàn toàn (*immutable*), bảo toàn $Q+R+S=0$, giá trị sát thương/MP/điểm không âm, hệ số độ khó > 0, `MaxHp > 0`, `Def >= 0`. |
| **Unit & Objective Entities (`Entities/`)** | `Unit` (`abstract`), `SwordUnit`, `AxeUnit`, `LanceUnit`, `ArcherUnit`, `ShieldUnit`, `BossUnit`, **`DefenseStructure`** | `0 <= CurrentHp <= MaxHp`, `MovePoints >= 0`, `0 <= RemainingMovePoints <= MovePoints`, `PendingMpPenalty >= 0` (tách khỏi `MovePoints` gốc); đa hình `CanMeleeCounter`, `GetEffectiveMaxRange`, `IsEnragedPhase`; `DefenseStructure` bảo vệ `0 <= CurrentHp <= MaxHp`, `Def >= 0`. |
| **Skill Entities (`Entities/`)** | `SkillBase` (`abstract : ISkill`), `TacticalAoESkillBase` (`abstract : SkillBase`), `HealSkill`, `AttackBuffSkill` (ID `"BladeFocusSkill"`), `WhirlwindSkill`, `PiercingThrustSkill`, `RetreatShotSkill`, `GuardSkill`, `SiegeQuakeSkill`, `StoneBarrageSkill`, `FireArrowVolleySkill` | `0 <= CurrentCooldown <= MaxCooldown`, `UsesUsed >= 0`; 9 kỹ năng khác biệt rõ cơ chế, gom chung logic AoE chiến thuật vào `TacticalAoESkillBase` (DRY). |
| **Board & Session Entities (`Entities/`)** | `HexTile`, `HexGrid`, `StatusBuff`, `CampaignProfile`, `BattleMetrics`, `BattleSession`, `BattleSnapshot` (`UnitSnapshot`, `DefenseStructureSnapshot`, `SkillStateSnapshot`, `BuffStateSnapshot`) | Không bao giờ cho đặt quân lên `Obstacle`, đè ô đã có quân hoặc Thành trì còn sống; mọi danh sách nội bộ trả ra `IReadOnlyList<T>` / `IReadOnlyDictionary<K,V>`. |
| **Rules, Patterns & AI (`Rules/`, `Patterns/`, `AI/`)** | `RuleEngine`, `Pathfinder`, `MoveValidator`, `SquadSetupValidator`, `VictoryEvaluator`, `ScoreCalculator`, `HighScoreService`, `TurnManager`, `UnitFactory`, `BaseDamageCalculator`, `DamageCalculatorDecorator` + 7 Decorators, `AIStrategyBase` + 3 AI (`AggressiveAI`, `TriangleHunterAI`, `BossAI`) | Áp dụng 5 mẫu GoF thực chiến (Strategy, Template Method, Decorator, Observer, Factory); 0 Singleton toàn cục. |
| **Enum giàu nghĩa ($\ge 3$ giá trị — 14 Enum)** | `UnitClass` (6), `WeaponType` (6), `TerrainType` (4), `ObjectiveType` (3), `TurnPhase` (5), `AIType` (3), **`DifficultyLevel` (3)**, `SkillType` (9), `BuffType` (3: `Guarding`, `AttackBoost`, `DamageImmunity`), `TriangleRelation` (3), `AIActionType` (3), `BattleOutcome` (3), `BattleCommandType` (8), `MoveBlockReason` (9) | Loại trừ `Faction` (2 giá trị) khỏi định mức đếm theo Khóa 1. |

### 4.2. Bảng Cân bằng — Balancing Table (Khớp 100% `Assets/StreamingAssets/config/balance.json`)

#### Bảng 4.2.1: Chỉ số 5 Binh chủng Người chơi & `BossUnit`

| Lớp đơn vị (`UnitClass`) | Vũ khí (`WeaponType`) | `MaxHp` | `Atk` | `Def` | `MovePoints` (`MP`) | Tầm đánh (`Min..Max`) | Tầm trên `Hill` | Phản công cận chiến (`canMeleeCounter`) | Bộ 2 Kỹ năng (`skills`) | Vai trò chiến thuật |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :--- | :--- |
| **`SwordUnit`** (`Sword`) | `Sword` | `105` | `23` | `8` | **`3`** | `1..1` | `1..1` | Có (`0.75×`) | `HealSkill`, `BladeFocusSkill` (`AttackBuffSkill`) | Tiên phong cơ động (`3 MP`, tối đa `+24% ATK` khi đứng yên), khắc `AxeUnit`; bật `+35% ATK` rồi đánh ngay trong cùng lượt. |
| **`AxeUnit`** (`Axe`) | `Axe` | `115` | `28` | `6` | **`2`** | `1..1` | `1..1` | Có (`0.75×`) | `HealSkill`, `WhirlwindSkill` | Hạng nặng (`2 MP`, tối đa `+16% ATK`) sát thương cận chiến cao nhất quân thường, khắc `LanceUnit`, chém quay 6 ô kề & **hồi `+2 HP/địch trúng chiêu`**. |
| **`LanceUnit`** (`Lance`) | `Lance` | `110` | `24` | `9` | **`3`** | `1..1` | `1..1` | Có (`0.75×`) | `HealSkill`, `PiercingThrustSkill` | Công thủ cân bằng cơ động (`3 MP`, tối đa `+24% ATK`), khắc `SwordUnit`, đâm xuyên tia thẳng 2 ô & **giảm `-1 MP` địch trong đúng 1 lượt kế tiếp (không giảm `MaxMP` gốc)**. |
| **`ArcherUnit`** (`Archer`) | `Bow` | `80` | `22` | `4` | **`3`** | `2..2` | **`2..3`** | **Không** (`false`) | `HealSkill`, `RetreatShotSkill` | Xạ thủ cơ động (`3 MP`, đứng yên bắn `+24% ATK`), hỏa lực tầm xa miễn phản công cận chiến, tăng tầm trên `Hill`, có kỹ năng bắn rồi nhảy lùi tối đa 2 ô. |
| **`ShieldUnit`** (`Shield`) | `Shield` | `135` | `17` | `14` | **`2`** | `1..1` | `1..1` | Có (`0.75×`) | `HealSkill`, `GuardSkill` | Bức tường tuyến trước (`2 MP`), giữ cửa ải màn Thủ thành và bật khiên đỡ 1 lần sát thương cho bản thân + đồng minh 6 ô kề. |
| **`BossUnit`** (`Boss`) | `BossHeavy` | `280` | `33` | `12` | **`2`** | `1..1` | `1..1` | Có (`0.75×`) | `HealSkill`, `SiegeQuakeSkill` | Thủ lĩnh màn 7 (`statMultiplier 1.05` → `294 HP`, `35 ATK`, `13 DEF`, `2 MP`); `BossAI` chuyển Pha 2 khóa 1 chiều khi `HP <= 50%` (`<= 147 HP`). |

#### Bảng 4.2.2: Thông số 4 Loại Địa hình (`TerrainType`)

| Địa hình | `moveCost` | `defenseBonus` | `attackMultiplier` | `archerRangeBonus` | `isPassable` | Chặn tầm bắn `Archer` |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: |
| **`Plain`** | `1` | `+0` | `1.00` | `+0` | `true` | Không |
| **`Forest`** | `2` | **`+3`** | `1.00` | `+0` | `true` | Không |
| **`Hill`** | `2` | **`+2`** | **`1.10`** (+10%) | **`+1`** (tầm `2..3`) | `true` | Không |
| **`Obstacle`** | `999` | `0` | `1.00` | `+0` | **`false`** | Không (bắn cầu vồng) |

#### Bảng 4.2.3: Thông số 9 Kỹ năng (`balance.json` → `skills` & `playerTacticalSkills`)

| Lớp kỹ năng | `skillType` | Phạm vi / Chủ sở hữu | Tầm (`Min..Max`) | `cooldownTurns` | `maxUsesPerBattle` | Thông số chính (`balance.json`) | Cơ chế đặc trưng |
| :--- | :--- | :--- | :---: | :---: | :---: | :--- | :--- |
| **`HealSkill`** | `Heal` | Mọi 6 lớp (Skill 1) | `0..1` | `0` | **`1`** | `healAmount = 25` | Hồi `25` HP cho bản thân hoặc đồng minh kề (kẹp `<= MaxHp`), dùng đúng 1 lần mỗi trận. |
| **`AttackBuffSkill`** (`BladeFocusSkill`) | `AttackBuff` | `SwordUnit` (Skill 2) | `0..0` | `3` | `0` (không giới hạn) | `attackBonusMultiplier = 0.35`, `durationRounds = 1` | `EndsCasterTurn = false`: tự buff `+35% ATK` cho đòn tấn công ngay trong cùng lượt (tiêu hao khi đánh hoặc hết lượt). |
| **`WhirlwindSkill`** | `Whirlwind` | `AxeUnit` (Skill 2) | `0..0` | `4` | `0` | `damageMultiplier = 0.85`, `healPerTargetHit = 2`, `triggersCounter = false` | Quét sát thương lên toàn bộ quân địch đứng ở 6 ô kề xung quanh (không phản công), đồng thời **hồi `+2 HP` cho mỗi mục tiêu địch trúng chiêu** (kẹp `<= MaxHp`). |
| **`PiercingThrustSkill`** | `PiercingThrust` | `LanceUnit` (Skill 2) | `1..2` | `4` | `0` | `damageMultiplier = 0.90`, `lineLength = 2`, `movePointsPenalty = 1`, `durationRounds = 1`, `triggersCounter = false` | Đâm xuyên đường thẳng tối đa 2 ô theo 1 trong 6 hướng lục giác (dừng trước `Obstacle`), đồng thời đặt `PendingMpPenalty = 1` để **địch trúng chiêu bị giảm `-1 MP` trong đúng 1 lượt kế tiếp (không giảm `MovePoints` gốc, reset ngay sau đầu lượt sau; lưu bền vững qua Save/Load)**. |
| **`RetreatShotSkill`** | `RetreatShot` | `ArcherUnit` (Skill 2) | `1..2` (`1..3` trên `Hill`) | `4` | `0` | `damageMultiplier = 0.96`, `retreatDistance = 2`, `triggersCounter = false` | Bắn mục tiêu (`1..2`, thành `1..3` khi đứng trên `Hill`) và lập tức nhảy lùi tối đa 2 ô theo hướng ngược lại, tự dừng ở ô hợp lệ gần nhất trước vật cản/quân/biên bản đồ. |
| **`GuardSkill`** | `Guard` | `ShieldUnit` (Skill 2) | `0..0` | `5` | `0` | `aoeRadius = 1`, `damageReduction = 1.00`, `blockHits = 1`, `durationRounds = 0` | Gắn khiên **chặn 100% sát thương của 1 đòn đánh/kỹ năng/phản công kế tiếp** cho bản thân và mọi đồng minh đứng kề. |
| **`SiegeQuakeSkill`** | `SiegeQuake` | `BossUnit` (Skill 2) | `0..0` | `3` | `0` | `damageMultiplier = 0.95`, `defenseBonus = 4`, `damageReduction = 0.35`, `durationRounds = 1` | Quét AoE 6 ô kề quanh Boss không bị phản công, đồng thời tự cộng `+4 DEF` và giảm `35%` sát thương nhận vào trong `1` vòng. |
| **`StoneBarrageSkill`** | `StoneBarrage` | Phe Người chơi (Phím `3`) | `1..6` | `5` | `0` | `baseDamage = 26`, `aoeRadius = 1`, `triggersCounter = false` | Kế thừa `TacticalAoESkillBase`: ném đá diện rộng 7 ô (tâm + 6 ô kề), sát thương AoE thuần, không đổi địa hình. |
| **`FireArrowVolleySkill`** | `FireArrowVolley` | Phe Người chơi (Phím `4`) | `1..7` | `4` | `0` | `baseDamage = 21`, `aoeRadius = 1`, `triggersCounter = false` | Kế thừa `TacticalAoESkillBase`: mưa tên lửa tầm xa diện rộng 7 ô, hồi chiêu nhanh hơn `StoneBarrage`, không đốt rừng. |

#### Bảng 4.2.4: Đặc tả 3 Hành vi AI (`IAIStrategy`)

| Chiến thuật AI | Nguyên lý chấm điểm & Ra quyết định | Nhận thức Địa hình, Mục tiêu & Kỹ năng | Cách người chơi khắc chế |
| :--- | :--- | :--- | :--- |
| **`AggressiveAI`** | Ưu tiên sát thương trực tiếp (`ExpectedDamage * 1.5`), kết liễu (`+100`), ít sợ phản công (`-0.25×`), phớt lờ bất lợi Tam giác Vũ khí. Ở màn `Defense` trực tiếp tấn công `DefenseStructure` (`ScoreDefenseStructureAttack`) và tiến gần Thành trì (`-2.5×dist * focus`). | Tự hồi `HealSkill` khi `HP <= 40%`; dùng `BladeFocus`, `Whirlwind`/`PiercingThrust` khi trúng nhiều mục tiêu (tần suất dùng kỹ năng điều chỉnh theo `aiSkillUsageBonus`). | Dễ dụ vào bẫy khắc chế Tam giác, chặn cổng trước Thành trì bằng `ShieldUnit` và kẹp đôi `Flanking`. |
| **`TriangleHunterAI`** | Chấm điểm sâu theo ma trận Tam giác Vũ khí (`+35` khi `Advantage`, `-30` khi `Disadvantage`), thưởng `Flanking (+20)`, kết liễu (`+120`), phạt nặng phản công (`-0.80×`), nhân hệ số `aiTacticalFocusMultiplier` theo **Độ khó** (`0.45×` / `1.00×` / `1.30×`), thưởng `Hill` (`+25`/`+15`) và `Forest (+15)`, phạt `-25/địch` khi đơn vị `!CanMeleeCounter` đứng kề địch. | Chủ động dùng `HealSkill` cho bản thân/đồng minh `<= 50% HP`, bật `GuardSkill` khi bị đe dọa hoặc che $\ge 2$ đồng minh, dùng `RetreatShot` thoát áp sát; ở màn `Defense` chủ động tiếp cận & công phá `DefenseStructure`. | Bố trí đội hình cân bằng nhiều binh chủng, bảo vệ quân bị khắc chế bằng `GuardSkill` và khóa tầm bắn lên Thành trì. |
| **`BossAI`** | **Pha 1 (`HP > 50%`):** Tiến đánh trực diện (`Lethal +110`, `-0.35× counter`), dùng `SiegeQuakeSkill` khi trúng $\ge 1$ mục tiêu.<br/>**Pha 2 (`HP <= 50%` — khóa 1 chiều):** Chuyển trọng tâm sang phòng thủ (`Forest +25`, `Hill +20`), kết liễu (`Lethal +160`, thiếu máu `+45×`), săn tuyến sau `!CanMeleeCounter (+35)` và giữ khoảng cách phản công (`-0.70×`). | Ở Pha 2: ưu tiên cực cao bật `HealSkill (+150)` khi `HP <= 45%` và `SiegeQuakeSkill (+140 + dmg×1.3)` khi chưa có buff giảm sát thương (`+4 DEF / -35% dmg`). | Giữ `ShieldUnit` che chắn ngăn Boss Pha 2 áp sát `ArcherUnit`; dồn `BladeFocus` + `Flanking` + kỹ năng chiến thuật AoE kết liễu Boss khi hết buff `SiegeQuake`. |

#### Bảng 4.2.5: 3 Mức Độ khó & Thông số Thành trì Thủ thành (`balance.json`, `level_05/06.json`)

| Thiết lập | `enemyStatMultiplier` | `aiTacticalFocusMultiplier` | `aiSkillUsageBonus` | `scoreMultiplier` | Tác động thực tế lên chỉ số (`Sword 105/23/8`) & Điểm BXH |
| :--- | :---: | :---: | :---: | :---: | :--- |
| **`Easy` (Dễ)** | `0.85×` | `0.45×` | `-40.0` | `0.80×` | Địch `89 HP / 20 ATK / 7 DEF`, AI ít dồn mục tiêu yếu; điểm thắng `×0.80` (ví dụ gốc `1760` → `1408`). |
| **`Normal` (Trung bình)** | `1.00×` | `1.00×` | `0.0` | `1.00×` | Địch giữ nguyên chỉ số chuẩn `105 HP / 23 ATK / 8 DEF` và logic AI tiêu chuẩn; điểm thắng `×1.00` (`1760`). |
| **`Hard` (Khó)** | `1.15×` | `1.30×` | `+25.0` | `1.50×` | Địch `121 HP / 26 ATK / 9 DEF`, AI sắc bén dùng kỹ năng tích cực hơn; điểm thắng `×1.50` (`1760` → `2640`). |

- **Thành trì Thủ thành (`DefenseStructure`):** Mặc định `defenseObjective` trong `balance.json` là `"Thành Trì IronHex" (250 HP, 10 DEF)`. Trong chiến dịch: Màn 5 có `"Cổng Thành Phía Bắc"` `(0,4)` với `260 HP / 10 DEF`; Màn 6 có `"Pháo Đài Trung Tâm"` `(1,5)` với `320 HP / 12 DEF`. Sát thương lên Thành trì tính bằng $\max(1, \lfloor \text{Atk}_{\text{eff}} \rfloor - (\text{Keep.Def} + \text{Tile.DefBonus}))$, không kích hoạt `Flanking` hay phản công.

---

## 5. Schema Dữ liệu JSON & Danh mục Tài nguyên (Output D)

> **Quy ước đường dẫn tương thích Windows Standalone Build (`.exe`) theo `GEMINI.md`:**
> - **Dữ liệu chỉ đọc (`balance.json`, `level_01..07.json`):** đặt tại `Assets/StreamingAssets/config/` và `Assets/StreamingAssets/levels/`; `GameBootstrap` ở tầng `App` đọc `Application.streamingAssetsPath` rồi tiêm chuỗi đường dẫn (`string`) vào `JsonBalanceLoader` / `JsonLevelLoader` (tầng `Data`, `noEngineReferences: true`).
> - **Dữ liệu ghi được (`campaign_profile.json`, `save_slot_1.json` .. `save_slot_5.json`, `highscores.json`):** `GameBootstrap` lấy `Application.persistentDataPath` rồi tiêm chuỗi đường dẫn (`string`) vào `JsonSaveStorage` (`Data`).
> - **Cấm tuyệt đối** hard-code đường dẫn tuyệt đối (`C:\...`, `D:\...`).

### 5.1. Schema `Assets/StreamingAssets/config/balance.json`

Tệp cấu hình thực tế đặt tại `Assets/StreamingAssets/config/balance.json` gồm 9 khối gốc:
- `schemaVersion`: `"1.0"`
- `combat`: `triangleAdvantageMultiplier (1.25)`, `triangleDisadvantageMultiplier (0.80)`, `flankingMultiplier (1.20)`, `counterAttackMultiplier (0.75)`, `minFinalDamage (1)`, `remainingMpAttackBonusPerPoint (0.08)`.
- `scoring`: `killBonus (50)`, `survivingUnitBonus (150)`, `parTurnSavedBonus (100)`, `flankHitBonus (30)`.
- `difficulties`: 3 mức `Easy`, `Normal`, `Hard` (`displayName`, `enemyStatMultiplier`, `aiTacticalFocusMultiplier`, `aiSkillUsageBonus`, `scoreMultiplier`).
- `defenseObjective`: cấu hình mặc định Thành trì Thủ thành (`defaultName`, `defaultMaxHp`, `defaultDef`).
- `terrains`: 4 loại `Plain`, `Forest`, `Hill`, `Obstacle` (`moveCost`, `defenseBonus`, `attackMultiplier`, `archerRangeBonus`, `isPassable`).
- `playerTacticalSkills`: `["StoneBarrageSkill", "FireArrowVolleySkill"]`.
- `skills`: 9 định nghĩa kỹ năng (`HealSkill`, `WhirlwindSkill`, `PiercingThrustSkill`, `BladeFocusSkill`, `GuardSkill`, `RetreatShotSkill`, `SiegeQuakeSkill`, `StoneBarrageSkill`, `FireArrowVolleySkill`).
- `units`: 6 lớp (`Sword: 3 MP`, `Lance: 3 MP`, `Archer: 3 MP`, `Axe: 2 MP`, `Shield: 2 MP`, `Boss: 2 MP`; kèm `canMeleeCounter`, mảng `skills` gồm `HealSkill` + Skill 2 riêng, `Boss` có thêm `enrageHpThreshold: 0.50`).

### 5.2. Schema 7 Màn chơi (`Assets/StreamingAssets/levels/level_01.json`..`level_07.json`)

Mọi tệp màn chơi dùng chung schema chuẩn hóa:
- `schemaVersion` (`"1.0"`), `levelId`, `levelIndex` (`1..7`), `title`
- `gridWidth` (`11..15`), `gridHeight` (`8..11`), `maxSquadSlots` (`4..6`)
- `objectiveType` (`"Elimination"` | `"Defense"` | `"BossKill"`), `objectiveDescription` (tùy chọn), `parTurns` (chỉ dùng để tính điểm BXH, **không còn `maxTurnLimit` hay `targetTurns` gây thua/thắng theo số lượt**), `baseClearScore`, `defensePoint` (`{ "q", "r" }` hoặc `null`), và `defenseObjective` (tùy chọn, dùng cho các màn `Defense`: `{ "name", "maxHp", "def" }`)
- `playerSpawnTiles[]`: đúng `maxSquadSlots` tọa độ xuất quân hợp lệ nằm trong 2 cột đầu
- `specialTiles[]`: danh sách ô `Forest`, `Hill`, `Obstacle` (mọi ô còn lại mặc định là `Plain`)
- `enemies[]`: danh sách quân địch gồm `{ "instanceId", "unitClass", "aiType", "q", "r", "statMultiplier" }`

### 5.3. Schema `<persistentDataPath>/saves/save_slot_1..5.json` & `campaign_profile.json`

`save_slot_1..5.json` bổ sung trường `"difficulty"` (`"Easy"`/`"Normal"`/`"Hard"`) và đối tượng `"defenseStructure"` (`id`, `displayName`, `q`, `r`, `maxHp`, `currentHp`, `def`) cho màn Thủ thành; `campaign_profile.json` lưu `"schemaVersion": "1.0"`, `"playerName"`, `"unlockedLevelIndex"`, `"difficulty"`, `"hasCompletedSquadPrepTutorial"` và `"hasCompletedBattleTutorial"`.

```json
{
  "schemaVersion": "1.0",
  "saveName": "Thành Cổ - Lượt 6",
  "playerName": "Tướng Quân",
  "savedAt": "2026-11-20T14:30:00Z",
  "levelId": "level_07",
  "unlockedLevelIndex": 7,
  "campaignTotalScore": 7420,
  "currentRound": 6,
  "currentPhase": "PlayerPhase",
  "battleMetrics": { "enemyKills": 3, "flankCount": 4 },
  "playerTacticalSkillStates": [
    { "skillId": "StoneBarrageSkill", "currentCooldown": 3, "usesUsed": 1 },
    { "skillId": "FireArrowVolleySkill", "currentCooldown": 0, "usesUsed": 0 }
  ],
  "initialSquadDeployment": [
    { "unitClass": "Shield", "q": -1, "r": 2 }
  ],
  "units": [
    {
      "instanceId": "P01",
      "faction": "Player",
      "unitClass": "Sword",
      "aiType": null,
      "position": { "q": 5, "r": 4 },
      "maxHp": 105,
      "currentHp": 84,
      "atk": 23,
      "def": 8,
      "movePoints": 3,
      "remainingMovePoints": 2,
      "pendingMpPenalty": 0,
      "hasMoved": true,
      "hasActed": false,
      "isEnragedPhase": false,
      "skillStates": [
        { "skillId": "HealSkill", "currentCooldown": 0, "usesUsed": 1 },
        { "skillId": "BladeFocusSkill", "currentCooldown": 3, "usesUsed": 1 }
      ],
      "activeBuffs": [
        {
          "buffType": "AttackBoost",
          "damageReduction": 0.0,
          "defenseBonus": 0,
          "attackBonusMultiplier": 0.35,
          "remainingRounds": 1,
          "consumeOnAttack": true,
          "remainingBlocks": 0
        }
      ]
    }
  ]
}
```

### 5.4. Schema `<persistentDataPath>/highscores.json`

Sử dụng **`schemaVersion: "2.0"`**, lưu `maxEntriesPerLevel` (`10`) và từ điển `levels` tách **7 mảng Top 10 độc lập cho từng màn (`level_01`..`level_07`)** (mỗi mục gồm `playerName`, `levelId`, `score`, `turnsUsed`, `survivingUnits`, `achievedAt`, `difficulty`), sắp xếp chuẩn `R11` bởi `HighScoreEntry.CompareTo`. Tự động mặc định `DifficultyLevel.Normal` nếu bản ghi cũ thiếu trường `difficulty` và tự động di trú an toàn dữ liệu `schemaVersion: "1.0"` cũ (`entries[]`).

### 5.5. Tài nguyên Đồ họa & Âm thanh (Asset + Procedural Synthesis)

- **Sprite & UI (`HexStrategy.App/View/`):** Sử dụng tài nguyên sprite/tile tùy chọn (và các tệp PNG sinh sẵn trong `Assets/Art/UI/Generated/`) kết hợp `ProceduralHexSpriteFactory` (gồm **GameLogo** phong cách chiến tranh trung cổ `ui_ironhex_game_logo.png`, **Thành trì Thủ thành** `ui_defense_keep_structure.png` & huy hiệu sẵn sàng `ReadyStar`) và `ProceduralUiSpriteFactory` (tạo tự động **14** loại sprite UI gồm khung vát cạnh 9-slice, **ChromeTab** 7 thẻ trình duyệt `ui_medieval_chrome_tab.png`, họa tiết lưới lục giác, thanh/huy hiệu `MP` trực quan trên `BattleHudPanel`, nhãn chi phí `MP` trên bản đồ và bàn tay chỉ hướng dẫn Màn 1 — có Unit Test riêng tại `ProceduralUiSpriteFactoryTests` & `Level1TutorialTests`).
- **Âm thanh (`HexStrategy.App/Audio/`):**
  - `AudioController` (`IGameObserver`) kết nối `AudioMixState` (quản lý độc lập âm lượng `BGM`/`SFX`, trạng thái `Mute` từng kênh hoặc tắt toàn bộ và giảm âm *Pause Ducking*) cùng `AudioCueResolver` (nằm trong `AudioMixState.cs`) định tuyến sự kiện chiến đấu sang đúng cue âm thanh.
  - `ProceduralAudioClipFactory` tổng hợp trực tiếp **3 nhạc nền BGM** (`Menu`, `Battle`, `Boss`) và đầy đủ **23 SFX cues** (`Move`, `MeleeAttack`, `BowAttack`, `Flank`, `Counter`, `ShieldBlock`, `SkillHeal`, `SkillAttackBuff`, `SkillWhirlwind`, `SkillPiercingThrust`, `SkillGuard`, `SkillRetreatShot`, `SkillSiegeQuake`, `SkillStoneBarrage`, `SkillFireArrowVolley`, `SkillReady`, `TurnEnd`, `UnitDefeated`, `BossPhaseShift`, `Victory`, `Defeat`, `UiClick`, `Error`) bằng PCM số học xác định (đã kiểm thử không im lặng, không clipping tại `AudioControllerTests`).

### 5.6. Bảng Phím Điều khiển trên Windows

| Thao tác / Phím | Chức năng trong `IronHex: Tactical Siege` | Ghi chú |
| :--- | :--- | :--- |
| **Chuột trái (`LMB`)** | Chọn đơn vị / Dàn quân (`SquadPrep`) / Di chuyển nhiều bước theo MP trên ô xanh / Tấn công ô đỏ / Chọn mục tiêu kỹ năng ô tím / Nhấn nút UI | Di chuột (*Hover*) vào địch hiện **Combat Preview**; di chuột vào ô đất hiện **chi phí MP đường đi / địa hình** hoặc lý do **thiếu MP / bị chặn**. |
| **Chuột phải (`RMB`)** | Hủy chọn đơn vị hiện tại hoặc thoát chế độ chọn mục tiêu kỹ năng | Không tiêu tốn lượt. |
| **`1` / `2`** | Kích hoạt Kỹ năng 1 (`HealSkill`, 1 lần/trận) / Kỹ năng 2 đặc trưng của đơn vị đang chọn | Báo rõ nếu đang hồi chiêu hoặc đã dùng hết lượt (`HealSkill`). |
| **`3` / `4`** | Kích hoạt Kỹ năng Chiến thuật AoE phe Người chơi (`3`: `StoneBarrageSkill`, `4`: `FireArrowVolleySkill`) | Dùng trực tiếp trong `PlayerPhase` khi hết hồi chiêu. |
| **`Space` hoặc `E`** | Chờ (`Wait`) — đánh dấu `HasActed = true` cho đơn vị đang chọn | Không ảnh hưởng các đơn vị khác. |
| **`Tab`** | Chuyển nhanh lựa chọn sang đơn vị đồng minh kế tiếp chưa hành động (`!HasActed`) | Thuận tiện trên bản đồ lớn (`13×10`..`15×11`). |
| **`Enter`** | Bắt đầu trận (khi ở `SquadPrep`) hoặc Kết thúc lượt người chơi (`End Turn`) | Chuyển sang `EnemyPhase`. |
| **`WASD` / Phím mũi tên** | Di chuyển camera quan sát bản đồ | Giới hạn trong khung biên bản đồ. |
| **Cuộn chuột (`Scroll`)** | Phóng to / thu nhỏ bản đồ (`Zoom`) | Hữu ích ở màn `level_05..07`. |
| **`Esc`** | Đóng modal Lưu/Nạp, hủy chế độ chọn kỹ năng; nếu không thì mở/đóng **Pause Menu** | Kích hoạt *Pause Ducking* âm lượng BGM. |
| **`F5` / `F9`** | Mở bảng **Lưu 5 ô lưu** (`save_slot_1..5.json`, đặt tên tệp) / Mở bảng **Nạp 5 ô lưu** | Chỉ lưu ở `PlayerPhase`; khi đầy 5 ô cho phép chọn 1 ô cũ để xóa vĩnh viễn và lưu mới. |
| **`H`** | Bật / tắt bảng tra cứu nhanh Luật chơi, Tam giác Vũ khí, Địa hình, MP & Phím tắt | Không làm gián đoạn trạng thái trận. |

---

## 6. Bảng Tự kiểm đối chiếu GDD với Checklist MI4090 (Nhóm 01 người)

| Mã Checklist | Yêu cầu Tiêu chí MI4090 (Nhóm 01 người) | Mức đáp ứng thực tế | Vị trí minh chứng | Trạng thái |
| :---: | :--- | :--- | :--- | :---: |
| **`1.1`** | Quy mô nội dung (`≥4` màn JSON + `≥1` Boss/chế độ) & `≥5` UC cốt lõi | **7 màn JSON** (`11×8`..`15×11`) với 3 mục tiêu (`4 Elimination`, `2 Defense`, `1 BossKill`) + **7 UC** (`UC01`–`UC07`). | Mục **3.1**, **3.2** & `Assets/StreamingAssets/levels/` | **Đạt (100%)** |
| **`1.2`** | Dữ liệu hóa JSON ngoài, Save/Load 100% trạng thái + BXH HighScore | Toàn bộ cân bằng (gồm 3 mức độ khó & Thành trì), 7 màn đọc từ `StreamingAssets`; `BattleSnapshot` lưu/nạp đủ trạng thái (kể cả `remainingMovePoints`, `difficulty`, `defenseStructure`) qua **5 ô lưu đặt tên** + `campaign_profile.json` + `highscores.json` v2.0 tách 7 màn tại `persistentDataPath`. | Mục **2.1 (`R11–R12`)**, **5.1–5.4** | **Đạt (100%)** |
| **`1.3`** | Chiều sâu nội dung & Balancing (`≥2` AI, `≥2` kỹ năng khác cơ chế, 100% khả thắng) | **3 AI** (`AggressiveAI`, `TriangleHunterAI`, `BossAI` 2 pha) điều chỉnh theo **3 mức Độ khó**, **9 kỹ năng khác cơ chế** (7 đơn vị + 2 chiến thuật AoE, highlight & chime khi hồi chiêu), hệ thống MP phân hóa (`3 MP` / `2 MP`), Thành trì Thủ thành HP/DEF + Balancing Table khớp 100% `balance.json`. | Mục **3.1**, **4.2 (Bảng 4.2.1–4.2.5)** | **Đạt (100%)** |
| **`2.3`** | Hiệu năng Turn-based & Config ngoài (0 đường dẫn tuyệt đối) | Đường dẫn tương đối chuẩn Unity Windows `.exe`; Turn Loop không nhúng luật vào `Update()`; AI tính dưới vài mili-giây. | Mục **1.2**, **2.2**, **5** | **Đạt (100%)** |
| **`3.1`** | Luật chơi định danh, Use Case & Turn Loop ánh xạ thẳng vào `Core` | 12 luật `R01`–`R12`, 7 UC, sơ đồ Turn Loop 5 giai đoạn tách tuyệt đối `Core` (`noEngineReferences: true`) khỏi `App`. | Mục **2.1**, **2.2**, **3.2** | **Đạt (100%)** |
| **`3.2`** | Mô hình Miền thực chất (`≥8` lớp Entity/VO/Enum, 0 Anemic, 0 Berserker) | 44+ lớp/VO thực chất (gồm `DefenseStructure`, `DifficultyConfig`) + **14 Enum** giàu nghĩa ($\ge 3$ giá trị), loại bỏ `Faction` khỏi định mức đếm, 0 `Berserker`, 0 tiền tệ. | Mục **4.1** | **Đạt (100%)** |
