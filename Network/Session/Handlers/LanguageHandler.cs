using SurvivalsJourneyServer.Exceptions;
using SurvivalsJourneyServer.Localizations;
using SurvivalsJourneyServer.Network.Messages;
using Serilog;

namespace SurvivalsJourneyServer.Network.Session.Handlers;

/// <summary>Đổi ngôn ngữ của client giữa phiên, không cần kết nối lại.</summary>
public sealed class LanguageHandler(Client client) : IClientHandler
{
    public MessageTag[] HandleTag { get; } = [MessageTag.ChangeLanguage];

    public void OnEnter()
    {
    }

    public void Handle(Message<MessageTag> message)
    {
        var result = new ChangeLanguageResult();
        try
        {
            var request = message.Reader.MemRead<ChangeLanguageRequest>();
            if (request == null || !client.Server.Languages.TryGet(request.Language, out var language))
            {
                // Ngôn ngữ chưa có file dịch: giữ nguyên ngôn ngữ hiện tại.
                throw new InvalidException(TextKeys.LanguageUnsupported);
            }

            client.Language = language;
            result.Success = true;
            // Trả lời bằng ngôn ngữ mới.
            result.Messages = [client.GetText(TextKeys.LanguageChanged, language.Name)];
            Log.Debug("Client {Id} changed language to {Language}", client.Id, language.Type);
        }
        catch (InvalidException e)
        {
            result.Success = false;
            result.Messages = e.GetMessages(client);
        }
        finally
        {
            result.Language = client.Language.Type;
            // Trả về cùng tag với request để client dùng được Request/MemRequestWait.
            client.MemSend(MessageTag.ChangeLanguage, result);
        }
    }

    public void OnDisconnect(IProtocol<MessageTag> protocol)
    {
    }

    public void OnLeave()
    {
    }
}
