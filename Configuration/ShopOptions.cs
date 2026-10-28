namespace SurvivalsJourneyServer.Configuration;

/// <summary>Cấu hình section "Shop".</summary>
public sealed class ShopOptions
{
    public const string SectionName = "Shop";

    /// <summary>Số lượng tối đa của một lần mua.</summary>
    public int MaxBuyQuantity { get; set; } = 99;

    /// <summary>Múi giờ của mốc reset giới hạn mua theo ngày (0h giờ địa phương), mặc định giờ Việt Nam.</summary>
    public int ResetUtcOffsetHours { get; set; } = 7;
}
