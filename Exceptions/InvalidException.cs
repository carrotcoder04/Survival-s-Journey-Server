using SurvivalsJourneyServer.Network;

namespace SurvivalsJourneyServer.Exceptions;

/// <summary>
/// Ném ra để dừng xử lý một request và trả kết quả thất bại cho client.
/// Mang key trong TextKeys (không phải câu chữ) để dịch theo ngôn ngữ của client lúc catch.
/// </summary>
public class InvalidException(string key, params object?[] args) : Exception(key)
{
    public string Key { get; } = key;
    public object?[] Args { get; } = args;

    public string[] GetMessages(ClientConnection client) => [Args.Length == 0 ? client.GetText(Key) : client.GetText(Key, Args)];
}
