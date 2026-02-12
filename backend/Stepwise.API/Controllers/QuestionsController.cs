using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Stepwise.API.Data;
using Stepwise.API.Entities;
using Microsoft.AspNetCore.SignalR;
using Stepwise.API.Hubs;

namespace Stepwise.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class QuestionsController : ControllerBase
{
    private readonly StepwiseDbContext _context;
    private readonly IHubContext<InteractionHub> _hubContext;

    public QuestionsController(StepwiseDbContext context, IHubContext<InteractionHub> hubContext)
    {
        _context = context;
        _hubContext = hubContext;
    }

    // GET /api/questions?sessionId=xxx&tab=recommended&userId=xxx
    [HttpGet]
    public async Task<ActionResult<QuestionListResponse>> GetQuestions(
        [FromQuery] Guid sessionId,
        [FromQuery] string tab = "recommended",
        [FromQuery] Guid? userId = null,
        [FromQuery] int limit = 20,
        [FromQuery] int offset = 0)
    {
        var query = _context.Questions
            .Where(q => q.SessionId == sessionId);

        if (tab == "answered")
        {
            // 回答済みタブ: 回答済みの質問を回答日時降順
            var questions = await query
                .Where(q => q.IsAnswered)
                .OrderByDescending(q => q.AnsweredAt)
                .Skip(offset)
                .Take(limit)
                .ToListAsync();

            var answeredQuestions = await MapToDtoListAsync(questions, userId);

            return Ok(new QuestionListResponse(
                NewQuestions: new List<QuestionItemDto>(),
                PopularQuestions: answeredQuestions,
                TotalCount: await query.Where(q => q.IsAnswered).CountAsync()
            ));
        }
        else if (tab == "new")
        {
            // 新着タブ: 未回答の質問を投稿日時降順
            var questions = await query
                .Where(q => !q.IsAnswered)
                .OrderByDescending(q => q.CreatedAt)
                .Skip(offset)
                .Take(limit)
                .ToListAsync();

            var newQuestions = await MapToDtoListAsync(questions, userId);

            return Ok(new QuestionListResponse(
                NewQuestions: newQuestions,
                PopularQuestions: new List<QuestionItemDto>(),
                TotalCount: await query.Where(q => !q.IsAnswered).CountAsync()
            ));
        }
        else
        {
            // おすすめタブ: 新着5問 + いいね順
            var unansweredQuery = query.Where(q => !q.IsAnswered);

            var newQuestionsRaw = await unansweredQuery
                .OrderByDescending(q => q.ContributorCount)
                .ThenByDescending(q => q.LikeCount)
                .ThenByDescending(q => q.CreatedAt)
                .Take(5)
                .ToListAsync();

            var newQuestions = await MapToDtoListAsync(newQuestionsRaw, userId);
            var newQuestionIds = newQuestions.Select(q => q.Id).ToList();

            var popularQuestionsRaw = await unansweredQuery
                .Where(q => !newQuestionIds.Contains(q.Id))
                .OrderByDescending(q => q.ContributorCount)
                .ThenByDescending(q => q.LikeCount)
                .ThenByDescending(q => q.CreatedAt)
                .Skip(offset)
                .Take(limit)
                .ToListAsync();

            var popularQuestions = await MapToDtoListAsync(popularQuestionsRaw, userId);

            return Ok(new QuestionListResponse(
                NewQuestions: newQuestions,
                PopularQuestions: popularQuestions,
                TotalCount: await unansweredQuery.CountAsync()
            ));
        }
    }

    // POST /api/questions/{questionId}/like
    [HttpPost("{questionId}/like")]
    public async Task<ActionResult> LikeQuestion(Guid questionId, [FromBody] LikeRequest request)
    {
        var question = await _context.Questions.FindAsync(questionId);
        if (question == null) return NotFound();

        var existingLike = await _context.QuestionLikes
            .FirstOrDefaultAsync(ql => ql.QuestionId == questionId && ql.UserId == request.UserId);

        if (existingLike != null)
        {
            return BadRequest("Already liked");
        }

        var like = new QuestionLike
        {
            QuestionId = questionId,
            UserId = request.UserId,
            CreatedAt = DateTime.UtcNow
        };

        _context.QuestionLikes.Add(like);
        question.LikeCount++;
        await _context.SaveChangesAsync();

        // Broadcast via SignalR
        await _hubContext.Clients.Group(question.SessionId.ToString())
            .SendAsync("QuestionLiked", new { questionId, likeCount = question.LikeCount });

        return Ok(new { likeCount = question.LikeCount });
    }

