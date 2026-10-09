namespace SurvivalsJourneyServer.Network.Session;

public sealed class ClientStateHandler : MessageStateHandler<MessageTag, ClientStateId>
{
    public override void OnDisconnect(IProtocol<MessageTag> protocol)
    {
        if (State is IClientState state)
        {
            state.OnDisconnect(protocol);
        }
    }
}
