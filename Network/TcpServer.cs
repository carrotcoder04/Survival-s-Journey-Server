using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NetworkServer;
using SurvivalsJourneyServer.Configuration;
using SurvivalsJourneyServer.Data;
using SurvivalsJourneyServer.Data.Items;
using SurvivalsJourneyServer.Data.Persistence;
using SurvivalsJourneyServer.Game.Characters;
using SurvivalsJourneyServer.Game.Currency;
using SurvivalsJourneyServer.Game.EquipmentFusion;
using SurvivalsJourneyServer.Game.GiftBox;
using SurvivalsJourneyServer.Game.Inventory;
using SurvivalsJourneyServer.Game.Lobby;
using SurvivalsJourneyServer.Game.Matches;
using SurvivalsJourneyServer.Game.Shop;
using SurvivalsJourneyServer.Game.Social;
using SurvivalsJourneyServer.Game.Stats;
using SurvivalsJourneyServer.Game.Admin;
using SurvivalsJourneyServer.Game.Upgrade;
using SurvivalsJourneyServer.Game.Warehouse;
using SurvivalsJourneyServer.Localizations;
using SurvivalsJourneyServer.Network.Handshake;
using SurvivalsJourneyServer.Network.Session;
using SurvivalsJourneyServer.Network.Session.States;
using Serilog;

namespace SurvivalsJourneyServer.Network;

public sealed class TcpServer : BaseTcpServer
{
    private readonly ConcurrentDictionary<int, HandshakeClient> handshakes = new();
    private readonly ConcurrentDictionary<int, Client> clients = new();
    // Token kết nối lại -> phiên. Mỗi phiên chỉ có một token còn hiệu lực.
    private readonly ConcurrentDictionary<string, Client> sessions = new();
    // UserId -> phiên đang đăng nhập tài khoản đó. Mỗi tài khoản chỉ một phiên.
    private readonly ConcurrentDictionary<int, Client> users = new();
    // UserId -> lần lưu cuối của phiên vừa đóng, để phiên mới chờ trước khi load nhân vật.
    private readonly ConcurrentDictionary<int, Task> releases = new();
    private volatile bool stopping;
    private int lastId;

    public ServerOptions Options { get; }
    public IDbContextFactory<AppDbContext> Db { get; }
    public LanguageManager Languages { get; }
    public PersistenceService Persistence { get; }
    public ItemFactory Items { get; }
    public CharacterFactory Characters { get; }
    public InventoryService Inventory { get; }
    public CurrencyService Currency { get; }
    public CombatStatsCalculator CombatStats { get; }
    public MatchService Matches { get; }
    public MatchRewardService MatchRewards { get; }
    public ShopService Shop { get; }
    public FusionService Fusion { get; }
    public UpgradeService Upgrade { get; }
    public WarehouseService Warehouse { get; }
    public AdminService Admin { get; }
    public GiftBoxService GiftBoxes { get; }
    public FriendService Friends { get; }
    public LeaderboardService Leaderboard { get; }
    public ChatService Chat { get; }
    public LobbyService Lobby { get; }

    public TcpServer(
        IOptions<ServerOptions> serverOptions,
        IDbContextFactory<AppDbContext> db,
        LanguageManager languages,
        PersistenceService persistence,
        ItemFactory items,
        CharacterFactory characters,
        InventoryService inventory,
        CurrencyService currency,
        CombatStatsCalculator combatStats,
        MatchService matches,
        MatchRewardService matchRewards,
        ShopService shop,
        FusionService fusion,
        UpgradeService upgrade,
        WarehouseService warehouse,
        AdminService admin,
        GiftBoxService giftBoxes,
        FriendService friends,
        LeaderboardService leaderboard,
        ChatService chat,
        LobbyService lobby) : base(serverOptions.Value.TcpPort)
    {
        Options = serverOptions.Value;
        Db = db;
        Languages = languages;
        Persistence = persistence;
        Items = items;
        Characters = characters;
        Inventory = inventory;
        Currency = currency;
        CombatStats = combatStats;
        Matches = matches;
        MatchRewards = matchRewards;
        Shop = shop;
        Fusion = fusion;
        Upgrade = upgrade;
        Warehouse = warehouse;
        Admin = admin;
        GiftBoxes = giftBoxes;
        Friends = friends;
        Leaderboard = leaderboard;
        Chat = chat;
        Lobby = lobby;
    }