    // DELETE /api/questions/{questionId}/like
    [HttpDelete("{questionId}/like")]
    public async Task<ActionResult> UnlikeQuestion(Guid questionId, [FromQuery] Guid userId)
    {
        var question = await _context.Questions.FindAsync(questionId);
        if (question == null) return NotFound();

        var existingLike = await _context.QuestionLikes
            .FirstOrDefaultAsync(ql => ql.QuestionId == questionId && ql.UserId == userId);

        if (existingLike == null)
        {
            return BadRequest("Not liked");
        }

        _context.QuestionLikes.Remove(existingLike);
        question.LikeCount = Math.Max(0, question.LikeCount - 1);
        await _context.SaveChangesAsync();

        // Broadcast via SignalR
        await _hubContext.Clients.Group(question.SessionId.ToString())
            .SendAsync("QuestionLiked", new { questionId, likeCount = question.LikeCount });

        return Ok(new { likeCount = question.LikeCount });
    }

    // GET /api/questions/{questionId}/comments
    [HttpGet("{questionId}/comments")]
    public async Task<ActionResult<List<CommentDto>>> GetComments(Guid questionId, [FromQuery] Guid? userId = null)
    {
        var comments = await _context.QuestionComments
            .Where(c => c.QuestionId == questionId)
            .OrderBy(c => c.CreatedAt)
            .ToListAsync();

        // Get liked comment IDs for user
        var likedCommentIds = userId.HasValue
            ? await _context.CommentLikes
                .Where(cl => cl.UserId == userId.Value && comments.Select(c => c.Id).Contains(cl.CommentId))
                .Select(cl => cl.CommentId)
                .ToListAsync()
            : new List<Guid>();

        var result = comments.Select(c => new CommentDto(
            c.Id,
            c.Content,
            c.LikeCount,
            likedCommentIds.Contains(c.Id),
            c.CreatedAt
        )).ToList();

        return Ok(result);
    }

    // POST /api/questions/{questionId}/comments
    [HttpPost("{questionId}/comments")]
    public async Task<ActionResult<CommentDto>> AddComment(Guid questionId, [FromBody] AddCommentRequest request)
    {
        var question = await _context.Questions.FindAsync(questionId);
        if (question == null) return NotFound();

        var comment = new QuestionComment
        {
            Id = Guid.NewGuid(),
            QuestionId = questionId,
            UserId = request.UserId,
            Content = request.Content,
            CreatedAt = DateTime.UtcNow,
            LikeCount = 0
        };

        _context.QuestionComments.Add(comment);
        question.CommentCount++;
        await _context.SaveChangesAsync();

        var commentDto = new CommentDto(
            comment.Id,
            comment.Content,
            comment.LikeCount,
            false,
            comment.CreatedAt
        );

        // Broadcast via SignalR
        await _hubContext.Clients.Group(question.SessionId.ToString())
            .SendAsync("CommentAdded", new { questionId, comment = commentDto, commentCount = question.CommentCount });

        return CreatedAtAction(nameof(GetComments), new { questionId }, commentDto);
    }

    // POST /api/comments/{commentId}/like
    [HttpPost("/api/comments/{commentId}/like")]
    public async Task<ActionResult> LikeComment(Guid commentId, [FromBody] LikeRequest request)
    {
        var comment = await _context.QuestionComments
            .Include(c => c.Question)
            .FirstOrDefaultAsync(c => c.Id == commentId);
        if (comment == null) return NotFound();

        var existingLike = await _context.CommentLikes
            .FirstOrDefaultAsync(cl => cl.CommentId == commentId && cl.UserId == request.UserId);

        if (existingLike != null)
        {
            return BadRequest("Already liked");
        }

        var like = new CommentLike
        {
            CommentId = commentId,
            UserId = request.UserId,
            CreatedAt = DateTime.UtcNow
        };

        _context.CommentLikes.Add(like);
        comment.LikeCount++;
        await _context.SaveChangesAsync();

        // Broadcast via SignalR
        await _hubContext.Clients.Group(comment.Question.SessionId.ToString())
            .SendAsync("CommentLiked", new { commentId, likeCount = comment.LikeCount });

        return Ok(new { likeCount = comment.LikeCount });
    }

