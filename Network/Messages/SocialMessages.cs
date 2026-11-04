using MemoryPack;
using SurvivalsJourneyServer.Data.Models;

namespace SurvivalsJourneyServer.Network.Messages;

/// <summary>Một nhân vật trong danh sách bạn bè / lời mời / kết quả tìm kiếm.</summary>
[MemoryPackable]
public partial class FriendInfo
{
    public int CharacterId { get; set; }
    public string Name { get; set; } = string.Empty;
    public CharacterClass Class { get; set; }
    public int Level { get; set; }
    public bool Online { get; set; }

    /// <summary>Mã phòng đang chờ (còn nhận người) mà bạn này đang ở; rỗng nếu không có. Chỉ có với bạn đã kết bạn.</summary>
    public string RoomCode { get; set; } = string.Empty;
}

/// <summary>Trả lời MessageTag.GetFriends: bạn bè, lời mời nhận được và lời mời đã gửi.</summary>
[MemoryPackable]
public partial class FriendListResult
{
    public FriendInfo[] Friends { get; set; } = [];
    public FriendInfo[] Incoming { get; set; } = [];
    public FriendInfo[] Outgoing { get; set; } = [];
}

/// <summary>MessageTag.SearchCharacters: tìm nhân vật theo tên (chứa chuỗi này).</summary>
[MemoryPackable]
public partial class SearchCharactersRequest
{
    public string Name { get; set; } = string.Empty;
}

[MemoryPackable]
public partial class SearchCharactersResult
{
    public FriendInfo[] Results { get; set; } = [];
}

/// <summary>Request của SendFriendRequest / AcceptFriend / DeclineFriend / RemoveFriend: nhân vật kia.</summary>
[MemoryPackable]
public partial class FriendActionRequest
{
    public int CharacterId { get; set; }
}

/// <summary>Trả lời các thao tác bạn bè; thành công thì kèm danh sách mới.</summary>
[MemoryPackable]
public partial class FriendActionResult : Result
{
    public FriendListResult List { get; set; } = new();
}

/// <summary>Một dòng bảng xếp hạng (cấp, rồi exp).</summary>
[MemoryPackable]
public partial class LeaderboardEntry
{
    public int Rank { get; set; }
    public int CharacterId { get; set; }
    public string Name { get; set; } = string.Empty;
    public CharacterClass Class { get; set; }
    public int Level { get; set; }
    public long Exp { get; set; }
}

/// <summary>MessageTag.GetLeaderboard. FriendsOnly = chỉ xếp hạng mình và bạn bè.</summary>
[MemoryPackable]
public partial class LeaderboardRequest
{
    public bool FriendsOnly { get; set; }
}

[MemoryPackable]
public partial class LeaderboardResult
{
    public bool FriendsOnly { get; set; }
    public LeaderboardEntry[] Entries { get; set; } = [];

    /// <summary>Dòng của chính người hỏi (kể cả khi ngoài top).</summary>
    public LeaderboardEntry Me { get; set; } = new();
}

/// <summary>Backend báo người chơi được bạn mời vào phòng chờ (MessageTag.RoomInvite).</summary>
[MemoryPackable]
public partial class RoomInviteMessage
{
    public int FromId { get; set; }
    public string FromName { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
}
