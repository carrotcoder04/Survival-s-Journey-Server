using SurvivalsJourneyServer.Data.Models;
using SurvivalsJourneyServer.Localizations;
using SurvivalsJourneyServer.Network.Handshake;
using SurvivalsJourneyServer.Network.Session.Handlers;

namespace SurvivalsJourneyServer.Network.Session;

/// <summary>
/// Phiên của một người chơi, tạo ra khi handshake xong. Message được xử lý bởi state hiện tại
/// (<see cref="ChangeState"/>) và các handler dùng chung cho mọi state (<see cref="AddHandler"/>).
/// Mất kết nối thì phiên chuyển sang Suspended và được giữ một lúc; client kết nối lại bằng
/// <see cref="SessionToken"/> sẽ được gắn socket mới vào đúng phiên này (state, nhân vật giữ nguyên).
/// </summary>
public sealed class Client : ClientConnection
{
    private readonly CoreMessageHandler<MessageTag> coreModule = new();
    private readonly ClientStateHandler stateModule = new();
    private long lastSeen;
    private long suspendedUntil;
    private volatile bool pauseRequested;

    public TcpServer Server { get; }
    public int Id { get; }
    public string Key { get; }
    public Platform Platform { get; }
    public object StateLock { get; } = new();
    public IClientState? State => stateModule.State as IClientState;
    public Character? Character { get; private set; }

    /// <summary>Tài khoản đã đăng nhập; null khi còn ở AuthState.</summary>
    public int? UserId { get; internal set; }

    /// <summary>Token để client kết nối lại vào phiên này. Đổi mới mỗi lần gắn socket.</summary>
    public string SessionToken { get; private set; } = string.Empty;

    /// <summary>Đang mất kết nối và chờ client quay lại. Gửi message lúc này sẽ bị bỏ qua.</summary>
    public bool IsSuspended => Volatile.Read(ref suspendedUntil) != 0;

    internal long LastSeen => Volatile.Read(ref lastSeen);

    internal long SuspendedUntil => Volatile.Read(ref suspendedUntil);

    internal Client(TcpServer server, int id, string key, Language language, Platform platform)
    {
        Server = server;
        Id = id;
        Key = key;
        Language = language;
        Platform = platform;
        AddModule(coreModule);
        AddModule(stateModule);
        AddHandler(new LanguageHandler(this));
        AddHandler(new HeartbeatHandler(this));
    }

    public void AddHandler(IClientHandler handler) => coreModule.AddHandler(handler);

    public void RemoveHandler<T>() where T : IClientHandler => coreModule.RemoveHandler<T>();

    public T? GetHandler<T>() where T : class, IClientHandler => coreModule.GetHandler<T>();

    /// <summary>Gắn socket của handshake vào phiên này: lần đầu, hoặc khi kết nối lại.</summary>
    internal void Attach(HandshakeClient handshake, string sessionToken)
    {
        var connection = handshake.Connection;
        TcpConnection? previous;
        lock (StateLock)
        {
            previous = Connection;
            // Đổi Connection trước khi ngắt socket cũ, để OnDisconnected của socket cũ bị bỏ qua.
            Connection = connection;
            SessionToken = sessionToken;
            pauseRequested = false;
            Volatile.Write(ref suspendedUntil, 0);
            Touch();
        }

        handshake.TransferProtocol(connection, this);

        if (previous != null && previous != connection)
        {
            // Socket cũ có thể vẫn "sống" ở phía server (mạng client đổi mà chưa báo đóng).
            previous.Disconnect();
            RemoveProtocol(previous);
        }
    }

    /// <summary>
    /// Gắn nhân vật đã load từ DB vào client và đưa vào hệ thống lưu định kỳ.
    /// </summary>
    public void AttachCharacter(Character character)
    {
        Server.Warehouse.Normalize(character);
        Character = character;
        Server.Persistence.Track(character);
    }

    public void ChangeState(IClientState state)
    {
        stateModule.ChangeState(state);
    }

    internal void Touch() => Volatile.Write(ref lastSeen, Environment.TickCount64);

    internal void MarkPaused() => pauseRequested = true;

    /// <summary>Chuyển sang Suspended nếu <paramref name="protocol"/> đúng là socket hiện tại.</summary>
    internal bool TrySuspend(IProtocol<MessageTag> protocol, TimeSpan grace, TimeSpan pausedGrace)
    {
        lock (StateLock)
        {
            if (!ReferenceEquals(protocol, Connection) || IsSuspended)
            {
                return false;
            }

            var keep = pauseRequested ? pausedGrace : grace;
            Volatile.Write(ref suspendedUntil, Environment.TickCount64 + (long)keep.TotalMilliseconds);
            return true;
        }
    }

    protected override void OnDisconnected(IProtocol<MessageTag> protocol)
    {
        Server.OnClientDisconnected(this, protocol);
    }
}
