using MemoryPack;

namespace SurvivalsJourneyServer.Network.Messages;

[MemoryPackable]
public partial class Result
{
    public bool Success { get; set; }
    public string[] Messages { get; set; } = [];
}
