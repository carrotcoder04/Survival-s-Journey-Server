namespace SurvivalsJourneyServer.Data.Models;

/// <summary>Đăng nhập bằng tên đăng nhập + mật khẩu. Mỗi User có tối đa một LocalAccount.</summary>
public class LocalAccount
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    /// <summary>Tên đăng nhập, luôn lưu chữ thường.</summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>Xem <see cref="SurvivalsJourneyServer.Security.PasswordHasher"/>.</summary>
    public string PasswordHash { get; set; } = string.Empty;
}
