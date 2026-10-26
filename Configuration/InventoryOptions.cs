namespace SurvivalsJourneyServer.Configuration;

/// <summary>Cấu hình section "Inventory": số ô của túi và kho.</summary>
public sealed class InventoryOptions
{
    public const string SectionName = "Inventory";

    public int BagSize { get; set; } = 40;

    public int WarehouseSize { get; set; } = 60;
}
