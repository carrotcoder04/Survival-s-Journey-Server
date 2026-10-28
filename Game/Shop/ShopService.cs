using Microsoft.Extensions.Options;
using SurvivalsJourneyServer.Configuration;
using SurvivalsJourneyServer.Data.Models;
using SurvivalsJourneyServer.Exceptions;
using SurvivalsJourneyServer.Game.Currency;
using SurvivalsJourneyServer.Game.Inventory;
using SurvivalsJourneyServer.Localizations;

namespace SurvivalsJourneyServer.Game.Shop;

/// <summary>
/// Mua bán với shop. Giá và danh mục lấy từ <see cref="ShopCatalog"/>, client chỉ gửi Id món và số lượng.
/// Mỗi thao tác chạy trọn trong lock <see cref="Character.Sync"/> và kiểm tra hết trước khi sửa:
/// lỗi giữa chừng không trừ tiền mà không đưa đồ.
/// </summary>
public sealed class ShopService(
    ShopCatalog catalog,
    InventoryService inventory,
    CurrencyService currency,
    IOptionsMonitor<ShopOptions> options)
{
    /// <summary>Danh mục kèm số lần nhân vật đã mua trong kỳ hiện tại.</summary>
    public (ShopEntry Entry, int Bought)[] List(Character character)
    {
        lock (character.Sync)
        {
            return catalog.Entries.Select(x => (x, Bought(character, x))).ToArray();
        }
    }

    public ShopPurchaseChange Buy(Character character, ushort entryId, int quantity)
    {
        if (!catalog.TryGet(entryId, out var entry))
        {
            throw new InvalidException(TextKeys.ShopEntryNotFound);
        }

        if (quantity < 1 || quantity > options.CurrentValue.MaxBuyQuantity)
        {
            throw new InvalidException(TextKeys.ShopInvalidQuantity);
        }

        lock (character.Sync)
        {
            var bought = Bought(character, entry);
            if (entry.IsLimited && bought + quantity > entry.Limit)
            {
                throw new InvalidException(TextKeys.ShopLimitReached, Math.Max(0, entry.Limit - bought));
            }

            var cost = checked(entry.Price * quantity);
            IReadOnlyList<(ushort, int)> goods = [(entry.TemplateId, quantity)];
            if (!inventory.CanAdd(character, goods))
            {
                throw new InvalidException(TextKeys.InventoryBagFull);
            }

            // Spend ném lỗi đúng loại tiền khi không đủ; túi đã kiểm tra đủ chỗ nên Add sau đó không lỗi.
            currency.Spend(character, entry.Currency, cost);
            var change = inventory.Add(character, goods);
            if (entry.IsLimited)
            {
                Record(character, entry, bought + quantity);
            }

            return new ShopPurchaseChange(change, entry.Id, entry.IsLimited ? bought + quantity : 0);
        }
    }

    /// <summary>Bán item trong túi hoặc kho lấy vàng theo <see cref="ItemTemplate.SellPrice"/>.</summary>
    public InventoryChange Sell(Character character, uint itemId, int quantity)
    {
        lock (character.Sync)
        {
            var item = character.Items.FirstOrDefault(x => x.Id == itemId)
                       ?? throw new InvalidException(TextKeys.InventoryItemNotFound);
            if (item.Container == ContainerType.Equipped)
            {
                throw new InvalidException(TextKeys.InventoryItemEquipped);
            }

            if (item.Template.SellPrice <= 0)
            {
                throw new InvalidException(TextKeys.ShopCannotSell);
            }

            if (quantity < 1 || quantity > item.Quantity)
            {
                throw new InvalidException(TextKeys.InventoryInvalidQuantity);
            }

            // Cộng tiền trước để kết quả của Discard chụp được số vàng mới; Discard không còn lỗi nào ở đây.
            currency.AddGold(character, checked(item.Template.SellPrice * quantity));
            return inventory.Discard(character, itemId, quantity);
        }
    }

    private int Bought(Character character, ShopEntry entry)
    {
        if (!entry.IsLimited)
        {
            return 0;
        }

        var purchase = character.ShopPurchases.FirstOrDefault(x => x.EntryId == entry.Id);
        return purchase != null && purchase.Period == PeriodOf(entry) ? purchase.Count : 0;
    }

    private void Record(Character character, ShopEntry entry, int count)
    {
        var purchase = character.ShopPurchases.FirstOrDefault(x => x.EntryId == entry.Id);
        if (purchase == null)
        {
            character.Tracking.ShopPurchases.Add(new ShopPurchase
            {
                EntryId = entry.Id,
                Count = count,
                Period = PeriodOf(entry),
            });
            return;
        }

        purchase.Count = count;
        purchase.Period = PeriodOf(entry);
        character.Tracking.ShopPurchases.MarkChanged(purchase);
    }

    /// <summary>Kỳ hiện tại: số ngày tính theo giờ reset với giới hạn theo ngày, 0 với giới hạn trọn đời.</summary>
    private int PeriodOf(ShopEntry entry)
    {
        if (entry.LimitPeriod != ShopLimitPeriod.Daily)
        {
            return 0;
        }

        var local = DateTime.UtcNow.AddHours(options.CurrentValue.ResetUtcOffsetHours);
        return (int)(local.Ticks / TimeSpan.TicksPerDay);
    }
}

/// <summary>Kết quả một lần mua: thay đổi túi đồ và số lần đã mua món đó trong kỳ.</summary>
public sealed record ShopPurchaseChange(InventoryChange Inventory, ushort EntryId, int Bought);
