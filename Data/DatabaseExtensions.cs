using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace SurvivalsJourneyServer.Data;

public static class DatabaseExtensions
{
    public const string ConnectionName = "DefaultConnection";

    /// <summary>
    /// Đăng ký IDbContextFactory&lt;AppDbContext&gt;. Kết nối TCP sống lâu nên không dùng scoped DbContext:
    /// mỗi lần cần thì <c>await using var db = await factory.CreateDbContextAsync();</c>
    /// </summary>
    public static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"Thiếu ConnectionStrings:{ConnectionName}. Kiểm tra appsettings.{{Environment}}.json và biến DOTNET_ENVIRONMENT.");
        }

        var configuredVersion = configuration["Database:ServerVersion"];

        services.AddDbContextFactory<AppDbContext>(options =>
        {
            // Để trống Database:ServerVersion thì tự dò (mở 1 kết nối lúc dùng lần đầu).
            // Dò không kèm tên database, vì lần chạy đầu database chưa có (migration sẽ tạo).
            var serverVersion = string.IsNullOrWhiteSpace(configuredVersion)
                ? ServerVersion.AutoDetect(new MySqlConnectionStringBuilder(connectionString) { Database = string.Empty }.ConnectionString)
                : ServerVersion.Parse(configuredVersion);

            options.UseMySql(connectionString, serverVersion, mysql =>
            {
                mysql.CommandTimeout(30);
                mysql.EnableRetryOnFailure(maxRetryCount: 3);
            });
        });

        return services;
    }
}
