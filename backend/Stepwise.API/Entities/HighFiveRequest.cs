namespace Stepwise.API.Entities;

public class HighFiveRequest
{
    public Guid Id { get; set; }
    public Guid ClusterId { get; set; }
    public Guid UserId { get; set; }
    public Guid SessionId { get; set; }
    public HighFiveRequestStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public Guid? PairedWithUserId { get; set; }
    public Guid? PairedRequestId { get; set; }
    public DateTime? PairedAt { get; set; }

    // Navigation
    public PinCluster Cluster { get; set; } = null!;
    public User User { get; set; } = null!;
    public Session Session { get; set; } = null!;
}
