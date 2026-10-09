using SurvivalsJourneyServer.Network;

namespace SurvivalsJourneyServer.Hosting;

public sealed class TcpHostedService(TcpServer server) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        server.Run();
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        server.Stop();
        return Task.CompletedTask;
    }
}