    /// <summary>Mọi phiên, kể cả phiên đang chờ kết nối lại (<see cref="Client.IsSuspended"/>).</summary>
    public Client[] GetClients() => clients.Values.ToArray();

    protected override void OnRun()
    {
        Log.Information("TCP server is running on port {Port}", Options.TcpPort);
    }

    protected override void OnAccept(TcpClient socket)
    {
        socket.NoDelay = true;
        var id = Interlocked.Increment(ref lastId);
        var key = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        var handshake = new HandshakeClient(this, id, key);
        handshakes.TryAdd(id, handshake);
        handshake.Start(socket);
    }

    protected override void OnError(Exception ex)
    {
        if (ex is SocketException)
        {
            Log.Debug(ex, "TCP socket error ignored");
            return;
        }

        Log.Error(ex, "TCP server error");
    }

    protected override void OnStop()
    {
        stopping = true;
        foreach (var handshake in handshakes.Values)
        {
            handshake.Disconnect();
        }

        foreach (var client in clients.Values)
        {
            if (client.IsSuspended)
            {
                Close(client, "server stopping");
            }
            else
            {
                client.Disconnect();
            }
        }

        Log.Information("TCP server stopped");
    }

    /// <summary>
    /// Chọn phiên cho handshake vừa Connect xong. Có ResumeToken hợp lệ thì giành lấy phiên cũ
    /// (bỏ token cũ khỏi bảng để phiên không bị hết hạn hoặc bị resume lần nữa), không thì sẽ tạo phiên mới.
    /// </summary>
    internal Promotion PreparePromotion(HandshakeClient handshake)
    {
        var token = NewSessionToken();
        if (handshake.ResumeToken is { } resumeToken && sessions.TryRemove(resumeToken, out var previous))
        {
            return new Promotion(previous, token);
        }

        return new Promotion(null, token);
    }

    internal void Promote(HandshakeClient handshake, Promotion promotion)
    {
        handshakes.TryRemove(handshake.Id, out _);

        if (promotion.Resume is { } resumed)
        {
            sessions[promotion.Token] = resumed;
            resumed.Attach(handshake, promotion.Token);
            if (!resumed.IsConnected)
            {
                // Socket mới chết ngay trong lúc handshake: quay lại chờ như trước.
                resumed.TrySuspend(resumed.Connection, Options.SessionGrace, Options.PausedSessionGrace);
                return;
            }

            Log.Information("Client {Id} resumed from {EndPoint}, platform {Platform}",
                resumed.Id, resumed.Connection.EndPoint, resumed.Platform);
            resumed.State?.OnResumed();
            return;
        }

        var client = new Client(this, handshake.Id, handshake.Key, handshake.Language, handshake.Platform);
        clients.TryAdd(client.Id, client);
        sessions[promotion.Token] = client;
        client.Attach(handshake, promotion.Token);

        if (!client.IsConnected)
        {
            Close(client, "socket closed during handshake");
            return;
        }

        client.ChangeState(new AuthState(client));
        Log.Information("Client {Id} connected from {EndPoint}, platform {Platform}, language {Language} ({Count} online)",
            client.Id, client.Connection.EndPoint, client.Platform, client.Language.Type, clients.Count);
    }

    /// <summary>
    /// Gắn tài khoản vào phiên. false nếu tài khoản đang đăng nhập ở phiên khác còn kết nối.
    /// Phiên cũ đã mất socket (đang chờ kết nối lại, ví dụ client vừa thoát hoặc tắt Editor) thì bị đóng
    /// ngay để đăng nhập lại được, không phải chờ hết thời gian giữ phiên. Nhân vật của phiên cũ được lưu xong
    /// trước khi phiên mới load (<see cref="WaitReleaseAsync"/>).
    /// </summary>
    internal bool TryBindUser(Client client, int userId)
    {
        while (true)
        {
            if (users.TryAdd(userId, client))
            {
                client.UserId = userId;
                return true;
            }

            if (!users.TryGetValue(userId, out var existing))
            {
                continue;
            }

            if (existing == client)
            {
                client.UserId = userId;
                return true;
            }

            // Giành token trước: nếu phiên cũ đang resume đúng lúc này thì nhường cho resume.
            if (!existing.IsSuspended
                || !sessions.TryRemove(new KeyValuePair<string, Client>(existing.SessionToken, existing)))
            {
                return false;
            }

            Close(existing, $"replaced by a new login of user {userId}");
        }
    }

