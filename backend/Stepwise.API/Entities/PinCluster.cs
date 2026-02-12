namespace Stepwise.API.Entities;

public class PinCluster
{
    public Guid Id { get; set; }
    public Guid SessionId { get; set; }
    public int SlideNumber { get; set; }
    public int TagId { get; set; }
    public float CenterX { get; set; }
    public float CenterY { get; set; }
    public int PinCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Session Session { get; set; } = null!;
    public Tag Tag { get; set; } = null!;
    public ICollection<PinClusterMember> Members { get; set; } = new List<PinClusterMember>();
    public ICollection<HighFiveRequest> HighFiveRequests { get; set; } = new List<HighFiveRequest>();
}
