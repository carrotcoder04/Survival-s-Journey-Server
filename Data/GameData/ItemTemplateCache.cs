using SurvivalsJourneyServer.Data.Models;

namespace SurvivalsJourneyServer.Data.GameData;

public sealed class ItemTemplateCache : DataCache<ushort, ItemTemplate>
{
    protected override ushort KeyOf(ItemTemplate value) => value.Id;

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
