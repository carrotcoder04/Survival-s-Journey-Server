namespace SurvivalsJourneyServer.Data.Models;

/// <summary>
/// Số lần nhân vật đã mua một món có giới hạn trong shop. Chỉ tạo dòng cho món có giới hạn.
/// <see cref="Period"/> là ngày (tính theo giờ reset của shop) của lần mua cuối, dùng để reset giới hạn theo ngày.
/// </summary>
public partial class ShopPurchase
{
    public int CharacterId { get; set; }
    public ushort EntryId { get; set; }
    public int Count { get; set; }
    public int Period { get; set; }
}
