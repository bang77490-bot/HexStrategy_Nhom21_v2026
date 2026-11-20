# GEMINI.md — Bộ Quy Tắc Bắt Buộc Dự Án HexStrategy (MI4090 - HUST)

> **Tài liệu này là quy tắc bắt buộc cho mọi phiên làm việc trong dự án `HexStrategy_Nhom21_v2026`.** Mọi thiết kế, mã nguồn, dữ liệu và kiểm thử đều phải tuân thủ nghiêm ngặt các nguyên tắc dưới đây.

---

## 1. Bối Cảnh & Phạm Vi Trò Chơi

- **Học phần:** Bài tập lớn Lập trình hướng đối tượng (MI4090 - HUST), nhóm 01 người.
- **Thể loại & Nền tảng:** Game Chiến thuật theo lượt trên bản đồ lục giác 2D (*Hex-grid Turn-based Tactical Strategy*), phát triển bằng **C# + Unity**, đóng gói chạy độc lập trên **Windows (`.exe`)**.
- **Chủ đề & Luật cốt lõi:**
  - **Tam giác Vũ khí Trung cổ:** `Sword > Axe > Lance > Sword`.
  - **Cung thủ (Archer):** Tấn công tầm xa, **không bị đơn vị cận chiến phản công** khi đánh từ khoảng cách tầm xa.
  - **Hiệp sĩ Khiên (Shield Knight):** Phòng thủ cao, giữ tuyến trước.
  - **KHÔNG có** class Cuồng Chiến Sĩ (Berserker).
  - **Đội hình trước trận:** Giới hạn slot chọn quân trước trận (**không có** hệ thống tiền tệ, mua quân hay mua bán vật phẩm).
  - **Chiến dịch 7 màn chơi:** Kết hợp các mục tiêu **Diệt địch**, **Thủ thành**, và **Công thành / Boss**.

---

## 2. Kiến Trúc Tối Thiểu 3 Tầng (Core / Data / App)

Dự án tách biệt nghiêm ngặt thành 3 tầng thông qua Unity Assembly Definitions (`.asmdef`):

1. **`Assets/Scripts/Core/` (`HexStrategy.Core`, `noEngineReferences: true`):**
   - Thuần C# 100%, hoàn toàn độc lập với Unity Engine.
   - **CẤM TUYỆT ĐỐI** `using UnityEngine`, `using UnityEditor`, hoặc bất kỳ API nào của Unity.
   - **CẤM TUYỆT ĐỐI** phụ thuộc trực tiếp vào hệ thống tệp (`System.IO`), bộ giải mã JSON, hoặc hệ thống Audio trong Core.
   - Chứa toàn bộ thực thể miền (`Entities`), luật chơi & tính toán chiến thuật (`Rules`), AI (`AI`), mẫu thiết kế (`Patterns`), hợp đồng giao tiếp (`Interfaces`), và ngoại lệ nghiệp vụ (`Exceptions`).
2. **`Assets/Scripts/Data/` (`HexStrategy.Data`, tham chiếu `HexStrategy.Core`):**
   - Chịu trách nhiệm đọc/ghi dữ liệu cấu hình cân bằng, dữ liệu màn chơi (JSON), và lưu/nạp tiến độ / điểm cao (`Save` / `HighScore`).
   - Triển khai các interface lưu trữ/tải dữ liệu mà `Core` định nghĩa (ví dụ: `ISaveStorage`).
   - Xác thực tính hợp lệ của dữ liệu đầu vào và ném CustomException phù hợp khi dữ liệu lỗi/hỏng.
3. **`Assets/Scripts/App/` (`HexStrategy.App`, tham chiếu `HexStrategy.Core`, `HexStrategy.Data`):**
   - Tầng trình diễn Unity (`MonoBehaviour`), chỉ đóng vai trò **Adapter mỏng**: hiển thị bản đồ/đơn vị/UI (`View`), nhận thao tác chuột/bàn phím (`Input`), phát âm thanh (`Audio`), và lắp ráp hệ thống (`Bootstrap`).
   - **CẤM TUYỆT ĐỐI** nhúng luật chơi, công thức tính sát thương, tính tầm di chuyển, hay kiểm tra điều kiện thắng/thua trong `Update()` hoặc bất kỳ `MonoBehaviour` nào.

### Nguyên tắc giao tiếp & Dependency Injection
- Mọi giao tiếp giữa `Core` với `App` và `Data` phải thông qua Interface:
  - `IInputProvider`
  - `ISaveStorage`
  - `IGameObserver`
  - `IRandomProvider`
  *(và các interface chuyên biệt khác khi được thiết kế trong từng bước).*
- Mọi phụ thuộc phải được tiêm qua **Constructor Injection** tại **Composition Root** (trong `Assets/Scripts/App/Bootstrap/`).
- **CẤM** sử dụng **Singleton toàn cục** (`Instance`, `static` mutable state) cho Core Logic.

