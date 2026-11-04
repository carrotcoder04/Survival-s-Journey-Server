namespace SurvivalsJourneyServer.Data.Models;

public enum FriendshipStatus : byte
{
    /// <summary>CharacterId đã gửi lời mời tới FriendId, chưa được trả lời.</summary>
    Pending,

    /// <summary>Đã là bạn; khi đó luôn có cả hai dòng (A, B) và (B, A).</summary>
    Accepted,
}

/// <summary>Quan hệ bạn bè một chiều từ CharacterId tới FriendId. Ghi thẳng xuống DB, không qua write-behind.</summary>
public class Friendship
{
    public int CharacterId { get; set; }
    public int FriendId { get; set; }
    public FriendshipStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
}
