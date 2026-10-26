namespace SurvivalsJourneyServer.Data.Models;

/// <summary>
/// Ô trang bị. Item đang mặc có Container = Equipped và Slot = giá trị enum này.
/// Phải giữ đúng thứ tự với enum tương ứng bên client.
/// </summary>
public enum EquipSlot : byte
{
    Weapon,
    Armor,
    Accessory,
}
