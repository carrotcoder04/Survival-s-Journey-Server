using SurvivalsJourneyServer.Data.GameData;
using SurvivalsJourneyServer.Data.Ids;
using SurvivalsJourneyServer.Data.Models;

namespace SurvivalsJourneyServer.Data.Items;

/// <summary>
/// Điểm duy nhất để tạo Item: cấp Id, gắn Template và kiểm tra số lượng.
/// Muốn thêm luật tạo item (thuộc tính ngẫu nhiên, độ bền mặc định...) thì sửa ở đây.
/// </summary>
public sealed class ItemFactory(ItemIdSequence ids, ItemTemplateCache templates)
{
    public ItemTemplateCache Templates { get; } = templates;

    public Item Create(ushort templateId, int quantity = 1, ContainerType container = ContainerType.Bag, ushort slot = 0)
    {
        var template = Templates.Get(templateId);
        if (quantity < 1 || quantity > template.MaxStack)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), quantity,
                $"Số lượng của {template.Name} phải từ 1 đến {template.MaxStack}");
        }

        return new Item
        {
            Id = ids.Next(),
            TemplateId = templateId,
            Template = template,
            Container = container,
            Slot = slot,
            Quantity = quantity,
        };
    }

    /// <summary>Gắn Template cho item vừa load từ DB (Template không được lưu trong bảng Item).</summary>
    public void BindTemplates(IEnumerable<Item> items)
    {
        foreach (var item in items)
        {
            item.Template = Templates.Get(item.TemplateId);
        }
    }
}
