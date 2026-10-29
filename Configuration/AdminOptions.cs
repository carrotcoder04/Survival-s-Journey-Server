namespace SurvivalsJourneyServer.Configuration;

/// <summary>
/// Cấu hình section "Admin": tài khoản được dùng lệnh cheat (thêm item, vàng, kim cương).
/// Đọc lại mỗi lần kiểm tra nên sửa file cấu hình là có hiệu lực ngay.
/// </summary>
public sealed class AdminOptions
{
    public const string SectionName = "Admin";

    /// <summary>Id tài khoản (bảng User) là admin.</summary>
    public List<int> UserIds { get; set; } = [];

    /// <summary>Mọi tài khoản đều là admin. Chỉ bật khi chạy thử, không bao giờ bật ở Production.</summary>
    public bool AllowAll { get; set; }

    /// <summary>Số lượng tối đa của một lần thêm item.</summary>
    public int MaxItemQuantity { get; set; } = 999;

    /// <summary>Số vàng/kim cương tối đa của một lần cộng hoặc trừ.</summary>
    public long MaxCurrencyAmount { get; set; } = 100_000_000;

    public bool IsAdmin(int? userId) => userId is { } id && (AllowAll || UserIds.Contains(id));
}
