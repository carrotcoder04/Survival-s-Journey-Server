using Microsoft.EntityFrameworkCore;
using SurvivalsJourneyServer.Data;
using Serilog;

namespace SurvivalsJourneyServer.Hosting;

/// <summary>
/// Kiểm tra kết nối MySQL lúc khởi động, rồi chạy các EF Migration chưa áp dụng (khi Database:AutoMigrate = true).
/// Không kết nối được hoặc migration lỗi thì dừng server luôn.
/// </summary>
public sealed class DatabaseStartupService(
    IDbContextFactory<AppDbContext> dbFactory,
    IConfiguration configuration) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
            if (configuration.GetValue("Database:AutoMigrate", true))
            {
                // Tạo database nếu chưa có, rồi áp các migration còn thiếu.
                var pending = (await db.Database.GetPendingMigrationsAsync(cancellationToken)).ToArray();
                if (pending.Length > 0)
                {
                    Log.Information("Áp dụng {Count} migration: {Migrations}", pending.Length, pending);
                    await db.Database.MigrateAsync(cancellationToken);
                }
            }

            if (!await db.Database.CanConnectAsync(cancellationToken))
            {
                throw new InvalidOperationException("Không kết nối được MySQL.");
            }

            var connection = db.Database.GetDbConnection();
            Log.Information("MySQL connected: {DataSource}/{Database}", connection.DataSource, connection.Database);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Kết nối MySQL thất bại, kiểm tra ConnectionStrings:{Name}", DatabaseExtensions.ConnectionName);
            throw;
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
