using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SurvivalsJourneyServer.Data;

/// <summary>
/// Dùng cho lệnh <c>dotnet ef</c> (tạo migration). Không cần MySQL đang chạy vì ServerVersion được ghi cố định;
/// đổi bằng biến môi trường SJ_MYSQL_VERSION nếu MySQL thật khác bản này.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    private const string DefaultConnection = "Server=localhost;Port=3306;Database=SurvivalsJourney;User=root;Password=;";
    private const string DefaultVersion = "8.0.36-mysql";

    public AppDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("SJ_CONNECTION") ?? DefaultConnection;
        var version = Environment.GetEnvironmentVariable("SJ_MYSQL_VERSION") ?? DefaultVersion;
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseMySql(connection, ServerVersion.Parse(version))
            .Options;
        return new AppDbContext(options);
    }
}
