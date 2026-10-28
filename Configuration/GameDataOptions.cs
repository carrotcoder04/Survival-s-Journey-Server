namespace SurvivalsJourneyServer.Configuration;

/// <summary>Cấu hình section "GameData": thư mục chứa file JSON xuất từ Item Editor của Unity.</summary>
public sealed class GameDataOptions
{
    public const string SectionName = "GameData";

    /// <summary>Đường dẫn tương đối tính từ thư mục chạy server.</summary>
    public string Directory { get; set; } = "GameData";

    public string PathOf(string fileName)
        => Path.Combine(AppContext.BaseDirectory, Directory, fileName);
}
