using Microsoft.Extensions.Options;
using SurvivalsJourneyServer.Configuration;
using SurvivalsJourneyServer.Data.Persistence;
using Serilog;

namespace SurvivalsJourneyServer.Hosting;

/// <summary>
/// Lưu định kỳ theo Persistence:SaveIntervalSeconds, và lưu lần cuối khi server tắt.
/// Đăng ký trước TcpHostedService để khi tắt, TCP dừng (ngắt client) trước rồi mới flush lần cuối.
/// </summary>
public sealed class PersistenceHostedService(
    PersistenceService persistence,
    IOptionsMonitor<PersistenceOptions> options) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(options.CurrentValue.SaveInterval, stoppingToken);
                // Không huỷ giữa chừng: snapshot đã lấy ra phải được ghi xong, nếu không sẽ mất thay đổi.
                var saved = await persistence.SaveAllAsync(CancellationToken.None);
                if (saved > 0)
                {
                    Log.Debug("Đã lưu {Saved}/{Tracked} nhân vật", saved, persistence.TrackedCount);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Lưu định kỳ thất bại");
            }
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);
        try
        {
            // Không truyền token tắt server: lần lưu cuối phải chạy xong.
            var saved = await persistence.SaveAllAsync(CancellationToken.None);
            Log.Information("Lưu lần cuối khi tắt server: {Saved} nhân vật", saved);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Lưu lần cuối khi tắt server thất bại");
        }
    }
}
