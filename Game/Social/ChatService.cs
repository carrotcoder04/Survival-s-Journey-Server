using System.Text;
using SurvivalsJourneyServer.Data.Models;
using SurvivalsJourneyServer.Exceptions;
using SurvivalsJourneyServer.Game.Matches;
using SurvivalsJourneyServer.Localizations;
using SurvivalsJourneyServer.Network.Messages;
using Serilog;

namespace SurvivalsJourneyServer.Game.Social;

/// <summary>
/// Chat ngoài trận: kênh chung cho mọi người đang online, kênh phòng cho những người cùng phòng (phòng chờ hoặc trận)
/// và tin riêng giữa hai người bạn đang online.
/// Chỉ giữ trong RAM một ít tin gần đây để người mới vào sảnh thấy lại (không lưu DB).
/// Tin được làm sạch (một dòng, bỏ ký tự điều khiển và dấu &lt; &gt;, tối đa <see cref="MaxLength"/> ký tự)
/// và giới hạn tốc độ gửi theo nhân vật. Service không gửi gì qua mạng: GameState gửi tin cho người nhận.
/// </summary>
public sealed class ChatService(FriendService friends, MatchService matches)
{
    public const int MaxLength = 120;
    private const int WorldHistory = 40;
    private const int PrivateHistory = 300;
    private const int RoomHistory = 30;
    private const int SendsPerWindow = 5;
    private static readonly TimeSpan Window = TimeSpan.FromSeconds(10);

    private readonly Lock sync = new();
    private readonly LinkedList<ChatMessage> world = new();
    private readonly LinkedList<ChatMessage> privates = new();
    // Mã phòng -> tin gần đây của phòng đó (bỏ khi phòng không còn ai hỏi tới, xem PruneRooms).
    private readonly Dictionary<string, LinkedList<ChatMessage>> rooms = new();
    private readonly Dictionary<int, Queue<DateTime>> sends = new();
    private long nextId;

    /// <summary>Tin kênh chung từ <paramref name="from"/>; ném InvalidException khi rỗng hoặc gửi quá nhanh.</summary>
    public ChatMessage SendWorld(Character from, string? text)
    {
        var clean = Clean(text);
        lock (sync)
        {
            Check(from.Id, clean);
            var message = Create(ChatChannel.World, from, 0, string.Empty, clean);
            Append(world, message, WorldHistory);
            return message;
        }
    }

    /// <summary>
    /// Tin kênh phòng: gửi vào phòng <paramref name="from"/> đang ở. Trả về tin và những người trong phòng (người nhận).
    /// </summary>
    public (ChatMessage Message, int[] Members) SendRoom(Character from, string? text)
    {
        var clean = Clean(text);
        if (!matches.TryGetRoomMembers(from.Id, out var code, out var members))
        {
            throw new InvalidException(TextKeys.ChatNoRoom);
        }

        lock (sync)
        {
            Check(from.Id, clean);
            var message = Create(ChatChannel.Room, from, 0, code, clean);
            if (!rooms.TryGetValue(code, out var list))
            {
                rooms[code] = list = new LinkedList<ChatMessage>();
            }

            Append(list, message, RoomHistory);
            PruneRooms();
            return (message, members);
        }
    }

    /// <summary>
    /// Tin riêng tới bạn <paramref name="toId"/>: hai người phải là bạn và người nhận đang online.
    /// </summary>
    public async Task<ChatMessage> SendPrivateAsync(Character from, int toId, string? text, Func<int, Character?> online)
    {
        var clean = Clean(text);
        if (!(await friends.FriendIdsAsync(from.Id)).Contains(toId))
        {
            throw new InvalidException(TextKeys.FriendNotFound);
        }

        var to = online(toId) ?? throw new InvalidException(TextKeys.FriendOffline);
        lock (sync)
        {
            Check(from.Id, clean);
            var message = Create(ChatChannel.Private, from, to.Id, to.Name, clean);
            Append(privates, message, PrivateHistory);
            Log.Information("Chat riêng {From} -> {To}", from.Id, to.Id);
            return message;
        }
    }

    /// <summary>Tin kênh chung gần đây, tin của phòng mình đang ở và tin riêng có mình, theo thứ tự gửi.</summary>
    public ChatMessage[] History(int me)
    {
        IEnumerable<ChatMessage> room = [];
        lock (sync)
        {
            if (matches.TryGetRoomMembers(me, out var code, out _) && rooms.TryGetValue(code, out var list))
            {
                room = list.ToArray();
            }

            return world.Concat(room).Concat(privates.Where(x => x.FromId == me || x.ToId == me))
                .OrderBy(x => x.Id)
                .ToArray();
        }
    }

    /// <summary>Gọi trong lock: giữ lịch sử tối đa 200 phòng gần nhất (phòng cũ đã đóng thì bỏ).</summary>
    private void PruneRooms()
    {
        if (rooms.Count <= 200)
        {
            return;
        }

        foreach (var code in rooms.OrderBy(x => x.Value.Last?.Value.Id ?? 0).Take(rooms.Count - 200).Select(x => x.Key).ToArray())
        {
            rooms.Remove(code);
        }
    }

    /// <summary>Một dòng chữ thường: bỏ ký tự điều khiển và &lt; &gt;, gộp khoảng trắng, cắt <see cref="MaxLength"/>.</summary>
    public static string Clean(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(Math.Min(text.Length, MaxLength));
        var space = false;
        foreach (var character in text)
        {
            if (builder.Length >= MaxLength)
            {
                break;
            }

            if (char.IsWhiteSpace(character) || char.IsControl(character))
            {
                space = builder.Length > 0;
                continue;
            }

            if (character is '<' or '>')
            {
                continue;
            }

            if (space && builder.Length < MaxLength - 1)
            {
                builder.Append(' ');
            }

            space = false;
            builder.Append(character);
        }

        return builder.ToString();
    }

    /// <summary>Gọi trong lock: tin không rỗng và người gửi còn lượt trong khung thời gian.</summary>
    private void Check(int characterId, string text)
    {
        if (text.Length == 0)
        {
            throw new InvalidException(TextKeys.ChatEmpty);
        }

        var now = DateTime.UtcNow;
        if (!sends.TryGetValue(characterId, out var times))
        {
            sends[characterId] = times = new Queue<DateTime>();
        }

        while (times.Count > 0 && now - times.Peek() >= Window)
        {
            times.Dequeue();
        }

        if (times.Count >= SendsPerWindow)
        {
            throw new InvalidException(TextKeys.ChatTooFast);
        }

        times.Enqueue(now);
    }

    private ChatMessage Create(ChatChannel channel, Character from, int toId, string toName, string text) => new()
    {
        Id = ++nextId,
        Channel = channel,
        FromId = from.Id,
        FromName = from.Name,
        ToId = toId,
        ToName = toName,
        Text = text,
        SentAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
    };

    private static void Append(LinkedList<ChatMessage> list, ChatMessage message, int limit)
    {
        list.AddLast(message);
        while (list.Count > limit)
        {
            list.RemoveFirst();
        }
    }
}
