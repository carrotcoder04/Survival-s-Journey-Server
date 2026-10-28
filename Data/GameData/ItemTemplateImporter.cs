using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SurvivalsJourneyServer.Configuration;
using SurvivalsJourneyServer.Data.Models;
using Serilog;

namespace SurvivalsJourneyServer.Data.GameData;

/// <summary>
/// Đồng bộ GameData/items.json (xuất từ Item Editor của Unity) vào bảng ItemTemplate lúc khởi động,
/// trước khi <see cref="ItemTemplateCache"/> nạp. Chỉ thêm và sửa: template bị xóa khỏi file vẫn giữ trong DB
/// vì item của người chơi còn trỏ tới. Không có file thì giữ nguyên DB.
/// </summary>
public sealed class ItemTemplateImporter(IOptions<GameDataOptions> options) : IStartupLoader
{
    public string Name => nameof(ItemTemplateImporter);

    public async Task LoadAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        var path = options.Value.PathOf(GameDataFiles.Items);
        if (!File.Exists(path))
        {
            Log.Warning("Không có {Path}, dùng ItemTemplate đang có trong DB", path);
            return;
        }

        var rows = (await GameDataFiles.ReadAsync<ItemFile>(path, cancellationToken))?.Items ?? [];
        Validate(rows);

        var existing = await db.ItemTemplates.ToDictionaryAsync(x => x.Id, cancellationToken);
        int added = 0, updated = 0;
        foreach (var row in rows)
        {
            if (!existing.TryGetValue(row.Id, out var template))
            {
                template = new ItemTemplate { Id = row.Id };
                db.ItemTemplates.Add(template);
                added++;
            }
            else
            {
                updated++;
            }

            row.CopyTo(template);
        }

        await db.SaveChangesAsync(cancellationToken);
        db.ChangeTracker.Clear();

        var missing = existing.Keys.Except(rows.Select(x => x.Id)).ToList();
        if (missing.Count > 0)
        {
            Log.Warning("ItemTemplate có trong DB nhưng không có trong {File}: {Ids}", GameDataFiles.Items, missing);
        }

        Log.Information("{File}: thêm {Added}, cập nhật {Updated} ItemTemplate", GameDataFiles.Items, added, updated);
    }

    private static void Validate(List<ItemRow> rows)
    {
        var ids = new HashSet<ushort>();
        foreach (var row in rows)
        {
            if (row.Id == 0 || !ids.Add(row.Id))
            {
                throw new InvalidDataException($"{GameDataFiles.Items}: Id {row.Id} bằng 0 hoặc bị trùng");
            }

            if (row.MaxStack < 1 || string.IsNullOrWhiteSpace(row.Name) || !Enum.IsDefined(row.Type) || !Enum.IsDefined(row.Rarity))
            {
                throw new InvalidDataException($"{GameDataFiles.Items}: item {row.Id} ({row.Name}) không hợp lệ");
            }

            if (row.SellPrice < 0 || row.RequiredLevel < 0)
            {
                throw new InvalidDataException($"{GameDataFiles.Items}: item {row.Id} có giá bán hoặc cấp yêu cầu âm");
            }
        }
    }
}
