using System.ComponentModel.DataAnnotations.Schema;
using MemoryPack;
using SurvivalsJourneyServer.Data.Persistence;

namespace SurvivalsJourneyServer.Data.Models;

public partial class Character : IPersistentEntity
{
    private CharacterTracking? tracking;

    /// <summary>
    /// Lock nghiệp vụ của nhân vật: mọi thao tác đọc-sửa túi đồ, trang bị, tiền phải chạy trong lock này,
    /// vì request của client và các nguồn khác (thưởng trận đấu...) có thể đến cùng lúc.
    /// </summary>
    [NotMapped]
    [MemoryPackIgnore]
    public Lock Sync { get; } = new();

    /// <summary>
    /// Đánh dấu thay đổi để lưu định kỳ. Quy ước: sửa giá trị trước rồi mới đánh dấu,
    /// khi đó thay đổi chắc chắn được lưu ở lần flush này hoặc lần sau.
    /// </summary>
    [NotMapped]
    [MemoryPackIgnore]
    public CharacterTracking Tracking =>
        LazyInitializer.EnsureInitialized(ref tracking, () => new CharacterTracking(this));

    object IPersistentEntity.PersistenceKey => Id;

    PersistenceState IPersistentEntity.Persistence => Tracking.State;

    /// <summary>Bản sao chỉ gồm cột của bảng Character, không kèm Stats/Items.</summary>
    internal Character CloneCore()
    {
        var copy = (Character)MemberwiseClone();
        copy.tracking = null;
        copy.Stats = null!;
        copy.Items = [];
        copy.ShopPurchases = [];
        return copy;
    }
}

/// <summary>
/// Các phần dữ liệu của nhân vật được lưu riêng, mỗi property là một phần.
/// Thêm dữ liệu mới (skill mở khóa, nâng cấp...): thêm một property ở đây và khởi tạo nó trong constructor,
/// không cần sửa <see cref="PersistenceService"/>.
/// </summary>
public sealed class CharacterTracking
{
    public PersistenceState State { get; } = new();

    /// <summary>Cột "nóng" của bảng Character: Level, Exp, Gold, Gem, WarehouseSlots.</summary>
    public TrackedRow<Character> Core { get; }

    /// <summary>Toàn bộ dòng CharacterStats.</summary>
    public TrackedRow<CharacterStats> Stats { get; }

    /// <summary>Item trong túi, kho và đang mặc. Item.Id phải được gán trước khi Add.</summary>
    public TrackedCollection<uint, Item> Items { get; }

    /// <summary>Số lần đã mua các món có giới hạn trong shop, khóa là Id của món.</summary>
    public TrackedCollection<ushort, ShopPurchase> ShopPurchases { get; }

    internal CharacterTracking(Character character)
    {
        Core = new TrackedRow<Character>(State, 
            () => character, 
            x => x.CloneCore(),
            nameof(Character.Level),
            nameof(Character.Exp),
            nameof(Character.Gold),
            nameof(Character.Gem),
            nameof(Character.WarehouseSlots));

        Stats = new TrackedRow<CharacterStats>(State, 
            () => character.Stats,
            x => x.CloneForSave(character.Id));

        Items = new TrackedCollection<uint, Item>(State,
            () => character.Items,
            x => x.Id,
            x => x.CloneForSave(character.Id),
            onAdd: x => x.OwnerId = character.Id);

        ShopPurchases = new TrackedCollection<ushort, ShopPurchase>(State,
            () => character.ShopPurchases,
            x => x.EntryId,
            x => x.CloneForSave(character.Id),
            onAdd: x => x.CharacterId = character.Id);
    }
}
