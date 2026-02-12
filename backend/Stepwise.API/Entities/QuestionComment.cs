namespace Stepwise.API.Entities;

public class QuestionComment
{
    public Guid Id { get; set; }
    public Guid QuestionId { get; set; }
    public Guid UserId { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public int LikeCount { get; set; }

    public Question Question { get; set; } = null!;
    public ICollection<CommentLike> Likes { get; set; } = new List<CommentLike>();
}
