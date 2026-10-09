using SurvivalsJourneyServer.Data.Models;

namespace SurvivalsJourneyServer.Network.Session.States;

/// <summary>
/// Đã chọn nhân vật: xử lý các request về dữ liệu bền của nhân vật (profile, kho đồ, kết quả trận...).
/// Gameplay trong trận (di chuyển, đánh nhau, phòng) do Photon Fusion lo, server không đồng bộ.
/// Thêm request mới: thêm tag trong <see cref="MessageTag"/> rồi thêm một nhánh trong <see cref="Handle"/>.
/// </summary>
public sealed class GameState(Client client, Character character) : IClientState
{
    public ClientStateId State => ClientStateId.Game;

    public Client Client { get; } = client;

    public Character Character { get; } = character;

    public void OnEnter()
    {
    }

    public void Handle(Message<MessageTag> message)
    {
    }

    public void OnDisconnect(IProtocol<MessageTag> protocol)
    {
    }

    public void OnLeave()
    {
    }
}