---

## 3. Chuẩn OOP, SOLID & Quy Ước Mã Nguồn C#

### Quy ước đặt tên (C# Naming Conventions)
- **Class / Struct / Enum / Interface / Method / Property:** `PascalCase`.
- **Private field:** `_camelCase` (có dấu gạch dưới ở đầu).
- **Interface:** Tiền tố `I` (ví dụ: `IInputProvider`, `IGameObserver`).
- **Event / Sự kiện:** Tiền tố `On...` (ví dụ: `OnUnitDamaged`, `OnTurnEnded`).

### Đóng gói & Bất biến miền (Encapsulation & Domain Invariants)
- Mọi trường dữ liệu phải là `private` (hoặc `[SerializeField] private` trong `MonoBehaviour` ở tầng `App`).
- Luôn kiểm soát và bảo vệ bất biến miền ngay trong constructor và method thay đổi trạng thái:
  - `0 <= CurrentHp <= MaxHp`
  - `MovePoints >= 0`
  - `Cooldown >= 0`
- Không bao giờ để lộ collection có thể chỉnh sửa từ bên ngoài; mọi danh sách nội bộ chỉ được trả về dưới dạng `IReadOnlyList<T>` (hoặc `IReadOnlyCollection<T>` / `IReadOnlyDictionary<TKey, TValue>`).

### Thiết kế hướng đối tượng chuẩn mực (SOLID)
- **CẤM Anemic Domain Model:** Thực thể miền không chỉ là túi chứa dữ liệu với getter/setter; hành vi nghiệp vụ gắn với dữ liệu phải nằm trên chính thực thể hoặc dịch vụ miền phù hợp.
- **CẤM `is` / `as` + downcast để thay thế đa hình:** Phải dùng đa hình thực thụ (`abstract` / `virtual` / Interface / Strategy / Double Dispatch).
- **CẤM `override` rỗng** (không ném `NotSupportedException` hay bỏ trống làm hỏng hợp đồng lớp cha — tuân thủ Liskov Substitution Principle).

---

## 4. Độ Tin Cậy, Xử Lý Lỗi & Đóng Gói Windows (`.exe`)

- **CẤM `catch {}` rỗng** hoặc nuốt ngoại lệ không rõ lý do.
- Sử dụng cây ngoại lệ riêng đặt tại `Assets/Scripts/Core/Exceptions/`:
  - `GameException` (lớp gốc)
  - `InvalidMoveException`
  - `InvalidLevelDataException`
  - `SaveCorruptedException`
- **CẤM hard-code đường dẫn tuyệt đối** (như `C:\...`, `D:\...`).
- **CẤM hard-code chỉ số cân bằng đơn vị, địa hình hoặc bố cục màn chơi** trong mã nguồn C#; tất cả phải nạp từ dữ liệu cấu hình/màn chơi.
- **Quy ước đường dẫn tương thích Windows Standalone Build:**
  - Tệp dữ liệu **chỉ đọc** (config cân bằng, 7 màn chơi): đặt trong `Assets/StreamingAssets/` (`config/`, `levels/`) và truy cập qua `Application.streamingAssetsPath` ở tầng `Data`/`App`.
  - Tệp **ghi được** (Save, HighScore): lưu và đọc tại `Application.persistentDataPath`.

---

## 5. Quy Tắc Kiểm Thử Đơn Vị & Tích Hợp (NUnit EditMode)

- Toàn bộ kiểm thử đặt trong `Assets/Tests/EditMode/` (`Fakes/`, `UnitTests/`, `IntegrationTests/`), sử dụng **NUnit** chạy trên Unity EditMode Test Runner.
- Mọi ca kiểm thử bắt buộc viết theo cấu trúc **AAA** (`// Arrange`, `// Act`, `// Assert`).
- Giá trị `expected` phải được **tính tay độc lập** theo đặc tả nghiệp vụ; **CẤM Tautology Test** (tái sử dụng lại chính công thức/hàm của mã sản phẩm để tính `expected`).
- **CẤM test getter/setter rỗng** không xác minh bất biến hay hành vi nghiệp vụ.
- Sử dụng các bản giả lập xác định trong `Fakes/` (ví dụ: `FakeRandomProvider`, `FakeSaveStorage`, `FakeGameObserver`) để kiểm thử hoàn toàn tái lập được (deterministic).

---

## 6. Kỷ Luật Làm Việc Theo Từng Bước

- **Chỉ thực hiện đúng phạm vi của từng prompt/phiên làm việc.** Không tự ý cài đặt trước tính năng của các bước sau.
- **KHÔNG sinh Dead Code:** Không tạo lớp, phương thức, biến, trường, hoặc tệp mã nguồn thừa không được sử dụng trong phạm vi hiện tại.
- Mọi thay đổi phải giữ dự án biên dịch sạch, không vi phạm ranh giới phụ thuộc giữa các assembly (`Core` ← `Data` ← `App`).
