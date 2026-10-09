using Microsoft.EntityFrameworkCore;

namespace SurvivalsJourneyServer.Data.Persistence;

/// <summary>
/// Danh sách dòng thuộc về đối tượng (item, sau này là skill, nhiệm vụ...).
/// Chỉ dòng được thêm/sửa/xóa mới được ghi, các thay đổi liên tiếp của cùng một dòng được gộp lại.
/// </summary>
public sealed class TrackedCollection<TKey, T> : TrackedPart
    where TKey : notnull
    where T : class
{
    private readonly Func<ICollection<T>> items;
    private readonly Func<T, TKey> keyOf;
    private readonly Func<T, T> clone;
    private readonly Action<T>? onAdd;
    private readonly Dictionary<TKey, (EntityChange Change, T Item)> changes = new();

    /// <param name="items">Lấy danh sách đang dùng trong game.</param>
    /// <param name="keyOf">Khóa chính của dòng, phải có trước khi <see cref="Add"/>.</param>
    /// <param name="clone">Tạo bản sao tách khỏi object gốc, không kèm navigation.</param>
    /// <param name="onAdd">Chạy trước khi thêm, ví dụ gán khóa ngoại về chủ sở hữu.</param>
    public TrackedCollection(
        PersistenceState owner,
        Func<ICollection<T>> items,
        Func<T, TKey> keyOf,
        Func<T, T> clone,
        Action<T>? onAdd = null) : base(owner)
    {
        this.items = items;
        this.keyOf = keyOf;
        this.clone = clone;
        this.onAdd = onAdd;
    }

    public void Add(T item)
    {
        onAdd?.Invoke(item);
        items().Add(item);
        Record(item, EntityChange.Added);
    }

    public bool Remove(T item)
    {
        if (!items().Remove(item))
        {
            return false;
        }

        Record(item, EntityChange.Removed);
        return true;
    }

    /// <summary>Gọi sau khi sửa một dòng đang có trong danh sách.</summary>
    public void MarkChanged(T item) => Record(item, EntityChange.Modified);

    protected internal override bool HasChanges => changes.Count > 0;

    protected internal override IPartSnapshot? Take()
    {
        if (changes.Count == 0)
        {
            return null;
        }

        var entries = new List<Entry>(changes.Count);
        foreach (var (key, (change, item)) in changes)
        {
            entries.Add(new Entry(key, change, item, clone(item)));
        }

        changes.Clear();
        return new Snapshot(entries);
    }

    protected internal override void Restore(IPartSnapshot snapshot)
    {
        foreach (var saved in ((Snapshot)snapshot).Entries)
        {
            if (changes.TryGetValue(saved.Key, out var newer))
            {
                // Thay đổi trong snapshot xảy ra trước thay đổi đang chờ.
                var merged = EntityChanges.Merge(saved.Change, newer.Change);
                if (merged is null)
                {
                    changes.Remove(saved.Key);
                }
                else
                {
                    changes[saved.Key] = (merged.Value, newer.Item);
                }
            }
            else
            {
                changes[saved.Key] = (saved.Change, saved.Original);
            }
        }
    }

    private void Record(T item, EntityChange change)
    {
        var key = keyOf(item);
        lock (Sync)
        {
            if (changes.TryGetValue(key, out var existing))
            {
                var merged = EntityChanges.Merge(existing.Change, change);
                if (merged is null)
                {
                    changes.Remove(key);
                    return;
                }

                change = merged.Value;
            }

            changes[key] = (change, item);
        }
    }

    /// <param name="Original">Object gốc, dùng để trả thay đổi về khi lưu lỗi.</param>
    /// <param name="Copy">Bản sao để ghi DB.</param>
    private readonly record struct Entry(TKey Key, EntityChange Change, T Original, T Copy);

    private sealed class Snapshot(List<Entry> entries) : IPartSnapshot
    {
        public List<Entry> Entries { get; } = entries;

        public void Apply(DbContext db)
        {
            foreach (var entry in Entries)
            {
                db.Entry(entry.Copy).State = entry.Change switch
                {
                    EntityChange.Added => EntityState.Added,
                    EntityChange.Removed => EntityState.Deleted,
                    _ => EntityState.Modified,
                };
            }
        }
    }
}
