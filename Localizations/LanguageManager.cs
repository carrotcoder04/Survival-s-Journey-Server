using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;
using Serilog;

namespace SurvivalsJourneyServer.Localizations;

/// <summary>
/// Load các file Resources/Localizations/*.json lúc khởi động (mỗi file một ngôn ngữ).
/// Bản server của Localizations.LanguageManager bên client: client giữ một ngôn ngữ hiện tại,
/// còn server thì mỗi kết nối có ngôn ngữ riêng (ClientConnection.Language).
/// </summary>
public sealed class LanguageManager
{
    public const LanguageType DefaultType = LanguageType.Vietnamese;
    public const string Folder = "Resources/Localizations";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private sealed class LanguageFile
    {
        public string Name { get; set; } = string.Empty;
        public LanguageType Type { get; set; }
        public Dictionary<string, string> Texts { get; set; } = new();
    }

    private readonly Dictionary<LanguageType, Language> languages = new();

    public Language Default { get; }
    public IReadOnlyCollection<Language> Languages => languages.Values;

    public LanguageManager(IHostEnvironment environment)
    {
        var folder = Path.Combine(environment.ContentRootPath, Folder);
        if (!Directory.Exists(folder))
        {
            throw new DirectoryNotFoundException($"Không tìm thấy thư mục ngôn ngữ: {folder}");
        }

        var files = new List<LanguageFile>();
        foreach (var path in Directory.GetFiles(folder, "*.json"))
        {
            var file = JsonSerializer.Deserialize<LanguageFile>(File.ReadAllText(path), JsonOptions)
                       ?? throw new InvalidDataException($"File ngôn ngữ rỗng: {path}");
            if (files.Any(x => x.Type == file.Type))
            {
                throw new InvalidDataException($"Trùng ngôn ngữ {file.Type}: {path}");
            }

            files.Add(file);
        }

        var defaultFile = files.FirstOrDefault(x => x.Type == DefaultType)
                          ?? throw new InvalidDataException($"Thiếu file ngôn ngữ mặc định ({DefaultType}) trong {folder}");
        Default = new Language(defaultFile.Name, defaultFile.Type, defaultFile.Texts, fallback: null);
        languages[Default.Type] = Default;

        foreach (var file in files.Where(x => x.Type != DefaultType))
        {
            languages[file.Type] = new Language(file.Name, file.Type, file.Texts, Default);
            var missing = defaultFile.Texts.Keys.Where(key => !file.Texts.ContainsKey(key)).ToArray();
            if (missing.Length > 0)
            {
                Log.Warning("Localization {Language} thiếu {Count} key: {Keys}", file.Type, missing.Length, missing);
            }
        }

        Log.Information("Loaded {Count} languages: {Languages}", languages.Count, languages.Keys);
    }

    /// <summary>Chỉ trả về true khi có file dịch cho đúng type đó.</summary>
    public bool TryGet(LanguageType type, [NotNullWhen(true)] out Language? language)
    {
        return languages.TryGetValue(type, out language);
    }

    /// <summary>Ngôn ngữ theo type; chưa có file cho type đó thì trả về ngôn ngữ mặc định.</summary>
    public Language Get(LanguageType type)
    {
        return languages.TryGetValue(type, out var language) ? language : Default;
    }
}
