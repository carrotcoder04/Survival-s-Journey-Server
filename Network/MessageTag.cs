namespace SurvivalsJourneyServer.Network;

public enum MessageTag : ushort
{
    /// <summary>Request và response dùng chung tag này.</summary>
    Ping = 10,
    Pause = 11,

    Connect = 21,
    ConnectResult = 22,

    ChangeLanguage = 30,

    /// <summary>Request và response dùng chung tag (AuthRequest / AuthResult).</summary>
    Login = 40,
    Register = 41,

    // CharacterState. Request và response dùng chung tag.
    GetCharacter = 50,
    CreateCharacter = 51,
    EnterGame = 52,

    // GameState: chỉ dữ liệu bền (profile, kết quả trận, kho đồ...). Gameplay trong trận do Photon lo.
    // Request và response dùng chung tag.
    GetCombatStats = 60,
    MoveItem = 61,
    SplitItem = 62,
    DiscardItem = 63,
    EquipItem = 64,
    UnequipItem = 65,
}
