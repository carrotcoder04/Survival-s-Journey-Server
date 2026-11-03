using Microsoft.Extensions.Options;
using SurvivalsJourneyServer.Configuration;
using SurvivalsJourneyServer.Data.GameData;
using SurvivalsJourneyServer.Data.Models;
using SurvivalsJourneyServer.Exceptions;
using SurvivalsJourneyServer.Game.Currency;
using SurvivalsJourneyServer.Game.Inventory;
using SurvivalsJourneyServer.Localizations;
using Serilog;

namespace SurvivalsJourneyServer.Game.GiftBox;

/// <summary>
/// Mở rương (item loại <see cref="ItemType.GiftBox"/>) trong túi: trừ rương, cộng vàng và item theo <see cref="GiftBoxOptions"/>.
/// Tất cả hoặc không: túi không đủ chỗ cho phần thưởng thì không mở và không trừ gì.
/// </summary>
public sealed class GiftBoxService(
    ItemTemplateCache templates,
    InventoryService inventory,
    CurrencyService currency,
    IOptionsMonitor<GiftBoxOptions> options)
{
    public GiftBoxChange Open(Character character, uint itemId, int count)
    {
        var rules = options.CurrentValue;
        lock (character.Sync)
        {
            var box = character.Items.FirstOrDefault(x => x.Id == itemId);
            if (box == null || box.Container != ContainerType.Bag)
            {
                throw new InvalidException(TextKeys.InventoryItemNotFound);
            }

            var rule = box.Template.Type == ItemType.GiftBox ? rules.Find(box.TemplateId) : null;
            if (rule == null)
            {
                throw new InvalidException(TextKeys.GiftBoxCannotOpen);
            }

            count = Math.Clamp(count, 1, Math.Min(box.Quantity, Math.Max(1, rules.MaxOpenPerRequest)));
            long gold = 0;
            var rewards = new Dictionary<ushort, int>();
            for (var opened = 0; opened < count; opened++)
            {
                gold += rule.GoldMax > rule.GoldMin ? Random.Shared.NextInt64(rule.GoldMin, rule.GoldMax + 1) : rule.GoldMin;
                for (var roll = 0; roll < rule.Rolls; roll++)
                {
                    if (Roll(character, rule) is { } drop)
                    {
                        rewards[drop.TemplateId] = rewards.GetValueOrDefault(drop.TemplateId) + drop.Quantity;
                    }
                }
            }

            var give = rewards.Select(x => (x.Key, x.Value)).ToList();
            var change = inventory.Exchange(character, box.Id, count, give);
            currency.AddGold(character, Math.Max(0, gold));
            Log.Information("Character {Id} mở {Count} {Box}: {Gold} vàng, {Items}",
                character.Id, count, box.TemplateId, gold, string.Join(", ", give.Select(x => $"{x.Key}x{x.Value}")));
            return new GiftBoxChange(change.Recapture(character), box.TemplateId, count, gold, give);
        }
    }

    private (ushort TemplateId, int Quantity)? Roll(Character character, GiftBoxRule rule)
    {
        var total = rule.Drops.Sum(x => Math.Max(0, x.Weight));
        if (total <= 0)
        {
            return null;
        }

        var pick = Random.Shared.Next(total);
        foreach (var drop in rule.Drops)
        {
            pick -= Math.Max(0, drop.Weight);
            if (pick >= 0)
            {
                continue;
            }

            var templateId = drop.TemplateId != 0 ? drop.TemplateId : RandomEquipment(character, drop.Rarity);
            if (templateId == 0 || !templates.Contains(templateId))
            {
                return null;
            }

            var quantity = drop.Max > drop.Min ? Random.Shared.Next(drop.Min, drop.Max + 1) : drop.Min;
            return quantity > 0 ? (templateId, quantity) : null;
        }

        return null;
    }

    /// <summary>Một trang bị độ hiếm <paramref name="rarity"/>; có món hệ của nhân vật dùng được thì chỉ lấy các món đó.</summary>
    private ushort RandomEquipment(Character character, ItemRarity rarity)
    {
        var all = templates.All.Where(x => x.EquipSlot != null && x.Rarity == rarity).ToList();
        var usable = all.Where(x => x.AllowsClass(character.Class)).ToList();
        var pool = usable.Count > 0 ? usable : all;
        return pool.Count > 0 ? pool[Random.Shared.Next(pool.Count)].Id : (ushort)0;
    }
}

/// <summary>Kết quả mở rương: thay đổi túi đồ (đã gồm vàng mới), rương đã mở và những gì nhận được.</summary>
public sealed record GiftBoxChange(
    InventoryChange Inventory,
    ushort BoxTemplateId,
    int Opened,
    long Gold,
    IReadOnlyList<(ushort TemplateId, int Quantity)> Rewards);
