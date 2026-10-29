namespace SurvivalsJourneyServer.Configuration;

/// <summary>Cấu hình section "GameData": thư mục chứa file JSON xuất từ Item Editor của Unity.</summary>
public sealed class GameDataOptions
{
    public const string SectionName = "GameData";

    /// <summary>Đường dẫn tương đối tính từ thư mục chạy server.</summary>
    public string Directory { get; set; } = "GameData";

    /// <summary>Theo dõi thư mục, file JSON đổi (Unity bấm Xuất JSON) thì nạp lại item và shop, không cần restart.</summary>
    public bool WatchChanges { get; set; }

    public string FullDirectory => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, Directory));

    public string PathOf(string fileName)
        => Path.Combine(FullDirectory, fileName);
}
