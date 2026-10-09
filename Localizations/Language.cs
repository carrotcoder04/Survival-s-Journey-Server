using System.Collections.Frozen;
using System.Text;
using Serilog;

namespace SurvivalsJourneyServer.Localizations;

/// <summary>Một ngôn ngữ: bảng key -> câu. Không đổi sau khi load nên dùng chung cho mọi client.</summary>
public sealed class Language
{
    /// <summary>
    /// Một câu đã parse sẵn lúc load. Format == null nghĩa là câu không cần tham số
    /// (hoặc sai format) nên trả thẳng Text, không gọi string.Format.
    /// </summary>
    private sealed class Entry(string text, CompositeFormat? format)
    {
        public readonly string Text = text;
        public readonly CompositeFormat? Format = format;
    }

    private readonly FrozenDictionary<string, Entry> texts;
    private readonly Language? fallback;

    public string Name { get; }
    public LanguageType Type { get; }

    internal Language(string name, LanguageType type, Dictionary<string, string> texts, Language? fallback)
    {
        Name = name;
        Type = type;
        this.fallback = fallback;

        var entries = new Dictionary<string, Entry>(texts.Count, StringComparer.Ordinal);
        foreach (var (key, value) in texts)
        {
            entries[key] = Parse(type, key, value);
        }

        this.texts = entries.ToFrozenDictionary(StringComparer.Ordinal);
    }

    private static Entry Parse(LanguageType type, string key, string value)
    {
        // Không có ngoặc nhọn thì chắc chắn không có {0} hay {{ cần xử lý.
        if (value.AsSpan().IndexOfAny('{', '}') < 0)
        {
            return new Entry(value, null);
        }

        CompositeFormat format;
        try
        {
            format = CompositeFormat.Parse(value);
        }
        catch (FormatException)
        {
            // Báo một lần lúc load thay vì mỗi lần gọi; lúc chạy trả nguyên câu.
            Log.Warning("Localization {Language}: key {Key} sai format: {Value}", type, key, value);
            return new Entry(value, null);
        }

        // Chỉ có {{ }} mà không có tham số: bỏ escape luôn một lần ở đây.
        return format.MinimumArgumentCount == 0
            ? new Entry(value.Replace("{{", "{").Replace("}}", "}"), null)
            : new Entry(value, format);
    }

    public bool Contains(string key) => texts.ContainsKey(key);

    /// <summary>Tìm key ở ngôn ngữ này, thiếu thì lấy ở ngôn ngữ mặc định.</summary>
    private Entry? Find(string key)
    {
        for (var language = this; language != null; language = language.fallback)
        {
            if (language.texts.TryGetValue(key, out var entry))
            {
                return entry;
            }
        }

        return null;
    }

    /// <summary>Đủ tham số cho format thì trả true; thiếu thì log và dùng nguyên câu.</summary>
    private bool CanFormat(Entry entry, string key, int count)
    {
        if (entry.Format!.MinimumArgumentCount <= count)
        {
            return true;
        }

        Log.Warning("Localization {Language}: key {Key} cần {Required} tham số nhưng nhận {Count}",
            Type, key, entry.Format.MinimumArgumentCount, count);
        return false;
    }

    /// <summary>
    /// Lấy câu theo key. Thiếu key thì lấy ở ngôn ngữ mặc định,
    /// vẫn thiếu thì trả về chính key để dễ phát hiện.
    /// </summary>
    public string GetText(string key)
    {
        return Find(key)?.Text ?? key;
    }

    /// <summary>Như <see cref="GetText(string)"/>, arg điền vào {0}. Generic nên không boxing, không cấp mảng.</summary>
    public string GetText<T0>(string key, T0 arg0)
    {
        var entry = Find(key);
        if (entry == null)
        {
            return key;
        }

        return entry.Format != null && CanFormat(entry, key, 1)
            ? string.Format(null, entry.Format, arg0)
            : entry.Text;
    }

    public string GetText<T0, T1>(string key, T0 arg0, T1 arg1)
    {
        var entry = Find(key);
        if (entry == null)
        {
            return key;
        }

        return entry.Format != null && CanFormat(entry, key, 2)
            ? string.Format(null, entry.Format, arg0, arg1)
            : entry.Text;
    }

    public string GetText<T0, T1, T2>(string key, T0 arg0, T1 arg1, T2 arg2)
    {
        var entry = Find(key);
        if (entry == null)
        {
            return key;
        }

        return entry.Format != null && CanFormat(entry, key, 3)
            ? string.Format(null, entry.Format, arg0, arg1, arg2)
            : entry.Text;
    }

    /// <summary>Bản mảng tham số, dùng khi số tham số không biết trước (vd. InvalidException.Args).</summary>
    public string GetText(string key, params object?[] args)
    {
        var entry = Find(key);
        if (entry == null)
        {
            return key;
        }

        return entry.Format != null && args.Length > 0 && CanFormat(entry, key, args.Length)
            ? string.Format(null, entry.Format, args)
            : entry.Text;
    }
}
