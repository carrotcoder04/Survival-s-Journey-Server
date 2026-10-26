using System.ComponentModel.DataAnnotations.Schema;
using MemoryPack;

namespace SurvivalsJourneyServer.Data.Models;

[MemoryPackable]
public partial class ItemTemplate
{
    public ushort Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public ItemType Type { get; set; }
    public int MaxStack { get; set; }
    public ItemBaseData? BaseData { get; set; }

    /// <summary>Ô trang bị của loại item này, null nếu không mặc được.</summary>
    [NotMapped]
    [MemoryPackIgnore]
    public EquipSlot? EquipSlot => Type switch
    {
        ItemType.Weapon => Models.EquipSlot.Weapon,
        ItemType.Armor => Models.EquipSlot.Armor,
        ItemType.Accessory => Models.EquipSlot.Accessory,
        _ => null,
    };

    [NotMapped]
    [MemoryPackIgnore]
    public bool IsStackable => MaxStack > 1;
}
