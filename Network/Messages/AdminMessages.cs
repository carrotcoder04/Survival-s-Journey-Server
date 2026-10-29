using MemoryPack;
using SurvivalsJourneyServer.Data.Models;

namespace SurvivalsJourneyServer.Network.Messages;

public enum CheatType : byte
{
    Item,
    Currency,
}

/// <summary>Trả lời MessageTag.GetAdminInfo (request là EmptyMessage).</summary>
[MemoryPackable]
public partial class AdminInfo
{
    public bool IsAdmin { get; set; }
}

/// <summary>
/// Request MessageTag.Cheat, trả lời là InventoryResult. Item: thêm <see cref="Amount"/> cái <see cref="TemplateId"/>;
/// Currency: cộng (dương) hoặc trừ (âm) <see cref="Amount"/> <see cref="Currency"/>.
/// </summary>
[MemoryPackable]
public partial class CheatRequest
{
    public CheatType Type { get; set; }
    public ushort TemplateId { get; set; }
    public CurrencyType Currency { get; set; }
    public long Amount { get; set; }
}
