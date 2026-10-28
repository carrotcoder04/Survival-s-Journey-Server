using MemoryPack;

namespace SurvivalsJourneyServer.Network.Messages;

/// <summary>Chi phí và tỉ lệ để lên cấp <see cref="Level"/>.</summary>
[MemoryPackable]
public partial class UpgradeStepInfo
{
    public int Level { get; set; }
    public int Materials { get; set; }
    public long Gold { get; set; }
    public float SuccessRate { get; set; }
    public bool DropOnFail { get; set; }
}

/// <summary>Trả lời MessageTag.GetUpgradeRules.</summary>
[MemoryPackable]
public partial class UpgradeRulesInfo
{
    public int MaxLevel { get; set; }
    public float BonusPerLevel { get; set; }
    public ushort MaterialTemplateId { get; set; }
    public UpgradeStepInfo[] Steps { get; set; } = [];
}

/// <summary>MessageTag.UpgradeItem. Trả lời bằng <see cref="UpgradeResult"/>.</summary>
[MemoryPackable]
public partial class UpgradeItemRequest
{
    public uint ItemId { get; set; }
}

/// <summary>Success: request hợp lệ (đã trừ vàng, nguyên liệu). Upgraded: lên cấp thành công. Level: cấp hiện tại của món.</summary>
[MemoryPackable]
public partial class UpgradeResult : InventoryResult
{
    public bool Upgraded { get; set; }
    public int Level { get; set; }
}
