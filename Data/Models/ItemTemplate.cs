using System.ComponentModel.DataAnnotations.Schema;
using MemoryPack;

namespace SurvivalsJourneyServer.Data.Models;

/// <summary>
/// Dữ liệu tĩnh của một loại vật phẩm. Nguồn gốc là Item Editor trong Unity, xuất ra GameData/items.json
/// và được <see cref="GameData.ItemTemplateImporter"/> ghi vào DB lúc khởi động.
/// Tên hiển thị, mô tả và icon chỉ nằm bên client; <see cref="Name"/> ở đây để đọc log.
/// </summary>
[MemoryPackable]
public partial class ItemTemplate
{
    public ushort Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public ItemType Type { get; set; }
    public int MaxStack { get; set; }
    public ItemRarity Rarity { get; set; }

    /// <summary>Cấp nhân vật tối thiểu để trang bị.</summary>
    public int RequiredLevel { get; set; }

    /// <summary>Bit (1 &lt;&lt; CharacterClass) của các hệ được trang bị, 0 là mọi hệ.</summary>
    public byte AllowedClasses { get; set; }

    /// <summary>Số vàng nhận được khi bán một cái, 0 là không bán được.</summary>
    public long SellPrice { get; set; }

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

    public bool AllowsClass(CharacterClass characterClass)
        => AllowedClasses == 0 || (AllowedClasses & (1 << (int)characterClass)) != 0;
}
