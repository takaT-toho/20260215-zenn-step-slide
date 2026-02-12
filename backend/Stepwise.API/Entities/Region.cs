namespace Stepwise.API.Entities;

/// <summary>
/// Represents a predefined region on a slide that groups related content.
/// Pins within a region will be matched together regardless of exact position.
/// </summary>
public class Region
{
    public Guid Id { get; set; }
    public Guid SessionId { get; set; }
    public int SlideNumber { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Top-left X coordinate (0-100%)
    /// </summary>
    public float X1 { get; set; }

    /// <summary>
    /// Top-left Y coordinate (0-100%)
    /// </summary>
    public float Y1 { get; set; }

    /// <summary>
    /// Bottom-right X coordinate (0-100%)
    /// </summary>
    public float X2 { get; set; }

    /// <summary>
    /// Bottom-right Y coordinate (0-100%)
    /// </summary>
    public float Y2 { get; set; }

    public DateTime CreatedAt { get; set; }

    public Session Session { get; set; } = null!;
}
