using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;

namespace Stepwise.LlmAdapter
{
    public class OpenAiProvider : ILlmProvider
    {
        private readonly string _apiKey;
        private readonly string _model;
        private readonly HttpClient _httpClient;
        private readonly ILogger<OpenAiProvider> _logger;
        private const string EndpointUrl = "https://api.openai.com/v1/chat/completions";

        public OpenAiProvider(string apiKey, string model, HttpClient httpClient, ILogger<OpenAiProvider> logger)
        {
            _apiKey = apiKey;
            _model = model;
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<string> GenerateQuestionTemplate(string slideContext, List<string> tags, int participantCount)
        {
            try
            {
                var mainTag = PromptBuilder.GetMainTag(tags);
                var prompt = PromptBuilder.BuildQuestionTemplatePrompt(slideContext, mainTag, participantCount);
                var responseText = await SendOpenAiRequest(prompt);

                if (string.IsNullOrEmpty(responseText))
                    return "質問の生成に失敗しました。";

                return PromptBuilder.FormatTemplateResponse(responseText);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "OpenAI API call failed");
                return "AIによる生成に失敗しました。もう一度試すか、手動で入力してください。";
            }
        }

        public async Task<List<QuestionCandidate>> GenerateQuestionCandidates(string slideContext, List<string> tags, string? sectionContent = null, int candidateCount = 3)
        {
            var mainTag = PromptBuilder.GetMainTag(tags);
            try
            {
                var prompt = PromptBuilder.BuildQuestionCandidatesPrompt(slideContext, mainTag, sectionContent, candidateCount);
                var responseText = await SendOpenAiRequest(prompt);

                if (string.IsNullOrEmpty(responseText))
                    return PromptBuilder.GetFallbackCandidates(mainTag, slideContext);

                var candidates = PromptBuilder.ParseCandidatesResponse(responseText);
                return candidates ?? PromptBuilder.GetFallbackCandidates(mainTag, slideContext);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "OpenAI API call failed for question candidates");
                return PromptBuilder.GetFallbackCandidates(mainTag, slideContext);
            }
        }

        public Task<List<string>> SuggestTags(string slideContent)
        {
            return Task.FromResult(PromptBuilder.GetDefaultTags());
        }

        /// <summary>
        /// OpenAI API にプロンプトを送信し、テキスト応答を返す。
        /// </summary>
        private async Task<string?> SendOpenAiRequest(string prompt)
        {
            var requestBody = new
            {
                model = _model,
                messages = new[]
                {
                    new { role = "user", content = prompt }
                },
                temperature = 0.7
            };

            var json = JsonSerializer.Serialize(requestBody);
            var request = new HttpRequestMessage(HttpMethod.Post, EndpointUrl);
            request.Headers.Add("Authorization", $"Bearer {_apiKey}");
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();

            var responseJson = await response.Content.ReadAsStringAsync();
            var openAiResponse = JsonSerializer.Deserialize<OpenAiResponse>(responseJson);
            return openAiResponse?.Choices?.FirstOrDefault()?.Message?.Content;
        }

        // Response DTOs
        private class OpenAiResponse
        {
            [JsonPropertyName("choices")]
            public List<Choice>? Choices { get; set; }
        }

        private class Choice
        {
            [JsonPropertyName("message")]
            public Message? Message { get; set; }
        }

        private class Message
        {
            [JsonPropertyName("content")]
            public string? Content { get; set; }
        }
    }
}
