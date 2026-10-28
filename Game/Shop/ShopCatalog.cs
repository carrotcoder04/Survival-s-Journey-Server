using Microsoft.Extensions.Options;
using SurvivalsJourneyServer.Configuration;
using SurvivalsJourneyServer.Data;
using SurvivalsJourneyServer.Data.GameData;
using Serilog;

namespace SurvivalsJourneyServer.Game.Shop;

/// <summary>
/// Danh mục shop cố định, nạp từ GameData/shop.json lúc khởi động (sau <see cref="ItemTemplateCache"/>
/// để kiểm tra template). Không có file thì shop trống.
/// </summary>
public sealed class ShopCatalog(IOptions<GameDataOptions> options, ItemTemplateCache templates) : IStartupLoader
{
    private IReadOnlyList<ShopEntry> entries = [];
    private IReadOnlyDictionary<ushort, ShopEntry> byId = new Dictionary<ushort, ShopEntry>();

    public string Name => nameof(ShopCatalog);

    public IReadOnlyList<ShopEntry> Entries => Volatile.Read(ref entries);

    public bool TryGet(ushort id, out ShopEntry entry) => Volatile.Read(ref byId).TryGetValue(id, out entry!);

    public async Task LoadAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        var path = options.Value.PathOf(GameDataFiles.Shop);
        if (!File.Exists(path))
        {
            Log.Warning("Không có {Path}, shop trống", path);
            return;
        }

        var loaded = (await GameDataFiles.ReadAsync<ShopFile>(path, cancellationToken))?.Entries ?? [];
        var map = new Dictionary<ushort, ShopEntry>();
        foreach (var entry in loaded)
        {
            if (entry.Id == 0 || !map.TryAdd(entry.Id, entry))
            {
                throw new InvalidDataException($"{GameDataFiles.Shop}: Id {entry.Id} bằng 0 hoặc bị trùng");
            }

            if (!templates.Contains(entry.TemplateId) || entry.Price <= 0 || entry.Limit < 0
                || !Enum.IsDefined(entry.Currency) || !Enum.IsDefined(entry.LimitPeriod))
            {
                throw new InvalidDataException($"{GameDataFiles.Shop}: món {entry.Id} (template {entry.TemplateId}) không hợp lệ");
            }
        }

        Volatile.Write(ref byId, map);
        Volatile.Write(ref entries, loaded);
        Log.Information("{Name}: đã nạp {Count} món", Name, loaded.Count);
    }
}
