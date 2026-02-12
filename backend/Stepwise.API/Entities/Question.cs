namespace Stepwise.API.Entities;

public class Question
{
    public Guid Id { get; set; }
    public Guid SessionId { get; set; }
    public Guid? RoomId { get; set; }  // Nullable for custom questions (その他)
    public int SlideNumber { get; set; }
    public string Content { get; set; } = string.Empty;
    public int ContributorCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? AnsweredAt { get; set; }
    public bool IsAnswered { get; set; }
    public int LikeCount { get; set; }
    public int CommentCount { get; set; }
    public float X { get; set; }  // スライド上の位置（0-100%）
    public float Y { get; set; }  // スライド上の位置（0-100%）

    public Session Session { get; set; } = null!;
    public ICollection<QuestionLike> Likes { get; set; } = new List<QuestionLike>();
    public ICollection<QuestionComment> Comments { get; set; } = new List<QuestionComment>();
}
