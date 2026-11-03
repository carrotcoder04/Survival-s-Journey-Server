using Microsoft.Extensions.Options;
using SurvivalsJourneyServer.Configuration;
using SurvivalsJourneyServer.Data.Items;
using SurvivalsJourneyServer.Data.Models;
using SurvivalsJourneyServer.Exceptions;
using SurvivalsJourneyServer.Game.Stats;
using SurvivalsJourneyServer.Localizations;

namespace SurvivalsJourneyServer.Game.Inventory;

/// <summary>
/// Mọi thao tác với túi, kho và đồ đang mặc của nhân vật. Không biết gì về mạng: request của client
/// và các hệ thống khác (phần thưởng, shop, chế tạo) đều gọi vào đây.
/// Quy tắc: mỗi ô của một container chỉ có một item; Slot của đồ đang mặc là <see cref="EquipSlot"/>.
/// Mỗi method chạy trọn trong lock <see cref="Character.Sync"/>, kiểm tra hết rồi mới sửa,
/// nên lỗi giữa chừng (<see cref="InvalidException"/>) không để lại trạng thái dở dang.
/// </summary>
public sealed class InventoryService(
    ItemFactory items,
    CombatStatsCalculator stats,
    IOptionsMonitor<InventoryOptions> options)
{
    /// <summary>Chuyển item trong túi/kho sang ô khác. Ô đích có item cùng loại thì gộp, khác loại thì đổi chỗ.</summary>
    public InventoryChange Move(Character character, uint itemId, ContainerType container, ushort slot)
    {
        lock (character.Sync)
        {
            var change = new InventoryChange();
            var item = FindStored(character, itemId);
            EnsureStorageSlot(character, container, slot);
            if (item.Container == container && item.Slot == slot)
            {
                return Finish(character, change);
            }

            var target = At(character, container, slot);
            if (target == null)
            {
                Place(character, change, item, container, slot);
            }
            else if (CanMerge(item, target))
            {
                var moved = Math.Min(item.Quantity, target.Template.MaxStack - target.Quantity);
                if (moved == 0)
                {
                    // Ô đích đã đầy chồng: đổi chỗ như item khác loại.
                    Swap(character, change, item, target);
                }
                else
                {
                    target.Quantity += moved;
                    Modified(character, change, target);
                    TakeQuantity(character, change, item, moved);
                }
            }
            else
            {
                Swap(character, change, item, target);
            }

            return Finish(character, change);
        }
    }

    /// <summary>Tách <paramref name="quantity"/> từ một chồng sang ô trống.</summary>
    public InventoryChange Split(Character character, uint itemId, int quantity, ContainerType container, ushort slot)
    {
        lock (character.Sync)
        {
            var change = new InventoryChange();
            var item = FindStored(character, itemId);
            EnsureStorageSlot(character, container, slot);
            if (quantity < 1 || quantity >= item.Quantity)
            {
                throw new InvalidException(TextKeys.InventoryInvalidQuantity);
            }

            if (At(character, container, slot) != null)
            {
                throw new InvalidException(TextKeys.InventorySlotOccupied);
            }

            var part = items.Create(item.TemplateId, quantity, container, slot);
            item.Quantity -= quantity;
            Modified(character, change, item);
            Added(character, change, part);
            return Finish(character, change);
        }
    }

    /// <summary>Vứt bỏ một phần hoặc cả chồng. Không vứt được đồ đang mặc.</summary>
    public InventoryChange Discard(Character character, uint itemId, int quantity)
    {
        lock (character.Sync)
        {
            var change = new InventoryChange();
            var item = FindStored(character, itemId);
            if (quantity < 1 || quantity > item.Quantity)
            {
                throw new InvalidException(TextKeys.InventoryInvalidQuantity);
            }

            TakeQuantity(character, change, item, quantity);
            return Finish(character, change);
        }
    }

    /// <summary>Mặc item từ túi. Ô trang bị đang có đồ thì đồ cũ về đúng ô túi của item mới.</summary>
    public InventoryChange Equip(Character character, uint itemId)
    {
        lock (character.Sync)
        {
            var change = new InventoryChange();
            var item = Find(character, itemId);
            if (item.Container == ContainerType.Equipped)
            {
                return Finish(character, change);
            }

            if (item.Container != ContainerType.Bag || item.Template.EquipSlot is not { } equipSlot)
            {
                throw new InvalidException(TextKeys.InventoryCannotEquip);
            }

            if (character.Level < item.Template.RequiredLevel)
            {
                throw new InvalidException(TextKeys.InventoryLevelRequired, item.Template.RequiredLevel);
            }

            if (!item.Template.AllowsClass(character.Class))
            {
                throw new InvalidException(TextKeys.InventoryWrongClass);
            }

            var current = At(character, ContainerType.Equipped, (ushort)equipSlot);
            if (current != null)
            {
                Swap(character, change, item, current);
            }
            else
            {
                Place(character, change, item, ContainerType.Equipped, (ushort)equipSlot);
            }

            return Finish(character, change);
        }
    }

    /// <summary>Tháo đồ ở <paramref name="equipSlot"/> về ô trống đầu tiên của túi.</summary>
    public InventoryChange Unequip(Character character, EquipSlot equipSlot)
    {
        lock (character.Sync)
        {
            var change = new InventoryChange();
            if (!Enum.IsDefined(equipSlot))
            {
                throw new InvalidException(TextKeys.InventoryInvalidSlot);
            }

            var item = At(character, ContainerType.Equipped, (ushort)equipSlot)
                       ?? throw new InvalidException(TextKeys.InventorySlotEmpty);
            var free = FreeSlots(character, ContainerType.Bag).FirstOrDefault(-1);
            if (free < 0)
            {
                throw new InvalidException(TextKeys.InventoryBagFull);
            }

            Place(character, change, item, ContainerType.Bag, (ushort)free);
            return Finish(character, change);
        }
    }

    /// <summary>Túi còn đủ chỗ cho cả danh sách này không (dồn vào chồng có sẵn trước, rồi mới dùng ô trống).</summary>
    public bool CanAdd(Character character, IReadOnlyList<(ushort TemplateId, int Quantity)> rewards)
    {
        lock (character.Sync)
        {
            return SlotsNeeded(character, rewards) <= FreeSlots(character, ContainerType.Bag).Count();
        }
    }

    /// <summary>
    /// Thêm item vào túi (phần thưởng, mua shop, chế tạo...). Tất cả hoặc không: túi không đủ chỗ
    /// thì ném <see cref="InvalidException"/> và không thêm gì.
    /// </summary>
    public InventoryChange Add(Character character, IReadOnlyList<(ushort TemplateId, int Quantity)> rewards)
    {
        lock (character.Sync)
        {
            foreach (var (templateId, quantity) in rewards)
            {
                if (quantity < 1 || !items.Templates.Contains(templateId))
                {
                    throw new ArgumentException($"Phần thưởng không hợp lệ: template {templateId} x{quantity}", nameof(rewards));
                }
            }

            if (SlotsNeeded(character, rewards) > FreeSlots(character, ContainerType.Bag).Count())
            {
                throw new InvalidException(TextKeys.InventoryBagFull);
            }

            var change = new InventoryChange();
            AddCore(character, change, rewards);
            return Finish(character, change);
        }
    }

    /// <summary>
    /// Xóa hẳn các item trong túi theo Id rồi thêm <paramref name="give"/> trong một thao tác (ghép trang bị).
    /// Chỗ trống tính sau khi xóa. Tất cả hoặc không: lỗi thì ném <see cref="InvalidException"/> và không đổi gì.
    /// </summary>
    public InventoryChange Replace(
        Character character,
        IReadOnlyList<uint> removeIds,
        IReadOnlyList<(ushort TemplateId, int Quantity)> give)
    {
        lock (character.Sync)
        {
            var removed = removeIds.Distinct().Select(id => Find(character, id)).ToList();
            if (removed.Count != removeIds.Count || removed.Any(x => x.Container != ContainerType.Bag))
            {
                throw new InvalidException(TextKeys.InventoryInvalidQuantity);
            }

            if (SlotsNeeded(character, give) > FreeSlots(character, ContainerType.Bag).Count() + removed.Count)
            {
                throw new InvalidException(TextKeys.InventoryBagFull);
            }

            var change = new InventoryChange();
            foreach (var item in removed)
            {
                TakeQuantity(character, change, item, item.Quantity);
            }

            AddCore(character, change, give);
            return Finish(character, change);
        }
    }

    /// <summary>
    /// Trừ <paramref name="take"/> cái từ một chồng trong túi rồi thêm <paramref name="give"/> trong một thao tác (mở rương).
    /// Chỗ trống tính sau khi trừ. Tất cả hoặc không: lỗi thì ném <see cref="InvalidException"/> và không đổi gì.
    /// </summary>
    public InventoryChange Exchange(
        Character character,
        uint itemId,
        int take,
        IReadOnlyList<(ushort TemplateId, int Quantity)> give)
    {
        lock (character.Sync)
        {
            var item = Find(character, itemId);
            if (item.Container != ContainerType.Bag || take < 1 || take > item.Quantity)
            {
                throw new InvalidException(TextKeys.InventoryInvalidQuantity);
            }

            var freed = take == item.Quantity ? 1 : 0;
            if (SlotsNeeded(character, give) > FreeSlots(character, ContainerType.Bag).Count() + freed)
            {
                throw new InvalidException(TextKeys.InventoryBagFull);
            }

            var change = new InventoryChange();
            TakeQuantity(character, change, item, take);
            AddCore(character, change, give);
            return Finish(character, change);
        }
    }

    /// <summary>Tổng số lượng của một loại item trong túi (dùng cho chế tạo, nhiệm vụ thu thập...).</summary>
    public int Count(Character character, ushort templateId)
    {
        lock (character.Sync)
        {
            return character.Items
                .Where(x => x.Container == ContainerType.Bag && x.TemplateId == templateId)
                .Sum(x => x.Quantity);
        }
    }

    /// <summary>Trừ <paramref name="quantity"/> item một loại trong túi, lấy từ chồng nhỏ trước. Không đủ thì không trừ gì.</summary>
    public InventoryChange Remove(Character character, ushort templateId, int quantity)
    {
        lock (character.Sync)
        {
            if (quantity < 1 || Count(character, templateId) < quantity)
            {
                throw new InvalidException(TextKeys.InventoryInvalidQuantity);
            }

            var change = new InventoryChange();
            var stacks = character.Items
                .Where(x => x.Container == ContainerType.Bag && x.TemplateId == templateId)
                .OrderBy(x => x.Quantity)
                .ToList();
            var left = quantity;
            foreach (var stack in stacks)
            {
                var taken = Math.Min(left, stack.Quantity);
                TakeQuantity(character, change, stack, taken);
                left -= taken;
                if (left == 0)
                {
                    break;
                }
            }

            return Finish(character, change);
        }
    }

    /// <summary>
    /// Trừ nguyên liệu trong túi rồi sửa một item (nâng cấp) trong một thao tác. Không đủ nguyên liệu thì
    /// ném <see cref="InvalidException"/> và không đổi gì. Item đang mặc thì kết quả kèm chỉ số chiến đấu mới.
    /// </summary>
    public InventoryChange ConsumeAndModify(
        Character character,
        IReadOnlyList<(ushort TemplateId, int Quantity)> take,
        uint itemId,
        Action<Item> modify)
    {
        lock (character.Sync)
        {
            var item = Find(character, itemId);
            if (take.Any(x => x.TemplateId == item.TemplateId))
            {
                throw new ArgumentException("Nguyên liệu không được cùng loại với item được sửa", nameof(take));
            }

            if (take.Any(x => x.Quantity < 0 || Count(character, x.TemplateId) < x.Quantity))
            {
                throw new InvalidException(TextKeys.InventoryInvalidQuantity);
            }

            var change = new InventoryChange();
            foreach (var (templateId, quantity) in take.Where(x => x.Quantity > 0))
            {
                var left = quantity;
                var stacks = character.Items
                    .Where(x => x.Container == ContainerType.Bag && x.TemplateId == templateId)
                    .OrderBy(x => x.Quantity)
                    .ToList();
                foreach (var stack in stacks)
                {
                    var taken = Math.Min(left, stack.Quantity);
                    TakeQuantity(character, change, stack, taken);
                    left -= taken;
                    if (left == 0)
                    {
                        break;
                    }
                }
            }

            modify(item);
            Modified(character, change, item);
            TrackEquipment(change, item.Container, item.Container);
            return Finish(character, change);
        }
    }

    /// <summary>Chỉ số chiến đấu hiện tại (gốc + trang bị).</summary>
    public CharacterStats CombatStats(Character character)
    {
        lock (character.Sync)
        {
            return stats.Calculate(character);
        }
    }

    /// <summary>Thêm vào túi, gọi sau khi đã kiểm tra đủ chỗ.</summary>
    private void AddCore(Character character, InventoryChange change, IReadOnlyList<(ushort TemplateId, int Quantity)> rewards)
    {
        var free = new Queue<int>(FreeSlots(character, ContainerType.Bag));
        foreach (var (templateId, quantity) in rewards)
        {
            var template = items.Templates.Get(templateId);
            var left = quantity;
            foreach (var stack in OpenStacks(character, template))
            {
                var moved = Math.Min(left, template.MaxStack - stack.Quantity);
                stack.Quantity += moved;
                Modified(character, change, stack);
                left -= moved;
                if (left == 0)
                {
                    break;
                }
            }

            while (left > 0)
            {
                var count = Math.Min(left, template.MaxStack);
                Added(character, change, items.Create(templateId, count, ContainerType.Bag, (ushort)free.Dequeue()));
                left -= count;
            }
        }
    }

    private InventoryChange Finish(Character character, InventoryChange change)
        => change.Capture(character, change.EquipmentChanged ? stats.Calculate(character) : null);

    private static Item Find(Character character, uint itemId)
        => character.Items.FirstOrDefault(x => x.Id == itemId)
           ?? throw new InvalidException(TextKeys.InventoryItemNotFound);

    /// <summary>Item trong túi hoặc kho; đồ đang mặc phải tháo ra trước.</summary>
    private static Item FindStored(Character character, uint itemId)
    {
        var item = Find(character, itemId);
        return item.Container == ContainerType.Equipped
            ? throw new InvalidException(TextKeys.InventoryItemEquipped)
            : item;
    }

    private static Item? At(Character character, ContainerType container, ushort slot)
        => character.Items.FirstOrDefault(x => x.Container == container && x.Slot == slot);

    private int Capacity(Character character, ContainerType container) => container switch
    {
        ContainerType.Bag => options.CurrentValue.BagSize,
        ContainerType.Warehouse => WarehouseSlots(character),
        _ => 0,
    };

    /// <summary>Số ô kho ban đầu (chưa mở rộng).</summary>
    public int BaseWarehouseSlots => options.CurrentValue.WarehouseSize;

    /// <summary>Số ô kho của nhân vật: phần đã mở rộng, không ít hơn số ô ban đầu.</summary>
    public int WarehouseSlots(Character character) => Math.Max(options.CurrentValue.WarehouseSize, character.WarehouseSlots);

    private void EnsureStorageSlot(Character character, ContainerType container, ushort slot)
    {
        if (slot >= Capacity(character, container))
        {
            throw new InvalidException(TextKeys.InventoryInvalidSlot);
        }
    }

    private IEnumerable<int> FreeSlots(Character character, ContainerType container)
    {
        var used = character.Items.Where(x => x.Container == container).Select(x => (int)x.Slot).ToHashSet();
        return Enumerable.Range(0, Capacity(character, container)).Where(slot => !used.Contains(slot));
    }

    /// <summary>Chồng có sẵn trong túi còn chỗ, chồng nhiều nhất trước để dồn cho gọn.</summary>
    private static IEnumerable<Item> OpenStacks(Character character, ItemTemplate template)
    {
        if (!template.IsStackable)
        {
            return [];
        }

        return character.Items
            .Where(x => x.Container == ContainerType.Bag
                        && x.TemplateId == template.Id
                        && x.Attrs == null
                        && x.Quantity < template.MaxStack)
            .OrderByDescending(x => x.Quantity)
            .ThenBy(x => x.Slot)
            .ToList();
    }

    private int SlotsNeeded(Character character, IReadOnlyList<(ushort TemplateId, int Quantity)> rewards)
    {
        var needed = 0;
        // Gộp theo template để hai dòng cùng loại không cùng tính chỗ trống của một chồng.
        foreach (var group in rewards.GroupBy(x => x.TemplateId))
        {
            var template = items.Templates.Get(group.Key);
            var left = group.Sum(x => x.Quantity);
            left -= OpenStacks(character, template).Sum(x => template.MaxStack - x.Quantity);
            if (left > 0)
            {
                needed += (left + template.MaxStack - 1) / template.MaxStack;
            }
        }

        return needed;
    }

    private static bool CanMerge(Item source, Item target)
        => source.TemplateId == target.TemplateId
           && source.Template.IsStackable
           && source.Attrs == null
           && target.Attrs == null;

    private static void Place(Character character, InventoryChange change, Item item, ContainerType container, ushort slot)
    {
        TrackEquipment(change, item.Container, container);
        item.Container = container;
        item.Slot = slot;
        Modified(character, change, item);
    }

    private static void Swap(Character character, InventoryChange change, Item a, Item b)
    {
        TrackEquipment(change, a.Container, b.Container);
        (a.Container, b.Container) = (b.Container, a.Container);
        (a.Slot, b.Slot) = (b.Slot, a.Slot);
        Modified(character, change, a);
        Modified(character, change, b);
    }

    private static void TrackEquipment(InventoryChange change, ContainerType from, ContainerType to)
    {
        if (from == ContainerType.Equipped || to == ContainerType.Equipped)
        {
            change.EquipmentChanged = true;
        }
    }

    /// <summary>Bớt số lượng, hết thì xóa item.</summary>
    private static void TakeQuantity(Character character, InventoryChange change, Item item, int quantity)
    {
        if (quantity >= item.Quantity)
        {
            character.Tracking.Items.Remove(item);
            change.Deleted(item);
            return;
        }

        item.Quantity -= quantity;
        Modified(character, change, item);
    }

    private static void Modified(Character character, InventoryChange change, Item item)
    {
        character.Tracking.Items.MarkChanged(item);
        change.Changed(item);
    }

    private static void Added(Character character, InventoryChange change, Item item)
    {
        character.Tracking.Items.Add(item);
        change.Changed(item);
    }
}
