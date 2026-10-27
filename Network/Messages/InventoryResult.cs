using MemoryPack;
using SurvivalsJourneyServer.Data.Models;

namespace SurvivalsJourneyServer.Network.Messages;

/// <summary>
/// Trả lời các request túi đồ (cùng tag với request). Chỉ gồm phần đã đổi:
/// client thay item theo Id trong <see cref="Items"/> và xóa các Id trong <see cref="Removed"/>.
/// </summary>
[MemoryPackable]
public partial class InventoryResult : Result
{
    public Item[] Items { get; set; } = [];
    public uint[] Removed { get; set; } = [];
    public long Gold { get; set; }

    /// <summary>Chỉ số chiến đấu mới khi đồ đang mặc thay đổi, null nếu không đổi.</summary>
    public CharacterStats? CombatStats { get; set; }

    public long Gem { get; set; }
}
