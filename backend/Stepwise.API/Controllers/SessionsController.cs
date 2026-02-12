using System.Security.Cryptography;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Stepwise.API.Data;
using Stepwise.API.Entities;
using Stepwise.API.Hubs;
using Stepwise.API.Services;

namespace Stepwise.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SessionsController : ControllerBase
{
    private readonly StepwiseDbContext _context;
    private readonly ISlideConversionService _slideConversion;
    private readonly ISlideStorageService _slideStorage;
    private readonly IHubContext<InteractionHub> _hubContext;
    private readonly ILogger<SessionsController> _logger;

    public SessionsController(
        StepwiseDbContext context,
        ISlideConversionService slideConversion,
        ISlideStorageService slideStorage,
        IHubContext<InteractionHub> hubContext,
        ILogger<SessionsController> logger)
    {
        _context = context;
        _slideConversion = slideConversion;
        _slideStorage = slideStorage;
        _hubContext = hubContext;
        _logger = logger;
    }

    private static string GeneratePresenterToken()
    {
        var bytes = new byte[24];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToBase64String(bytes).Replace("+", "-").Replace("/", "_").TrimEnd('=');
    }

    /// <summary>
    /// Get all sessions
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<SessionSummaryDto>>> GetSessions()
    {
        var sessions = await _context.Sessions
            .Include(s => s.SlideSet)
            .OrderByDescending(s => s.CreatedAt)
            .Select(s => new SessionSummaryDto(
                s.Id,
                s.Title,
                s.Description,
                s.IsActive,
                s.CreatedAt,
                s.SlideSetId,
                s.SlideSet != null ? s.SlideSet.Name : null,
                s.SlideSet != null ? s.SlideSet.TotalSlides : s.TotalSlides
            ))
            .ToListAsync();

        return Ok(sessions);
    }

