using MemoryPack;
using SurvivalsJourneyServer.Data.Models;
using SurvivalsJourneyServer.Game.Shop;

namespace SurvivalsJourneyServer.Network.Messages;

/// <summary>Một món trong shop. Tên, icon, mô tả client tự lấy theo TemplateId.</summary>
[MemoryPackable]
public partial class ShopEntryInfo
{
    public ushort Id { get; set; }
    public ushort TemplateId { get; set; }
    public CurrencyType Currency { get; set; }
    public long Price { get; set; }
    public int Limit { get; set; }
    public ShopLimitPeriod LimitPeriod { get; set; }

    /// <summary>Số lần đã mua trong kỳ hiện tại.</summary>
    public int Bought { get; set; }
}

/// <summary>Trả lời MessageTag.GetShop.</summary>
[MemoryPackable]
public partial class ShopInfo
{
    public ShopEntryInfo[] Entries { get; set; } = [];
}

/// <summary>MessageTag.BuyItem. Trả lời bằng <see cref="ShopResult"/>.</summary>
[MemoryPackable]
public partial class BuyItemRequest
{
    public ushort EntryId { get; set; }
    public int Quantity { get; set; }
}

/// <summary>MessageTag.SellItem. Trả lời bằng <see cref="ShopResult"/>.</summary>
[MemoryPackable]
public partial class SellItemRequest
{
    public uint ItemId { get; set; }
    public int Quantity { get; set; }
}

/// <summary>Kết quả mua/bán: phần túi đồ đã đổi, kèm số lần đã mua món vừa mua (EntryId 0 khi bán).</summary>
[MemoryPackable]
public partial class ShopResult : InventoryResult
{
    public ushort EntryId { get; set; }
    public int Bought { get; set; }
}
