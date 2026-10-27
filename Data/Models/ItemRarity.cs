namespace SurvivalsJourneyServer.Data.Models;

/// <summary>Độ hiếm của vật phẩm. Giữ đúng thứ tự với Data.Models.ItemRarity bên client.</summary>
public enum ItemRarity : byte
{
    Common,
    Rare,
    Epic,
    Legendary,
}
