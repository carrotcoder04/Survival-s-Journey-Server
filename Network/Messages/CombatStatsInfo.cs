using MemoryPack;
using SurvivalsJourneyServer.Data.Models;

namespace SurvivalsJourneyServer.Network.Messages;

/// <summary>Trả lời MessageTag.GetCombatStats: chỉ số gốc cộng trang bị, để client hiển thị.</summary>
[MemoryPackable]
public partial class CombatStatsInfo
{
    public CharacterStats Stats { get; set; } = new();
}
