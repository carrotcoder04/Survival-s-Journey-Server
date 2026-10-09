using Microsoft.EntityFrameworkCore;
using SurvivalsJourneyServer.Data;
using SurvivalsJourneyServer.Data.GameData;
using Serilog;

namespace SurvivalsJourneyServer.Hosting;

/// <summary>
/// Chạy mọi <see cref="IStartupLoader"/> đã đăng ký (cache dữ liệu tĩnh, bộ sinh Id) sau khi kết nối DB,
/// trước khi mở cổng TCP. Một loader lỗi thì server dừng, không chạy với dữ liệu thiếu.
/// </summary>
public sealed class DataStartupService(
    IDbContextFactory<AppDbContext> dbFactory,
    IEnumerable<IStartupLoader> loaders) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        foreach (var loader in loaders)
        {
            try
            {
                await loader.LoadAsync(db, cancellationToken);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Nạp {Name} thất bại", loader.Name);
                throw;
            }
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
