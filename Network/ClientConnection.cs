using SurvivalsJourneyServer.Localizations;
using Serilog;

namespace SurvivalsJourneyServer.Network;

public abstract class ClientConnection : BaseClient<MessageTag>, ISender<MessageTag>
{
    public TcpConnection Connection { get; protected set; } = null!;
    public Language Language { get; set; } = null!;
    public string GetText(string key) => Language.GetText(key);
    public string GetText<T0>(string key, T0 arg0) => Language.GetText(key, arg0);
    public string GetText<T0, T1>(string key, T0 arg0, T1 arg1) => Language.GetText(key, arg0, arg1);
    public string GetText<T0, T1, T2>(string key, T0 arg0, T1 arg1, T2 arg2) => Language.GetText(key, arg0, arg1, arg2);
    public string GetText(string key, params object?[] args) => Language.GetText(key, args);
    public bool IsConnected => Connection is { IsConnected: true };
    public void Send(Span<byte> data)
    {
        // Phiên đang chờ kết nối lại thì bỏ qua, không ghi vào socket đã đóng.
        if (Connection is { IsConnected: true } connection)
        {
            connection.Send(data);
        }
    }
    public void Disconnect() => Connection.Disconnect();
    protected override void OnError(IProtocol<MessageTag> protocol, Exception ex)
    {
        if (ex is InvalidPacketSizeException)
        {
            Log.Warning("Invalid packet size from {EndPoint}, disconnecting", protocol.EndPoint);
            protocol.Disconnect();
            return;
        }

        Log.Error(ex, "Error while handling message from {EndPoint}", protocol.EndPoint);
    }
}
