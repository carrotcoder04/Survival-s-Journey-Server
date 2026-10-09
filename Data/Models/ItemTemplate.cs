using MemoryPack;

namespace SurvivalsJourneyServer.Data.Models;

[MemoryPackable]
public partial class ItemTemplate
{
    public ushort Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public ItemType Type { get; set; }
    public int MaxStack { get; set; }
    public ItemBaseData? BaseData { get; set; }
}