    // DELETE /api/comments/{commentId}/like
    [HttpDelete("/api/comments/{commentId}/like")]
    public async Task<ActionResult> UnlikeComment(Guid commentId, [FromQuery] Guid userId)
    {
        var comment = await _context.QuestionComments
            .Include(c => c.Question)
            .FirstOrDefaultAsync(c => c.Id == commentId);
        if (comment == null) return NotFound();

        var existingLike = await _context.CommentLikes
            .FirstOrDefaultAsync(cl => cl.CommentId == commentId && cl.UserId == userId);

        if (existingLike == null)
        {
            return BadRequest("Not liked");
        }

        _context.CommentLikes.Remove(existingLike);
        comment.LikeCount = Math.Max(0, comment.LikeCount - 1);
        await _context.SaveChangesAsync();

        // Broadcast via SignalR
        await _hubContext.Clients.Group(comment.Question.SessionId.ToString())
            .SendAsync("CommentLiked", new { commentId, likeCount = comment.LikeCount });

        return Ok(new { likeCount = comment.LikeCount });
    }

    // PUT /api/questions/{questionId}/answer
    [HttpPut("{questionId}/answer")]
    public async Task<ActionResult> MarkAsAnswered(Guid questionId, [FromBody] AnswerRequest request)
    {
        var question = await _context.Questions.FindAsync(questionId);
        if (question == null) return NotFound();

        // Verify presenter token
        var session = await _context.Sessions.FindAsync(question.SessionId);
        if (session == null || session.PresenterToken != request.PresenterToken)
        {
            return Unauthorized("Invalid presenter token");
        }

        question.IsAnswered = request.IsAnswered;
        question.AnsweredAt = request.IsAnswered ? DateTime.UtcNow : null;
        await _context.SaveChangesAsync();

        // Broadcast via SignalR
        await _hubContext.Clients.Group(question.SessionId.ToString())
            .SendAsync("QuestionAnswered", new { questionId, isAnswered = question.IsAnswered });

        return Ok(new { isAnswered = question.IsAnswered });
    }

    private async Task<List<QuestionItemDto>> MapToDtoListAsync(List<Question> questions, Guid? userId)
    {
        if (!questions.Any())
        {
            return new List<QuestionItemDto>();
        }

        // Get liked question IDs for user in a separate query
        var questionIds = questions.Select(q => q.Id).ToList();
        var likedQuestionIds = userId.HasValue
            ? await _context.QuestionLikes
                .Where(ql => ql.UserId == userId.Value && questionIds.Contains(ql.QuestionId))
                .Select(ql => ql.QuestionId)
                .ToListAsync()
            : new List<Guid>();

        return questions.Select(q => new QuestionItemDto(
            q.Id,
            q.SlideNumber,
            q.Content,
            q.LikeCount,
            q.CommentCount,
            likedQuestionIds.Contains(q.Id),
            q.IsAnswered,
            q.ContributorCount,
            q.CreatedAt,
            q.AnsweredAt,
            q.X,
            q.Y
        )).ToList();
    }
}

// Request/Response DTOs
public record QuestionListResponse(
    List<QuestionItemDto> NewQuestions,
    List<QuestionItemDto> PopularQuestions,
    int TotalCount
);

public record QuestionItemDto(
    Guid Id,
    int SlideNumber,
    string Content,
    int LikeCount,
    int CommentCount,
    bool IsLikedByMe,
    bool IsAnswered,
    int ContributorCount,
    DateTime CreatedAt,
    DateTime? AnsweredAt,
    float X,
    float Y
);

public record CommentDto(
    Guid Id,
    string Content,
    int LikeCount,
    bool IsLikedByMe,
    DateTime CreatedAt
);

public record LikeRequest(Guid UserId);
public record AddCommentRequest(Guid UserId, string Content);
public record AnswerRequest(bool IsAnswered, string PresenterToken);
