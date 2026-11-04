namespace SurvivalsJourneyServer.Configuration;

/// <summary>Cấu hình section "Social": bạn bè và bảng xếp hạng.</summary>
public sealed class SocialOptions
{
    public const string SectionName = "Social";

    /// <summary>Số bạn tối đa của một nhân vật (tính cả lời mời đã gửi đang chờ).</summary>
    public int MaxFriends { get; set; } = 50;

    /// <summary>Số kết quả tối đa khi tìm nhân vật theo tên.</summary>
    public int SearchLimit { get; set; } = 20;

    /// <summary>Số dòng đầu của bảng xếp hạng gửi cho client.</summary>
    public int LeaderboardSize { get; set; } = 50;
}
