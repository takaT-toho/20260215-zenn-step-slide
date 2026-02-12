namespace Stepwise.API.Entities;

public class Session
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public DateTime LastActivityAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; }
    public string PresenterToken { get; set; } = string.Empty;
    public Guid? CreatorUserId { get; set; }
    public int CurrentSlide { get; set; } = 1; // 現在表示中のスライド番号

    // SlideSet reference (nullable for backward compatibility during migration)
    public Guid? SlideSetId { get; set; }
    public SlideSet? SlideSet { get; set; }

    // Legacy fields - will be removed after Phase 9 migration
    public int TotalSlides { get; set; } = 0;
    public string? SlidesPath { get; set; }
    public float SlideAspectRatio { get; set; } = 16f / 9f; // デフォルトは16:9

    // Navigation properties
    public ICollection<Pin> Pins { get; set; } = new List<Pin>();
    public ICollection<Question> Questions { get; set; } = new List<Question>();
    public ICollection<HighFiveRequest> HighFiveRequests { get; set; } = new List<HighFiveRequest>();
}
