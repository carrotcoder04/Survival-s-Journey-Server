using Microsoft.EntityFrameworkCore;

namespace SurvivalsJourneyServer.Data.Persistence;

/// <summary>Một phần dữ liệu đã chụp lại, tự biết cách ghi vào DbContext.</summary>
public interface IPartSnapshot
{
    void Apply(DbContext db);
}

/// <summary>
/// Một phần dữ liệu được theo dõi thay đổi (một dòng, một danh sách dòng...).
/// Muốn kiểu lưu mới thì kế thừa lớp này; các method abstract luôn được gọi trong lock <see cref="Sync"/>.
/// </summary>
public abstract class TrackedPart
{
    protected TrackedPart(PersistenceState owner)
    {
        Sync = owner.Sync;
        owner.Register(this);
    }

    /// <summary>Lock chung của cả đối tượng, method public của lớp con phải lock trên nó.</summary>
    protected object Sync { get; }

    protected internal abstract bool HasChanges { get; }

    /// <summary>Chụp bản sao các thay đổi đang chờ rồi xóa chúng. Trả null nếu không có gì.</summary>
    protected internal abstract IPartSnapshot? Take();

    /// <summary>Lưu lỗi: trả thay đổi trong snapshot về, coi như cũ hơn các thay đổi đang chờ.</summary>
    protected internal abstract void Restore(IPartSnapshot snapshot);
}
