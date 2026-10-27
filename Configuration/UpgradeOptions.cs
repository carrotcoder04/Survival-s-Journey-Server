namespace SurvivalsJourneyServer.Configuration;

/// <summary>
/// Cấu hình section "Upgrade": nâng cấp trang bị +1..+MaxLevel, cấp lưu ở <c>ItemAttrs.Level</c>.
/// Mỗi cấp cộng thêm <see cref="BonusPerLevel"/> chỉ số gốc của món đó (+10 với 0.1 là gấp đôi).
/// </summary>
public sealed class UpgradeOptions
{
    public const string SectionName = "Upgrade";

    public int MaxLevel { get; set; } = 10;

    public float BonusPerLevel { get; set; } = 0.1f;

    /// <summary>Template của nguyên liệu nâng cấp (Đá cường hóa).</summary>
    public ushort MaterialTemplateId { get; set; } = 3;

    /// <summary>Một dòng cho mỗi cấp đích (1..MaxLevel).</summary>
    public List<UpgradeStep> Steps { get; set; } = [];

    public UpgradeStep? StepTo(int level) => Steps.FirstOrDefault(x => x.Level == level);

    /// <summary>Hệ số nhân chỉ số gốc của món ở <paramref name="level"/>.</summary>
    public float Multiplier(int level) => 1f + BonusPerLevel * level;
}

public sealed class UpgradeStep
{
    /// <summary>Cấp đạt được khi thành công.</summary>
    public int Level { get; set; }

    public int Materials { get; set; }
    public long Gold { get; set; }

    /// <summary>Trong (0, 1]. Thất bại luôn mất nguyên liệu và vàng.</summary>
    public float SuccessRate { get; set; } = 1;

    /// <summary>Thất bại thì tụt 1 cấp.</summary>
    public bool DropOnFail { get; set; }
}
