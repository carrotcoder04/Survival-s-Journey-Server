using SurvivalsJourneyServer.Data.Models;

namespace SurvivalsJourneyServer.Game;

/// <summary>
/// Tạo nhân vật mới với chỉ số khởi đầu. Giá trị mặc định khớp Gameplay.Stats.CharacterStatDefaults bên client;
/// muốn chỉnh chỉ số ban đầu thì sửa ở đây.
/// </summary>
public sealed class CharacterFactory
{
    public Character Create(int userId, string name)
    {
        return new Character
        {
            UserId = userId,
            Name = name,
            Level = 1,
            Stats = new CharacterStats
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
            CreatedAt = DateTime.UtcNow,
        };
    }
}
