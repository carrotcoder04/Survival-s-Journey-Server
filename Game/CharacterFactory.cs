using SurvivalsJourneyServer.Data.Models;

namespace SurvivalsJourneyServer.Game;

/// <summary>
/// Tạo nhân vật mới với chỉ số khởi đầu theo hệ. Hệ Warrior giữ đúng giá trị của
/// Gameplay.Stats.CharacterStatDefaults bên client; muốn chỉnh chỉ số ban đầu thì sửa ở đây.
/// </summary>
public sealed class CharacterFactory
{
    public Character Create(int userId, string name, CharacterClass characterClass)
    {
        return new Character
        {
            UserId = userId,
            Name = name,
            Class = characterClass,
            Level = 1,
            Stats = StartingStats(characterClass),
            CreatedAt = DateTime.UtcNow,
        };
    }

    // Số tạm để có khác biệt giữa các hệ, chưa cân bằng.
    private static CharacterStats StartingStats(CharacterClass characterClass) => characterClass switch
    {
        CharacterClass.Mage => new CharacterStats
        {
            MaxHealth = 80f,
            MaxMana = 150f,
            Attack = 8f,
            Defense = 3f,
            CritRate = 0.05f,
            CritDamage = 1.5f,
            AttackSpeed = 0.9f,
            MoveSpeed = 1.4f,
            CooldownReduction = 0.1f,
            SkillDamage = 1.3f,
        },
        CharacterClass.Archer => new CharacterStats
        {
            MaxHealth = 85f,
            MaxMana = 100f,
            Attack = 12f,
            Defense = 4f,
            CritRate = 0.1f,
            CritDamage = 1.6f,
            AttackSpeed = 1.2f,
            MoveSpeed = 1.6f,
            CooldownReduction = 0f,
            SkillDamage = 1f,
        },
        CharacterClass.Assassin => new CharacterStats
        {
            MaxHealth = 75f,
            MaxMana = 90f,
            Attack = 13f,
            Defense = 3f,
            CritRate = 0.2f,
            CritDamage = 1.8f,
            AttackSpeed = 1.3f,
            MoveSpeed = 1.8f,
            CooldownReduction = 0.05f,
            SkillDamage = 1f,
        },
        _ => new CharacterStats
        {
            MaxHealth = 100f,
            MaxMana = 100f,
            Attack = 10f,
            Defense = 5f,
            CritRate = 0.05f,
            CritDamage = 1.5f,
            AttackSpeed = 1f,
            MoveSpeed = 1.5f,
            CooldownReduction = 0f,
            SkillDamage = 1f,
        },
    };
}
