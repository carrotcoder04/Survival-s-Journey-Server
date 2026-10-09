using MemoryPack;
using SurvivalsJourneyServer.Localizations;

namespace SurvivalsJourneyServer.Network.Messages;

[MemoryPackable]
public partial class ChangeLanguageResult : Result
{
    public LanguageType Language { get; set; }
}
