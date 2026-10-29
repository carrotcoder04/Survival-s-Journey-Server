namespace SurvivalsJourneyServer.Data.Models;

// Bản sao dùng cho lưu nền, tách khỏi object đang được game sửa.

public partial class CharacterStats
{
    internal CharacterStats CloneForSave(int charId)
    {
        var copy = (CharacterStats)MemberwiseClone();
        copy.CharId = charId;
        return copy;
    }

    internal CharacterStats Copy() => (CharacterStats)MemberwiseClone();
}

public partial class Item
{
    internal Item CloneForSave(int ownerId)
    {
        var copy = (Item)MemberwiseClone();
        copy.OwnerId = ownerId;
        copy.Template = null!;
        copy.Attrs = Attrs?.Clone();
        return copy;
    }

    /// <summary>Bản sao để gửi cho client, tách khỏi object game đang sửa.</summary>
    internal Item Copy()
    {
        var copy = (Item)MemberwiseClone();
        copy.Attrs = Attrs?.Clone();
        return copy;
    }
}

public partial class ItemAttrs
{
    internal ItemAttrs Clone() => (ItemAttrs)MemberwiseClone();
}

public partial class ItemTemplate
{
    /// <summary>Nạp lại dữ liệu tĩnh tại chỗ, giữ nguyên object mà các Item đang trỏ tới.</summary>
    internal void CopyDataFrom(ItemTemplate other)
    {
        Name = other.Name;
        Type = other.Type;
        MaxStack = other.MaxStack;
        Rarity = other.Rarity;
        RequiredLevel = other.RequiredLevel;
        AllowedClasses = other.AllowedClasses;
        SellPrice = other.SellPrice;
        BaseData = other.BaseData;
    }
}

public partial class ShopPurchase
{
    internal ShopPurchase CloneForSave(int characterId)
    {
        var copy = (ShopPurchase)MemberwiseClone();
        copy.CharacterId = characterId;
        return copy;
    }
}
