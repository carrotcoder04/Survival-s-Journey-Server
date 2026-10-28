using Microsoft.Extensions.Options;
using SurvivalsJourneyServer.Configuration;
using SurvivalsJourneyServer.Data.Models;
using SurvivalsJourneyServer.Exceptions;
using SurvivalsJourneyServer.Game.Currency;
using SurvivalsJourneyServer.Game.Inventory;
using SurvivalsJourneyServer.Localizations;
using Serilog;

namespace SurvivalsJourneyServer.Game.Warehouse;

/// <summary>
/// Kho đồ: số ô kho của nhân vật và mở rộng bằng Gem theo <see cref="WarehouseOptions"/>.
/// Chuyển đồ giữa túi và kho dùng <see cref="InventoryService.Move"/> / Split như bình thường.
/// </summary>
public sealed class WarehouseService(
    InventoryService inventory,
    CurrencyService currency,
    IOptionsMonitor<WarehouseOptions> options)
{
    /// <summary>Gọi khi nạp nhân vật (trước khi theo dõi lưu): nhân vật cũ (0 ô) nhận số ô ban đầu.</summary>
    public void Normalize(Character character)
    {
        character.WarehouseSlots = inventory.WarehouseSlots(character);
    }

    public WarehouseState Info(Character character)
    {
        lock (character.Sync)
        {
            var rules = options.CurrentValue;
            var slots = inventory.WarehouseSlots(character);
            return new WarehouseState(slots, rules.MaxSlots, rules.SlotsPerExpand, NextCost(slots, rules));
        }
    }

    /// <summary>Mở rộng thêm <see cref="WarehouseOptions.SlotsPerExpand"/> ô (không vượt MaxSlots), trừ Gem.</summary>
    public (InventoryChange Inventory, WarehouseState Warehouse) Expand(Character character)
    {
        lock (character.Sync)
        {
            var rules = options.CurrentValue;
            var slots = inventory.WarehouseSlots(character);
            var cost = NextCost(slots, rules);
            if (cost == 0)
            {
                throw new InvalidException(TextKeys.WarehouseMaxSlots);
            }

            // Spend ném lỗi khi không đủ Gem, chưa đổi gì.
            currency.Spend(character, CurrencyType.Gem, cost);
            character.WarehouseSlots = Math.Min(rules.MaxSlots, slots + Math.Max(1, rules.SlotsPerExpand));
            character.Tracking.Core.MarkDirty();
            Log.Information("Character {Id} mở rộng kho {From} -> {To} ô, tốn {Cost} Gem",
                character.Id, slots, character.WarehouseSlots, cost);

            var state = new WarehouseState(character.WarehouseSlots, rules.MaxSlots, rules.SlotsPerExpand,
                NextCost(character.WarehouseSlots, rules));
            return (new InventoryChange().Capture(character, null), state);
        }
    }

    /// <summary>Giá lần mở rộng kế tiếp, 0 khi đã đủ MaxSlots.</summary>
    private long NextCost(int slots, WarehouseOptions rules)
    {
        if (slots >= rules.MaxSlots)
        {
            return 0;
        }

        var expanded = Math.Max(0, slots - inventory.BaseWarehouseSlots);
        var times = expanded / Math.Max(1, rules.SlotsPerExpand);
        return Math.Max(1, rules.FirstExpandCost + rules.CostStep * times);
    }
}

public sealed record WarehouseState(int Slots, int MaxSlots, int SlotsPerExpand, long NextExpandCost);