    [HttpPost]
    public async Task<ActionResult<SessionCreatedResponse>> CreateSession([FromBody] CreateSessionRequest request)
    {
        // If SlideSetId is provided, validate it exists
        SlideSet? slideSet = null;
        if (request.SlideSetId.HasValue)
        {
            slideSet = await _context.SlideSets.FindAsync(request.SlideSetId.Value);
            if (slideSet == null)
            {
                return BadRequest("SlideSet not found");
            }
        }

        var presenterToken = GeneratePresenterToken();
        var now = DateTime.UtcNow;
        var session = new Session
        {
            Id = Guid.NewGuid(),
            Title = request.Title,
            Description = request.Description,
            CreatedAt = now,
            LastActivityAt = now,
            IsActive = true,
            PresenterToken = presenterToken,
            CreatorUserId = request.CreatorUserId,
            SlideSetId = request.SlideSetId
        };

        _context.Sessions.Add(session);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetSession), new { id = session.Id }, new SessionCreatedResponse(
            session.Id,
            session.Title,
            session.Description,
            presenterToken,
            request.SlideSetId,
            slideSet?.Name
        ));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<SessionDetailDto>> GetSession(Guid id)
    {
        var session = await _context.Sessions
            .Include(s => s.SlideSet)
            .FirstOrDefaultAsync(s => s.Id == id);
        if (session == null) return NotFound();

        // Use SlideSet info if available, otherwise fall back to session's own values (legacy)
        var totalSlides = session.SlideSet?.TotalSlides ?? session.TotalSlides;
        var slideAspectRatio = session.SlideSet?.SlideAspectRatio ?? session.SlideAspectRatio;
        var slidesPath = session.SlideSet?.SlidesPath ?? session.SlidesPath;

        return Ok(new SessionDetailDto(
            session.Id,
            session.Title,
            session.Description,
            session.IsActive,
            session.CreatedAt,
            session.EndedAt,
            session.LastActivityAt,
            session.CurrentSlide,
            totalSlides,
            slideAspectRatio,
            session.SlideSetId,
            session.SlideSet?.Name,
            slidesPath != null
        ));
    }

    /// <summary>
    /// Delete a session
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteSession(Guid id, [FromQuery] string? token)
    {
        var session = await _context.Sessions.FindAsync(id);
        if (session == null) return NotFound();

        // Validate presenter token
        if (string.IsNullOrEmpty(token) || session.PresenterToken != token)
        {
            return Unauthorized("Invalid presenter token");
        }

        // Delete legacy slide files if they exist and are session-specific
        if (!string.IsNullOrEmpty(session.SlidesPath) && session.SlideSetId == null)
        {
            try
            {
                await _slideStorage.DeleteSlidesAsync(session.SlidesPath);
                _logger.LogInformation("Deleted slides for Session {SessionId}", id);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to delete slides for Session {SessionId}", id);
            }
        }

        _context.Sessions.Remove(session);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// End a session (mark as inactive)
    /// </summary>
    [HttpPost("{id}/end")]
    public async Task<IActionResult> EndSession(Guid id, [FromQuery] string? token)
    {
        var session = await _context.Sessions.FindAsync(id);
        if (session == null) return NotFound();

        // Validate presenter token
        if (string.IsNullOrEmpty(token) || session.PresenterToken != token)
        {
            return Unauthorized("Invalid presenter token");
        }

        if (!session.IsActive)
        {
            return BadRequest("Session is already ended");
        }

        session.IsActive = false;
        session.EndedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        // Broadcast to all connected clients in this session
        await _hubContext.Clients.Group(id.ToString()).SendAsync("SessionStatusChanged", new
        {
            IsActive = false,
            EndedAt = session.EndedAt
        });

        _logger.LogInformation("Session {SessionId} ended by presenter", id);

        return Ok(new { message = "Session ended", endedAt = session.EndedAt });
    }

    /// <summary>
    /// Restart a session (mark as active again)
    /// </summary>
    [HttpPost("{id}/restart")]
    public async Task<IActionResult> RestartSession(Guid id, [FromQuery] string? token)
    {
        var session = await _context.Sessions.FindAsync(id);
        if (session == null) return NotFound();

        // Validate presenter token
        if (string.IsNullOrEmpty(token) || session.PresenterToken != token)
        {
            return Unauthorized("Invalid presenter token");
        }

        if (session.IsActive)
        {
            return BadRequest("Session is already active");
        }

        session.IsActive = true;
        session.EndedAt = null;
        session.LastActivityAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        // Broadcast to all connected clients in this session
        await _hubContext.Clients.Group(id.ToString()).SendAsync("SessionStatusChanged", new
        {
            IsActive = true,
            EndedAt = (DateTime?)null
        });

        _logger.LogInformation("Session {SessionId} restarted by presenter", id);

        return Ok(new { message = "Session restarted" });
    }

    [HttpGet("{id}/questions")]
    public async Task<ActionResult<IEnumerable<QuestionDto>>> GetSessionQuestions(Guid id)
    {
        var questions = await _context.Questions
            .Where(q => q.SessionId == id)
            .OrderByDescending(q => q.CreatedAt)
            .Select(q => new QuestionDto(
                q.Id,
                q.SlideNumber,
                q.Content,
                q.ContributorCount,
                $"参加者{q.ContributorCount}名からの質問",
                q.CreatedAt,
                q.X,
                q.Y
            ))
            .ToListAsync();

        return Ok(questions);
    }

    [HttpGet("{id}/validate")]
    public async Task<ActionResult<TokenValidationResponse>> ValidatePresenterToken(Guid id, [FromQuery] string token)
    {
        var session = await _context.Sessions.FindAsync(id);
        if (session == null) return NotFound();

        var isValid = !string.IsNullOrEmpty(token) && session.PresenterToken == token;
        return Ok(new TokenValidationResponse(isValid));
    }

    [HttpPost("{id}/slides")]
    [RequestSizeLimit(100_000_000)] // 100MB limit
    public async Task<ActionResult<SlideUploadResponse>> UploadSlides(
        Guid id,
        [FromQuery] string token,
        IFormFile file)
    {
        // Validate session and token
        var session = await _context.Sessions.FindAsync(id);
        if (session == null) return NotFound("Session not found");

        if (string.IsNullOrEmpty(token) || session.PresenterToken != token)
        {
            return Unauthorized("Invalid presenter token");
        }

        // Validate file
        if (file == null || file.Length == 0)
        {
            return BadRequest("No file uploaded");
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (extension != ".pptx" && extension != ".ppt")
        {
            return BadRequest("Only .pptx and .ppt files are supported");
        }

        _logger.LogInformation("Uploading slides for session {SessionId}, file: {FileName}, size: {Size} bytes",
            id, file.FileName, file.Length);

        try
        {
            // Convert PPTX to images in a temp directory
            var tempOutputDir = Path.Combine(Path.GetTempPath(), $"stepwise_slides_{Guid.NewGuid()}");
            Directory.CreateDirectory(tempOutputDir);

            try
            {
                await using var stream = file.OpenReadStream();
                var result = await _slideConversion.ConvertPptxToImagesAsync(stream, tempOutputDir);

                // Upload converted slides to storage
                var storageKey = _slideStorage.GetStorageKey(id);
                for (int i = 1; i <= result.SlideCount; i++)
                {
                    var localPath = Path.Combine(tempOutputDir, $"slide_{i:D3}.png");
                    await using var slideStream = System.IO.File.OpenRead(localPath);
                    await _slideStorage.UploadSlideAsync(storageKey, i, slideStream);
                }

                // Update session
                session.TotalSlides = result.SlideCount;
                session.SlidesPath = storageKey;
                session.SlideAspectRatio = result.AspectRatio;
                await _context.SaveChangesAsync();

                _logger.LogInformation("Successfully converted {SlideCount} slides for session {SessionId} with aspect ratio {AspectRatio}",
                    result.SlideCount, id, result.AspectRatio);

                return Ok(new SlideUploadResponse(result.SlideCount, result.AspectRatio, "Slides uploaded successfully"));
            }
            finally
            {
                // Clean up temp directory
                try { Directory.Delete(tempOutputDir, recursive: true); }
                catch { /* ignore cleanup errors */ }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to convert slides for session {SessionId}", id);
            return StatusCode(500, $"Failed to convert slides: {ex.Message}");
        }
    }

    [HttpGet("{id}/slides/{number:int}")]
    public async Task<IActionResult> GetSlide(Guid id, int number)
    {
        var session = await _context.Sessions
            .Include(s => s.SlideSet)
            .FirstOrDefaultAsync(s => s.Id == id);
        if (session == null) return NotFound("Session not found");

        // Use SlideSet if available, otherwise fall back to session's own values (legacy)
        var slidesPath = session.SlideSet?.SlidesPath ?? session.SlidesPath;
        var totalSlides = session.SlideSet?.TotalSlides ?? session.TotalSlides;

        if (string.IsNullOrEmpty(slidesPath))
        {
            return NotFound("No slides uploaded for this session");
        }

        if (number < 1 || number > totalSlides)
        {
            return BadRequest($"Slide number must be between 1 and {totalSlides}");
        }

        var imageBytes = await _slideStorage.GetSlideAsync(slidesPath, number);
        if (imageBytes == null)
        {
            return NotFound($"Slide {number} not found");
        }

        return File(imageBytes, "image/png", $"slide_{number}.png");
    }
}

public record CreateSessionRequest(string Title, string? Description, Guid? CreatorUserId = null, Guid? SlideSetId = null);
public record SessionCreatedResponse(Guid Id, string Title, string? Description, string PresenterToken, Guid? SlideSetId = null, string? SlideSetName = null);
public record SessionSummaryDto(Guid Id, string Title, string? Description, bool IsActive, DateTime CreatedAt, Guid? SlideSetId, string? SlideSetName, int TotalSlides);
public record SessionDetailDto(Guid Id, string Title, string? Description, bool IsActive, DateTime CreatedAt, DateTime? EndedAt, DateTime LastActivityAt, int CurrentSlide, int TotalSlides, float SlideAspectRatio, Guid? SlideSetId, string? SlideSetName, bool HasSlides);
public record TokenValidationResponse(bool IsValid);
public record QuestionDto(Guid Id, int SlideNumber, string Content, int ContributorCount, string DisplayName, DateTime CreatedAt, float X, float Y);
public record SlideUploadResponse(int TotalSlides, float AspectRatio, string Message);
