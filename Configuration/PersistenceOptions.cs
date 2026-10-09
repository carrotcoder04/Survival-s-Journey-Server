namespace SurvivalsJourneyServer.Configuration;

/// <summary>Cấu hình section "Persistence": lưu định kỳ dữ liệu nhân vật xuống DB.</summary>
public sealed class PersistenceOptions
{
    public const string SectionName = "Persistence";

    /// <summary>Chu kỳ lưu các nhân vật có thay đổi.</summary>
    public int SaveIntervalSeconds { get; set; } = 30;

    /// <summary>Số nhân vật tối đa gộp trong một lần SaveChanges.</summary>
    public int MaxBatchSize { get; set; } = 200;

    public TimeSpan SaveInterval => TimeSpan.FromSeconds(Math.Max(1, SaveIntervalSeconds));
}
