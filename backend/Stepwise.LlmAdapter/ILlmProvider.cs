using System.Collections.Generic;
using System.Threading.Tasks;

namespace Stepwise.LlmAdapter
{
    public interface ILlmProvider
    {
        Task<string> GenerateQuestionTemplate(string slideContext, List<string> tags, int participantCount);
        Task<List<string>> SuggestTags(string slideContent);
        Task<List<QuestionCandidate>> GenerateQuestionCandidates(string slideContext, List<string> tags, string? sectionContent = null, int candidateCount = 3);
    }
}
