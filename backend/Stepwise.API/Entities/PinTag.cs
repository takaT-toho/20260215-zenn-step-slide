namespace Stepwise.API.Entities;

public class PinTag
{
    public Guid PinId { get; set; }
    public int TagId { get; set; }
    public DateTime AssignedAt { get; set; }

    public Pin Pin { get; set; } = null!;
    public Tag Tag { get; set; } = null!;
}
