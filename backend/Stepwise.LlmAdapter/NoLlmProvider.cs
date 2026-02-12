using System.Collections.Generic;
using System.Threading.Tasks;

namespace Stepwise.LlmAdapter
{
    /// <summary>
    /// LLMなしで動作するフォールバック実装。
    /// ルールベースのテンプレート生成と定義済みタグを使用。
    /// </summary>
    public class NoLlmProvider : ILlmProvider
    {
        private static readonly Dictionary<string, (string Template, string Description)> TagTemplates = new()
        {
            ["わからない"] = ("「{0}」について、もう少し詳しく説明していただけますか？", "説明が不十分だった点への質問"),
            ["本当？"] = ("「{0}」の根拠や出典を教えていただけますか？", "根拠・出典への質問"),
            ["例えば？"] = ("「{0}」について、具体的な例を挙げていただけますか？", "具体例の要求"),
            ["なぜ？"] = ("「{0}」について、その理由や背景を教えていただけますか？", "理由・背景への質問"),
            ["それで？"] = ("「{0}」によって、今後どのような影響やアクションが考えられますか？", "影響・次のアクションへの質問"),
            ["他の人は？"] = ("「{0}」について、異なる見解や他のアプローチはありますか？", "他の見解への質問"),
            // English fallbacks
            ["Unclear"] = ("Could you please explain more about '{0}'?", "Question about unclear point"),
            ["Evidence?"] = ("Could you share the evidence or source for '{0}'?", "Question about evidence"),
            ["Example?"] = ("Could you provide a concrete example of '{0}'?", "Request for example"),
            ["Why?"] = ("What is the reason or background behind '{0}'?", "Question about reason"),
            ["Impact?"] = ("What impact or next actions does '{0}' imply?", "Question about impact"),
            ["Others?"] = ("Are there different perspectives on '{0}'?", "Question about other views"),
        };

        // 候補生成用テンプレート（タグごとに3つの異なる角度）
        private static readonly Dictionary<string, List<(string Template, string Intent)>> CandidateTemplates = new()
        {
            ["わからない"] = new()
            {
                ("「{0}」について、もう少し詳しく説明していただけますか？", "詳細の確認"),
                ("「{0}」の前提知識として何を知っておくべきですか？", "前提知識の確認"),
                ("「{0}」を簡単な言葉で言い換えるとどうなりますか？", "平易な説明の要求"),
            },
            ["本当？"] = new()
            {
                ("「{0}」の根拠や出典を教えていただけますか？", "根拠の確認"),
                ("「{0}」を裏付けるデータはありますか？", "データの要求"),
                ("「{0}」に対する反論や異論はありますか？", "反論の確認"),
            },
            ["例えば？"] = new()
            {
                ("「{0}」の具体的な例を教えていただけますか？", "具体例の要求"),
                ("「{0}」が実際に使われている場面を教えてください", "実用例の要求"),
                ("「{0}」を身近なもので例えるとどうなりますか？", "たとえの要求"),
            },
            ["なぜ？"] = new()
            {
                ("「{0}」について、その理由や背景を教えていただけますか？", "理由の確認"),
                ("「{0}」を選んだ判断基準は何ですか？", "判断基準の確認"),
                ("「{0}」の歴史的な経緯はどのようなものですか？", "経緯の確認"),
            },
            ["それで？"] = new()
            {
                ("「{0}」によって、今後どのような影響がありますか？", "影響の確認"),
                ("「{0}」を踏まえて、次に何をすべきですか？", "次のアクションの確認"),
                ("「{0}」の実務への適用方法を教えてください", "実務適用の確認"),
            },
            ["他の人は？"] = new()
            {
                ("「{0}」について、異なる見解はありますか？", "異なる見解の確認"),
                ("「{0}」以外のアプローチにはどんなものがありますか？", "代替案の確認"),
                ("「{0}」について、業界での一般的な認識はどうですか？", "一般認識の確認"),
            },
        };

        public Task<string> GenerateQuestionTemplate(string slideContext, List<string> tags, int participantCount)
        {
            var mainTag = tags.Count > 0 ? tags[0] : "わからない";

            if (!TagTemplates.TryGetValue(mainTag, out var template))
            {
                template = TagTemplates["わからない"];
            }

            var questionText = string.Format(template.Template, slideContext);

            var result = $@"**【スライドについて】**
- 類型：{template.Description}
- 参加者：{participantCount}人

📝 質問の下書き：
「{questionText}」";

            return Task.FromResult(result);
        }

        public Task<List<QuestionCandidate>> GenerateQuestionCandidates(string slideContext, List<string> tags, string? sectionContent = null, int candidateCount = 3)
        {
            var mainTag = tags.Count > 0 ? tags[0] : "わからない";

            if (!CandidateTemplates.TryGetValue(mainTag, out var templates))
            {
                templates = CandidateTemplates["わからない"];
            }

            var candidates = new List<QuestionCandidate>();
            for (var i = 0; i < Math.Min(candidateCount, templates.Count); i++)
            {
                candidates.Add(new QuestionCandidate
                {
                    Question = string.Format(templates[i].Template, slideContext),
                    Intent = templates[i].Intent,
                });
            }

            return Task.FromResult(candidates);
        }

        public Task<List<string>> SuggestTags(string slideContent)
        {
            return Task.FromResult(PromptBuilder.GetDefaultTags());
        }
    }
}
