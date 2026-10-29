using MemoryPack;

namespace SurvivalsJourneyServer.Data.Models;

/// <summary>
/// Chỉ số gốc của nhân vật, mỗi cột ứng với một giá trị của Gameplay.Stats.CharacterStatId bên client
/// (cùng tên, cùng đơn vị). Thêm chỉ số mới bên client thì thêm cột ở đây và một migration.
/// </summary>
[MemoryPackable]
public partial class CharacterStats
{
    [MemoryPackIgnore]
    public int CharId { get; set; }
    public float MaxHealth { get; set; }
    public float MaxMana { get; set; }
    public float Attack { get; set; }
    public float Defense { get; set; }
    /// <summary>Tỉ lệ 0..1.</summary>
    public float CritRate { get; set; }
    /// <summary>Hệ số nhân, 1.5 = 150%.</summary>
    public float CritDamage { get; set; }
    public float AttackSpeed { get; set; }
    public float MoveSpeed { get; set; }
    /// <summary>Tỉ lệ 0..1.</summary>
    public float CooldownReduction { get; set; }
    /// <summary>Hệ số nhân, 1 = 100%.</summary>
    public float SkillDamage { get; set; }
    /// <summary>Máu hồi mỗi giây.</summary>
    public float HealthRegen { get; set; }
    /// <summary>Mana hồi mỗi giây.</summary>
    public float ManaRegen { get; set; }
    /// <summary>Tỉ lệ 0..1 sát thương gây ra được hồi thành máu.</summary>
    public float LifeSteal { get; set; }
    /// <summary>Tỉ lệ 0..1 né đòn đánh của quái.</summary>
    public float DodgeRate { get; set; }
}
