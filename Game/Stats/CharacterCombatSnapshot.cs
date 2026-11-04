using MemoryPack;
using SurvivalsJourneyServer.Data.Models;

namespace SurvivalsJourneyServer.Game.Stats;

/// <summary>
/// Dữ liệu chiến đấu của nhân vật mà Dedicated Server cần khi spawn người chơi vào trận.
/// Chỉ đọc: Dedicated dùng để mô phỏng trong RAM, mọi thay đổi vĩnh viễn vẫn phải đi qua Backend.
/// </summary>
[MemoryPackable]
public partial class CharacterCombatSnapshot
{
    public int CharId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Level { get; set; }

    /// <summary>Chỉ số cuối cùng (gốc + trang bị), xem <see cref="CombatStatsCalculator"/>.</summary>
    public CharacterStats Stats { get; set; } = new();

    public EquippedItemInfo[] Equipment { get; set; } = [];

    /// <summary>Thời điểm tạo (UTC), để Dedicated biết snapshot cũ hay mới.</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Vật phẩm tiêu hao (bình máu, mana...) trong túi, gộp theo template: số bình mang vào trận.</summary>
    public ConsumableStock[] Consumables { get; set; } = [];
}

/// <summary>Số lượng một loại vật phẩm tiêu hao trong túi.</summary>
[MemoryPackable]
public partial class ConsumableStock
{
    public ushort TemplateId { get; set; }
    public int Quantity { get; set; }
}

/// <summary>Đồ đang mặc, để Dedicated hiển thị và chọn hiệu ứng theo vũ khí.</summary>
[MemoryPackable]
public partial class EquippedItemInfo
{
    public EquipSlot Slot { get; set; }
    public uint ItemId { get; set; }
    public ushort TemplateId { get; set; }
    public ushort Level { get; set; }
}
