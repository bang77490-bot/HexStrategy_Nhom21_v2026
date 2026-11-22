using System;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Exceptions;

namespace HexStrategy.App.Bootstrap
{
    /// <summary>
    /// Translates domain CustomExceptions into polite, localized Vietnamese messages for UI display.
    /// Technical details and file paths remain exclusively in Debug logs — never exposed to players.
    /// </summary>
    public static class UserFacingErrorFormatter
    {
        public static string FormatStartupConfigError(InvalidLevelDataException exception)
        {
            return "Không thể nạp dữ liệu cấu hình hoặc màn chơi (config/balance.json, levels/*.json).\n" +
                   "Vui lòng kiểm tra lại tệp dữ liệu rồi nhấn THỬ NẠP LẠI hoặc THOÁT GAME.";
        }

        public static string FormatStartupStorageError(SaveCorruptedException exception)
        {
            return "Không thể khởi tạo thư mục lưu trữ dữ liệu trò chơi.\n" +
                   "Vui lòng kiểm tra quyền ghi tệp rồi nhấn THỬ NẠP LẠI hoặc THOÁT GAME.";
        }

        public static string FormatLevelLoadError(string levelId)
        {
            return "Không thể mở dữ liệu màn chơi đã chọn do tệp màn chơi bị thiếu hoặc không hợp lệ.";
        }

        public static string FormatSaveError(GameException exception)
        {
            if (exception is InvalidMoveException)
            {
                return "Chỉ có thể lưu trận đấu trong lượt của Người chơi.";
            }

            return "Không thể lưu trạng thái trận đấu. Vui lòng kiểm tra quyền ghi tệp và thử lại.";
        }

        public static string FormatLoadError(GameException exception)
        {
            if (exception is InvalidLevelDataException)
            {
                return "Không thể nạp màn chơi tương ứng với tệp lưu đã chọn do dữ liệu màn không hợp lệ.";
            }

            return "Tệp lưu bị hỏng hoặc thiếu dữ liệu. Vui lòng chọn ô lưu khác hoặc bắt đầu màn chơi mới.";
        }

        public static string FormatDeleteSaveError(SaveCorruptedException exception)
        {
            return "Không thể xóa tệp lưu đã chọn. Vui lòng kiểm tra quyền truy cập tệp và thử lại.";
        }

        public static string FormatRestartError(GameException exception)
        {
            return "Không thể khởi động lại màn chơi lúc này. Vui lòng quay lại Menu chính và thử lại.";
        }

        public static string FormatHighScoreResetError(SaveCorruptedException exception)
        {
            return "Không thể đặt lại Bảng Xếp hạng do lỗi ghi tệp lưu trữ.";
        }

