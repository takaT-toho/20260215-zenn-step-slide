using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Stepwise.API.Data;
using Stepwise.API.Entities;

namespace Stepwise.API.Controllers;

/// <summary>
/// Controller for data migration operations.
/// Should be removed or restricted in production after migration is complete.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class MigrationController : ControllerBase
{
    private readonly StepwiseDbContext _context;
    private readonly ILogger<MigrationController> _logger;
    private const string SlidesBasePath = "/app/slides";

    public MigrationController(StepwiseDbContext context, ILogger<MigrationController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Migrate existing sessions with slides to SlideSet structure
    /// </summary>
    [HttpPost("to-slideset")]
    public async Task<ActionResult<MigrationResult>> MigrateToSlideSet()
    {
        var result = new MigrationResult();

        try
        {
            // Get all sessions that have slides but no SlideSetId
            var sessionsToMigrate = await _context.Sessions
                .Where(s => s.SlideSetId == null && s.TotalSlides > 0 && s.SlidesPath != null)
                .ToListAsync();

            result.TotalSessions = sessionsToMigrate.Count;
            _logger.LogInformation("Found {Count} sessions to migrate", sessionsToMigrate.Count);

            foreach (var session in sessionsToMigrate)
            {
                try
                {
                    await MigrateSessionAsync(session);
                    result.MigratedSessions++;
                    result.MigratedSessionIds.Add(session.Id);
                    _logger.LogInformation("Successfully migrated session {SessionId}: {Title}", session.Id, session.Title);
                }
                catch (Exception ex)
                {
                    result.FailedSessions++;
                    result.Errors.Add($"Session {session.Id}: {ex.Message}");
                    _logger.LogError(ex, "Failed to migrate session {SessionId}: {Title}", session.Id, session.Title);
                }
            }

            result.Success = result.FailedSessions == 0;
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Migration failed");
            result.Success = false;
            result.Errors.Add(ex.Message);
            return StatusCode(500, result);
        }
    }

    private async Task MigrateSessionAsync(Session session)
    {
        // Create SlideSet from Session data
        var slideSet = new SlideSet
        {
            Id = Guid.NewGuid(),
            Name = $"Slides - {session.Title}",
            Description = $"Migrated from session: {session.Title}",
            CreatedAt = session.CreatedAt,
            TotalSlides = session.TotalSlides,
            SlideAspectRatio = session.SlideAspectRatio,
        };

        // Move slide files
        var oldPath = session.SlidesPath;
        var newPath = Path.Combine(SlidesBasePath, slideSet.Id.ToString());

        if (!string.IsNullOrEmpty(oldPath) && Directory.Exists(oldPath))
        {
            Directory.CreateDirectory(newPath);

            foreach (var file in Directory.GetFiles(oldPath))
            {
                var fileName = Path.GetFileName(file);
                var destPath = Path.Combine(newPath, fileName);
                System.IO.File.Copy(file, destPath, overwrite: true);
            }

            slideSet.SlidesPath = newPath;
        }

        _context.SlideSets.Add(slideSet);

        // Migrate regions
        var regions = await _context.Regions
            .Where(r => r.SessionId == session.Id)
            .ToListAsync();

        foreach (var region in regions)
        {
            var slideSetRegion = new SlideSetRegion
            {
                Id = Guid.NewGuid(),
                SlideSetId = slideSet.Id,
                SlideNumber = region.SlideNumber,
                Name = region.Name,
                X1 = region.X1,
                Y1 = region.Y1,
                X2 = region.X2,
                Y2 = region.Y2,
                CreatedAt = region.CreatedAt,
            };
            _context.SlideSetRegions.Add(slideSetRegion);
        }

        // Update session to reference SlideSet
        session.SlideSetId = slideSet.Id;

        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Verify migration status
    /// </summary>
    [HttpGet("verify")]
    public async Task<ActionResult<VerificationResult>> VerifyMigration()
    {
        var result = new VerificationResult();

        // Check for unmigrated sessions
        result.UnmigratedSessionCount = await _context.Sessions
            .Where(s => s.SlideSetId == null && s.TotalSlides > 0)
            .CountAsync();

        // Check SlideSet slide files
        var slideSets = await _context.SlideSets
            .Where(ss => ss.TotalSlides > 0)
            .ToListAsync();

        foreach (var ss in slideSets)
        {
            var check = new SlideSetCheck
            {
                SlideSetId = ss.Id,
                Name = ss.Name,
                ExpectedSlides = ss.TotalSlides,
            };

            if (string.IsNullOrEmpty(ss.SlidesPath))
            {
                check.HasPath = false;
                check.Issue = "No slides path";
            }
            else if (!Directory.Exists(ss.SlidesPath))
            {
                check.HasPath = true;
                check.DirectoryExists = false;
                check.Issue = "Directory does not exist";
            }
            else
            {
                check.HasPath = true;
                check.DirectoryExists = true;
                check.ActualSlides = Directory.GetFiles(ss.SlidesPath, "slide_*.png").Length;
                if (check.ActualSlides != check.ExpectedSlides)
                {
                    check.Issue = $"Slide count mismatch: {check.ActualSlides} vs {check.ExpectedSlides}";
                }
            }

            result.SlideSetChecks.Add(check);
        }

        result.AllOk = result.UnmigratedSessionCount == 0 &&
                       result.SlideSetChecks.All(c => string.IsNullOrEmpty(c.Issue));

        return Ok(result);
    }

    /// <summary>
    /// Clean up old slide directories after successful migration
    /// </summary>
    [HttpPost("cleanup-old-slides")]
    public async Task<ActionResult<CleanupResult>> CleanupOldSlides()
    {
        var result = new CleanupResult();

        // Find sessions that have been migrated (have SlideSetId) but still have old SlidesPath
        var migratedSessions = await _context.Sessions
            .Where(s => s.SlideSetId != null && s.SlidesPath != null)
            .ToListAsync();

        foreach (var session in migratedSessions)
        {
            if (!string.IsNullOrEmpty(session.SlidesPath) && Directory.Exists(session.SlidesPath))
            {
                try
                {
                    Directory.Delete(session.SlidesPath, recursive: true);
                    result.DeletedDirectories.Add(session.SlidesPath);
                    _logger.LogInformation("Deleted old slides directory: {Path}", session.SlidesPath);

                    // Clear the old path from session
                    session.SlidesPath = null;
                }
                catch (Exception ex)
                {
                    result.Errors.Add($"{session.SlidesPath}: {ex.Message}");
                    _logger.LogWarning(ex, "Failed to delete old slides directory: {Path}", session.SlidesPath);
                }
            }
        }

        await _context.SaveChangesAsync();
        result.Success = result.Errors.Count == 0;
        return Ok(result);
    }
}

public record MigrationResult
{
    public bool Success { get; set; }
    public int TotalSessions { get; set; }
    public int MigratedSessions { get; set; }
    public int FailedSessions { get; set; }
    public List<Guid> MigratedSessionIds { get; set; } = new();
    public List<string> Errors { get; set; } = new();
}

public record VerificationResult
{
    public bool AllOk { get; set; }
    public int UnmigratedSessionCount { get; set; }
    public List<SlideSetCheck> SlideSetChecks { get; set; } = new();
}

public record SlideSetCheck
{
    public Guid SlideSetId { get; set; }
    public string Name { get; set; } = "";
    public bool HasPath { get; set; }
    public bool DirectoryExists { get; set; }
    public int ExpectedSlides { get; set; }
    public int ActualSlides { get; set; }
    public string? Issue { get; set; }
}

public record CleanupResult
{
    public bool Success { get; set; }
    public List<string> DeletedDirectories { get; set; } = new();
    public List<string> Errors { get; set; } = new();
}
