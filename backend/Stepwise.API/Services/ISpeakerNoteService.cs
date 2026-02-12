namespace Stepwise.API.Services;

/// <summary>
/// LLM に渡すスライドコンテキスト情報。
/// </summary>
public record SlideContext(
    string SlideDescription,
    string? SectionContent
);

public interface ISpeakerNoteService
{
    /// <summary>
    /// LLM質問生成用のスライドコンテキストを構築する。
    /// セッションからSlideSetを辿り、スピーカーノートをパースし、
    /// リージョン名でセクションを照合する。
    /// </summary>
    Task<SlideContext> GetSlideContextAsync(Guid sessionId, int slideNumber, string? regionName);
}
