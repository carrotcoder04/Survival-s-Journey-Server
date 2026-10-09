namespace SurvivalsJourneyServer.Data.Persistence;

public enum EntityChange : byte
{
    Added,
    Modified,
    Removed,
}

internal static class EntityChanges
{
    /// <summary>
    /// Gộp hai thay đổi liên tiếp của cùng một dòng (previous xảy ra trước next).
    /// Trả về null khi hai thay đổi triệt tiêu nhau (thêm rồi xóa trong cùng chu kỳ).
    /// </summary>
    public static EntityChange? Merge(EntityChange previous, EntityChange next)
    {
        return previous switch
        {
            EntityChange.Added => next == EntityChange.Removed ? null : EntityChange.Added,
            // Dòng đã có trong DB: xóa rồi thêm lại chỉ cần UPDATE.
            EntityChange.Removed => next == EntityChange.Removed ? EntityChange.Removed : EntityChange.Modified,
            _ => next == EntityChange.Removed ? EntityChange.Removed : EntityChange.Modified,
        };
    }
}
