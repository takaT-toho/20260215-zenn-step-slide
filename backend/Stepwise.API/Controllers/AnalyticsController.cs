using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Stepwise.API.Data;

namespace Stepwise.API.Controllers;

[ApiController]
[Route("api/sessions/{sessionId}/[controller]")]
public class AnalyticsController : ControllerBase
{
    private readonly StepwiseDbContext _context;

    public AnalyticsController(StepwiseDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Get comprehensive analytics for a session
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<SessionAnalyticsDto>> GetSessionAnalytics(Guid sessionId)
    {
        var session = await _context.Sessions
            .Include(s => s.SlideSet)
            .FirstOrDefaultAsync(s => s.Id == sessionId);

        if (session == null)
            return NotFound("Session not found");

        var totalSlides = session.SlideSet?.TotalSlides ?? session.TotalSlides;

        // Get all pins for this session
        var pins = await _context.Pins
            .Where(p => p.SessionId == sessionId)
            .ToListAsync();

        // Get unique user IDs from pins
        var uniqueUserIds = pins.Select(p => p.UserId).Distinct().ToList();

        // Get all questions for this session
        var questions = await _context.Questions
            .Include(q => q.Likes)
            .Include(q => q.Comments)
            .Where(q => q.SessionId == sessionId)
            .OrderByDescending(q => q.LikeCount)
            .ThenByDescending(q => q.CreatedAt)
            .ToListAsync();

        // Calculate per-slide analytics
        var slideAnalytics = new List<SlideAnalyticsDto>();
        for (int slideNum = 1; slideNum <= totalSlides; slideNum++)
        {
            var slidePins = pins.Where(p => p.SlideNumber == slideNum).ToList();
            var slideQuestions = questions.Where(q => q.SlideNumber == slideNum).ToList();

            // Calculate heatmap points (aggregate pins by position)
            var heatmapPoints = CalculateHeatmap(slidePins);

            slideAnalytics.Add(new SlideAnalyticsDto
            {
                SlideNumber = slideNum,
                TotalPins = slidePins.Count,
                QuestionPins = slidePins.Count(p => p.Type == Entities.PinType.Question),
                AttentionPins = slidePins.Count(p => p.Type == Entities.PinType.Attention),
                CustomPins = slidePins.Count(p => p.Type == Entities.PinType.Custom),
                QuestionCount = slideQuestions.Count,
                TotalLikes = slideQuestions.Sum(q => q.LikeCount),
                HeatmapPoints = heatmapPoints,
            });
        }

        // Question details
        var questionDetails = questions.Select(q => new QuestionAnalyticsDto
        {
            Id = q.Id,
            SlideNumber = q.SlideNumber,
            Content = q.Content,
            ContributorCount = q.ContributorCount,
            LikeCount = q.LikeCount,
            CommentCount = q.CommentCount,
            IsAnswered = q.IsAnswered,
            AnsweredAt = q.AnsweredAt,
            CreatedAt = q.CreatedAt,
            X = q.X,
            Y = q.Y,
        }).ToList();

        // Tag distribution
        var tagStats = await _context.PinTags
            .Where(pt => pt.Pin.SessionId == sessionId)
            .GroupBy(pt => pt.Tag.NameJa)
            .Select(g => new TagStatDto
            {
                TagName = g.Key,
                Count = g.Count(),
            })
            .OrderByDescending(t => t.Count)
            .ToListAsync();

        return Ok(new SessionAnalyticsDto
        {
            SessionId = sessionId,
            SessionTitle = session.Title,
            TotalSlides = totalSlides,
            TotalPins = pins.Count,
            TotalParticipants = uniqueUserIds.Count,
            TotalQuestions = questions.Count,
            AnsweredQuestions = questions.Count(q => q.IsAnswered),
            TotalLikes = questions.Sum(q => q.LikeCount),
            TotalComments = questions.Sum(q => q.CommentCount),
            SlideAnalytics = slideAnalytics,
            Questions = questionDetails,
            TagDistribution = tagStats,
            CreatedAt = session.CreatedAt,
            EndedAt = session.EndedAt,
        });
    }

    /// <summary>
    /// Get heatmap data for a specific slide
    /// </summary>
    [HttpGet("slides/{slideNumber}/heatmap")]
    public async Task<ActionResult<List<HeatmapPointDto>>> GetSlideHeatmap(Guid sessionId, int slideNumber)
    {
        var pins = await _context.Pins
            .Where(p => p.SessionId == sessionId && p.SlideNumber == slideNumber)
            .ToListAsync();

        var heatmap = CalculateHeatmap(pins);
        return Ok(heatmap);
    }

    private static List<HeatmapPointDto> CalculateHeatmap(List<Entities.Pin> pins)
    {
        if (pins.Count == 0)
            return new List<HeatmapPointDto>();

        // Grid-based aggregation (10% x 10% cells)
        const float cellSize = 10f;
        var grid = new Dictionary<(int, int), List<Entities.Pin>>();

        foreach (var pin in pins)
        {
            var cellX = (int)(pin.X / cellSize);
            var cellY = (int)(pin.Y / cellSize);
            var key = (cellX, cellY);

            if (!grid.ContainsKey(key))
                grid[key] = new List<Entities.Pin>();
            grid[key].Add(pin);
        }

        var maxCount = grid.Values.Max(v => v.Count);

        return grid.Select(kvp => new HeatmapPointDto
        {
            X = kvp.Key.Item1 * cellSize + cellSize / 2,
            Y = kvp.Key.Item2 * cellSize + cellSize / 2,
            Count = kvp.Value.Count,
            Intensity = (float)kvp.Value.Count / maxCount,
        }).ToList();
    }
}

// DTOs
public record SessionAnalyticsDto
{
    public Guid SessionId { get; init; }
    public string SessionTitle { get; init; } = "";
    public int TotalSlides { get; init; }
    public int TotalPins { get; init; }
    public int TotalParticipants { get; init; }
    public int TotalQuestions { get; init; }
    public int AnsweredQuestions { get; init; }
    public int TotalLikes { get; init; }
    public int TotalComments { get; init; }
    public List<SlideAnalyticsDto> SlideAnalytics { get; init; } = new();
    public List<QuestionAnalyticsDto> Questions { get; init; } = new();
    public List<TagStatDto> TagDistribution { get; init; } = new();
    public DateTime CreatedAt { get; init; }
    public DateTime? EndedAt { get; init; }
}

public record SlideAnalyticsDto
{
    public int SlideNumber { get; init; }
    public int TotalPins { get; init; }
    public int QuestionPins { get; init; }
    public int AttentionPins { get; init; }
    public int CustomPins { get; init; }
    public int QuestionCount { get; init; }
    public int TotalLikes { get; init; }
    public List<HeatmapPointDto> HeatmapPoints { get; init; } = new();
}

public record QuestionAnalyticsDto
{
    public Guid Id { get; init; }
    public int SlideNumber { get; init; }
    public string Content { get; init; } = "";
    public int ContributorCount { get; init; }
    public int LikeCount { get; init; }
    public int CommentCount { get; init; }
    public bool IsAnswered { get; init; }
    public DateTime? AnsweredAt { get; init; }
    public DateTime CreatedAt { get; init; }
    public float X { get; init; }
    public float Y { get; init; }
}

public record HeatmapPointDto
{
    public float X { get; init; }
    public float Y { get; init; }
    public int Count { get; init; }
    public float Intensity { get; init; }
}

public record TagStatDto
{
    public string TagName { get; init; } = "";
    public int Count { get; init; }
}
