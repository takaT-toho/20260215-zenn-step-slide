using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;

namespace Stepwise.LlmAdapter
{
    public class GoogleGeminiProvider : ILlmProvider
    {
        private readonly string _apiKey;
        private readonly string _model;
        private readonly bool _useVertexAi;
        private readonly HttpClient _httpClient;
        private readonly ILogger<GoogleGeminiProvider> _logger;

        // AI Studio endpoint
        private const string AiStudioEndpoint = "https://generativelanguage.googleapis.com/v1beta/models";
        // Vertex AI endpoint (APIキー認証)
        private const string VertexAiEndpoint = "https://aiplatform.googleapis.com/v1/publishers/google/models";

        public GoogleGeminiProvider(string apiKey, string model, bool useVertexAi, HttpClient httpClient, ILogger<GoogleGeminiProvider> logger)
        {
            _apiKey = apiKey;
            _model = model;
            _useVertexAi = useVertexAi;
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<string> GenerateQuestionTemplate(string slideContext, List<string> tags, int participantCount)
        {
            try
            {
                var mainTag = PromptBuilder.GetMainTag(tags);
                var prompt = PromptBuilder.BuildQuestionTemplatePrompt(slideContext, mainTag, participantCount);
                var responseText = await SendGeminiRequest(prompt);

                if (string.IsNullOrEmpty(responseText))
                    return "質問の生成に失敗しました。";

                return PromptBuilder.FormatTemplateResponse(responseText);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Gemini API call failed");
                return "AIによる生成に失敗しました。もう一度試すか、手動で入力してください。";
            }
        }

        public async Task<List<QuestionCandidate>> GenerateQuestionCandidates(string slideContext, List<string> tags, string? sectionContent = null, int candidateCount = 3)
        {
            var mainTag = PromptBuilder.GetMainTag(tags);
            try
            {
                var prompt = PromptBuilder.BuildQuestionCandidatesPrompt(slideContext, mainTag, sectionContent, candidateCount);
                var responseText = await SendGeminiRequest(prompt);

                if (string.IsNullOrEmpty(responseText))
                    return PromptBuilder.GetFallbackCandidates(mainTag, slideContext);

                var candidates = PromptBuilder.ParseCandidatesResponse(responseText);
                return candidates ?? PromptBuilder.GetFallbackCandidates(mainTag, slideContext);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Gemini API call failed for question candidates");
                return PromptBuilder.GetFallbackCandidates(mainTag, slideContext);
            }
        }

        public Task<List<string>> SuggestTags(string slideContent)
        {
            return Task.FromResult(PromptBuilder.GetDefaultTags());
        }

        /// <summary>
        /// Gemini API にプロンプトを送信し、テキスト応答を返す。
        /// </summary>
        private async Task<string?> SendGeminiRequest(string prompt)
        {
            var requestBody = new
            {
                contents = new[]
                {
                    new { role = "user", parts = new[] { new { text = prompt } } }
                }
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var url = _useVertexAi
                ? $"{VertexAiEndpoint}/{_model}:streamGenerateContent?key={_apiKey}"
                : $"{AiStudioEndpoint}/{_model}:generateContent?key={_apiKey}";

            var response = await _httpClient.PostAsync(url, content);
            var responseJson = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Gemini API returned {StatusCode}: {ResponseBody}",
                    (int)response.StatusCode, responseJson);
                return null;
            }

            if (_useVertexAi)
            {
                // streamGenerateContent returns JSON array of chunks
                var streamResponses = JsonSerializer.Deserialize<List<GeminiResponse>>(responseJson);
                return string.Join("", streamResponses?
                    .SelectMany(r => r.Candidates ?? Enumerable.Empty<Candidate>())
                    .SelectMany(c => c.Content?.Parts ?? Enumerable.Empty<Part>())
                    .Select(p => p.Text)
                    .Where(t => t != null) ?? Enumerable.Empty<string>());
            }
            else
            {
                var geminiResponse = JsonSerializer.Deserialize<GeminiResponse>(responseJson);
                return geminiResponse?.Candidates?.FirstOrDefault()?.Content?.Parts?.FirstOrDefault()?.Text;
            }
        }

        // Response DTOs
        private class GeminiResponse
        {
            [JsonPropertyName("candidates")]
            public List<Candidate>? Candidates { get; set; }
        }

        private class Candidate
        {
            [JsonPropertyName("content")]
            public Content? Content { get; set; }
        }

        private class Content
        {
            [JsonPropertyName("parts")]
            public List<Part>? Parts { get; set; }
        }

        private class Part
        {
            [JsonPropertyName("text")]
            public string? Text { get; set; }
        }
    }
}
