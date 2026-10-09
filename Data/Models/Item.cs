using System.ComponentModel.DataAnnotations.Schema;
using MemoryPack;

namespace SurvivalsJourneyServer.Data.Models;
[MemoryPackable]
public partial class Item
{
    public uint Id { get; set; }
    [MemoryPackIgnore]
    public int OwnerId { get; set; }
    public ushort TemplateId { get; set; }
    [MemoryPackIgnore]
    [NotMapped]
    public ItemTemplate Template { get; set; } = null!;
    public ContainerType Container { get; set; }
    public ushort Slot { get; set; }
    public int Quantity { get; set; } = 1;
    public ItemAttrs? Attrs { get; set; }
}