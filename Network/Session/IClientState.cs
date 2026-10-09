namespace SurvivalsJourneyServer.Network.Session;

public interface IClientState : IMessageState<MessageTag, ClientStateId>
{
    void OnDisconnect(IProtocol<MessageTag> protocol);

    /// <summary>Client kết nối lại vào phiên này (state giữ nguyên). Mặc định không làm gì.</summary>
    void OnResumed()
    {
    }
}
