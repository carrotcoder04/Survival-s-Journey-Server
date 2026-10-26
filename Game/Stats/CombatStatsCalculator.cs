using SurvivalsJourneyServer.Data.Models;

namespace SurvivalsJourneyServer.Game.Stats;

/// <summary>
/// Tính chỉ số chiến đấu cuối cùng của nhân vật: chỉ số gốc cộng chỉ số của đồ đang mặc.
/// Đây là chỉ số vĩnh viễn; buff và nâng cấp tạm thời trong trận do Dedicated Server tự cộng thêm.
/// Thêm nguồn chỉ số mới (nâng cấp item, kỹ năng bị động...) thì sửa ở đây.
/// </summary>
public sealed class CombatStatsCalculator
{
    /// <summary>Gọi trong lock của nhân vật (<see cref="Character.Sync"/>).</summary>
    public CharacterStats Calculate(Character character)
    {
        var stats = character.Stats.Copy();
        foreach (var item in character.Items)
        {
            if (item.Container == ContainerType.Equipped && item.Template.BaseData is { } bonus)
            {
                Add(stats, bonus);
            }
        }

        // Các chỉ số dạng tỉ lệ 0..1, xem CharacterStats.
        stats.CritRate = Math.Clamp(stats.CritRate, 0f, 1f);
        stats.CooldownReduction = Math.Clamp(stats.CooldownReduction, 0f, 1f);
        return stats;
    }

    public CharacterCombatSnapshot CreateSnapshot(Character character)
    {
        lock (character.Sync)
        {
            return new CharacterCombatSnapshot
            {
                CharId = character.Id,
                Name = character.Name,
                Level = character.Level,
                Stats = Calculate(character),
                Equipment = character.Items
                    .Where(x => x.Container == ContainerType.Equipped)
                    .OrderBy(x => x.Slot)
                    .Select(x => new EquippedItemInfo
                    {
                        Slot = (EquipSlot)x.Slot,
                        ItemId = x.Id,
                        TemplateId = x.TemplateId,
                        Level = x.Attrs?.Level ?? 0,
                    })
                    .ToArray(),
                CreatedAt = DateTime.UtcNow,
            };
        }
    }

    private static void Add(CharacterStats stats, ItemBaseData bonus)
    {
        stats.MaxHealth += bonus.MaxHealth ?? 0f;
        stats.MaxMana += bonus.MaxMana ?? 0f;
        stats.Attack += bonus.Attack ?? 0f;
        stats.Defense += bonus.Defense ?? 0f;
        stats.CritRate += bonus.CritRate ?? 0f;
        stats.CritDamage += bonus.CritDamage ?? 0f;
        stats.AttackSpeed += bonus.AttackSpeed ?? 0f;
        stats.MoveSpeed += bonus.MoveSpeed ?? 0f;
        stats.CooldownReduction += bonus.CooldownReduction ?? 0f;
        stats.SkillDamage += bonus.SkillDamage ?? 0f;
    }
}
