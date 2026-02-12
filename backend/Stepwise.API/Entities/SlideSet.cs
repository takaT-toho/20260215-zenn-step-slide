namespace Stepwise.API.Entities;

/// <summary>
/// Represents a reusable set of slides with predefined regions.
/// Can be associated with multiple sessions.
/// </summary>
public class SlideSet
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public int TotalSlides { get; set; } = 0;
    public string? SlidesPath { get; set; }
    public float SlideAspectRatio { get; set; } = 16f / 9f;
    public string? SpeakerNotes { get; set; }

    // Navigation properties
    public ICollection<SlideSetRegion> Regions { get; set; } = new List<SlideSetRegion>();
    public ICollection<Session> Sessions { get; set; } = new List<Session>();
}
