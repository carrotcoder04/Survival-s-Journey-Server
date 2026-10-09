using SurvivalsJourneyServer.Network.Session;

namespace SurvivalsJourneyServer.Network.Handshake;

/// <summary>Kết quả chọn phiên cho một handshake: gắn vào phiên cũ (<see cref="Resume"/>) hoặc tạo phiên mới.</summary>
internal sealed record Promotion(Client? Resume, string Token)
{
    public bool Resumed => Resume != null;
}
