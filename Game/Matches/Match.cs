using SurvivalsJourneyServer.Data.Models;
using SurvivalsJourneyServer.Network.Session;

namespace SurvivalsJourneyServer.Game.Matches;

public enum MatchStatus
{
    /// <summary>Đã giao cho Dedicated Server, chờ server mở session Fusion.</summary>
    Allocating,

    /// <summary>Đang ở sảnh chờ, còn nhận người.</summary>
    Open,

    /// <summary>Chủ phòng đã Start, không nhận thêm người.</summary>
    Playing,

    Closed,
}

/// <summary>Một Dedicated Server (Unity Editor hoặc bản build) đã đăng nhập. Mỗi server chạy tối đa một phòng.</summary>
public sealed class GameServer(string id, string name, Client client)
{
    public string Id { get; } = id;
    public string Name { get; } = name;
    public Client Client { get; } = client;

    /// <summary>Phòng server đang chạy; null là đang rảnh. Chỉ đổi trong lock của MatchService.</summary>
    public Match? Match { get; set; }
}

/// <summary>Một người đã được cấp vé vào phòng.</summary>
public sealed class MatchPlayer(int characterId, string name, CharacterClass characterClass)
{
    public int CharacterId { get; } = characterId;
    public string Name { get; } = name;
    public CharacterClass Class { get; } = characterClass;

    /// <summary>Dedicated Server đã báo người này đang ở trong phòng.</summary>
    public bool Connected { get; set; }

    /// <summary>Chưa vào phòng thì chỉ giữ chỗ đến lúc này (Environment.TickCount64).</summary>
    public long ReservedUntil { get; set; }

    public bool IsActive(long now) => Connected || ReservedUntil > now;
}

/// <summary>Một phòng chơi. Chỉ đọc/ghi trong lock của MatchService.</summary>
public sealed class Match(string id, string code, string ticketSecret, GameServer server)
{
    public string Id { get; } = id;

    /// <summary>Mã 6 chữ số, cũng là tên session Fusion.</summary>
    public string Code { get; } = code;
    public string TicketSecret { get; } = ticketSecret;
    public GameServer Server { get; } = server;
    public MatchStatus Status { get; set; } = MatchStatus.Allocating;
    public int LeaderId { get; set; }
    public Dictionary<int, MatchPlayer> Players { get; } = new();

    /// <summary>Nhân vật đã ở trong phòng lúc trận đang chơi; vẫn giữ khi họ rời phòng, để nhận thưởng cuối trận.</summary>
    public HashSet<int> Participants { get; } = new();

    /// <summary>Đã nhận báo cáo phần thưởng cuối trận (mỗi phòng chỉ một lần).</summary>
    public bool Rewarded { get; set; }

    /// <summary>true khi server mở xong session, false khi thất bại hoặc phòng bị đóng.</summary>
    public TaskCompletionSource<bool> Ready { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public int CountActive(long now) => Players.Values.Count(p => p.IsActive(now));
}
