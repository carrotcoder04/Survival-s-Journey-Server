using MemoryPack;
using SurvivalsJourneyServer.Localizations;

namespace SurvivalsJourneyServer.Network.Messages;

[MemoryPackable]
public partial class ChangeLanguageRequest
{
    public LanguageType Language { get; set; }
}
