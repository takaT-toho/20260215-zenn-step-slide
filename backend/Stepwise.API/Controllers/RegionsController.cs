using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Stepwise.API.Data;
using Stepwise.API.Entities;

namespace Stepwise.API.Controllers;

[ApiController]
[Route("api/sessions/{sessionId}/[controller]")]
public class RegionsController : ControllerBase
{
    private readonly StepwiseDbContext _context;

    public RegionsController(StepwiseDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Get all regions for a session
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<RegionDto>>> GetRegions(Guid sessionId)
    {
        var regions = await _context.Regions
            .Where(r => r.SessionId == sessionId)
            .OrderBy(r => r.SlideNumber)
            .ThenBy(r => r.Name)
            .Select(r => new RegionDto(r.Id, r.SlideNumber, r.Name, r.X1, r.Y1, r.X2, r.Y2))
            .ToListAsync();

        return Ok(regions);
    }

    /// <summary>
    /// Get regions for a specific slide
    /// </summary>
    [HttpGet("slide/{slideNumber}")]
    public async Task<ActionResult<IEnumerable<RegionDto>>> GetSlideRegions(Guid sessionId, int slideNumber)
    {
        var regions = await _context.Regions
            .Where(r => r.SessionId == sessionId && r.SlideNumber == slideNumber)
            .OrderBy(r => r.Name)
            .Select(r => new RegionDto(r.Id, r.SlideNumber, r.Name, r.X1, r.Y1, r.X2, r.Y2))
            .ToListAsync();

        return Ok(regions);
    }

    /// <summary>
    /// Create a new region (presenter only)
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<RegionDto>> CreateRegion(Guid sessionId, [FromBody] CreateRegionRequest request)
    {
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

        // Ensure Session exists (auto-create if not)
        var session = await _context.Sessions.FindAsync(sessionId);
        if (session == null)
        {
            session = new Session
            {
                Id = sessionId,
                Title = "Auto-created Session",
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };
            _context.Sessions.Add(session);
        }

        var region = new Region
        {
            Id = Guid.NewGuid(),
            SessionId = sessionId,
            SlideNumber = request.SlideNumber,
            Name = request.Name,
            X1 = request.X1,
            Y1 = request.Y1,
            X2 = request.X2,
            Y2 = request.Y2,
            CreatedAt = DateTime.UtcNow
        };

        _context.Regions.Add(region);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetRegions),
            new { sessionId },
            new RegionDto(region.Id, region.SlideNumber, region.Name, region.X1, region.Y1, region.X2, region.Y2));
    }

    /// <summary>
    /// Update a region
    /// </summary>
    [HttpPut("{regionId}")]
    public async Task<ActionResult<RegionDto>> UpdateRegion(Guid sessionId, Guid regionId, [FromBody] UpdateRegionRequest request)
    {
        var region = await _context.Regions.FindAsync(regionId);
        if (region == null || region.SessionId != sessionId)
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

        return Ok(new RegionDto(region.Id, region.SlideNumber, region.Name, region.X1, region.Y1, region.X2, region.Y2));
    }

    /// <summary>
    /// Delete a region
    /// </summary>
    [HttpDelete("{regionId}")]
    public async Task<IActionResult> DeleteRegion(Guid sessionId, Guid regionId)
    {
        var region = await _context.Regions.FindAsync(regionId);
        if (region == null || region.SessionId != sessionId)
        {
            return NotFound();
        }

        _context.Regions.Remove(region);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}

public record RegionDto(Guid Id, int SlideNumber, string Name, float X1, float Y1, float X2, float Y2);
public record CreateRegionRequest(int SlideNumber, string Name, float X1, float Y1, float X2, float Y2);
public record UpdateRegionRequest(string? Name, float? X1, float? Y1, float? X2, float? Y2);
