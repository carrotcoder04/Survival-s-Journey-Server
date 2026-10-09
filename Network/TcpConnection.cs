namespace SurvivalsJourneyServer.Network;

public sealed class TcpConnection(System.Net.Sockets.TcpClient socket) : Tcp<MessageTag>(socket);
