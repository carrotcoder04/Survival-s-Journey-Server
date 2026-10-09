using MemoryPack;

namespace SurvivalsJourneyServer.Data.Models;

/// <summary>Chỉ số cộng thêm khi trang bị, cùng tên với các chỉ số trong <see cref="CharacterStats"/>.</summary>
[MemoryPackable]
public partial class ItemBaseData
{
    public float? MaxHealth { get; set; }
    public float? MaxMana { get; set; }
    public float? Attack { get; set; }
    public float? Defense { get; set; }
}
