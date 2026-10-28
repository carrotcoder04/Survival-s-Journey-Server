using Microsoft.Extensions.Options;
using SurvivalsJourneyServer.Configuration;
using SurvivalsJourneyServer.Data.Models;
using SurvivalsJourneyServer.Exceptions;
using SurvivalsJourneyServer.Game.Currency;
using SurvivalsJourneyServer.Game.Inventory;
using SurvivalsJourneyServer.Localizations;
using Serilog;

namespace SurvivalsJourneyServer.Game.Upgrade;

/// <summary>
/// Nâng cấp trang bị (trong túi hoặc đang mặc) lên +1 theo <see cref="UpgradeOptions"/>: tốn Đá cường hóa và vàng,
/// có tỉ lệ thất bại; thất bại mất nguyên liệu, vàng và có thể tụt một cấp, không bao giờ mất đồ.
/// Chạy trọn trong lock <see cref="Character.Sync"/>, kiểm tra hết rồi mới sửa.
/// </summary>
public sealed class UpgradeService(
    InventoryService inventory,
    CurrencyService currency,
    IOptionsMonitor<UpgradeOptions> options)
{
    public UpgradeOptions Rules => options.CurrentValue;

    public UpgradeChange Upgrade(Character character, uint itemId)
    {
        var rules = options.CurrentValue;
        lock (character.Sync)
        {
            var item = character.Items.FirstOrDefault(x => x.Id == itemId)
                       ?? throw new InvalidException(TextKeys.InventoryItemNotFound);
            if (item.Template.EquipSlot == null || item.Container == ContainerType.Warehouse)
            {
                throw new InvalidException(TextKeys.UpgradeNotEquipment);
            }

            var level = item.Attrs?.Level ?? 0;
            var step = level < rules.MaxLevel ? rules.StepTo(level + 1) : null;
            if (step == null)
            {
                throw new InvalidException(TextKeys.UpgradeMaxLevel);
            }

            if (inventory.Count(character, rules.MaterialTemplateId) < step.Materials)
            {
                throw new InvalidException(TextKeys.UpgradeNotEnoughMaterials);
            }

            // Spend ném lỗi khi không đủ vàng; sau đó không còn lỗi nào.
            currency.SpendGold(character, step.Gold);
            var success = Random.Shared.NextDouble() < step.SuccessRate;
            var newLevel = success ? level + 1 : step.DropOnFail ? Math.Max(0, level - 1) : level;
            var change = inventory.ConsumeAndModify(character, [(rules.MaterialTemplateId, step.Materials)], item.Id,
                x => SetLevel(x, newLevel));
            Log.Information("Character {Id} nâng cấp item {Item} (template {Template}) +{From} -> +{To}: {Result}",
                character.Id, item.Id, item.TemplateId, level, newLevel, success ? "thành công" : "thất bại");
            return new UpgradeChange(change, success, newLevel);
        }
    }

    /// <summary>Cấp 0 thì bỏ Level; không còn thuộc tính nào thì Attrs = null để item lại ghép/gộp được.</summary>
    private static void SetLevel(Item item, int level)
    {
        if (level > 0)
        {
            item.Attrs ??= new ItemAttrs();
            item.Attrs.Level = (ushort)level;
            return;
        }

        if (item.Attrs == null)
        {
            return;
        }

        item.Attrs.Level = null;
        if (item.Attrs.Durability == null)
        {
            item.Attrs = null;
        }
    }
}

/// <summary>Kết quả một lần nâng cấp: thay đổi túi đồ, có thành công không và cấp hiện tại của món.</summary>
public sealed record UpgradeChange(InventoryChange Inventory, bool Upgraded, int Level);
