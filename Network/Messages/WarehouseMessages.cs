using MemoryPack;

namespace SurvivalsJourneyServer.Network.Messages;

/// <summary>Trả lời MessageTag.GetWarehouse (request là EmptyMessage).</summary>
[MemoryPackable]
public partial class WarehouseInfo
{
    public int Slots { get; set; }
    public int MaxSlots { get; set; }
    public int SlotsPerExpand { get; set; }

    /// <summary>Giá Gem của lần mở rộng kế tiếp, 0 khi đã tối đa.</summary>
    public long NextExpandCost { get; set; }
}

/// <summary>Trả lời MessageTag.ExpandWarehouse (request là EmptyMessage).</summary>
[MemoryPackable]
public partial class ExpandWarehouseResult : InventoryResult
{
    public WarehouseInfo Warehouse { get; set; } = new();
}
