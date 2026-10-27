using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SurvivalsJourneyServer.Data;

/// <summary>
/// Dùng cho lệnh <c>dotnet ef</c> (tạo migration, <c>database update</c>). Đọc chuỗi kết nối từ cùng các file cấu hình
/// với server: appsettings.json, appsettings.{môi trường}.json, serversettings*.json trong thư mục project,
/// môi trường lấy từ DOTNET_ENVIRONMENT (mặc định Development). Ví dụ cập nhật database Production:
/// <c>DOTNET_ENVIRONMENT=Production dotnet ef database update</c>.
/// Thứ tự ưu tiên: biến SJ_CONNECTION / SJ_MYSQL_VERSION, rồi file cấu hình, rồi giá trị mặc định.
/// Không cần MySQL đang chạy để tạo migration vì ServerVersion được ghi cố định (không tự dò).
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    private const string DefaultConnection = "Server=localhost;Port=3306;Database=SurvivalsJourney;User=root;Password=;";
    private const string DefaultVersion = "8.0.36-mysql";

    public AppDbContext CreateDbContext(string[] args)
    {
        var environment = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") ?? "Development";
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile($"appsettings.{environment}.json", optional: true)
            .AddJsonFile("serversettings.json", optional: true)
            .AddJsonFile($"serversettings.{environment}.json", optional: true)
            .Build();

        var connection = Environment.GetEnvironmentVariable("SJ_CONNECTION")
                         ?? configuration.GetConnectionString(DatabaseExtensions.ConnectionName)
                         ?? DefaultConnection;
        var version = Environment.GetEnvironmentVariable("SJ_MYSQL_VERSION");
        if (string.IsNullOrWhiteSpace(version))
        {
            version = configuration["Database:ServerVersion"];
        }

        if (string.IsNullOrWhiteSpace(version))
        {
            version = DefaultVersion;
        }

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseMySql(connection, ServerVersion.Parse(version))
            .Options;
        return new AppDbContext(options);
    }
}
