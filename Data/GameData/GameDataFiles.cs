using System.Text.Json;
using SurvivalsJourneyServer.Data.Models;
using SurvivalsJourneyServer.Game.Shop;

namespace SurvivalsJourneyServer.Data.GameData;

/// <summary>
/// Định dạng file JSON do Item Editor của Unity xuất ra (JsonUtility: tên field camelCase, enum là số,
/// chỉ số bằng 0 nghĩa là không cộng). Đổi định dạng thì sửa cả ItemDataExporter bên Unity.
/// </summary>
public static class GameDataFiles
{
    public const string Items = "items.json";
    public const string Shop = "shop.json";

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static async Task<T?> ReadAsync<T>(string path, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<T>(stream, Options, cancellationToken);
    }
}

public sealed class ItemFile
{
    public List<ItemRow> Items { get; set; } = [];
}

public sealed class ItemRow
{
    public ushort Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public ItemType Type { get; set; }
    public int MaxStack { get; set; } = 1;
    public ItemRarity Rarity { get; set; }
    public int RequiredLevel { get; set; }
    public byte AllowedClasses { get; set; }
    public long SellPrice { get; set; }
    public StatRow? Stats { get; set; }

    public void CopyTo(ItemTemplate template)
    {
        template.Name = Name;
        template.Type = Type;
        template.MaxStack = MaxStack;
        template.Rarity = Rarity;
        template.RequiredLevel = RequiredLevel;
        template.AllowedClasses = AllowedClasses;
        template.SellPrice = SellPrice;
        template.BaseData = Stats?.ToBaseData();
    }
}

public sealed class StatRow
{
    public float MaxHealth { get; set; }
    public float MaxMana { get; set; }
    public float Attack { get; set; }
    public float Defense { get; set; }
    public float CritRate { get; set; }
    public float CritDamage { get; set; }
    public float AttackSpeed { get; set; }
    public float MoveSpeed { get; set; }
    public float CooldownReduction { get; set; }
    public float SkillDamage { get; set; }
    public float HealthRegen { get; set; }
    public float ManaRegen { get; set; }
    public float LifeSteal { get; set; }
    public float DodgeRate { get; set; }

    public ItemBaseData? ToBaseData()
    {
        var data = new ItemBaseData
        {
            MaxHealth = OrNull(MaxHealth),
            MaxMana = OrNull(MaxMana),
            Attack = OrNull(Attack),
            Defense = OrNull(Defense),
            CritRate = OrNull(CritRate),
            CritDamage = OrNull(CritDamage),
            AttackSpeed = OrNull(AttackSpeed),
            MoveSpeed = OrNull(MoveSpeed),
            CooldownReduction = OrNull(CooldownReduction),
            SkillDamage = OrNull(SkillDamage),
            HealthRegen = OrNull(HealthRegen),
            ManaRegen = OrNull(ManaRegen),
            LifeSteal = OrNull(LifeSteal),
            DodgeRate = OrNull(DodgeRate),
        };
        return data is { MaxHealth: null, MaxMana: null, Attack: null, Defense: null, CritRate: null, CritDamage: null,
            AttackSpeed: null, MoveSpeed: null, CooldownReduction: null, SkillDamage: null, HealthRegen: null,
            ManaRegen: null, LifeSteal: null, DodgeRate: null }
            ? null
            : data;
    }

    private static float? OrNull(float value) => value == 0 ? null : value;
}

public sealed class ShopFile
{
    public List<ShopEntry> Entries { get; set; } = [];
}
