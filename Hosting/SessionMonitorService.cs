using SurvivalsJourneyServer.Network;
using Serilog;

namespace SurvivalsJourneyServer.Hosting;

/// <summary>Mỗi giây kiểm tra heartbeat và hết hạn phiên chờ kết nối lại.</summary>
public sealed class SessionMonitorService(TcpServer server) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    server.CheckSessions();
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Kiểm tra phiên thất bại");
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
    }
}
