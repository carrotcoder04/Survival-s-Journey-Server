namespace SurvivalsJourneyServer.Network.Session.Handlers;

/// <summary>
/// Handler chạy song song với state của Client: xử lý các message không phụ thuộc
/// client đang ở state nào. Đăng ký bằng <see cref="Client.AddHandler"/>.
/// </summary>
public interface IClientHandler : ICoreMessageHandler<MessageTag>
{
}
