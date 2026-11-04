using MemoryPack;
using SurvivalsJourneyServer.Game.Stats;

namespace SurvivalsJourneyServer.Network.Messages;

/// <summary>Dedicated Server đăng nhập (MessageTag.ServerLogin), thay cho đăng nhập tài khoản.</summary>
[MemoryPackable]
public partial class ServerLoginRequest
{
    public string Secret { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}

[MemoryPackable]
public partial class ServerLoginResult : Result
{
    public string ServerId { get; set; } = string.Empty;
}

/// <summary>Backend giao một phòng cho Dedicated Server đang rảnh (MessageTag.AssignMatch).</summary>
[MemoryPackable]
public partial class AssignMatchMessage
{
    public string MatchId { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;

    /// <summary>Key ký vé vào phòng, chỉ dùng cho trận này.</summary>
    public string TicketSecret { get; set; } = string.Empty;
    public int MaxPlayers { get; set; }
    public int MinPlayers { get; set; }
    public int TicketLifetimeSeconds { get; set; }
    public int EmptyRoomTimeoutSeconds { get; set; }
}

/// <summary>Dedicated Server báo đã mở (hoặc không mở được) session Fusion (MessageTag.MatchReady).</summary>
[MemoryPackable]
public partial class MatchReadyMessage
{
    public string MatchId { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string Error { get; set; } = string.Empty;
}

/// <summary>Danh sách nhân vật đang ở trong phòng, gửi mỗi khi có người vào/ra (MessageTag.MatchPlayers).</summary>
[MemoryPackable]
public partial class MatchPlayersMessage
{
    public string MatchId { get; set; } = string.Empty;
    public int LeaderId { get; set; }
    public int[] CharacterIds { get; set; } = [];
}

/// <summary>Dùng cho MessageTag.MatchStarted và MessageTag.MatchClosed.</summary>
[MemoryPackable]
public partial class MatchEventMessage
{
    public string MatchId { get; set; } = string.Empty;
}

/// <summary>Dedicated Server hỏi chỉ số chiến đấu của nhân vật đang ở trong phòng (MessageTag.GetCombatSnapshot).</summary>
[MemoryPackable]
public partial class CombatSnapshotRequest
{
    public string MatchId { get; set; } = string.Empty;
    public int CharacterId { get; set; }
}

/// <summary>
/// Trả lời MessageTag.GetCombatSnapshot. Success = false (Snapshot null) khi phòng không khớp, nhân vật không
/// thuộc phòng hoặc không tìm thấy; Dedicated Server khi đó dùng chỉ số mặc định.
/// </summary>
[MemoryPackable]
public partial class CombatSnapshotResult : Result
{
    public string MatchId { get; set; } = string.Empty;
    public int CharacterId { get; set; }
    public CharacterCombatSnapshot? Snapshot { get; set; }
}

/// <summary>Một loại item thưởng: TemplateId là Id của item (ItemTemplate).</summary>
[MemoryPackable]
public partial class MatchRewardItem
{
    public ushort TemplateId { get; set; }
    public int Quantity { get; set; }
}

/// <summary>Phần thưởng một nhân vật kiếm được trong trận.</summary>
[MemoryPackable]
public partial class MatchPlayerReward
{
    public int CharacterId { get; set; }
    public long Gold { get; set; }
    public MatchRewardItem[] Items { get; set; } = [];

    /// <summary>Vật phẩm tiêu hao đã dùng trong trận (bình máu, mana), trừ khỏi túi.</summary>
    public MatchRewardItem[] Consumed { get; set; } = [];
}

/// <summary>
/// Dedicated Server báo kết quả cuối trận (MessageTag.MatchResult), thắng hay thua đều gửi.
/// Backend chỉ nhận một lần cho mỗi phòng và chỉ cho nhân vật đã chơi trong phòng.
/// </summary>
[MemoryPackable]
public partial class MatchResultMessage
{
    public string MatchId { get; set; } = string.Empty;
    public bool Victory { get; set; }
    public int WavesCleared { get; set; }
    public int TeamLevel { get; set; }
    public MatchPlayerReward[] Players { get; set; } = [];
}
