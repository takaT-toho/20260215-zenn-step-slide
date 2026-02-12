namespace Stepwise.API.Entities;

public class CommentLike
{
    public Guid CommentId { get; set; }
    public Guid UserId { get; set; }
    public DateTime CreatedAt { get; set; }

    public QuestionComment Comment { get; set; } = null!;
}
