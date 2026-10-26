using MemoryPack;
using SurvivalsJourneyServer.Data.Models;

namespace SurvivalsJourneyServer.Network.Messages;

[MemoryPackable]
public partial class CreateCharacterRequest
{
    public string Name { get; set; } = string.Empty;
    public CharacterClass Class { get; set; }
}
