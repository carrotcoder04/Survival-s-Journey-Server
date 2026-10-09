namespace SurvivalsJourneyServer.Data.GameData;

/// <summary>
/// Thứ cần nạp từ DB một lần lúc khởi động, trước khi mở cổng TCP (cache dữ liệu tĩnh, bộ sinh Id...).
/// Đăng ký bằng <see cref="StartupLoaderExtensions.AddStartupLoader{T}"/>; lỗi khi nạp sẽ dừng server.
/// </summary>
public interface IStartupLoader
{
    string Name { get; }

    Task LoadAsync(AppDbContext db, CancellationToken cancellationToken);
}

public static class StartupLoaderExtensions
{
    /// <summary>Đăng ký <typeparamref name="T"/> làm singleton và đưa vào danh sách nạp lúc khởi động.</summary>
    public static IServiceCollection AddStartupLoader<T>(this IServiceCollection services)
        where T : class, IStartupLoader
    {
        services.AddSingleton<T>();
        services.AddSingleton<IStartupLoader>(sp => sp.GetRequiredService<T>());
        return services;
    }
}
