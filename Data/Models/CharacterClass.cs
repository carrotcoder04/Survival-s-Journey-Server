namespace SurvivalsJourneyServer.Data.Models;

/// <summary>
/// Hệ nhân vật, chọn khi tạo nhân vật và không đổi được. Chỉ số khởi đầu của từng hệ ở CharacterFactory.
/// Phải giữ đúng thứ tự với Data.Models.CharacterClass bên client; thêm hệ mới thì thêm vào cuối.
/// </summary>
public enum CharacterClass : byte
{
    /// <summary>Pháp sư.</summary>
    Mage,

    /// <summary>Xạ thủ.</summary>
    Marksman,

    /// <summary>Đấu sĩ.</summary>
    Fighter,

    /// <summary>Đỡ đòn.</summary>
    Tank,
}
