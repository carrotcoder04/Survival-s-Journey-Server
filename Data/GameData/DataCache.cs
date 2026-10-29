using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace SurvivalsJourneyServer.Data.GameData;

/// <summary>
/// Cache chỉ đọc của một bảng dữ liệu tĩnh (template item, skill, map...), nạp toàn bộ lúc khởi động.
/// Thêm cache mới: kế thừa lớp này, cài <see cref="KeyOf"/>, rồi gọi <c>AddStartupLoader&lt;T&gt;()</c>.
/// Nạp lại thì thay cả dictionary một lần, luồng đang đọc không bao giờ thấy dữ liệu dở dang.
/// </summary>
public abstract class DataCache<TKey, TValue> : IStartupLoader
    where TKey : notnull
    where TValue : class
{
    private FrozenDictionary<TKey, TValue> items = FrozenDictionary<TKey, TValue>.Empty;

    public virtual string Name => GetType().Name;

    public int Count => items.Count;

    public IEnumerable<TValue> All => items.Values;

    /// <summary>Lấy theo khóa, không có thì ném lỗi. Dùng khi khóa chắc chắn hợp lệ (dữ liệu từ DB).</summary>
    public TValue Get(TKey key)
    {
        return items.TryGetValue(key, out var value)
            ? value
            : throw new KeyNotFoundException($"{Name}: không có dữ liệu với khóa {key}");
    }

    /// <summary>Dùng khi khóa đến từ client hoặc nguồn không tin cậy.</summary>
    public bool TryGet(TKey key, [MaybeNullWhen(false)] out TValue value) => items.TryGetValue(key, out value);

    public bool Contains(TKey key) => items.ContainsKey(key);

    public async Task LoadAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        var rows = await Query(db).AsNoTracking().ToListAsync(cancellationToken);
        var current = Volatile.Read(ref items);
        var loaded = rows
            .Select(x => current.TryGetValue(KeyOf(x), out var old) ? Merge(old, x) : x)
            .ToFrozenDictionary(KeyOf);
        Validate(loaded);
        Volatile.Write(ref items, loaded);
        Log.Information("{Name}: đã nạp {Count} dòng", Name, loaded.Count);
    }

    protected abstract TKey KeyOf(TValue value);

    /// <summary>
    /// Khi nạp lại, dòng đã có trong cache đi qua đây. Mặc định dùng object mới; đổi khi nơi khác đang giữ
    /// tham chiếu tới object cũ và cần thấy dữ liệu mới (xem <see cref="ItemTemplateCache"/>).
    /// </summary>
    protected virtual TValue Merge(TValue current, TValue loaded) => loaded;

    /// <summary>Đổi khi cần lọc hoặc Include bảng con.</summary>
    protected virtual IQueryable<TValue> Query(AppDbContext db) => db.Set<TValue>();

    /// <summary>Kiểm tra dữ liệu sau khi nạp, ném lỗi để chặn server khởi động với dữ liệu hỏng.</summary>
    protected virtual void Validate(IReadOnlyDictionary<TKey, TValue> loaded)
    {
    }
}
