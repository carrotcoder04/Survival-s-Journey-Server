namespace SurvivalsJourneyServer.Data.Persistence;

/// <summary>
/// Đối tượng được lưu write-behind bởi <see cref="PersistenceService"/> (nhân vật, sau này có thể là bang hội...).
/// </summary>
public interface IPersistentEntity
{
    /// <summary>Khóa duy nhất trong cùng loại đối tượng, ví dụ Id nhân vật.</summary>
    object PersistenceKey { get; }

    PersistenceState Persistence { get; }
}
