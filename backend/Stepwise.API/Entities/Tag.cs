namespace Stepwise.API.Entities;

public class Tag
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameJa { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string DescriptionJa { get; set; } = string.Empty;
    public string DescriptionEn { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }

    public ICollection<PinTag> PinTags { get; set; } = new List<PinTag>();
}
