using MemoryPack;

namespace SurvivalsJourneyServer.Network.Messages;

/// <summary>Client gửi định kỳ, server trả lại nguyên nội dung để client đo độ trễ.</summary>
[MemoryPackable]
public partial class PingMessage
{
    /// <summary>Thời điểm client gửi (ms, theo đồng hồ của client).</summary>
    public long Time { get; set; }
}
