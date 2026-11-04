using MemoryPack;

namespace SurvivalsJourneyServer.Network.Messages;

/// <summary>Một phòng đang mở trong danh sách (MessageTag.ListRooms).</summary>
[MemoryPackable]
public partial class RoomInfo
{
    public string Code { get; set; } = string.Empty;
    public string LeaderName { get; set; } = string.Empty;
    public int Players { get; set; }
    public int MaxPlayers { get; set; }
}

[MemoryPackable]
public partial class RoomListResult
{
    public RoomInfo[] Rooms { get; set; } = [];
}

/// <summary>Vào phòng bằng mã (MessageTag.JoinRoom).</summary>
[MemoryPackable]
public partial class JoinRoomRequest
{
    public string Code { get; set; } = string.Empty;
}

/// <summary>
/// Trả lời CreateRoom / JoinRoom / QuickMatch: mã phòng, region Photon và vé vào phòng.
/// Client dùng vé làm connection token khi vào session Fusion có tên là <see cref="Code"/>.
/// </summary>
[MemoryPackable]
public partial class RoomTicketResult : Result
{
    public string Code { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public string Ticket { get; set; } = string.Empty;
}

/// <summary>
/// Backend gửi xuống người chơi (MessageTag.MatchReward) sau khi cộng phần thưởng cuối trận.
/// Items/Gold/Gem như InventoryResult (item mới hoặc đã gộp, tiền hiện tại); Rewards là những gì đã nhận,
/// Lost là item không nhận được vì túi đầy.
/// </summary>
[MemoryPackable]
public partial class MatchRewardResult : InventoryResult
{
    public string MatchId { get; set; } = string.Empty;
    public bool Victory { get; set; }
    public long RewardGold { get; set; }

    /// <summary>Exp nhận được trong trận; Level và Exp là cấp và exp hiện tại của nhân vật sau khi cộng.</summary>
    public long ExpGained { get; set; }
    public int Level { get; set; }
    public long Exp { get; set; }
    public MatchRewardItem[] Rewards { get; set; } = [];
    public MatchRewardItem[] Lost { get; set; } = [];
}
