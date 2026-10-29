using SurvivalsJourneyServer.Data.Models;

namespace SurvivalsJourneyServer.Data.GameData;

public sealed class ItemTemplateCache : DataCache<ushort, ItemTemplate>
{
    protected override ushort KeyOf(ItemTemplate value) => value.Id;

    /// <summary>Item đang load giữ tham chiếu tới template cũ, nên nạp lại thì chép dữ liệu mới vào chính object đó.</summary>
    protected override ItemTemplate Merge(ItemTemplate current, ItemTemplate loaded)
    {
        current.CopyDataFrom(loaded);
        return current;
    }

    protected override void Validate(IReadOnlyDictionary<ushort, ItemTemplate> loaded)
    {
        foreach (var template in loaded.Values)
        {
            if (template.MaxStack < 1)
            {
                throw new InvalidOperationException(
                    $"ItemTemplate {template.Id} ({template.Name}) có MaxStack = {template.MaxStack}, phải >= 1");
            }
        }
    }
}
