namespace Stepwise.API.Services;

public interface IHighFiveService
{
    Task<HighFiveResult> RequestHighFiveAsync(Guid clusterId, Guid userId, Guid sessionId);
    Task<MatchNotificationData?> GetMatchNotificationDataAsync(Guid clusterId);
}

public class HighFiveResult
{
    public Guid RequestId { get; set; }
    public Guid ClusterId { get; set; }
    public bool IsPaired { get; set; }
    public DateTime ExpiresAt { get; set; }

    // ペア成立時のみ設定
    public Guid? PairedWithUserId { get; set; }
    public int SlideNumber { get; set; }
    public string TagName { get; set; } = "";
    public float CenterX { get; set; }
    public float CenterY { get; set; }
    public Guid SessionId { get; set; }
    public List<string> PairedUserIds { get; set; } = new();

    // 3人目以降のグループ参加
    public bool IsGroupJoin { get; set; }
    public int GroupCount { get; set; }
}

public class MatchNotificationData
{
    public Guid ClusterId { get; set; }
    public int SlideNumber { get; set; }
    public string TagName { get; set; } = "";
    public int ParticipantCount { get; set; }
    public List<string> ParticipantUserIds { get; set; } = new();
    public Guid SessionId { get; set; }
}
