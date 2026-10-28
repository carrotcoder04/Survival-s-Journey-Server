using SurvivalsJourneyServer.Data.Models;

namespace SurvivalsJourneyServer.Configuration;

/// <summary>
/// Cấu hình section "Fusion": ghép N trang bị cùng loại, cùng độ hiếm ra một trang bị ngẫu nhiên độ hiếm kế tiếp.
/// Mỗi bậc một dòng; độ hiếm không có dòng nào thì không ghép lên được.
/// </summary>
public sealed class FusionOptions
{
    public const string SectionName = "Fusion";

    public List<FusionTier> Tiers { get; set; } = [];

    public FusionTier? TierOf(ItemRarity rarity) => Tiers.FirstOrDefault(x => x.From == rarity);
}

public sealed class FusionTier
{
    /// <summary>Độ hiếm của các món đưa vào; kết quả có độ hiếm From + 1.</summary>
    public ItemRarity From { get; set; }

    /// <summary>Số món cần đưa vào.</summary>
    public int Count { get; set; } = 3;

    public CurrencyType Currency { get; set; }
    public long Cost { get; set; }

    /// <summary>Tỉ lệ thành công trong (0, 1]. Thất bại: mất tiền và một món ngẫu nhiên trong số đã đưa vào.</summary>
    public float SuccessRate { get; set; } = 1;
}
