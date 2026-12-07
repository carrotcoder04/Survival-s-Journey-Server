using System.Text;
using SurvivalsJourneyServer.Configuration;
using SurvivalsJourneyServer.Data;
using SurvivalsJourneyServer.Data.GameData;
using SurvivalsJourneyServer.Data.Ids;
using SurvivalsJourneyServer.Data.Items;
using SurvivalsJourneyServer.Data.Persistence;
using SurvivalsJourneyServer.Game.Characters;
using SurvivalsJourneyServer.Game.Admin;
using SurvivalsJourneyServer.Game.Currency;
using SurvivalsJourneyServer.Game.EquipmentFusion;
using SurvivalsJourneyServer.Game.GiftBox;
using SurvivalsJourneyServer.Game.Inventory;
using SurvivalsJourneyServer.Game.Lobby;
using SurvivalsJourneyServer.Game.Matches;
using SurvivalsJourneyServer.Game.Shop;
using SurvivalsJourneyServer.Game.Social;
using SurvivalsJourneyServer.Game.Stats;
using SurvivalsJourneyServer.Game.Upgrade;
using SurvivalsJourneyServer.Game.Warehouse;
using SurvivalsJourneyServer.Hosting;
using SurvivalsJourneyServer.Localizations;
using SurvivalsJourneyServer.Network;
using Serilog;
using Serilog.Events;

namespace SurvivalsJourneyServer;

/// <summary>
/// Server quản lý tài khoản, nhân vật và dữ liệu lưu trữ. Gameplay trong trận do Photon Fusion lo,
/// nên server này không đồng bộ di chuyển và không có Master Server hay kiểm tra version.
/// </summary>
public static class Program
{
    public static async Task Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Error)
            .Enrich.FromLogContext()
            .WriteTo.Console()
            .WriteTo.File("Logs/sj-.log", rollingInterval: RollingInterval.Day, retainedFileCountLimit: 14)
            .CreateLogger();

        try
        {
            var builder = Host.CreateApplicationBuilder(args);
            builder.Services.AddSerilog();

            // Cấu hình riêng của từng server (cổng, thời gian giữ phiên) nằm ở serversettings.json,
            // nạp sau appsettings nên ghi đè được. Biến môi trường và tham số dòng lệnh vẫn ưu tiên cao nhất.
            builder.Configuration
                .AddJsonFile("serversettings.json", optional: false, reloadOnChange: true)
                .AddJsonFile($"serversettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true)
                .AddEnvironmentVariables()
                .AddCommandLine(args);

            builder.Services.Configure<ServerOptions>(builder.Configuration.GetSection(ServerOptions.SectionName));
            builder.Services.Configure<PersistenceOptions>(builder.Configuration.GetSection(PersistenceOptions.SectionName));
            builder.Services.Configure<InventoryOptions>(builder.Configuration.GetSection(InventoryOptions.SectionName));
            builder.Services.Configure<MatchOptions>(builder.Configuration.GetSection(MatchOptions.SectionName));
            builder.Services.Configure<GameDataOptions>(builder.Configuration.GetSection(GameDataOptions.SectionName));
            builder.Services.Configure<ShopOptions>(builder.Configuration.GetSection(ShopOptions.SectionName));
            builder.Services.Configure<FusionOptions>(builder.Configuration.GetSection(FusionOptions.SectionName));
            builder.Services.Configure<UpgradeOptions>(builder.Configuration.GetSection(UpgradeOptions.SectionName));
            builder.Services.Configure<WarehouseOptions>(builder.Configuration.GetSection(WarehouseOptions.SectionName));
            builder.Services.Configure<SocialOptions>(builder.Configuration.GetSection(SocialOptions.SectionName));
            builder.Services.Configure<GiftBoxOptions>(builder.Configuration.GetSection(GiftBoxOptions.SectionName));
            builder.Services.Configure<AdminOptions>(builder.Configuration.GetSection(AdminOptions.SectionName));

            builder.Services.AddDatabase(builder.Configuration);
            builder.Services.AddSingleton<LanguageManager>();
            builder.Services.AddSingleton<PersistenceService>();

            // Nạp lúc khởi động, theo thứ tự đăng ký. Thêm cache hoặc bộ sinh Id mới: thêm một dòng ở đây.
            // ItemTemplateImporter ghi GameData/items.json vào DB trước khi cache nạp; ShopCatalog cần cache để kiểm tra.
            builder.Services.AddStartupLoader<ItemTemplateImporter>();
            builder.Services.AddStartupLoader<ItemTemplateCache>();
            builder.Services.AddStartupLoader<ShopCatalog>();
            builder.Services.AddStartupLoader<ItemIdSequence>();
            builder.Services.AddSingleton<ItemFactory>();

            builder.Services.AddSingleton<CharacterFactory>();
            builder.Services.AddSingleton<CombatStatsCalculator>();
            builder.Services.AddSingleton<InventoryService>();
            builder.Services.AddSingleton<CurrencyService>();
            builder.Services.AddSingleton<ShopService>();
            builder.Services.AddSingleton<FusionService>();
            builder.Services.AddSingleton<UpgradeService>();
            builder.Services.AddSingleton<WarehouseService>();
            builder.Services.AddSingleton<AdminService>();
            builder.Services.AddSingleton<GiftBoxService>();
            builder.Services.AddSingleton<FriendService>();
            builder.Services.AddSingleton<LeaderboardService>();
            builder.Services.AddSingleton<ChatService>();
            builder.Services.AddSingleton<LobbyService>();
            builder.Services.AddSingleton<MatchService>();
            builder.Services.AddSingleton<MatchRewardService>();
            builder.Services.AddSingleton<TcpServer>();

            // Chạy theo thứ tự đăng ký: DB lỗi thì TCP server không mở cổng.
            builder.Services.AddHostedService<DatabaseStartupService>();
            builder.Services.AddHostedService<DataStartupService>();
            builder.Services.AddHostedService<GameDataReloader>();
            // Đăng ký trước TCP: khi tắt, TCP dừng trước rồi mới flush lần cuối.
            builder.Services.AddHostedService<PersistenceHostedService>();
            builder.Services.AddHostedService<TcpHostedService>();
            builder.Services.AddHostedService<SessionMonitorService>();
            builder.Services.AddHostedService<LobbyBroadcastService>();

            using var host = builder.Build();
            Log.Information("Survival's Journey server starting ({Environment})", builder.Environment.EnvironmentName);
            await host.RunAsync();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Survival's Journey server terminated unexpectedly");
            Environment.ExitCode = 1;
        }
        finally
        {
            await Log.CloseAndFlushAsync();
        }
    }
}
