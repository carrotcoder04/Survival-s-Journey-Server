using Microsoft.Extensions.Options;
using SurvivalsJourneyServer.Configuration;
using SurvivalsJourneyServer.Data.GameData;
using SurvivalsJourneyServer.Data.Models;
using SurvivalsJourneyServer.Exceptions;
using SurvivalsJourneyServer.Game.Currency;
using SurvivalsJourneyServer.Game.Inventory;
using SurvivalsJourneyServer.Localizations;
using Serilog;

namespace SurvivalsJourneyServer.Game.EquipmentFusion;

/// <summary>
/// Ghép trang bị: N món trong túi cùng loại (vũ khí/giáp/phụ kiện), cùng độ hiếm, chưa nâng cấp
/// đổi lấy một món ngẫu nhiên cùng loại ở độ hiếm kế tiếp, ưu tiên món hệ của nhân vật dùng được.
/// Luật từng bậc ở <see cref="FusionOptions"/>. Chạy trọn trong lock <see cref="Character.Sync"/>, kiểm tra hết rồi mới sửa.
/// </summary>
public sealed class FusionService(
    ItemTemplateCache templates,
    InventoryService inventory,
    CurrencyService currency,
    IOptionsMonitor<FusionOptions> options)
{
    public IReadOnlyList<FusionTier> Tiers => options.CurrentValue.Tiers;

    public FusionChange Fuse(Character character, uint[] itemIds)
    {
        lock (character.Sync)
        {
            var ids = itemIds.Distinct().ToArray();
            var selected = ids.Select(id => character.Items.FirstOrDefault(x => x.Id == id)).ToList();
            if (ids.Length < 2 || ids.Length != itemIds.Length
                || selected.Any(x => x == null || x.Container != ContainerType.Bag || x.Attrs != null || x.Template.EquipSlot == null))
            {
                throw new InvalidException(TextKeys.FusionInvalidItems);
            }

            var first = selected[0]!.Template;
            if (selected.Any(x => x!.Template.Type != first.Type || x.Template.Rarity != first.Rarity))
            {
                throw new InvalidException(TextKeys.FusionInvalidItems);
            }

            var tier = options.CurrentValue.TierOf(first.Rarity) ?? throw new InvalidException(TextKeys.FusionMaxRarity);
            if (ids.Length != tier.Count)
            {
                throw new InvalidException(TextKeys.FusionInvalidCount, tier.Count);
            }

            var candidates = Candidates(character, first.Type, first.Rarity);
            if (candidates.Count == 0)
            {
                throw new InvalidException(TextKeys.FusionNoResult);
            }

            // Spend ném lỗi đúng loại tiền khi không đủ; xóa N món nhả N ô nên thêm 1 món luôn đủ chỗ.
            currency.Spend(character, tier.Currency, tier.Cost);
            if (Random.Shared.NextDouble() < tier.SuccessRate)
            {
                var result = candidates[Random.Shared.Next(candidates.Count)];
                var change = inventory.Replace(character, ids, [(result.Id, 1)]);
                Log.Information("Character {Id} ghép {Count} {Rarity} {Type}: thành công, nhận {Template}",
                    character.Id, ids.Length, first.Rarity, first.Type, result.Id);
                return new FusionChange(change, true, result.Id);
            }

            var lost = ids[Random.Shared.Next(ids.Length)];
            var failed = inventory.Replace(character, [lost], []);
            Log.Information("Character {Id} ghép {Count} {Rarity} {Type}: thất bại, mất item {Item}",
                character.Id, ids.Length, first.Rarity, first.Type, lost);
            return new FusionChange(failed, false, 0);
        }
    }

    /// <summary>Trang bị cùng loại ở độ hiếm kế tiếp; có món hệ của nhân vật dùng được thì chỉ lấy các món đó.</summary>
    public List<ItemTemplate> Candidates(Character character, ItemType type, ItemRarity rarity)
    {
        var next = rarity + 1;
        var all = templates.All.Where(x => x.Type == type && x.Rarity == next).ToList();
        var usable = all.Where(x => x.AllowsClass(character.Class)).ToList();
        return usable.Count > 0 ? usable : all;
    }
}

/// <summary>Kết quả một lần ghép: thay đổi túi đồ, có thành công không và trang bị nhận được.</summary>
public sealed record FusionChange(InventoryChange Inventory, bool Fused, ushort ResultTemplateId);
