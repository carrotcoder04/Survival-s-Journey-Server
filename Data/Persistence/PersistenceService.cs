using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SurvivalsJourneyServer.Configuration;
using Serilog;

namespace SurvivalsJourneyServer.Data.Persistence;

/// <summary>
/// Lưu write-behind: đối tượng online được giữ trong RAM, chỉ phần đã đổi được ghi xuống DB
/// theo chu kỳ, khi release (logout), hoặc khi gọi SaveNowAsync.
/// Service không biết gì về Character hay Item: mọi kiểu dữ liệu tự mô tả cách lưu qua <see cref="TrackedPart"/>.
/// Mỗi lô dùng một DbContext và một SaveChanges, EF gộp các câu UPDATE/INSERT/DELETE thành ít round trip.
/// </summary>
public sealed class PersistenceService(
    IDbContextFactory<AppDbContext> dbFactory,
    IOptionsMonitor<PersistenceOptions> options)
{
    private readonly ConcurrentDictionary<(Type Type, object Key), IPersistentEntity> tracked = new();
    // Các lần lưu chạy tuần tự để snapshot của cùng một đối tượng được ghi đúng thứ tự.
    private readonly SemaphoreSlim saveLock = new(1, 1);

    public int TrackedCount => tracked.Count;

    /// <summary>Bắt đầu theo dõi đối tượng vừa load (ví dụ nhân vật vào game).</summary>
    public void Track(IPersistentEntity entity) => tracked[KeyOf(entity)] = entity;

    /// <summary>
    /// Khi logout: lưu ngay phần còn lại rồi bỏ theo dõi. Nếu lưu lỗi thì vẫn giữ lại
    /// để chu kỳ sau thử tiếp, không mất dữ liệu.
    /// </summary>
    public async Task ReleaseAsync(IPersistentEntity entity, CancellationToken cancellationToken = default)
    {
        try
        {
            await SaveAsync([entity], cancellationToken);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Lưu {Type} {Key} khi release thất bại", entity.GetType().Name, entity.PersistenceKey);
        }

        if (entity.Persistence.HasPendingChanges)
        {
            Log.Warning("{Type} {Key} được release nhưng còn thay đổi chưa lưu, giữ lại để thử lại",
                entity.GetType().Name, entity.PersistenceKey);
            return;
        }

        tracked.TryRemove(new KeyValuePair<(Type, object), IPersistentEntity>(KeyOf(entity), entity));
    }

    /// <summary>Lưu ngay một đối tượng, dùng cho sự kiện quan trọng (lên cấp, giao dịch, mua bán).</summary>
    public Task<int> SaveNowAsync(IPersistentEntity entity, CancellationToken cancellationToken = default)
        => SaveAsync([entity], cancellationToken);

    /// <summary>Lưu mọi đối tượng đang theo dõi có thay đổi. Trả về số đối tượng đã lưu thành công.</summary>
    public Task<int> SaveAllAsync(CancellationToken cancellationToken = default)
        => SaveAsync(tracked.Values, cancellationToken);

    private static (Type, object) KeyOf(IPersistentEntity entity) => (entity.GetType(), entity.PersistenceKey);

    private async Task<int> SaveAsync(IEnumerable<IPersistentEntity> entities, CancellationToken cancellationToken)
    {
        await saveLock.WaitAsync(cancellationToken);
        try
        {
            var snapshots = new List<EntitySnapshot>();
            foreach (var entity in entities)
            {
                if (entity.Persistence.Take(entity) is { } snapshot)
                {
                    snapshots.Add(snapshot);
                }
            }

            var saved = 0;
            foreach (var batch in snapshots.Chunk(Math.Max(1, options.CurrentValue.MaxBatchSize)))
            {
                saved += await SaveBatchAsync(batch, cancellationToken);
            }

            return saved;
        }
        finally
        {
            saveLock.Release();
        }
    }

    private async Task<int> SaveBatchAsync(EntitySnapshot[] batch, CancellationToken cancellationToken)
    {
        try
        {
            await WriteAsync(batch, cancellationToken);
            return batch.Length;
        }
        catch (Exception ex) when (batch.Length > 1 && ex is not OperationCanceledException)
        {
            // Một dòng lỗi làm hỏng cả lô: lưu lại từng đối tượng để chỉ đối tượng lỗi phải thử lại.
            Log.Warning(ex, "Lưu lô {Count} đối tượng thất bại, thử lưu từng đối tượng", batch.Length);
            var saved = 0;
            foreach (var snapshot in batch)
            {
                saved += await SaveBatchAsync([snapshot], cancellationToken);
            }

            return saved;
        }
        catch (Exception ex)
        {
            foreach (var snapshot in batch)
            {
                snapshot.Restore();
            }

            if (ex is OperationCanceledException)
            {
                throw;
            }

            var owner = batch[0].Owner;
            Log.Error(ex, "Lưu {Type} {Key} thất bại, sẽ thử lại ở lần lưu sau",
                owner.GetType().Name, owner.PersistenceKey);
            return 0;
        }
    }

    private async Task WriteAsync(IReadOnlyList<EntitySnapshot> batch, CancellationToken cancellationToken)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        db.ChangeTracker.AutoDetectChangesEnabled = false;
        foreach (var snapshot in batch)
        {
            snapshot.Apply(db);
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
