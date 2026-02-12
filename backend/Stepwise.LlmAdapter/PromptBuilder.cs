using System.Text.Json;

namespace Stepwise.LlmAdapter;

/// <summary>
/// LLM プロンプトの構築・フォールバック・レスポンス処理を一元管理する。
/// 各プロバイダ（Google/OpenAI/Azure）で共通のロジックを集約。
/// </summary>
public static class PromptBuilder
{
    private static readonly JsonSerializerOptions CaseInsensitiveOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// 質問候補生成用のプロンプトを構築する。
    /// </summary>
    public static string BuildQuestionCandidatesPrompt(
        string slideContext, string mainTag,
        string? sectionContent, int candidateCount)
    {
        var backgroundBlock = sectionContent != null
            ? $"参加者が興味を示した箇所の背景情報: {sectionContent}\n"
            : "";
        var backgroundConstraint = sectionContent != null
            ? "\n- 背景情報は質問の方向性を定めるための参考情報です。背景情報の用語をそのまま質問文に使わず、内容を踏まえた質問にしてください。"
            : "";

        return $@"
あなたは会議のファシリテーターを支援するAIです。
参加者がスライドの特定の箇所にピンを留め、「{mainTag}」というタグを付けました。
この情報を元に、異なる角度から質問候補を{candidateCount}つ生成してください。

## コンテキスト
スライドの内容: {slideContext}
{backgroundBlock}タグ: {mainTag}

## 制約
- 質問文は20文字以内を厳守してください。簡潔で核心を突く表現にしてください。
- 丁寧語（ですます調）を使用してください。
- 各質問は異なる視点・角度から作成してください。{backgroundConstraint}
- 出力はJSON配列形式のみとしてください。

## 出力フォーマット
[
  {{""question"": ""質問文1"", ""intent"": ""質問の意図1""}},
  {{""question"": ""質問文2"", ""intent"": ""質問の意図2""}},
  {{""question"": ""質問文3"", ""intent"": ""質問の意図3""}}
]
";
    }

    /// <summary>
    /// 質問テンプレート生成用のプロンプトを構築する。
    /// </summary>
    public static string BuildQuestionTemplatePrompt(
        string slideContext, string mainTag, int participantCount)
    {
        return $@"
あなたは会議のファシリテーターを支援するAIです。
{participantCount}人の参加者がスライドの特定の箇所にピンを留め、「{mainTag}」というタグを付けました。
この情報を元に、参加者が抱いているであろう疑問を言語化し、質問のたたき台（ドラフト）を作成してください。

## コンテキスト
スライドの内容（推定）: {slideContext}
タグ: {mainTag}
参加者数: {participantCount}人

## 制約
- 質問は簡潔な日本語で記述してください。
- 丁寧語（ですます調）を使用してください。
- 出力はJSON形式のみとしてください。

## 出力フォーマット
{{
  ""question"": ""生成された質問文"",
  ""intent"": ""質問の意図や背景""
}}
";
    }

    /// <summary>
    /// LLM 応答テキストから JSON を抽出する。
    /// Markdown コードブロック（```json ... ```）を除去する。
    /// </summary>
    public static string CleanJsonResponse(string responseText)
    {
        return responseText.Replace("```json", "").Replace("```", "").Trim();
    }

    /// <summary>
    /// LLM 応答テキストから質問候補リストをパースする。
    /// パース失敗時は null を返す。
    /// </summary>
    public static List<QuestionCandidate>? ParseCandidatesResponse(string responseText)
    {
        var cleaned = CleanJsonResponse(responseText);
        return JsonSerializer.Deserialize<List<QuestionCandidate>>(cleaned, CaseInsensitiveOptions);
    }

    /// <summary>
    /// LLM 応答テキストからテンプレート結果を整形する。
    /// </summary>
    public static string FormatTemplateResponse(string responseText)
    {
        var cleaned = CleanJsonResponse(responseText);
        var resultObj = JsonSerializer.Deserialize<GeneratedQuestion>(cleaned);

        return $@"**【AI自動生成】**
- 意図：{resultObj?.Intent ?? "不明"}

📝 質問の下書き：
「{resultObj?.Question ?? cleaned}」";
    }

    /// <summary>
    /// LLM 呼び出し失敗時のフォールバック候補を返す。
    /// </summary>
    public static List<QuestionCandidate> GetFallbackCandidates(string tagName, string slideContext)
    {
        return new List<QuestionCandidate>
        {
            new() { Question = $"「{slideContext}」について、もう少し詳しく説明していただけますか？", Intent = "詳細の確認" },
            new() { Question = $"「{slideContext}」の具体的な例を教えていただけますか？", Intent = "具体例の要求" },
            new() { Question = $"「{slideContext}」が実際にどう影響するのか教えていただけますか？", Intent = "影響の確認" },
        };
    }

    /// <summary>
    /// デフォルトのタグ候補を返す。
    /// </summary>
    public static List<string> GetDefaultTags()
    {
        return new List<string>
        {
            "わからない", "本当？", "例えば？", "なぜ？", "それで？", "他の人は？"
        };
    }

    /// <summary>
    /// tags リストから主タグ名を取得する。
    /// </summary>
    public static string GetMainTag(List<string> tags, string fallback = "不明")
    {
        return tags.Count > 0 ? tags[0] : fallback;
    }

    // テンプレート応答パース用の内部 DTO
    private class GeneratedQuestion
    {
        [System.Text.Json.Serialization.JsonPropertyName("question")]
        public string? Question { get; set; }
        [System.Text.Json.Serialization.JsonPropertyName("intent")]
        public string? Intent { get; set; }
    }
}
