using MemoryPack;

namespace SurvivalsJourneyServer.Network.Messages;

/// <summary>Trả về cùng tag với request (Login hoặc Register).</summary>
[MemoryPackable]
public partial class AuthResult : Result
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
}
