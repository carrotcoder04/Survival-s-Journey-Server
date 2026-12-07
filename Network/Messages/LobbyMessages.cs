using MemoryPack;

namespace SurvivalsJourneyServer.Network.Messages;

/// <summary>MessageTag.LobbyEnter: vào map sảnh ở vị trí này. Trả lời LobbySnapshot cùng tag.</summary>
[MemoryPackable]
public partial class LobbyEnterRequest
{
    public float X { get; set; }
    public float Y { get; set; }
}

/// <summary>Một người đang đứng ở sảnh. Thứ tự field phải khớp client.</summary>
[MemoryPackable]
public partial class LobbyPlayerInfo
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public byte Class { get; set; }
    public int Level { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public bool Moving { get; set; }
    public bool FlipX { get; set; }
}

/// <summary>Trả lời LobbyEnter: kênh sảnh được xếp vào và những người khác đang ở kênh đó.</summary>
[MemoryPackable]
public partial class LobbySnapshot
{
    public int Channel { get; set; }
    public LobbyPlayerInfo[] Players { get; set; } = [];
}

/// <summary>MessageTag.LobbyMove: vị trí mới của mình. Không trả lời.</summary>
[MemoryPackable]
public partial class LobbyMoveRequest
{
    public float X { get; set; }
    public float Y { get; set; }
    public bool Moving { get; set; }
    public bool FlipX { get; set; }
}

/// <summary>Vị trí mới của một người trong kênh.</summary>
[MemoryPackable]
public partial class LobbyPlayerMove
{
    public int Id { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public bool Moving { get; set; }
    public bool FlipX { get; set; }
}

/// <summary>
/// MessageTag.LobbyUpdate (backend đẩy xuống mỗi nhịp): ai rời kênh, ai mới vào, ai vừa đi.
/// Client xử lý theo thứ tự Left, Joined, Moved và bỏ qua chính mình.
/// </summary>
[MemoryPackable]
public partial class LobbyUpdate
{
    public int[] Left { get; set; } = [];
    public LobbyPlayerInfo[] Joined { get; set; } = [];
    public LobbyPlayerMove[] Moved { get; set; } = [];
}
