using Stepwise.API.Entities;

namespace Stepwise.API.Services;

public interface IPinService
{
    Task<Pin> CreatePinAsync(Guid sessionId, Guid userId, int slideNumber, float x, float y);
    Task<Pin?> GetPinAsync(Guid pinId);
    Task<IEnumerable<Pin>> GetUserPinsAsync(Guid sessionId, Guid userId);
    Task<bool> DeletePinAsync(Guid pinId, Guid userId);
    Task AssignTagAsync(Guid pinId, int tagId);
    Task<PinCluster?> CheckForMatchAsync(Guid pinId);

    // 気になるマーク
    Task<Pin> CreateAttentionMarkAsync(Guid sessionId, Guid userId, int slideNumber, float x, float y);
    Task<IEnumerable<AttentionHeatmapPoint>> GetAttentionHeatmapAsync(Guid sessionId, int slideNumber);
    Task<Pin> ConvertAttentionToQuestionAsync(Guid pinId);

    // 興味ヒートマップ
    Task<IEnumerable<AttentionHeatmapPoint>> GetInterestHeatmapAsync(Guid sessionId, int slideNumber);

    // 付近のピン・質問を取得
    Task<NearbyItemsResult> GetNearbyItemsAsync(Guid sessionId, int slideNumber, float x, float y, float radius = StepwiseConstants.NearbyItemsRadius);

    /// <summary>
    /// 同エリア・同タグの他ユーザーのピンを検出する (SimilarPinsFound 通知用)。
    /// </summary>
    Task<SimilarPinsResult> FindSimilarPinsAsync(Guid pinId, int tagId, Guid excludeUserId);

    /// <summary>
    /// タグ名 (日本語) を取得する。
    /// </summary>
    Task<string> GetTagNameAsync(int tagId);

    /// <summary>
    /// 指定位置の近くにある同タグのピンのユニークユーザー数を返す。
    /// </summary>
    Task<int> CountNearbyPinUsersAsync(Guid sessionId, int slideNumber, float x, float y, int tagId);

    /// <summary>
    /// セッションの有効性を確認する。
    /// </summary>
    Task<bool> IsSessionActiveAsync(Guid sessionId);

    /// <summary>
    /// セッションの最終アクティビティを更新する。
    /// </summary>
    Task UpdateSessionActivityAsync(Guid sessionId);

    /// <summary>
    /// セッション参加者数を返す。
    /// </summary>
    Task<int> GetSessionParticipantCountAsync(Guid sessionId);

    /// <summary>
    /// セッション情報を取得する (JoinSession 時の SessionInfo 送信用)。
    /// </summary>
    Task<SessionInfoDto?> GetSessionInfoAsync(Guid sessionId);

    /// <summary>
    /// 現在のスライド番号を更新する。無効な番号の場合は false を返す。
    /// </summary>
    Task<bool> ChangeSlideAsync(Guid sessionId, int slideNumber);

    /// <summary>
    /// 指定位置・タグのピンを最初に立てたユーザーのIDを返す。
    /// </summary>
    Task<Guid?> FindOriginalPinCreatorAsync(Guid sessionId, int slideNumber, float x, float y, int tagId);

    /// <summary>
    /// 指定位置・タグのピンを立てたユーザーID一覧を返す（指定ユーザーを除く）。
    /// </summary>
    Task<List<Guid>> FindRiderUserIdsAsync(Guid sessionId, int slideNumber, float x, float y, int tagId, Guid excludeUserId);
}

public class SessionInfoDto
{
    public int TotalSlides { get; set; }
    public bool HasSlides => TotalSlides > 0;
    public float SlideAspectRatio { get; set; }
    public int CurrentSlide { get; set; }
    public bool IsActive { get; set; }
}

// 類似ピン検出結果のDTO
public class SimilarPinsResult
{
    public int UniqueUserCount { get; set; }
    public string TagName { get; set; } = "";
    public bool HasSimilarPins => UniqueUserCount > 0;
}

// 付近のピン・質問の結果DTO
public class NearbyItemsResult
{
    public IEnumerable<NearbyPin> Pins { get; set; } = Enumerable.Empty<NearbyPin>();
    public IEnumerable<NearbyQuestion> Questions { get; set; } = Enumerable.Empty<NearbyQuestion>();
}

public class NearbyPin
{
    public Guid Id { get; set; }
    public int TagId { get; set; }
    public string TagName { get; set; } = "";
    public int ContributorCount { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
}

public class NearbyQuestion
{
    public Guid Id { get; set; }
    public string Content { get; set; } = "";
    public int ContributorCount { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
}

// ヒートマップ用のDTO
public class AttentionHeatmapPoint
{
    public float X { get; set; }
    public float Y { get; set; }
    public int Count { get; set; }
    public float Intensity { get; set; } // 0.0 - 1.0
}
