using SurvivalsJourneyServer.Data.Models;
using SurvivalsJourneyServer.Network;
using SurvivalsJourneyServer.Network.Messages;
using SurvivalsJourneyServer.Network.Session;

namespace SurvivalsJourneyServer.Game.Lobby;

/// <summary>
/// Ai đang đứng ở map sảnh (Home) và đứng ở đâu, để người chơi nhìn thấy nhau.
/// Chia kênh tối đa <see cref="ChannelCapacity"/> người; người mới vào kênh đầu tiên còn chỗ.
/// Vị trí chỉ giữ trong RAM. Thay đổi được gom lại và gửi một gói <see cref="LobbyUpdate"/> mỗi nhịp
/// (<see cref="Tick"/>, gọi từ LobbyBroadcastService).
/// Server không tin vị trí client gửi: bỏ gói gửi quá dày và kéo ngắn bước đi quá xa so với tốc độ chạy.
/// </summary>
public sealed class LobbyService
{
    public const int ChannelCapacity = 30;

    /// <summary>Nhân vật ở sảnh chạy 1.6 đơn vị/giây; để dư cho trễ mạng.</summary>
    private const float MaxSpeed = 3f;

    /// <summary>Độ lệch cho phép thêm vào mỗi bước (gói đến dồn sau khi mạng chập chờn).</summary>
    private const float StepSlack = 0.3f;

    private const float MaxCoordinate = 1000f;
    private const long MinMoveIntervalMs = 80;

    private readonly Lock sync = new();
    private readonly Dictionary<int, Member> members = new();
    private readonly List<Channel> channels = new();

    public LobbySnapshot Enter(Client client, Character character, float x, float y)
    {
        lock (sync)
        {
            if (members.TryGetValue(character.Id, out var old))
            {
                RemoveLocked(old);
            }

            var channel = channels.FirstOrDefault(c => c.Members.Count < ChannelCapacity);
            if (channel == null)
            {
                channel = new Channel(channels.Count + 1);
                channels.Add(channel);
            }

            var member = new Member(client, channel, new LobbyPlayerInfo
            {
                Id = character.Id,
                Name = character.Name,
                Class = (byte)character.Class,
                Level = character.Level,
                X = Clamp(x),
                Y = Clamp(y),
            })
            {
                LastMoveAt = Environment.TickCount64,
            };
            channel.Members.Add(member);
            members[character.Id] = member;
            channel.Left.Remove(character.Id);
            channel.Joined.Add(character.Id);

            return new LobbySnapshot
            {
                Channel = channel.Number,
                Players = channel.Members.Where(m => m != member).Select(m => Copy(m.Info)).ToArray(),
            };
        }
    }

    public void Move(int characterId, float x, float y, bool moving, bool flipX)
    {
        if (!float.IsFinite(x) || !float.IsFinite(y))
        {
            return;
        }

        lock (sync)
        {
            if (!members.TryGetValue(characterId, out var member))
            {
                return;
            }

            var now = Environment.TickCount64;
            var elapsed = now - member.LastMoveAt;
            if (elapsed < MinMoveIntervalMs)
            {
                return;
            }

            var info = member.Info;
            float dx = Clamp(x) - info.X, dy = Clamp(y) - info.Y;
            var distance = MathF.Sqrt(dx * dx + dy * dy);
            var maxStep = MaxSpeed * Math.Min(elapsed, 1000) / 1000f + StepSlack;
            if (distance > maxStep)
            {
                dx *= maxStep / distance;
                dy *= maxStep / distance;
            }

            info.X += dx;
            info.Y += dy;
            info.Moving = moving;
            info.FlipX = flipX;
            member.LastMoveAt = now;
            member.Channel.Moved.Add(characterId);
        }
    }

    public void Leave(int characterId)
    {
        lock (sync)
        {
            if (members.TryGetValue(characterId, out var member))
            {
                RemoveLocked(member);
            }
        }
    }

    /// <summary>Gửi thay đổi từ nhịp trước tới mọi người trong từng kênh.</summary>
    public void Tick()
    {
        var outgoing = new List<(Client[] To, LobbyUpdate Update)>();
        lock (sync)
        {
            foreach (var channel in channels)
            {
                if (channel.Left.Count == 0 && channel.Joined.Count == 0 && channel.Moved.Count == 0)
                {
                    continue;
                }

                var joined = channel.Joined.Select(id => members.GetValueOrDefault(id)).Where(m => m != null).ToArray();
                var update = new LobbyUpdate
                {
                    Left = channel.Left.ToArray(),
                    Joined = joined.Select(m => Copy(m!.Info)).ToArray(),
                    Moved = channel.Moved.Except(channel.Joined)
                        .Select(id => members.GetValueOrDefault(id))
                        .Where(m => m != null)
                        .Select(m => new LobbyPlayerMove
                        {
                            Id = m!.Info.Id,
                            X = m.Info.X,
                            Y = m.Info.Y,
                            Moving = m.Info.Moving,
                            FlipX = m.Info.FlipX,
                        })
                        .ToArray(),
                };
                channel.Left.Clear();
                channel.Joined.Clear();
                channel.Moved.Clear();
                if (channel.Members.Count > 0)
                {
                    outgoing.Add((channel.Members.Select(m => m.Client).ToArray(), update));
                }
            }

            // Bỏ các kênh rỗng ở cuối để số kênh co lại khi vắng người.
            while (channels.Count > 0 && channels[^1].Members.Count == 0 && channels[^1].Joined.Count == 0)
            {
                channels.RemoveAt(channels.Count - 1);
            }
        }

        foreach (var (to, update) in outgoing)
        {
            foreach (var client in to)
            {
                if (!client.IsSuspended)
                {
                    client.MemSend(MessageTag.LobbyUpdate, update);
                }
            }
        }
    }

    private void RemoveLocked(Member member)
    {
        var id = member.Info.Id;
        members.Remove(id);
        var channel = member.Channel;
        channel.Members.Remove(member);
        channel.Joined.Remove(id);
        channel.Moved.Remove(id);
        channel.Left.Add(id);
    }

    private static float Clamp(float value) => Math.Clamp(value, -MaxCoordinate, MaxCoordinate);

    private static LobbyPlayerInfo Copy(LobbyPlayerInfo x) => new()
    {
        Id = x.Id,
        Name = x.Name,
        Class = x.Class,
        Level = x.Level,
        X = x.X,
        Y = x.Y,
        Moving = x.Moving,
        FlipX = x.FlipX,
    };

    private sealed class Channel(int number)
    {
        public int Number { get; } = number;
        public List<Member> Members { get; } = new();
        public HashSet<int> Left { get; } = new();
        public HashSet<int> Joined { get; } = new();
        public HashSet<int> Moved { get; } = new();
    }

    private sealed class Member(Client client, Channel channel, LobbyPlayerInfo info)
    {
        public Client Client { get; } = client;
        public Channel Channel { get; } = channel;
        public LobbyPlayerInfo Info { get; } = info;
        public long LastMoveAt { get; set; }
    }
}
