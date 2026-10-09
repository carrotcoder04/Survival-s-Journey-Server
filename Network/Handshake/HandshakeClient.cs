using Serilog;

namespace SurvivalsJourneyServer.Network.Handshake;
public sealed class HandshakeClient : ClientConnection
{
    private const int MaxPacketSize = 1024;
    private readonly MessageStateHandler<MessageTag, HandshakeState> stateModule = new();
    private readonly CancellationTokenSource timeoutCts = new();
    private int finished;

    public TcpServer Server { get; }
    public int Id { get; }
    public string Key { get; }
    public Platform Platform { get; internal set; }
    public string? ResumeToken { get; internal set; }

    internal HandshakeClient(TcpServer server, int id, string key)
    {
        Server = server;
        Id = id;
        Key = key;
        Language = server.Languages.Default;
        stateModule.ChangeState(new ConnectState(this));
        AddModule(stateModule);
    }

    internal void Start(System.Net.Sockets.TcpClient socket)
    {
        Connection = new TcpConnection(socket);
        AddProtocol(Connection);
        _ = DisconnectOnTimeoutAsync();
        Connection.StartRead();
    }

    internal void ChangeState(IMessageState<MessageTag, HandshakeState> state)
    {
        stateModule.ChangeState(state);
    }

    internal bool TryComplete()
    {
        if (Interlocked.Exchange(ref finished, 1) != 0)
        {
            return false;
        }

        timeoutCts.Cancel();
        return true;
    }

    private async Task DisconnectOnTimeoutAsync()
    {
        try
        {
            await Task.Delay(Server.Options.HandshakeTimeout, timeoutCts.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (Interlocked.Exchange(ref finished, 1) == 0)
        {
            Log.Debug("Handshake {Id} timed out", Id);
            Connection.Disconnect();
        }
    }

    public override bool ValidatePacketSize(int size)
    {
        return size >= 0 && size <= MaxPacketSize;
    }

    protected override void OnDisconnected(IProtocol<MessageTag> protocol)
    {
        timeoutCts.Cancel();
        Server.Remove(this);
    }

    protected override void OnError(IProtocol<MessageTag> protocol, Exception ex)
    {
        // Chưa handshake xong mà gửi dữ liệu lỗi thì ngắt luôn.
        Log.Debug(ex, "Handshake {Id} error from {EndPoint}", Id, protocol.EndPoint);
        protocol.Disconnect();
    }
}
