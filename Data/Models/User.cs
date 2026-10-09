namespace SurvivalsJourneyServer.Data.Models;

/// <summary>
/// Tài khoản người chơi, không phụ thuộc cách đăng nhập. Mỗi phương thức đăng nhập có bảng riêng
/// trỏ về User (tên + mật khẩu: <see cref="LocalAccount"/>), thêm phương thức mới thì thêm bảng mới.
/// </summary>
public partial class User
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
}
