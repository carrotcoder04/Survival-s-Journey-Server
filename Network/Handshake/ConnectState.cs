using SurvivalsJourneyServer.Localizations;
using SurvivalsJourneyServer.Network.Messages;

namespace SurvivalsJourneyServer.Network.Handshake;

/// <summary>
/// Bước duy nhất của handshake: nhận ngôn ngữ, nền tảng, token phiên cũ; chọn phiên (cũ hoặc mới)
/// rồi trả ConnectResult và chuyển kết nối sang <see cref="Session.Client"/>. Không kiểm tra version.
/// </summary>
internal sealed class ConnectState(HandshakeClient client) : IMessageState<MessageTag, HandshakeState>
{
    public HandshakeState State => HandshakeState.Connect;

    public void OnEnter()
    {
    }

    public void Handle(Message<MessageTag> message)
    {
        if (message.Tag != MessageTag.Connect)
        {
            return;
        }

        var request = message.Reader.MemRead<ConnectRequest>();
        if (request != null)
        {
            client.Language = client.Server.Languages.Get(request.Language);
            // Giá trị lạ (client sửa gói tin hoặc bản cũ hơn server) thì coi như Unknown.
            client.Platform = Enum.IsDefined(request.Platform) ? request.Platform : Platform.Unknown;
            client.ResumeToken = request.ResumeToken is { Length: > 0 and <= 64 } token ? token : null;
        }

        if (!client.TryComplete())
        {
            // Hết thời gian handshake, kết nối đang bị ngắt.
            return;
        }

        // Chọn phiên (cũ hoặc mới) trước khi trả lời, để client biết đã resume được hay chưa.
        var promotion = client.Server.PreparePromotion(client);
        var result = new ConnectResult
        {
            Success = true,
            Messages = [client.GetText(TextKeys.ConnectSuccess)],
            Id = client.Id,
            Key = client.Key,
            Resumed = promotion.Resumed,
            SessionToken = promotion.Token,
        };
        client.MemSend(MessageTag.ConnectResult, result);
        client.Server.Promote(client, promotion);
    }

    public void OnLeave()
    {
    }
}
