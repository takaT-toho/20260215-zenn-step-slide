namespace Stepwise.API.Entities;

public class QuestionLike
{
    public Guid QuestionId { get; set; }
    public Guid UserId { get; set; }
    public DateTime CreatedAt { get; set; }

    public Question Question { get; set; } = null!;
}
