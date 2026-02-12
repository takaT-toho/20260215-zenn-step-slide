using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Stepwise.API.Data;
using Stepwise.API.Entities;
using Stepwise.API.Services;

namespace Stepwise.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SlideSetsController : ControllerBase
{
    private readonly StepwiseDbContext _context;
    private readonly ISlideConversionService _slideConversion;
    private readonly ISlideStorageService _slideStorage;
    private readonly ILogger<SlideSetsController> _logger;

    public SlideSetsController(
        StepwiseDbContext context,
        ISlideConversionService slideConversion,
        ISlideStorageService slideStorage,
        ILogger<SlideSetsController> logger)
    {
        _context = context;
        _slideConversion = slideConversion;
        _slideStorage = slideStorage;
        _logger = logger;
    }

    /// <summary>
    /// Get all slide sets
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<SlideSetSummaryDto>>> GetSlideSets()
    {
        var slideSets = await _context.SlideSets
            .OrderByDescending(ss => ss.CreatedAt)
            .Select(ss => new SlideSetSummaryDto(
                ss.Id,
                ss.Name,
                ss.Description,
                ss.TotalSlides,
                ss.SlideAspectRatio,
                ss.CreatedAt,
                ss.Sessions.Count(s => s.IsActive)
            ))
            .ToListAsync();

        return Ok(slideSets);
    }

    /// <summary>
    /// Get slide set by ID with regions
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<SlideSetDetailDto>> GetSlideSet(Guid id)
    {
        var slideSet = await _context.SlideSets
            .Include(ss => ss.Regions)
            .FirstOrDefaultAsync(ss => ss.Id == id);

        if (slideSet == null) return NotFound();

        var regions = slideSet.Regions
            .OrderBy(r => r.SlideNumber)
            .ThenBy(r => r.Name)
            .Select(r => new SlideSetRegionDto(r.Id, r.SlideNumber, r.Name, r.X1, r.Y1, r.X2, r.Y2))
            .ToList();

        Dictionary<int, string>? speakerNotes = null;
        if (!string.IsNullOrEmpty(slideSet.SpeakerNotes))
        {
            try { speakerNotes = JsonSerializer.Deserialize<Dictionary<int, string>>(slideSet.SpeakerNotes); }
            catch { /* ignore deserialization errors */ }
        }

        return Ok(new SlideSetDetailDto(
            slideSet.Id,
            slideSet.Name,
            slideSet.Description,
            slideSet.TotalSlides,
            slideSet.SlideAspectRatio,
            slideSet.CreatedAt,
            regions,
            speakerNotes
        ));
    }

    /// <summary>
    /// Create a new slide set
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<SlideSetDetailDto>> CreateSlideSet([FromBody] CreateSlideSetRequest request)
    {
        var slideSet = new SlideSet
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description,
            CreatedAt = DateTime.UtcNow
        };

