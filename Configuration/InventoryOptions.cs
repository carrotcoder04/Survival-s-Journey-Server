namespace SurvivalsJourneyServer.Configuration;

/// <summary>Cấu hình section "Inventory": số ô của túi và số ô kho ban đầu.</summary>
public sealed class InventoryOptions
{
    public const string SectionName = "Inventory";

    public int BagSize { get; set; } = 40;

    /// <summary>Số ô kho ban đầu; mở rộng thêm bằng Gem, xem <see cref="WarehouseOptions"/>.</summary>
    public int WarehouseSize { get; set; } = 20;
}
