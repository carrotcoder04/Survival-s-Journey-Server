using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SurvivalsJourneyServer.Configuration;
using SurvivalsJourneyServer.Data;
using SurvivalsJourneyServer.Data.GameData;
using SurvivalsJourneyServer.Game.Shop;
using Serilog;

namespace SurvivalsJourneyServer.Hosting;

/// <summary>
/// Bật bằng GameData:WatchChanges. Theo dõi thư mục GameData, khi items.json hoặc shop.json đổi thì chạy lại
/// <see cref="ItemTemplateImporter"/>, <see cref="ItemTemplateCache"/> rồi <see cref="ShopCatalog"/> như lúc khởi động.
/// File lỗi thì ghi log và giữ dữ liệu đang chạy. Item người chơi đang online thấy template mới ngay
/// (cache cập nhật tại chỗ); client nhận danh mục shop mới ở lần mở shop kế tiếp.
/// </summary>
public sealed class GameDataReloader(
    IOptions<GameDataOptions> options,
    IDbContextFactory<AppDbContext> dbFactory,
    ItemTemplateImporter importer,
    ItemTemplateCache templates,
    ShopCatalog shop) : BackgroundService
{
    // Unity ghi items.json rồi shop.json liền nhau: đợi yên một lúc để nạp một lần cho cả hai.
    private static readonly TimeSpan Debounce = TimeSpan.FromMilliseconds(500);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.WatchChanges)
            return;

        var directory = options.Value.FullDirectory;
        if (!Directory.Exists(directory))
        {
            Log.Warning("GameData: không có thư mục {Directory}, không theo dõi thay đổi", directory);
            return;
        }

        var changes = Channel.CreateUnbounded<string>();
        using var watcher = new FileSystemWatcher(directory, "*.json")
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size,
        };
        FileSystemEventHandler onChange = (_, e) => changes.Writer.TryWrite(e.Name ?? string.Empty);
        watcher.Changed += onChange;
        watcher.Created += onChange;
        watcher.Renamed += (_, e) => changes.Writer.TryWrite(e.Name ?? string.Empty);
        watcher.EnableRaisingEvents = true;
        Log.Information("GameData: theo dõi {Directory}, file đổi sẽ tự nạp lại", directory);

        try
        {
            while (await changes.Reader.WaitToReadAsync(stoppingToken))
            {
                var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var drained = true;
                while (drained)
                {
                    drained = false;
                    while (changes.Reader.TryRead(out var name))
                    {
                        files.Add(name);
                        drained = true;
                    }

                    if (drained)
                        await Task.Delay(Debounce, stoppingToken);
                }

                if (files.Contains(GameDataFiles.Items) || files.Contains(GameDataFiles.Shop))
                    await ReloadAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private async Task ReloadAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
            await importer.LoadAsync(db, cancellationToken);
            await templates.LoadAsync(db, cancellationToken);
            await shop.LoadAsync(db, cancellationToken);
            Log.Information("GameData: đã nạp lại {Count} item, {Shop} món shop", templates.Count, shop.Entries.Count);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Log.Error(ex, "GameData: nạp lại thất bại, giữ dữ liệu đang chạy");
        }
    }
}
