using SurvivalsJourneyServer.Data.Models;

namespace SurvivalsJourneyServer.Game.Inventory;

/// <summary>
/// Các thay đổi của một thao tác túi đồ, để trả về cho client đúng phần đã đổi thay vì cả túi.
/// Dữ liệu trả về là bản sao chụp lúc còn giữ lock của nhân vật, gửi ở luồng nào cũng an toàn.
/// </summary>
public sealed class InventoryChange
{
    private readonly Dictionary<uint, Item> changed = new();
    private readonly HashSet<uint> removed = new();

    /// <summary>Item được thêm hoặc sửa (vị trí, số lượng...).</summary>
    public IReadOnlyList<Item> Items { get; private set; } = [];

    /// <summary>Id của item đã bị xóa khỏi nhân vật.</summary>
    public IReadOnlyList<uint> Removed { get; private set; } = [];

    public long Gold { get; private set; }

    public long Gem { get; private set; }

    /// <summary>Có thay đổi đồ đang mặc thì chỉ số chiến đấu cũng đổi.</summary>
    public bool EquipmentChanged { get; internal set; }

    /// <summary>Chỉ số chiến đấu mới, chỉ có khi <see cref="EquipmentChanged"/>.</summary>
    public CharacterStats? CombatStats { get; private set; }

    public bool IsEmpty => changed.Count == 0 && removed.Count == 0;

    internal void Changed(Item item)
    {
        removed.Remove(item.Id);
        changed[item.Id] = item;
    }

    internal void Deleted(Item item)
    {
        changed.Remove(item.Id);
        removed.Add(item.Id);
    }

    /// <summary>Chụp lại tiền sau khi nơi gọi đổi thêm tiền trong cùng lock (item giữ nguyên bản đã chụp).</summary>
    internal InventoryChange Recapture(Character character)
    {
        Gold = character.Gold;
        Gem = character.Gem;
        return this;
    }

    /// <summary>Chụp kết quả. Gọi trong lock của nhân vật, sau khi thao tác xong.</summary>
    internal InventoryChange Capture(Character character, CharacterStats? combatStats)
    {
        Items = changed.Values.Select(x => x.Copy()).ToArray();
        Removed = removed.ToArray();
        Gold = character.Gold;
        Gem = character.Gem;
        CombatStats = combatStats;
        return this;
    }
}