    /// <summary>Chờ phiên cũ của tài khoản lưu xong nhân vật (nếu vừa đóng).</summary>
    internal Task WaitReleaseAsync(int userId)
        => releases.TryGetValue(userId, out var release) ? release : Task.CompletedTask;

    /// <summary>
    /// Chạy <paramref name="work"/> (sửa nhân vật offline trong DB) sau lần lưu cuối của tài khoản; phiên đăng nhập
    /// load nhân vật trong lúc đó chờ nó xong (<see cref="WaitReleaseAsync"/>), nên không đọc phải dữ liệu cũ.
    /// </summary>
    internal Task RunForUserAsync(int userId, Func<Task> work)
    {
        Task task;
        lock (releases)
        {
            task = RunAfterAsync(WaitReleaseAsync(userId), work);
            releases[userId] = task;
        }

        _ = task.ContinueWith(
            _ => releases.TryRemove(new KeyValuePair<int, Task>(userId, task)),
            TaskScheduler.Default);
        return task;

        static async Task RunAfterAsync(Task previous, Func<Task> work)
        {
            try
            {
                await previous;
            }
            catch
            {
                // Lần lưu trước lỗi đã tự ghi log; vẫn chạy tiếp.
            }

            await work();
        }
    }

    internal void Remove(HandshakeClient handshake)
    {
        handshakes.TryRemove(handshake.Id, out _);
    }

    /// <summary>Socket của client đóng: giữ phiên để chờ kết nối lại, trừ khi server đang tắt.</summary>
    internal void OnClientDisconnected(Client client, IProtocol<MessageTag> protocol)
    {
        if (stopping)
        {
            Close(client, "server stopping");
            return;
        }

        if (client.TrySuspend(protocol, Options.SessionGrace, Options.PausedSessionGrace))
        {
            Log.Information("Client {Id} lost connection, session kept until {Until:HH:mm:ss}",
                client.Id, DateTime.Now.AddMilliseconds(client.SuspendedUntil - Environment.TickCount64));
        }
    }

    /// <summary>
    /// Gọi định kỳ (mỗi giây): ngắt kết nối không còn Ping, đóng hẳn phiên đã hết thời gian chờ.
    /// </summary>
    internal void CheckSessions()
    {
        var now = Environment.TickCount64;
        var heartbeatTimeout = (long)Options.HeartbeatTimeout.TotalMilliseconds;
        foreach (var client in clients.Values)
        {
            if (client.IsSuspended)
            {
                // Giành token trước: nếu client đang resume đúng lúc này thì nhường cho resume.
                if (now >= client.SuspendedUntil
                    && sessions.TryRemove(new KeyValuePair<string, Client>(client.SessionToken, client)))
                {
                    Close(client, "session expired");
                }

                continue;
            }

            if (client.IsConnected && now - client.LastSeen > heartbeatTimeout)
            {
                Log.Debug("Client {Id} heartbeat timeout, disconnecting", client.Id);
                client.Disconnect();
            }
        }
    }

    /// <summary>Đóng hẳn phiên: bỏ khỏi danh sách, lưu và giải phóng nhân vật.</summary>
    private void Close(Client client, string reason)
    {
        sessions.TryRemove(new KeyValuePair<string, Client>(client.SessionToken, client));
        if (!clients.TryRemove(new KeyValuePair<int, Client>(client.Id, client)))
        {
            return;
        }

        try
        {
            client.State?.OnClosed();
        }
        catch (Exception e)
        {
            Log.Error(e, "Client {Id} OnClosed thất bại", client.Id);
        }

        // Ghi lại lần lưu cuối trước khi bỏ ràng buộc tài khoản: phiên đăng nhập sau sẽ chờ nó.
        if (client.Character is { } character)
        {
            var release = Persistence.ReleaseAsync(character);
            if (client.UserId is { } owner)
            {
                releases[owner] = release;
                _ = release.ContinueWith(
                    _ => releases.TryRemove(new KeyValuePair<int, Task>(owner, release)),
                    TaskScheduler.Default);
            }
        }

        if (client.UserId is { } userId)
        {
            users.TryRemove(new KeyValuePair<int, Client>(userId, client));
        }

        Log.Information("Client {Id} closed: {Reason} ({Count} online)", client.Id, reason, clients.Count);
    }

    private static string NewSessionToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
}
