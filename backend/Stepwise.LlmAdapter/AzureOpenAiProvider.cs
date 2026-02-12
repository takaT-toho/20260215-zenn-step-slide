using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;

namespace Stepwise.LlmAdapter
{
    public class AzureOpenAiProvider : ILlmProvider
    {
        private readonly string _apiKey;
        private readonly string _endpoint;
        private readonly string _deploymentName;
        private readonly string _apiVersion;
        private readonly HttpClient _httpClient;
        private readonly ILogger<AzureOpenAiProvider> _logger;

        public AzureOpenAiProvider(
            string apiKey,
            string endpoint,
            string deploymentName,
            string apiVersion,
            HttpClient httpClient,
            ILogger<AzureOpenAiProvider> logger)
        {
            _apiKey = apiKey;
            _endpoint = endpoint.TrimEnd('/');
            _deploymentName = deploymentName;
            _apiVersion = apiVersion;
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<string> GenerateQuestionTemplate(string slideContext, List<string> tags, int participantCount)
        {
            try
            {
                var mainTag = PromptBuilder.GetMainTag(tags);
                var prompt = PromptBuilder.BuildQuestionTemplatePrompt(slideContext, mainTag, participantCount);
                var responseText = await SendAzureRequest(prompt);

                if (string.IsNullOrEmpty(responseText))
                    return "質問の生成に失敗しました。";

                return PromptBuilder.FormatTemplateResponse(responseText);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Azure OpenAI API call failed");
                return "AIによる生成に失敗しました。もう一度試すか、手動で入力してください。";
            }
        }

        public async Task<List<QuestionCandidate>> GenerateQuestionCandidates(string slideContext, List<string> tags, string? sectionContent = null, int candidateCount = 3)
        {
            var mainTag = PromptBuilder.GetMainTag(tags);
            try
            {
                var prompt = PromptBuilder.BuildQuestionCandidatesPrompt(slideContext, mainTag, sectionContent, candidateCount);
                var responseText = await SendAzureRequest(prompt);

                if (string.IsNullOrEmpty(responseText))
                    return PromptBuilder.GetFallbackCandidates(mainTag, slideContext);

                var candidates = PromptBuilder.ParseCandidatesResponse(responseText);
                return candidates ?? PromptBuilder.GetFallbackCandidates(mainTag, slideContext);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Azure OpenAI API call failed for question candidates");
                return PromptBuilder.GetFallbackCandidates(mainTag, slideContext);
            }
        }

        public Task<List<string>> SuggestTags(string slideContent)
        {
            return Task.FromResult(PromptBuilder.GetDefaultTags());
        }

        /// <summary>
        /// Azure OpenAI API にプロンプトを送信し、テキスト応答を返す。
        /// </summary>
        private async Task<string?> SendAzureRequest(string prompt)
        {
            var url = $"{_endpoint}/openai/deployments/{_deploymentName}/chat/completions?api-version={_apiVersion}";

            var requestBody = new
            {
                messages = new[]
                {
                    new { role = "user", content = prompt }
                },
                temperature = 0.7
            };

            var json = JsonSerializer.Serialize(requestBody);
            var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Headers.Add("api-key", _apiKey);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();

            var responseJson = await response.Content.ReadAsStringAsync();
            var azureResponse = JsonSerializer.Deserialize<AzureOpenAiResponse>(responseJson);
            return azureResponse?.Choices?.FirstOrDefault()?.Message?.Content;
        }

        // Response DTOs (same format as OpenAI)
        private class AzureOpenAiResponse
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
