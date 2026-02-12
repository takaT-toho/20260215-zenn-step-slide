namespace Stepwise.API.Entities;

public class User
{
    public Guid Id { get; set; }
    public string? ExternalId { get; set; }
    public string? DisplayName { get; set; }
    public string? ConnectionId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime LastActiveAt { get; set; }

    public ICollection<Pin> Pins { get; set; } = new List<Pin>();
}
