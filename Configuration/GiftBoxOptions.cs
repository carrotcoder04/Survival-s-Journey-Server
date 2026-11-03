using SurvivalsJourneyServer.Data.Models;

namespace SurvivalsJourneyServer.Configuration;

/// <summary>
/// Cấu hình section "GiftBox": phần thưởng khi mở rương (item loại GiftBox). Mỗi rương một dòng theo TemplateId;
/// rương không có dòng nào thì không mở được.
/// </summary>
public sealed class GiftBoxOptions
{
    public const string SectionName = "GiftBox";

    /// <summary>Số rương mở tối đa trong một lần bấm.</summary>
    public int MaxOpenPerRequest { get; set; } = 10;

    public List<GiftBoxRule> Boxes { get; set; } = [];

    public GiftBoxRule? Find(ushort templateId) => Boxes.FirstOrDefault(x => x.TemplateId == templateId);
}

public sealed class GiftBoxRule
{
    public ushort TemplateId { get; set; }

    /// <summary>Vàng nhận được mỗi rương, ngẫu nhiên trong [GoldMin, GoldMax].</summary>
    public long GoldMin { get; set; }
    public long GoldMax { get; set; }

    /// <summary>Số lần quay <see cref="Drops"/> mỗi rương (mỗi lần ra một dòng theo trọng số).</summary>
    public int Rolls { get; set; } = 1;

    public List<GiftBoxDrop> Drops { get; set; } = [];
}

public sealed class GiftBoxDrop
{
    public int Weight { get; set; } = 1;

    /// <summary>Item cố định; 0 là một trang bị ngẫu nhiên độ hiếm <see cref="Rarity"/> (ưu tiên hệ của nhân vật).</summary>
    public ushort TemplateId { get; set; }

    public ItemRarity Rarity { get; set; }

    public int Min { get; set; } = 1;
    public int Max { get; set; } = 1;
}
