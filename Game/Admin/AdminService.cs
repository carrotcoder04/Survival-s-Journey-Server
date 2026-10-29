using Microsoft.Extensions.Options;
using SurvivalsJourneyServer.Configuration;
using SurvivalsJourneyServer.Data.GameData;
using SurvivalsJourneyServer.Data.Models;
using SurvivalsJourneyServer.Exceptions;
using SurvivalsJourneyServer.Game.Currency;
using SurvivalsJourneyServer.Game.Inventory;
using SurvivalsJourneyServer.Localizations;
using Serilog;

namespace SurvivalsJourneyServer.Game.Admin;

/// <summary>
/// Lệnh cheat cho admin (<see cref="AdminOptions"/>): thêm item vào túi, cộng/trừ vàng và kim cương.
/// Nơi gọi phải kiểm tra <see cref="IsAdmin"/>; mọi lệnh đều ghi log để truy vết.
/// </summary>
public sealed class AdminService(
    InventoryService inventory,
    CurrencyService currency,
    ItemTemplateCache templates,
    IOptionsMonitor<AdminOptions> options)
{
    public bool IsAdmin(int? userId) => options.CurrentValue.IsAdmin(userId);

    /// <summary>Thêm <paramref name="quantity"/> item vào túi; túi không đủ chỗ thì không thêm gì.</summary>
    public InventoryChange GiveItem(Character character, int userId, ushort templateId, int quantity)
    {
        if (!templates.TryGet(templateId, out var template))
        {
            throw new InvalidException(TextKeys.InventoryItemNotFound);
        }

        if (quantity < 1 || quantity > options.CurrentValue.MaxItemQuantity)
        {
            throw new InvalidException(TextKeys.InventoryInvalidQuantity);
        }

        var change = inventory.Add(character, [(templateId, quantity)]);
        Log.Warning("Admin {UserId}: character {Id} nhận {Quantity} x {Template} ({Name})",
            userId, character.Id, quantity, templateId, template.Name);
        return change;
    }

    /// <summary>Số dương là cộng, số âm là trừ (không đủ thì báo lỗi, không trừ gì).</summary>
    public InventoryChange ChangeCurrency(Character character, int userId, CurrencyType type, long amount)
    {
        if (!Enum.IsDefined(type) || amount == 0 || Math.Abs(amount) > options.CurrentValue.MaxCurrencyAmount)
        {
            throw new InvalidException(TextKeys.InventoryInvalidQuantity);
        }

        lock (character.Sync)
        {
            if (amount > 0)
            {
                currency.Add(character, type, amount);
            }
            else
            {
                currency.Spend(character, type, -amount);
            }

            Log.Warning("Admin {UserId}: character {Id} {Amount:+#;-#} {Currency}, còn {Balance}",
                userId, character.Id, amount, type, currency.Get(character, type));
            return new InventoryChange().Capture(character, null);
        }
    }
}
