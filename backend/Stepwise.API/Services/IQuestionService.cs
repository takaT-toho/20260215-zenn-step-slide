using Stepwise.API.Entities;

namespace Stepwise.API.Services;

public interface IQuestionService
{
    /// <summary>
    /// 質問を直接作成する (タグ付き即投稿、乗っかり投稿で使用)。
    /// </summary>
    Task<Question> CreateDirectQuestionAsync(
        Guid sessionId, int slideNumber, float x, float y,
        string content, int contributorCount);

    /// <summary>
    /// 自由記述で Pin + Question を同時に作成する。
    /// </summary>
    Task<(Pin Pin, Question Question)> CreateCustomQuestionAsync(
        Guid sessionId, Guid userId, int slideNumber, float x, float y, string content);

    /// <summary>
    /// 質問を ID で取得する。
    /// </summary>
    Task<Question?> GetQuestionAsync(Guid questionId);

    /// <summary>
    /// 質問に乗っかる (ContributorCount を +1)。
    /// </summary>
    Task<bool> JoinQuestionAsync(Guid questionId);
}
