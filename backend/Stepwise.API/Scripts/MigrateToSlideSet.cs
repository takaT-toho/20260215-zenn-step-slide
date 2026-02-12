// Data Migration Script: Session -> SlideSet
// Run this script BEFORE Phase 8 (旧API廃止と必須化)
//
// This script:
// 1. Creates SlideSet for each Session that has slides
// 2. Moves slide files from /app/slides/{sessionId}/ to /app/slides/{slideSetId}/
// 3. Migrates Region data to SlideSetRegion
// 4. Updates Session to reference the new SlideSet
//
// Usage: Add this as a console command or run as a standalone script

using Microsoft.EntityFrameworkCore;
using Stepwise.API.Data;
using Stepwise.API.Entities;

namespace Stepwise.API.Scripts;

public class MigrateToSlideSet
{
    private readonly StepwiseDbContext _context;
    private readonly ILogger<MigrateToSlideSet> _logger;
    private const string SlidesBasePath = "/app/slides";

    public MigrateToSlideSet(StepwiseDbContext context, ILogger<MigrateToSlideSet> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task MigrateAsync()
    {
        _logger.LogInformation("Starting migration to SlideSet structure...");

        // Get all sessions that have slides but no SlideSetId
        var sessionsToMigrate = await _context.Sessions
            .Where(s => s.SlideSetId == null && s.TotalSlides > 0 && s.SlidesPath != null)
            .Include(s => s.Pins)
            .ToListAsync();

        _logger.LogInformation("Found {Count} sessions to migrate", sessionsToMigrate.Count);

        foreach (var session in sessionsToMigrate)
        {
            try
            {
                await MigrateSessionAsync(session);
                _logger.LogInformation("Successfully migrated session {SessionId}: {Title}", session.Id, session.Title);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to migrate session {SessionId}: {Title}", session.Id, session.Title);
                // Continue with next session
            }
        }

        _logger.LogInformation("Migration completed.");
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
            // Create new directory
            Directory.CreateDirectory(newPath);

            // Copy all files to new location
            foreach (var file in Directory.GetFiles(oldPath))
            {
                var fileName = Path.GetFileName(file);
                var destPath = Path.Combine(newPath, fileName);
                File.Copy(file, destPath, overwrite: true);
            }

            slideSet.SlidesPath = newPath;
            _logger.LogInformation("Copied slides from {OldPath} to {NewPath}", oldPath, newPath);
        }
        else
        {
            _logger.LogWarning("Session {SessionId} has no slides directory at {Path}", session.Id, oldPath);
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

        _logger.LogInformation("Migrated {Count} regions for session {SessionId}", regions.Count, session.Id);

        // Update session to reference SlideSet
        session.SlideSetId = slideSet.Id;

        await _context.SaveChangesAsync();

        // Optionally: Delete old slide directory after successful migration
        // Uncomment this after verifying migration is successful
        // if (!string.IsNullOrEmpty(oldPath) && Directory.Exists(oldPath))
        // {
        //     Directory.Delete(oldPath, recursive: true);
        //     _logger.LogInformation("Deleted old slides directory: {Path}", oldPath);
        // }
    }

    // Verification method - call after migration
    public async Task VerifyMigrationAsync()
    {
        _logger.LogInformation("Verifying migration...");

        // Check for sessions without SlideSetId that have slides
        var unmigrated = await _context.Sessions
            .Where(s => s.SlideSetId == null && s.TotalSlides > 0)
            .CountAsync();

        if (unmigrated > 0)
        {
            _logger.LogWarning("Found {Count} sessions that were not migrated", unmigrated);
        }
        else
        {
            _logger.LogInformation("All sessions with slides have been migrated to SlideSet structure");
        }

        // Verify all SlideSets have accessible slide files
        var slideSets = await _context.SlideSets
            .Where(ss => ss.TotalSlides > 0)
            .ToListAsync();

        foreach (var ss in slideSets)
        {
            if (string.IsNullOrEmpty(ss.SlidesPath))
            {
                _logger.LogWarning("SlideSet {Id} has no slides path", ss.Id);
                continue;
            }

            if (!Directory.Exists(ss.SlidesPath))
            {
                _logger.LogError("SlideSet {Id} slides directory does not exist: {Path}", ss.Id, ss.SlidesPath);
                continue;
            }

            var slideCount = Directory.GetFiles(ss.SlidesPath, "slide_*.png").Length;
            if (slideCount != ss.TotalSlides)
            {
                _logger.LogWarning("SlideSet {Id} has {Actual} slide files but TotalSlides is {Expected}",
                    ss.Id, slideCount, ss.TotalSlides);
            }
        }

        _logger.LogInformation("Verification completed.");
    }
}
