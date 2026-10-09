using SurvivalsJourneyServer.Network.Messages;

namespace SurvivalsJourneyServer.Network.Session.Handlers;

/// <summary>
/// Ping: đánh dấu client còn sống và trả lại cho client đo độ trễ.
/// Pause: client sắp vào nền, mất kết nối sau đó được giữ phiên lâu hơn.
/// </summary>
public sealed class HeartbeatHandler(Client client) : IClientHandler
{
    public MessageTag[] HandleTag { get; } = [MessageTag.Ping, MessageTag.Pause];

    public void OnEnter()
    {
    }

    public void Handle(Message<MessageTag> message)
    {
        if (message.Tag == MessageTag.Pause)
        {
            client.MarkPaused();
            return;
        }

        client.Touch();
        var ping = message.Reader.MemRead<PingMessage>() ?? new PingMessage();
        client.MemSend(MessageTag.Ping, ping);
    }

    public void OnDisconnect(IProtocol<MessageTag> protocol)
    {
    }

    public void OnLeave()
    {
    }
}
