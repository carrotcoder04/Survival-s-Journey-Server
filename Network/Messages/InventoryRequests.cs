using MemoryPack;
using SurvivalsJourneyServer.Data.Models;

namespace SurvivalsJourneyServer.Network.Messages;

/// <summary>MessageTag.MoveItem: chuyển item trong túi/kho sang ô khác (gộp nếu cùng loại, đổi chỗ nếu khác loại).</summary>
[MemoryPackable]
public partial class MoveItemRequest
{
    public uint ItemId { get; set; }
    public ContainerType Container { get; set; }
    public ushort Slot { get; set; }
}

/// <summary>MessageTag.SplitItem: tách Quantity từ một chồng sang ô trống.</summary>
[MemoryPackable]
public partial class SplitItemRequest
{
    public uint ItemId { get; set; }
    public int Quantity { get; set; }
    public ContainerType Container { get; set; }
    public ushort Slot { get; set; }
}

/// <summary>MessageTag.DiscardItem.</summary>
[MemoryPackable]
public partial class DiscardItemRequest
{
    public uint ItemId { get; set; }
    public int Quantity { get; set; }
}

/// <summary>MessageTag.EquipItem: mặc item trong túi vào ô trang bị theo loại của nó.</summary>
[MemoryPackable]
public partial class EquipItemRequest
{
    public uint ItemId { get; set; }
}

/// <summary>MessageTag.UnequipItem: tháo đồ ở ô trang bị về túi.</summary>
[MemoryPackable]
public partial class UnequipItemRequest
{
    public EquipSlot Slot { get; set; }
}
