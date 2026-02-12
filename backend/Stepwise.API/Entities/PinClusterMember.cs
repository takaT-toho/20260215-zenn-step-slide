namespace Stepwise.API.Entities;

public class PinClusterMember
{
    public Guid ClusterId { get; set; }
    public Guid PinId { get; set; }
    public DateTime JoinedAt { get; set; }

    public PinCluster Cluster { get; set; } = null!;
    public Pin Pin { get; set; } = null!;
}
