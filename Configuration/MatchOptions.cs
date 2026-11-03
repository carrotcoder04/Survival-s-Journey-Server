namespace SurvivalsJourneyServer.Configuration;

/// <summary>Cấu hình section "Match": phòng chơi và Dedicated Server (Photon Fusion).</summary>
public sealed class MatchOptions
{
    public const string SectionName = "Match";

    /// <summary>Secret chung để Dedicated Server đăng nhập. Để trống thì không server nào đăng nhập được.</summary>
    public string ServerSecret { get; set; } = string.Empty;

    public string PhotonRegion { get; set; } = "asia";

    public int MaxPlayers { get; set; } = 4;

    /// <summary>Số người tối thiểu để chủ phòng bấm Start. Đặt 1 khi test một mình.</summary>
    public int MinPlayersToStart { get; set; } = 2;

    /// <summary>Vé vào phòng hết hạn sau chừng này giây. Chỗ giữ cho người chưa vào phòng cũng hết hạn theo.</summary>
    public int TicketLifetimeSeconds { get; set; } = 60;

    /// <summary>Chờ Dedicated Server mở phòng Fusion tối đa chừng này giây.</summary>
    public int AllocateTimeoutSeconds { get; set; } = 20;

    /// <summary>Phòng không còn ai quá chừng này giây thì Dedicated Server tự đóng.</summary>
    public int EmptyRoomTimeoutSeconds { get; set; } = 120;

    /// <summary>Vàng tối đa một nhân vật nhận được sau một trận; báo cáo vượt mức thì bị cắt bớt.</summary>
    public long MaxRewardGold { get; set; } = 1_000_000;

    /// <summary>Tổng số item tối đa một nhân vật nhận được sau một trận.</summary>
    public int MaxRewardItems { get; set; } = 500;
}
