namespace SurvivalsJourneyServer.Network.Session;

/// <summary>Các trạng thái của client sau khi handshake xong. Thêm state mới thì thêm vào đây.</summary>
public enum ClientStateId
{
    Auth,
    Character,
    Game,

    /// <summary>Kết nối của Dedicated Server, không phải người chơi.</summary>
    GameServer,
}