        _context.SlideSets.Add(slideSet);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetSlideSet),
            new { id = slideSet.Id },
            new SlideSetDetailDto(
                slideSet.Id,
                slideSet.Name,
                slideSet.Description,
                slideSet.TotalSlides,
                slideSet.SlideAspectRatio,
                slideSet.CreatedAt,
                new List<SlideSetRegionDto>(),
                null
            ));
    }

    /// <summary>
    /// Update slide set
    /// </summary>
    [HttpPut("{id}")]
    public async Task<ActionResult<SlideSetDetailDto>> UpdateSlideSet(Guid id, [FromBody] UpdateSlideSetRequest request)
    {
        var slideSet = await _context.SlideSets
            .Include(ss => ss.Regions)
            .FirstOrDefaultAsync(ss => ss.Id == id);

        if (slideSet == null) return NotFound();

        if (request.Name != null)
            slideSet.Name = request.Name;

        if (request.Description != null)
            slideSet.Description = request.Description;

        await _context.SaveChangesAsync();

        var regions = slideSet.Regions
            .OrderBy(r => r.SlideNumber)
            .ThenBy(r => r.Name)
            .Select(r => new SlideSetRegionDto(r.Id, r.SlideNumber, r.Name, r.X1, r.Y1, r.X2, r.Y2))
            .ToList();

        return Ok(new SlideSetDetailDto(
            slideSet.Id,
            slideSet.Name,
            slideSet.Description,
            slideSet.TotalSlides,
            slideSet.SlideAspectRatio,
            slideSet.CreatedAt,
            regions,
            null
        ));
    }

    /// <summary>
    /// Delete slide set
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteSlideSet(Guid id)
    {
        var slideSet = await _context.SlideSets.FindAsync(id);
        if (slideSet == null) return NotFound();

        // Delete slide files if they exist
        if (!string.IsNullOrEmpty(slideSet.SlidesPath))
        {
            try
            {
                await _slideStorage.DeleteSlidesAsync(slideSet.SlidesPath);
                _logger.LogInformation("Deleted slides for SlideSet {SlideSetId}", id);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to delete slides for SlideSet {SlideSetId}", id);
            }
        }

        _context.SlideSets.Remove(slideSet);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Upload slides to a slide set
    /// </summary>
    [HttpPost("{id}/slides")]
    [RequestSizeLimit(100_000_000)] // 100MB limit
    public async Task<ActionResult<SlideUploadResponse>> UploadSlides(Guid id, IFormFile file)
    {
        var slideSet = await _context.SlideSets.FindAsync(id);
        if (slideSet == null) return NotFound("SlideSet not found");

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

        _logger.LogInformation("Uploading slides for SlideSet {SlideSetId}, file: {FileName}, size: {Size} bytes",
            id, file.FileName, file.Length);

        try
        {
            // Delete existing slides if any
            var storageKey = _slideStorage.GetStorageKey(id);
            if (!string.IsNullOrEmpty(slideSet.SlidesPath))
            {
                await _slideStorage.DeleteSlidesAsync(slideSet.SlidesPath);
            }

            // Convert PPTX to images in a temp directory
            var tempOutputDir = Path.Combine(Path.GetTempPath(), $"stepwise_slides_{Guid.NewGuid()}");
            Directory.CreateDirectory(tempOutputDir);

            try
            {
                await using var stream = file.OpenReadStream();
                var result = await _slideConversion.ConvertPptxToImagesAsync(stream, tempOutputDir);

                // Upload converted slides to storage
                for (int i = 1; i <= result.SlideCount; i++)
                {
                    var localPath = Path.Combine(tempOutputDir, $"slide_{i:D3}.png");
                    await using var slideStream = System.IO.File.OpenRead(localPath);
                    await _slideStorage.UploadSlideAsync(storageKey, i, slideStream);
                }

                // Update slide set
                slideSet.TotalSlides = result.SlideCount;
                slideSet.SlidesPath = storageKey;
                slideSet.SlideAspectRatio = result.AspectRatio;
                slideSet.SpeakerNotes = result.SpeakerNotes != null
                    ? JsonSerializer.Serialize(result.SpeakerNotes)
                    : null;
                await _context.SaveChangesAsync();

                _logger.LogInformation("Successfully converted {SlideCount} slides for SlideSet {SlideSetId} with aspect ratio {AspectRatio}",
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
            _logger.LogError(ex, "Failed to convert slides for SlideSet {SlideSetId}", id);
            return StatusCode(500, $"Failed to convert slides: {ex.Message}");
        }
    }

    /// <summary>
    /// Get a slide image
    /// </summary>
    [HttpGet("{id}/slides/{number:int}")]
    public async Task<IActionResult> GetSlide(Guid id, int number)
    {
        var slideSet = await _context.SlideSets.FindAsync(id);
        if (slideSet == null) return NotFound("SlideSet not found");

        if (string.IsNullOrEmpty(slideSet.SlidesPath))
        {
            return NotFound("No slides uploaded for this slide set");
        }

        if (number < 1 || number > slideSet.TotalSlides)
        {
            return BadRequest($"Slide number must be between 1 and {slideSet.TotalSlides}");
        }

        var imageBytes = await _slideStorage.GetSlideAsync(slideSet.SlidesPath, number);
        if (imageBytes == null)
        {
            return NotFound($"Slide {number} not found");
        }

        return File(imageBytes, "image/png", $"slide_{number}.png");
    }

    /// <summary>
    /// Get all regions for a slide set
    /// </summary>
    [HttpGet("{id}/regions")]
    public async Task<ActionResult<IEnumerable<SlideSetRegionDto>>> GetRegions(Guid id)
    {
        var slideSet = await _context.SlideSets.FindAsync(id);
        if (slideSet == null) return NotFound();

        var regions = await _context.SlideSetRegions
            .Where(r => r.SlideSetId == id)
            .OrderBy(r => r.SlideNumber)
            .ThenBy(r => r.Name)
            .Select(r => new SlideSetRegionDto(r.Id, r.SlideNumber, r.Name, r.X1, r.Y1, r.X2, r.Y2))
            .ToListAsync();

        return Ok(regions);
    }

    /// <summary>
    /// Create a region in a slide set
    /// </summary>
    [HttpPost("{id}/regions")]
    public async Task<ActionResult<SlideSetRegionDto>> CreateRegion(Guid id, [FromBody] CreateSlideSetRegionRequest request)
    {
        var slideSet = await _context.SlideSets.FindAsync(id);
        if (slideSet == null) return NotFound();

        // Validate coordinates
        if (request.X1 < 0 || request.X1 > 100 || request.Y1 < 0 || request.Y1 > 100 ||
            request.X2 < 0 || request.X2 > 100 || request.Y2 < 0 || request.Y2 > 100)
        {
            return BadRequest("Coordinates must be between 0 and 100");
        }

        if (request.X1 >= request.X2 || request.Y1 >= request.Y2)
        {
            return BadRequest("Invalid region: X1 must be less than X2 and Y1 must be less than Y2");
        }

        var region = new SlideSetRegion
        {
            Id = Guid.NewGuid(),
            SlideSetId = id,
            SlideNumber = request.SlideNumber,
            Name = request.Name,
            X1 = request.X1,
            Y1 = request.Y1,
            X2 = request.X2,
            Y2 = request.Y2,
            CreatedAt = DateTime.UtcNow
        };

        _context.SlideSetRegions.Add(region);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetRegions),
            new { id },
            new SlideSetRegionDto(region.Id, region.SlideNumber, region.Name, region.X1, region.Y1, region.X2, region.Y2));
    }

    /// <summary>
    /// Update a region
    /// </summary>
    [HttpPut("{id}/regions/{regionId}")]
    public async Task<ActionResult<SlideSetRegionDto>> UpdateRegion(Guid id, Guid regionId, [FromBody] UpdateSlideSetRegionRequest request)
    {
        var region = await _context.SlideSetRegions.FindAsync(regionId);
        if (region == null || region.SlideSetId != id)
        {
            return NotFound();
        }

        if (request.Name != null)
            region.Name = request.Name;

        if (request.X1.HasValue && request.Y1.HasValue && request.X2.HasValue && request.Y2.HasValue)
        {
            if (request.X1.Value >= request.X2.Value || request.Y1.Value >= request.Y2.Value)
            {
                return BadRequest("Invalid region coordinates");
            }
            region.X1 = request.X1.Value;
            region.Y1 = request.Y1.Value;
            region.X2 = request.X2.Value;
            region.Y2 = request.Y2.Value;
        }

        await _context.SaveChangesAsync();

        return Ok(new SlideSetRegionDto(region.Id, region.SlideNumber, region.Name, region.X1, region.Y1, region.X2, region.Y2));
    }

    /// <summary>
    /// Delete a region
    /// </summary>
    [HttpDelete("{id}/regions/{regionId}")]
    public async Task<IActionResult> DeleteRegion(Guid id, Guid regionId)
    {
        var region = await _context.SlideSetRegions.FindAsync(regionId);
        if (region == null || region.SlideSetId != id)
        {
            return NotFound();
        }

        _context.SlideSetRegions.Remove(region);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}

// DTOs for SlideSets
public record SlideSetSummaryDto(
    Guid Id,
    string Name,
    string? Description,
    int TotalSlides,
    float SlideAspectRatio,
    DateTime CreatedAt,
    int ActiveSessionCount
);

public record SlideSetDetailDto(
    Guid Id,
    string Name,
    string? Description,
    int TotalSlides,
    float SlideAspectRatio,
    DateTime CreatedAt,
    List<SlideSetRegionDto> Regions,
    Dictionary<int, string>? SpeakerNotes
);

public record SlideSetRegionDto(Guid Id, int SlideNumber, string Name, float X1, float Y1, float X2, float Y2);

public record CreateSlideSetRequest(string Name, string? Description);
public record UpdateSlideSetRequest(string? Name, string? Description);
public record CreateSlideSetRegionRequest(int SlideNumber, string Name, float X1, float Y1, float X2, float Y2);
public record UpdateSlideSetRegionRequest(string? Name, float? X1, float? Y1, float? X2, float? Y2);
