namespace SurvivalsJourneyServer.Configuration;

/// <summary>
/// Cấu hình section "Warehouse": mở rộng kho đồ bằng Gem. Số ô ban đầu là <see cref="InventoryOptions.WarehouseSize"/>.
/// Lần mở rộng thứ n (tính từ 0) tốn <c>FirstExpandCost + CostStep * n</c> Gem.
/// </summary>
public sealed class WarehouseOptions
{
    public const string SectionName = "Warehouse";

    public int SlotsPerExpand { get; set; } = 10;

    public int MaxSlots { get; set; } = 100;

    public long FirstExpandCost { get; set; } = 50;

    public long CostStep { get; set; } = 50;
}
