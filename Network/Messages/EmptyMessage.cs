using MemoryPack;

namespace SurvivalsJourneyServer.Network.Messages;

/// <summary>Request không cần dữ liệu, khớp EmptyMessage bên client. Dùng khi handler cần đọc request (Respond).</summary>
[MemoryPackable]
public partial class EmptyMessage
{
}
