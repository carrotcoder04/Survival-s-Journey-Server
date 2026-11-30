using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using SurvivalsJourneyServer.Configuration;
using SurvivalsJourneyServer.Data.Models;
using SurvivalsJourneyServer.Exceptions;
using SurvivalsJourneyServer.Localizations;
using SurvivalsJourneyServer.Network;
using SurvivalsJourneyServer.Network.Messages;
using SurvivalsJourneyServer.Network.Session;
using Serilog;

namespace SurvivalsJourneyServer.Game.Matches;

/// <summary>Kết quả tạo/vào phòng: client dùng để vào session Fusion.</summary>
public readonly record struct RoomTicket(string Code, string Region, string Ticket);

/// <summary>
/// Game Session Manager: giữ danh sách Dedicated Server đã đăng nhập và các phòng đang chạy (chỉ trong RAM).
/// Backend chỉ quyết định ai vào phòng nào và cấp vé; luật trong phòng (Ready, Start, chiến đấu)
/// do Dedicated Server lo. Mọi trạng thái đổi trong <see cref="sync"/>, gửi message ra ngoài lock.
/// </summary>
public sealed class MatchService(IOptions<MatchOptions> options)
{
    private readonly MatchOptions options = options.Value;
    private readonly Lock sync = new();
    private readonly Dictionary<string, GameServer> servers = new();
    // Mã phòng -> phòng còn mở hoặc đang chơi.
    private readonly Dictionary<string, Match> matches = new();
    // CharacterId -> phòng người đó đang ở hoặc được giữ chỗ. Mỗi người một phòng.
    private readonly Dictionary<int, Match> playerMatches = new();

