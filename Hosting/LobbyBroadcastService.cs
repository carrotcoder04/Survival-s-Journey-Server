using SurvivalsJourneyServer.Game.Lobby;
using Serilog;

namespace SurvivalsJourneyServer.Hosting;

/// <summary>Mỗi 150 ms gửi các thay đổi ở map sảnh (ai vào, ai rời, ai đi) tới người cùng kênh.</summary>
public sealed class LobbyBroadcastService(LobbyService lobby) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(150);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    lobby.Tick();
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Gửi cập nhật sảnh thất bại");
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
    }
}
