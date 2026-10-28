using MemoryPack;
using SurvivalsJourneyServer.Data.Models;

namespace SurvivalsJourneyServer.Network.Messages;

/// <summary>Luật ghép của một bậc: Count món độ hiếm From ra một món độ hiếm From + 1.</summary>
[MemoryPackable]
public partial class FusionTierInfo
{
    public ItemRarity From { get; set; }
    public int Count { get; set; }
    public CurrencyType Currency { get; set; }
    public long Cost { get; set; }
    public float SuccessRate { get; set; }
}

/// <summary>Trả lời MessageTag.GetFusionRules.</summary>
[MemoryPackable]
public partial class FusionRulesInfo
{
    public FusionTierInfo[] Tiers { get; set; } = [];
}

/// <summary>MessageTag.Fuse: Id các trang bị trong túi đem ghép. Trả lời bằng <see cref="FuseResult"/>.</summary>
[MemoryPackable]
public partial class FuseRequest
{
    public uint[] ItemIds { get; set; } = [];
}

/// <summary>
/// Success là request hợp lệ (đã trừ tiền); Fused là ghép thành công và nhận ResultTemplateId.
/// Thất bại thì một trong các món đem ghép nằm trong Removed.
/// </summary>
[MemoryPackable]
public partial class FuseResult : InventoryResult
{
    public bool Fused { get; set; }
    public ushort ResultTemplateId { get; set; }
}
