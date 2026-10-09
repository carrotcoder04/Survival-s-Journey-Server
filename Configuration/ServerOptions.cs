namespace SurvivalsJourneyServer.Configuration;

/// <summary>Cấu hình section "Server" trong appsettings.</summary>
public sealed class ServerOptions
{
    public const string SectionName = "Server";

    public int TcpPort { get; set; } = 6787;

    /// <summary>Thời gian tối đa để client hoàn tất Connect.</summary>
    public int HandshakeTimeoutSeconds { get; set; } = 10;

    public TimeSpan HandshakeTimeout => TimeSpan.FromSeconds(HandshakeTimeoutSeconds);

    /// <summary>Không nhận được Ping trong khoảng này thì coi kết nối đã chết và ngắt.</summary>
    public int HeartbeatTimeoutSeconds { get; set; } = 20;

    /// <summary>Mất kết nối thì giữ phiên (nhân vật vẫn trong RAM) chừng này giây để client kết nối lại.</summary>
    public int SessionGraceSeconds { get; set; } = 60;

    /// <summary>Như <see cref="SessionGraceSeconds"/> nhưng khi client đã báo Pause (app vào nền).</summary>
    public int PausedSessionGraceSeconds { get; set; } = 300;

    public TimeSpan HeartbeatTimeout => TimeSpan.FromSeconds(Math.Max(5, HeartbeatTimeoutSeconds));

    public TimeSpan SessionGrace => TimeSpan.FromSeconds(Math.Max(0, SessionGraceSeconds));

    public TimeSpan PausedSessionGrace => TimeSpan.FromSeconds(Math.Max(0, PausedSessionGraceSeconds));
}
