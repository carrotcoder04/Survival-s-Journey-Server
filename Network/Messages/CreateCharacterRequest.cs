using MemoryPack;

namespace SurvivalsJourneyServer.Network.Messages;

[MemoryPackable]
public partial class CreateCharacterRequest
{
    public string Name { get; set; } = string.Empty;
}