    public bool CheckSecret(string? secret)
    {
        if (string.IsNullOrEmpty(options.ServerSecret) || string.IsNullOrEmpty(secret))
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(options.ServerSecret));
    }

    public GameServer RegisterServer(Client client, string name)
    {
        var server = new GameServer($"gs-{client.Id}", string.IsNullOrWhiteSpace(name) ? $"server-{client.Id}" : name.Trim(), client);
        lock (sync)
        {
            servers[server.Id] = server;
        }

        Log.Information("Game server {Id} ({Name}) registered ({Count} servers)", server.Id, server.Name, servers.Count);
        return server;
    }

    /// <summary>Phiên TCP của server đã đóng hẳn: đóng phòng nó đang chạy.</summary>
    public void UnregisterServer(GameServer server)
    {
        lock (sync)
        {
            servers.Remove(server.Id);
            if (server.Match is { } match)
            {
                Close(match);
                server.Match = null;
            }
        }

        Log.Information("Game server {Id} unregistered", server.Id);
    }

    public RoomInfo[] ListRooms()
    {
        var now = Environment.TickCount64;
        lock (sync)
        {
            var rooms = new List<RoomInfo>();
            foreach (var match in matches.Values)
            {
                if (match.Status != MatchStatus.Open)
                {
                    continue;
                }

                Prune(match, now);
                var count = match.CountActive(now);
                if (count == 0)
                {
                    continue;
                }

                var leader = match.Players.GetValueOrDefault(match.LeaderId) ?? match.Players.Values.First();
                rooms.Add(new RoomInfo
                {
                    Code = match.Code,
                    LeaderName = leader.Name,
                    Players = count,
                    MaxPlayers = options.MaxPlayers,
                });
            }

            return rooms.OrderByDescending(r => r.Players).ThenBy(r => r.Code).ToArray();
        }
    }

    /// <summary>Lấy một server rảnh, giao phòng mới và chờ server mở session Fusion.</summary>
    public async Task<RoomTicket> CreateAsync(Character character)
    {
        Match match;
        lock (sync)
        {
            var server = servers.Values.FirstOrDefault(s => s.Match == null && s.Client.IsConnected)
                         ?? throw new InvalidException(TextKeys.RoomNoServer);
            match = new Match(
                Guid.NewGuid().ToString("N"),
                NewCode(),
                Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
                server)
            {
                LeaderId = character.Id,
            };
            server.Match = match;
            matches[match.Code] = match;
            Reserve(match, character, Environment.TickCount64);
        }

        Log.Information("Match {Code} ({Id}) assigned to {Server} for character {CharacterId}",
            match.Code, match.Id, match.Server.Id, character.Id);
        match.Server.Client.MemSend(MessageTag.AssignMatch, new AssignMatchMessage
        {
            MatchId = match.Id,
            Code = match.Code,
            Region = options.PhotonRegion,
            TicketSecret = match.TicketSecret,
            MaxPlayers = options.MaxPlayers,
            MinPlayers = Math.Clamp(options.MinPlayersToStart, 1, options.MaxPlayers),
            TicketLifetimeSeconds = options.TicketLifetimeSeconds,
            EmptyRoomTimeoutSeconds = options.EmptyRoomTimeoutSeconds,
        });

        bool ready;
        try
        {
            ready = await match.Ready.Task.WaitAsync(TimeSpan.FromSeconds(Math.Max(1, options.AllocateTimeoutSeconds)));
        }
        catch (TimeoutException)
        {
            ready = false;
        }

        lock (sync)
        {
            if (!ready || match.Status != MatchStatus.Open)
            {
                // Server vẫn bận cho đến khi nó báo MatchClosed (phòng trống sẽ tự đóng).
                Close(match);
                Log.Warning("Match {Code} on {Server} failed to start", match.Code, match.Server.Id);
                throw new InvalidException(TextKeys.RoomAllocateFailed);
            }

            // Thời gian chờ server không tính vào thời hạn giữ chỗ của người tạo.
            return Reserve(match, character, Environment.TickCount64);
        }
    }

    public RoomTicket Join(Character character, string? code)
    {
        code = code?.Trim() ?? string.Empty;
        lock (sync)
        {
            if (!matches.TryGetValue(code, out var match) || match.Status is MatchStatus.Allocating or MatchStatus.Closed)
            {
                throw new InvalidException(TextKeys.RoomNotFound);
            }

            var now = Environment.TickCount64;
            if (match.Status == MatchStatus.Playing)
            {
                // Người đã chơi trong trận này (rớt mạng, thoát game) được vào lại bằng mã phòng.
                return match.Participants.Contains(character.Id)
                    ? Reserve(match, character, now)
                    : throw new InvalidException(TextKeys.RoomStarted);
            }

            Prune(match, now);
            if (!match.Players.ContainsKey(character.Id) && match.CountActive(now) >= options.MaxPlayers)
            {
                throw new InvalidException(TextKeys.RoomFull);
            }

            return Reserve(match, character, now);
        }
    }

    /// <summary>
    /// Vé vào lại trận đang chơi mà nhân vật đã tham gia (rớt mạng, tắt game rồi đăng nhập lại).
    /// Dedicated Server vẫn giữ nhân vật trong trận và trao lại cho kết nối mới.
    /// </summary>
    public RoomTicket Rejoin(Character character)
    {
        lock (sync)
        {
            var match = matches.Values.FirstOrDefault(m =>
                m.Status == MatchStatus.Playing && !m.Rewarded && m.Participants.Contains(character.Id));
            if (match == null)
            {
                throw new InvalidException(TextKeys.RoomNoMatchToRejoin);
            }

            Log.Information("Character {Id} rejoins match {Code}", character.Id, match.Code);
            return Reserve(match, character, Environment.TickCount64);
        }
    }

    /// <summary>Vào phòng đang mở đông người nhất còn chỗ; không có thì tạo phòng mới.</summary>
    public Task<RoomTicket> QuickMatchAsync(Character character)
    {
        lock (sync)
        {
            var now = Environment.TickCount64;
            Match? best = null;
            var bestCount = -1;
            foreach (var match in matches.Values)
            {
                if (match.Status != MatchStatus.Open)
                {
                    continue;
                }

                Prune(match, now);
                var count = match.CountActive(now);
                if (count > 0 && count < options.MaxPlayers && count > bestCount)
                {
                    best = match;
                    bestCount = count;
                }
            }

            if (best != null)
            {
                return Task.FromResult(Reserve(best, character, now));
            }
        }

        return CreateAsync(character);
    }

    public void OnMatchReady(GameServer server, MatchReadyMessage message)
    {
        lock (sync)
        {
            if (server.Match is not { } match || match.Id != message.MatchId)
            {
                return;
            }

            if (message.Success && match.Status == MatchStatus.Allocating)
            {
                match.Status = MatchStatus.Open;
                match.Ready.TrySetResult(true);
                Log.Information("Match {Code} is open on {Server}", match.Code, server.Id);
                return;
            }

            if (!message.Success)
            {
                Log.Warning("Match {Code} failed on {Server}: {Error}", match.Code, server.Id, message.Error);
                Close(match);
                // Server không mở được session thì vẫn rảnh.
                server.Match = null;
            }
        }
    }

    /// <summary>Nhân vật có chỗ (đang trong phòng hoặc đã giữ chỗ) ở phòng <paramref name="matchId"/> của server này không.</summary>
    /// <summary>Mã phòng đang chờ (còn nhận người) mà nhân vật đang ở trong; null nếu không có.</summary>
    public string? OpenRoomCodeOf(int characterId)
    {
        lock (sync)
        {
            return playerMatches.TryGetValue(characterId, out var match) && match.Status == MatchStatus.Open
                   && match.Players.TryGetValue(characterId, out var player) && player.Connected
                ? match.Code
                : null;
        }
    }

    /// <summary>
    /// Phòng (đang chờ hoặc đang chơi) mà nhân vật đang ở hoặc giữ chỗ: mã phòng và những người trong phòng.
    /// False nếu không ở phòng nào. Dùng cho kênh chat phòng.
    /// </summary>
    public bool TryGetRoomMembers(int characterId, out string code, out int[] members)
    {
        lock (sync)
        {
            if (playerMatches.TryGetValue(characterId, out var match)
                && match.Status is MatchStatus.Open or MatchStatus.Playing
                && match.Players.ContainsKey(characterId))
            {
                code = match.Code;
                members = match.Players.Keys.ToArray();
                return true;
            }

            code = string.Empty;
            members = [];
            return false;
        }
    }

    public bool HasPlayer(GameServer server, string matchId, int characterId)
    {
        lock (sync)
        {
            return server.Match is { } match && match.Id == matchId && match.Players.ContainsKey(characterId);
        }
    }

    public void OnMatchPlayers(GameServer server, MatchPlayersMessage message)
    {
        lock (sync)
        {
            if (server.Match is not { } match || match.Id != message.MatchId)
            {
                return;
            }

            var inRoom = message.CharacterIds.ToHashSet();
            foreach (var player in match.Players.Values)
            {
                player.Connected = inRoom.Contains(player.CharacterId);
                if (player.Connected && match.Status == MatchStatus.Playing)
                {
                    match.Participants.Add(player.CharacterId);
                }
            }

            if (match.Players.ContainsKey(message.LeaderId))
            {
                match.LeaderId = message.LeaderId;
            }

            Prune(match, Environment.TickCount64);
        }
    }

    public void OnMatchStarted(GameServer server, MatchEventMessage message)
    {
        lock (sync)
        {
            if (server.Match is { } match && match.Id == message.MatchId && match.Status == MatchStatus.Open)
            {
                match.Status = MatchStatus.Playing;
                match.Participants.UnionWith(match.Players.Values.Where(p => p.Connected).Select(p => p.CharacterId));
                Log.Information("Match {Code} started with {Count} players", match.Code, match.Players.Values.Count(p => p.Connected));
            }
        }
    }

    /// <summary>
    /// Nhận báo cáo phần thưởng cuối trận của phòng đang chạy trên <paramref name="server"/>: chỉ một lần mỗi phòng,
    /// chỉ khi trận đã bắt đầu. Trả về những nhân vật trong báo cáo đã thực sự chơi trong phòng (không trùng);
    /// rỗng nếu báo cáo bị từ chối.
    /// </summary>
    public int[] ClaimRewards(GameServer server, string matchId, IEnumerable<int> characterIds)
    {
        lock (sync)
        {
            if (server.Match is not { } match || match.Id != matchId || match.Rewarded
                || match.Status is not (MatchStatus.Playing or MatchStatus.Closed) || match.Participants.Count == 0)
            {
                return [];
            }

            match.Rewarded = true;
            return characterIds.Where(match.Participants.Contains).Distinct().ToArray();
        }
    }

    /// <summary>Dedicated Server đã đóng session Fusion và rảnh trở lại.</summary>
    public void OnMatchClosed(GameServer server, MatchEventMessage message)
    {
        lock (sync)
        {
            if (server.Match is not { } match || match.Id != message.MatchId)
            {
                return;
            }

            Close(match);
            server.Match = null;
        }

        Log.Information("Game server {Id} is idle", server.Id);
    }

    /// <summary>Phiên TCP của người chơi đóng hẳn: bỏ chỗ đang giữ nếu người đó chưa vào phòng.</summary>
    public void OnPlayerClosed(int characterId)
    {
        lock (sync)
        {
            if (playerMatches.TryGetValue(characterId, out var match)
                && match.Players.TryGetValue(characterId, out var player)
                && !player.Connected)
            {
                match.Players.Remove(characterId);
                playerMatches.Remove(characterId);
            }
        }
    }

    /// <summary>Giữ chỗ cho nhân vật trong phòng và cấp vé. Gọi trong lock.</summary>
    private RoomTicket Reserve(Match match, Character character, long now)
    {
        if (playerMatches.TryGetValue(character.Id, out var previous) && previous != match)
        {
            previous.Players.Remove(character.Id);
        }

        playerMatches[character.Id] = match;
        if (!match.Players.TryGetValue(character.Id, out var player))
        {
            player = new MatchPlayer(character.Id, character.Name, character.Class);
            match.Players[character.Id] = player;
        }

        var lifetime = Math.Max(10, options.TicketLifetimeSeconds);
        player.ReservedUntil = now + lifetime * 1000L;
        var ticket = JoinTicket.Create(match, character.Id, character.Name, character.Class, lifetime);
        return new RoomTicket(match.Code, options.PhotonRegion, ticket);
    }

    /// <summary>Bỏ những người được cấp vé mà không vào phòng kịp. Gọi trong lock.</summary>
    private void Prune(Match match, long now)
    {
        foreach (var player in match.Players.Values.Where(p => !p.IsActive(now)).ToArray())
        {
            match.Players.Remove(player.CharacterId);
            if (playerMatches.TryGetValue(player.CharacterId, out var current) && current == match)
            {
                playerMatches.Remove(player.CharacterId);
            }
        }
    }

    /// <summary>Gọi trong lock. Không đổi <see cref="GameServer.Match"/>: server còn bận cho tới khi báo MatchClosed.</summary>
    private void Close(Match match)
    {
        match.Status = MatchStatus.Closed;
        match.Ready.TrySetResult(false);
        if (matches.TryGetValue(match.Code, out var current) && current == match)
        {
            matches.Remove(match.Code);
        }

        foreach (var characterId in match.Players.Keys)
        {
            if (playerMatches.TryGetValue(characterId, out var playerMatch) && playerMatch == match)
            {
                playerMatches.Remove(characterId);
            }
        }
    }

    /// <summary>Mã 6 chữ số chưa trùng phòng nào (Fusion dùng làm tên session). Gọi trong lock.</summary>
    private string NewCode()
    {
        while (true)
        {
            var code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
            if (!matches.ContainsKey(code))
            {
                return code;
            }
        }
    }
}
