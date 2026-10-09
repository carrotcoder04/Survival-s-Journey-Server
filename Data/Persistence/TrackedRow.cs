using Microsoft.EntityFrameworkCore;

namespace SurvivalsJourneyServer.Data.Persistence;

/// <summary>
/// Một dòng đã có trong DB. Không truyền <c>columns</c> thì UPDATE cả dòng,
/// có <c>columns</c> thì chỉ UPDATE các cột đó.
/// </summary>
public sealed class TrackedRow<T> : TrackedPart where T : class
{
    private readonly Func<T> current;
    private readonly Func<T, T> clone;
    private readonly string[] columns;
    private bool dirty;

    /// <param name="current">Lấy object đang dùng trong game (có thể bị thay bằng object khác).</param>
    /// <param name="clone">Tạo bản sao tách khỏi object gốc, không kèm navigation.</param>
    public TrackedRow(PersistenceState owner, Func<T> current, Func<T, T> clone, params string[] columns)
        : base(owner)
    {
        this.current = current;
        this.clone = clone;
        this.columns = columns;
    }

    /// <summary>Gọi sau khi sửa giá trị của dòng này.</summary>
    public void MarkDirty()
    {
        lock (Sync)
        {
            dirty = true;
        }
    }

    protected internal override bool HasChanges => dirty;

    protected internal override IPartSnapshot? Take()
    {
        if (!dirty)
        {
            return null;
        }

        dirty = false;
        return new Snapshot(clone(current()), columns);
    }

    protected internal override void Restore(IPartSnapshot snapshot) => dirty = true;

    private sealed class Snapshot(T copy, string[] columns) : IPartSnapshot
    {
        public void Apply(DbContext db)
        {
            var entry = db.Entry(copy);
            if (columns.Length == 0)
            {
                entry.State = EntityState.Modified;
                return;
            }

            entry.State = EntityState.Unchanged;
            foreach (var column in columns)
            {
                entry.Property(column).IsModified = true;
            }
        }
    }
}
