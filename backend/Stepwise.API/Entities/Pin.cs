namespace Stepwise.API.Entities;

public enum PinType
{
    Question,   // 通常の質問ピン（タグ選択でマッチング）
    Attention,  // 気になるマーク（ヒートマップ用）
    Custom      // その他（自由記述で直接投稿）
}

public class Pin
{
    public Guid Id { get; set; }
    public Guid SessionId { get; set; }
    public Guid UserId { get; set; }
    public int SlideNumber { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public DateTime CreatedAt { get; set; }

    // 新規追加
    public PinType Type { get; set; } = PinType.Question;
    public string? CustomContent { get; set; }  // その他用の自由記述

    public Session Session { get; set; } = null!;
    public User User { get; set; } = null!;
    public ICollection<PinTag> PinTags { get; set; } = new List<PinTag>();
}
