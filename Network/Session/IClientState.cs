namespace SurvivalsJourneyServer.Network.Session;

public interface IClientState : IMessageState<MessageTag, ClientStateId>
{
    void OnDisconnect(IProtocol<MessageTag> protocol);

    /// <summary>Client kết nối lại vào phiên này (state giữ nguyên). Mặc định không làm gì.</summary>
    void OnResumed()
    {
    }

    /// <summary>Phiên đóng hẳn (đăng xuất, hết thời gian chờ kết nối lại, server tắt). Mặc định không làm gì.</summary>
    void OnClosed()
    {
    }
}
