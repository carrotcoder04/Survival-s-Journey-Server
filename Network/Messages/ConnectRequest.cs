using MemoryPack;
using SurvivalsJourneyServer.Localizations;

namespace SurvivalsJourneyServer.Network.Messages;

[MemoryPackable]
public partial class ConnectRequest
{
    public LanguageType Language { get; set; }
    public Platform Platform { get; set; }

    /// <summary>Token phiên cũ khi kết nối lại; rỗng nếu là phiên mới.</summary>
    public string ResumeToken { get; set; } = string.Empty;
}
