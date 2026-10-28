using SurvivalsJourneyServer.Data.Models;

namespace SurvivalsJourneyServer.Game.Shop;

/// <summary>Kiểu giới hạn số lần mua. Giữ đúng thứ tự với Data.Models.ShopLimitPeriod bên client.</summary>
public enum ShopLimitPeriod : byte
{
    None,
    Daily,
    Lifetime,
}

/// <summary>Một món đang bán, đọc từ GameData/shop.json (xuất từ Item Editor của Unity).</summary>
public sealed class ShopEntry
{
    public ushort Id { get; set; }
    public ushort TemplateId { get; set; }
    public CurrencyType Currency { get; set; }

    /// <summary>Giá của một cái.</summary>
    public long Price { get; set; }

    /// <summary>Số lần mua tối đa trong một kỳ (<see cref="LimitPeriod"/>), 0 là không giới hạn.</summary>
    public int Limit { get; set; }

    public ShopLimitPeriod LimitPeriod { get; set; }

    public bool IsLimited => Limit > 0 && LimitPeriod != ShopLimitPeriod.None;
}