        public static string FormatSquadSetupError(GameException exception)
        {
            if (exception is InvalidLevelDataException)
            {
                return "Dữ liệu màn chơi không hợp lệ, không thể bắt đầu trận đấu.";
            }

            string raw = exception?.Message ?? string.Empty;
            if (raw.IndexOf("locked", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Màn chơi này đang bị khóa! Hãy chiến thắng màn trước đó để mở khóa.";
            }

            if (raw.IndexOf("deployment", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Đội hình xuất quân phải nằm hoàn toàn trong 2 hàng đầu của bản đồ.";
            }

            if (raw.IndexOf("Obstacle", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Không thể đặt quân lên ô Vật cản (Đá).";
            }

            if (raw.IndexOf("slot", StringComparison.OrdinalIgnoreCase) >= 0 ||
                raw.IndexOf("at least", StringComparison.OrdinalIgnoreCase) >= 0 ||
                raw.IndexOf("exceed", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Số lượng quân trong đội hình chưa hợp lệ so với giới hạn slot của màn chơi.";
            }

            return "Đội hình xuất quân chưa hợp lệ. Vui lòng kiểm tra lại vị trí và số lượng quân.";
        }

        public static string FormatMoveBlockedReason(MovePreview preview)
        {
            string terrainVi = FormatTerrainName(preview.TerrainType);
            switch (preview.BlockReason)
            {
                case MoveBlockReason.OutOfMovePoints:
                    return $"Đơn vị đã hết điểm di chuyển trong lượt này (0/{preview.MaxMovePoints} MP) — hãy Tấn công, Dùng kỹ năng hoặc Chờ lượt.";

                case MoveBlockReason.InsufficientMovePoints:
                    return $"Không đủ MP để tới ô {terrainVi} (cần {preview.PathMoveCost} MP, hiện còn {preview.RemainingMovePointsBefore}/{preview.MaxMovePoints} MP).";

                case MoveBlockReason.ImpassableTerrain:
                    return "Không thể di chuyển vào ô Đá (Obstacle) — chướng ngại vật chắn lối.";

                case MoveBlockReason.PathBlocked:
                    return $"Lối đi tới ô {terrainVi} đang bị chặn kín bởi vật cản hoặc đơn vị khác.";

                case MoveBlockReason.OccupiedTile:
                    return "Ô đích đang có đơn vị khác đứng — không thể di chuyển đè lên.";

                case MoveBlockReason.AlreadyActed:
                    return "Đơn vị này đã hoàn thành hành động trong lượt hiện tại.";

                case MoveBlockReason.OutOfBounds:
                    return "Ô mục tiêu nằm ngoài phạm vi bản đồ.";

                default:
                    return "Ô đích không thể di chuyển tới ở trạng thái hiện tại.";
            }
        }

        public static string FormatInvalidMoveError(InvalidMoveException exception)
        {
            string raw = exception?.Message ?? string.Empty;

            if (raw.IndexOf("deployment", StringComparison.OrdinalIgnoreCase) >= 0 ||
                raw.IndexOf("SquadPrep", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Chỉ được sắp xếp quân trong 2 hàng đầu (ô sáng xanh ngọc) ở pha chuẩn bị.";
            }

            if (raw.IndexOf("outside grid bounds", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Ô mục tiêu nằm ngoài phạm vi bản đồ.";
            }

            if (raw.IndexOf("0 MovePoints remaining", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Đơn vị đã hết điểm di chuyển (0 MP) trong lượt này — hãy Tấn công, Dùng kỹ năng hoặc Chờ lượt.";
            }

            if (raw.IndexOf("Insufficient MovePoints", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Không đủ điểm di chuyển (MP) để đi tới ô đích hoặc vượt qua địa hình tốn MP này.";
            }

            if (raw.IndexOf("impassable", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Không thể di chuyển vào ô Đá (Obstacle) — chướng ngại vật chắn lối.";
            }

            if (raw.IndexOf("unreachable", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Ô đích không thể di chuyển tới (bị chặn hoặc không đủ MP).";
            }

            if (raw.IndexOf("outside attack range", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Mục tiêu nằm ngoài tầm tấn công của đơn vị đang chọn.";
            }

            if (raw.IndexOf("cooldown", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Kỹ năng này đang trong thời gian hồi chiêu.";
            }

            if (raw.IndexOf("exhausted", StringComparison.OrdinalIgnoreCase) >= 0 ||
                raw.IndexOf("maximum uses", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Kỹ năng này đã hết lượt sử dụng trong trận đấu.";
            }

            if (raw.IndexOf("already acted", StringComparison.OrdinalIgnoreCase) >= 0 ||
                raw.IndexOf("already moved", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Đơn vị này đã hoàn thành hành động trong lượt hiện tại.";
            }

            if (raw.IndexOf("PlayerPhase", StringComparison.OrdinalIgnoreCase) >= 0 ||
                raw.IndexOf("forbidden during phase", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Thao tác chỉ được phép thực hiện trong lượt của Người chơi.";
            }

            return "Thao tác chiến thuật không hợp lệ ở vị trí hoặc trạng thái hiện tại.";
        }

        private static string FormatTerrainName(TerrainType terrain)
        {
            switch (terrain)
            {
                case TerrainType.Plain: return "Đồng bằng";
                case TerrainType.Forest: return "Rừng";
                case TerrainType.Hill: return "Đồi";
                case TerrainType.Obstacle: return "Đá (Obstacle)";
                default: return terrain.ToString();
            }
        }

        public static string FormatGeneralDomainError(GameException exception)
        {
            if (exception is InvalidMoveException moveEx)
            {
                return FormatInvalidMoveError(moveEx);
            }

            if (exception is SaveCorruptedException)
            {
                return "Dữ liệu lưu trữ không hợp lệ hoặc bị hỏng.";
            }

            if (exception is InvalidLevelDataException)
            {
                return "Dữ liệu cấu hình màn chơi không hợp lệ.";
            }

            return "Không thể thực hiện thao tác do trạng thái trận đấu không hợp lệ.";
        }
    }
}
