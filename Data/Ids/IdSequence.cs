using System.Numerics;
using SurvivalsJourneyServer.Data.GameData;
using Serilog;

namespace SurvivalsJourneyServer.Data.Ids;

/// <summary>
/// Sinh Id tăng dần trong RAM cho bảng có Id do server tự cấp (<c>ValueGeneratedNever</c>).
/// Lúc khởi động đọc Id lớn nhất trong DB, sau đó mỗi lần <see cref="Next"/> chỉ là một phép cộng nguyên tử,
/// không chạm DB, nên dùng được ngay cả khi item chưa được lưu (write-behind).
/// Thêm bảng mới: kế thừa lớp này với kiểu Id của bảng (int, uint, long...), cài <see cref="QueryMaxAsync"/>,
/// rồi gọi <c>AddStartupLoader&lt;T&gt;()</c>.
/// Giả định chỉ có một tiến trình server ghi vào bảng đó.
/// </summary>
public abstract class IdSequence<TId> : IStartupLoader
    where TId : struct, IBinaryInteger<TId>, IMinMaxValue<TId>
{
    private static readonly long MaxId = long.CreateSaturating(TId.MaxValue);
    private long current;
    private volatile bool loaded;

    public virtual string Name => GetType().Name;

    public TId Next()
    {
        if (!loaded)
        {
            throw new InvalidOperationException($"{Name} chưa được nạp từ DB");
        }

        var next = Interlocked.Increment(ref current);
        if (next > MaxId)
        {
            throw new OverflowException($"{Name} đã dùng hết dải Id của {typeof(TId).Name}");
        }

        return TId.CreateTruncating(next);
    }

    public async Task LoadAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        var max = await QueryMaxAsync(db, cancellationToken) is { } value ? long.CreateSaturating(value) : 0L;

        // Không bao giờ lùi: nạp lại khi đang chạy vẫn giữ Id đã cấp nhưng chưa kịp lưu.
        long seen;
        do
        {
            seen = Volatile.Read(ref current);
        } while (max > seen && Interlocked.CompareExchange(ref current, max, seen) != seen);

        loaded = true;
        Log.Information("{Name}: Id tiếp theo bắt đầu từ {Next}, tối đa {Max}", Name, Volatile.Read(ref current) + 1, MaxId);
    }

    /// <summary>Id lớn nhất đang có trong DB, null nếu bảng rỗng.</summary>
    protected abstract Task<TId?> QueryMaxAsync(AppDbContext db, CancellationToken cancellationToken);
}
