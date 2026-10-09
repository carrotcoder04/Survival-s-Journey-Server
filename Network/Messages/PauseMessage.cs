using MemoryPack;

namespace SurvivalsJourneyServer.Network.Messages;

/// <summary>Client sắp vào nền: server cho phiên được giữ lâu hơn khi mất kết nối.</summary>
[MemoryPackable]
public partial class PauseMessage
{
}
