using SurvivalsJourneyServer.Game.Matches;
using SurvivalsJourneyServer.Network.Messages;

namespace SurvivalsJourneyServer.Network.Session.States;

/// <summary>
/// Kết nối của một Dedicated Server (Photon Fusion) đã đăng nhập bằng secret chung.
/// Server nhận phòng qua MessageTag.AssignMatch và báo lại trạng thái phòng; không có nhân vật hay dữ liệu bền.
/// Phiên đóng hẳn (hết thời gian chờ kết nối lại) thì phòng đang chạy trên server bị đóng.
/// </summary>
public sealed class GameServerState(Client client, GameServer server) : IClientState
{
    public ClientStateId State => ClientStateId.GameServer;

    public GameServer Server { get; } = server;

    private MatchService Matches => client.Server.Matches;

    public void OnEnter()
    {
    }

    public void Handle(Message<MessageTag> message)
    {
        switch (message.Tag)
        {
            case MessageTag.MatchReady when message.Reader.MemRead<MatchReadyMessage>() is { } ready:
                Matches.OnMatchReady(Server, ready);
                break;
            case MessageTag.MatchPlayers when message.Reader.MemRead<MatchPlayersMessage>() is { } players:
                Matches.OnMatchPlayers(Server, players);
                break;
            case MessageTag.MatchStarted when message.Reader.MemRead<MatchEventMessage>() is { } started:
                Matches.OnMatchStarted(Server, started);
                break;
            case MessageTag.MatchClosed when message.Reader.MemRead<MatchEventMessage>() is { } closed:
                Matches.OnMatchClosed(Server, closed);
                break;
        }
    }

    public void OnClosed()
    {
        Matches.UnregisterServer(Server);
    }

    public void OnDisconnect(IProtocol<MessageTag> protocol)
    {
    }

    public void OnLeave()
    {
    }
}
