using Microsoft.Extensions.Options;
using SurvivalsJourneyServer.Configuration;
using SurvivalsJourneyServer.Data.GameData;
using SurvivalsJourneyServer.Data.Models;
using SurvivalsJourneyServer.Exceptions;
using SurvivalsJourneyServer.Game.Currency;
using SurvivalsJourneyServer.Game.Inventory;
using SurvivalsJourneyServer.Network.Messages;
using Serilog;

namespace SurvivalsJourneyServer.Game.Matches;

/// <summary>
/// Cộng phần thưởng cuối trận (Dedicated Server báo) vào nhân vật: vàng và item vào túi.
/// Không biết nhân vật online hay offline: nơi gọi đưa nhân vật đang dùng (RAM hoặc vừa load) rồi tự lưu.
/// Số liệu từ Dedicated Server vẫn bị giới hạn theo <see cref="MatchOptions"/>; template lạ bị bỏ qua.
/// </summary>
public sealed class MatchRewardService(
    InventoryService inventory,
    CurrencyService currency,
    ItemTemplateCache templates,
    IOptionsMonitor<MatchOptions> options)
{
    /// <summary>
    /// Cộng thưởng trong một lock của nhân vật. Túi không đủ chỗ cho tất cả thì thêm từng loại item còn vừa,
    /// loại không vừa ghi vào <see cref="MatchRewardResult.Lost"/>. Kết quả đã chụp lại, gửi đi được ngay.
    /// </summary>
    public MatchRewardResult Grant(Character character, MatchResultMessage report, MatchPlayerReward reward)
    {
        var matchId = report.MatchId;
        var victory = report.Victory;
        var rules = options.CurrentValue;
        var gold = Math.Clamp(reward.Gold, 0, rules.MaxRewardGold);
        var items = Sanitize(reward.Items, rules.MaxRewardItems);
        var result = new MatchRewardResult { MatchId = matchId, Victory = victory, RewardGold = gold };
        var changed = new Dictionary<uint, Item>();
        var granted = new List<MatchRewardItem>();
        var lost = new List<MatchRewardItem>();

        var removed = new HashSet<uint>();
        lock (character.Sync)
        {
            // Bình đã dùng trong trận trừ trước, nhả chỗ trong túi cho phần thưởng.
            Consume(character, reward.Consumed, changed, removed);
            currency.AddGold(character, gold);
            result.ExpGained = AddExp(character, rules, ExpOf(rules, report));
            if (!TryAdd(character, items, changed))
            {
                // Túi gần đầy: thêm từng loại, loại nào không vừa thì mất.
                foreach (var item in items)
                {
                    (TryAdd(character, [item], changed) ? granted : lost).Add(ToMessage(item));
                }
            }
            else
            {
                granted.AddRange(items.Select(ToMessage));
            }

            result.Success = true;
            result.Items = changed.Values.ToArray();
            result.Removed = removed.ToArray();
            result.Gold = character.Gold;
            result.Gem = character.Gem;
            result.Level = character.Level;
            result.Exp = character.Exp;
        }

        result.Rewards = granted.ToArray();
        result.Lost = lost.ToArray();
        Log.Information("Match {Match}: character {Id} nhận {Gold} vàng, {Exp} exp (cấp {Level}), {Items} item{Lost}",
            matchId, character.Id, gold, result.ExpGained, result.Level, granted.Sum(x => x.Quantity),
            lost.Count > 0 ? $", mất {lost.Sum(x => x.Quantity)} item vì túi đầy" : string.Empty);
        return result;
    }

    /// <summary>Exp của một trận, tính ở backend từ số đợt và cấp đội (không tin số exp từ Dedicated Server).</summary>
    private static long ExpOf(MatchOptions rules, MatchResultMessage report)
    {
        var waves = Math.Clamp(report.WavesCleared, 0, 200);
        var teamLevel = Math.Clamp(report.TeamLevel, 0, 100);
        var exp = waves * rules.ExpPerWave + teamLevel * rules.ExpPerTeamLevel;
        return (long)(exp * (report.Victory ? Math.Max(1f, rules.VictoryExpMultiplier) : 1f));
    }

    /// <summary>
    /// Cộng exp và lên cấp liên tiếp khi đủ (cấp N cần N × <see cref="MatchOptions.ExpPerLevelStep"/> exp).
    /// Đạt cấp tối đa thì không nhận thêm. Trả về exp thực sự nhận. Gọi trong lock của nhân vật.
    /// </summary>
    private static long AddExp(Character character, MatchOptions rules, long exp)
    {
        if (exp <= 0 || character.Level >= rules.MaxCharacterLevel)
        {
            return 0;
        }

        character.Exp += exp;
        while (character.Level < rules.MaxCharacterLevel
               && character.Exp >= (long)character.Level * Math.Max(1, rules.ExpPerLevelStep))
        {
            character.Exp -= (long)character.Level * Math.Max(1, rules.ExpPerLevelStep);
            character.Level++;
        }

        if (character.Level >= rules.MaxCharacterLevel)
        {
            character.Exp = 0;
        }

        character.Tracking.Core.MarkDirty();
        return exp;
    }

    /// <summary>Gộp các dòng cùng template, bỏ template lạ hoặc số lượng không hợp lệ, cắt theo tổng tối đa.</summary>
    private List<(ushort TemplateId, int Quantity)> Sanitize(MatchRewardItem[]? items, int maxTotal)
    {
        var merged = new List<(ushort TemplateId, int Quantity)>();
        var budget = Math.Max(0, maxTotal);
        foreach (var group in (items ?? []).Where(x => x.Quantity > 0).GroupBy(x => x.TemplateId))
        {
            if (!templates.TryGet(group.Key, out _))
            {
                Log.Warning("Phần thưởng trận có template lạ {Template}, bỏ qua", group.Key);
                continue;
            }

            var quantity = (int)Math.Min(group.Sum(x => (long)x.Quantity), budget);
            if (quantity < 1)
            {
                break;
            }

            merged.Add((group.Key, quantity));
            budget -= quantity;
        }

        return merged;
    }

    /// <summary>
    /// Trừ vật phẩm tiêu hao đã dùng trong trận. Chỉ loại Consumable; dùng nhiều hơn số đang có (đã dùng hết ở chỗ
    /// khác) thì trừ phần còn lại. Gọi trong lock của nhân vật.
    /// </summary>
    private void Consume(Character character, MatchRewardItem[]? consumed, Dictionary<uint, Item> changed, HashSet<uint> removed)
    {
        foreach (var group in (consumed ?? []).Where(x => x.Quantity > 0).GroupBy(x => x.TemplateId))
        {
            if (!templates.TryGet(group.Key, out var template) || template.Type != ItemType.Consumable)
            {
                Log.Warning("Character {Id} báo dùng {Template} không phải vật phẩm tiêu hao, bỏ qua", character.Id, group.Key);
                continue;
            }

            var quantity = (int)Math.Min(group.Sum(x => (long)x.Quantity), inventory.Count(character, group.Key));
            if (quantity < 1)
            {
                continue;
            }

            var change = inventory.Remove(character, group.Key, quantity);
            foreach (var item in change.Items)
            {
                changed[item.Id] = item;
            }

            foreach (var id in change.Removed)
            {
                changed.Remove(id);
                removed.Add(id);
            }
        }
    }

    private bool TryAdd(Character character, IReadOnlyList<(ushort TemplateId, int Quantity)> items, Dictionary<uint, Item> changed)
    {
        if (items.Count == 0)
        {
            return true;
        }

        try
        {
            foreach (var item in inventory.Add(character, items).Items)
            {
                changed[item.Id] = item;
            }

            return true;
        }
        catch (InvalidException)
        {
            return false;
        }
    }

    private static MatchRewardItem ToMessage((ushort TemplateId, int Quantity) item)
        => new() { TemplateId = item.TemplateId, Quantity = item.Quantity };
}
