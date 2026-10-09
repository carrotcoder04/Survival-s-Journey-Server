namespace SurvivalsJourneyServer.Network;

/// <summary>Nền tảng client gửi lên khi kết nối. Phải giữ đúng thứ tự với Network.Platform bên client.</summary>
public enum Platform : byte
{
    Unknown,
    Android,
    IOS,
    Windows,
    MacOS,
    Linux,
    WebGL,
    Editor,
}
