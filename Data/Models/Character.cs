using MemoryPack;

namespace SurvivalsJourneyServer.Data.Models;

/// <summary>Nhân vật của tài khoản (mỗi tài khoản một nhân vật). Chỉ gồm dữ liệu bền, không có vị trí: trong trận do Photon lo.</summary>
[MemoryPackable]
public partial class Character
{
    public int Id { get; set; }
    [MemoryPackIgnore]
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public CharacterClass Class { get; set; }
    public int Level { get; set; } = 1;
    public long Exp { get; set; }
    public long Gold { get; set; }
    public long Gem { get; set; }
    public CharacterStats Stats { get; set; } = new();
    public List<Item> Items { get; set; } = new();
    [MemoryPackIgnore]
    public List<ShopPurchase> ShopPurchases { get; set; } = new();
    [MemoryPackIgnore]
    public DateTime CreatedAt { get; set; }

    /// <summary>Số ô kho hiện có (đã tính phần mở rộng). Luôn ≥ số ô ban đầu sau khi nạp, xem WarehouseService.Normalize.</summary>
    public int WarehouseSlots { get; set; }
}
