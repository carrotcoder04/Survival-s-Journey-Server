using MemoryPack;
using SurvivalsJourneyServer.Data.Models;

namespace SurvivalsJourneyServer.Network.Messages;

[MemoryPackable]
public partial class CreateCharacterResult : Result
{
    public Character? Character { get; set; }
}
