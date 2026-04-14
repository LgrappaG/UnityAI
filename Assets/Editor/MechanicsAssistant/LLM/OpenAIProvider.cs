using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace MechanicsAssistant.LLM
{
    /// <summary>
    /// OpenAI API provider for generating game mechanics using GPT models.
    /// Implements retry logic with exponential backoff and configurable timeout.
    /// </summary>
    public class OpenAIProvider : ILLMProvider
    {
        private const string API_ENDPOINT = "https://api.openai.com/v1/chat/completions";
        private const string DEFAULT_MODEL = "gpt-4o";
        private const int DEFAULT_TIMEOUT_SECONDS = 30;
        private const int MAX_TOKENS = 2000;
        private const int RETRY_ATTEMPTS = 3;

        private static readonly List<string> AVAILABLE_MODELS = new()
        {
            "gpt-4o",
            "gpt-4-turbo",
            "gpt-4"
        };

        private string _apiKey;
        private string _currentModel;
        private int _timeoutSeconds;
        private HttpClient _httpClient;

        public string ProviderName => "OpenAI";

        public OpenAIProvider(string apiKey, int timeoutSeconds = DEFAULT_TIMEOUT_SECONDS)
        {
            if (string.IsNullOrWhiteSpace(apiKey))
                throw new ArgumentNullException(nameof(apiKey), "API key cannot be null or empty");

            _apiKey = apiKey;
            _currentModel = DEFAULT_MODEL;
            _timeoutSeconds = timeoutSeconds;

            // Initialize HTTP client with timeout
            _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(_timeoutSeconds) };
            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_apiKey}");
        }

        /// <summary>
        /// Generates C# mechanic code using OpenAI API with retry logic.
        /// Implements exponential backoff: 1s, 2s, 4s delays between retries.
        /// </summary>
        public async Task<string> GenerateMechanic(string prompt, string context)
        {
            if (string.IsNullOrWhiteSpace(prompt))
                throw new ArgumentException("Prompt cannot be null or empty", nameof(prompt));

            var systemPrompt = BuildSystemPrompt(context);
            Exception lastException = null;

            // Retry logic with exponential backoff
            for (int attempt = 0; attempt < RETRY_ATTEMPTS; attempt++)
            {
                try
                {
                    Debug.Log($"[OpenAI] Attempt {attempt + 1}/{RETRY_ATTEMPTS} - Calling API...");

                    var request = BuildRequest(systemPrompt, prompt);
                    var jsonRequest = JsonUtility.ToJson(request);

                    using (var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json"))
                    {
                        var response = await _httpClient.PostAsync(API_ENDPOINT, content);

                        if (!response.IsSuccessStatusCode)
                        {
                            await HandleErrorResponse(response, attempt);
                            continue; // Try next attempt for retryable errors
                        }

                        var responseContent = await response.Content.ReadAsStringAsync();
                        var generatedCode = ExtractCodeFromResponse(responseContent);

                        Debug.Log($"[OpenAI] Successfully generated {generatedCode.Length} characters of code");
                        return generatedCode;
                    }
                }
                catch (HttpRequestException ex) when (attempt < RETRY_ATTEMPTS - 1)
                {
                    lastException = ex;
                    int delayMs = (int)Math.Pow(2, attempt) * 1000; // 1s, 2s, 4s
                    Debug.LogWarning($"[OpenAI] Network error on attempt {attempt + 1}: {ex.Message}. Retrying in {delayMs}ms...");
                    await Task.Delay(delayMs);
                }
                catch (OperationCanceledException ex) when (attempt < RETRY_ATTEMPTS - 1)
                {
                    lastException = ex;
                    int delayMs = (int)Math.Pow(2, attempt) * 1000;
                    Debug.LogWarning($"[OpenAI] Timeout on attempt {attempt + 1} (>{_timeoutSeconds}s). Retrying in {delayMs}ms...");
                    await Task.Delay(delayMs);
                }
                catch (Exception ex)
                {
                    lastException = ex;
                    Debug.LogError($"[OpenAI] Unexpected error on attempt {attempt + 1}: {ex.Message}");
                    if (attempt == RETRY_ATTEMPTS - 1)
                        throw;
                }
            }

            // All retries exhausted
            throw new InvalidOperationException(
                $"Failed to generate mechanic after {RETRY_ATTEMPTS} attempts: {lastException?.Message}",
                lastException);
        }

        /// <summary>
        /// Validates connection to OpenAI API by checking API key and making a minimal request.
        /// </summary>
        public async Task<bool> ValidateConnectionAsync()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(_apiKey))
                    return false;

                // Make a minimal request to validate the connection
                var testRequest = new
                {
                    model = _currentModel,
                    messages = new[] { new { role = "user", content = "test" } },
                    max_tokens = 10
                };

                var jsonRequest = JsonUtility.ToJson(testRequest);
                using (var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json"))
                {
                    var response = await _httpClient.PostAsync(API_ENDPOINT, content);
                    return response.IsSuccessStatusCode;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[OpenAI] Validation failed: {ex.Message}");
                return false;
            }
        }

        public List<string> GetAvailableModels() => new List<string>(AVAILABLE_MODELS);

        public string GetCurrentModel() => _currentModel;

        public void SetModel(string modelName)
        {
            if (!AVAILABLE_MODELS.Contains(modelName))
            {
                Debug.LogWarning($"[OpenAI] Model '{modelName}' not recognized");
                return;
            }

            _currentModel = modelName;
            Debug.Log($"[OpenAI] Model changed to: {modelName}");
        }

        public void SetTimeout(int seconds)
        {
            _timeoutSeconds = Math.Max(5, seconds); // Minimum 5 seconds
            _httpClient.Timeout = TimeSpan.FromSeconds(_timeoutSeconds);
            Debug.Log($"[OpenAI] Timeout set to {_timeoutSeconds}s");
        }

        /// <summary>
        /// Builds the request object for OpenAI API.
        /// </summary>
        private object BuildRequest(string systemPrompt, string userPrompt)
        {
            return new
            {
                model = _currentModel,
                messages = new[]
                {
                    new { role = "system", content = systemPrompt },
                    new { role = "user", content = userPrompt }
                },
                temperature = 0.7f,
                max_tokens = MAX_TOKENS,
                top_p = 1.0f,
                frequency_penalty = 0.0f,
                presence_penalty = 0.0f
            };
        }

        /// <summary>
        /// Extracts C# code from OpenAI API response.
        /// Expected format: { "choices": [{ "message": { "content": "code" } }] }
        /// </summary>
        private string ExtractCodeFromResponse(string jsonResponse)
        {
            try
            {
                // Simple JSON parsing - looks for "content" field in response
                var contentStart = jsonResponse.IndexOf("\"content\":");
                if (contentStart < 0)
                    throw new FormatException("Response missing 'content' field");

                contentStart += 10; // Skip "content":
                var quoteStart = jsonResponse.IndexOf("\"", contentStart);
                var quoteEnd = jsonResponse.IndexOf("\"", quoteStart + 1);

                while (quoteEnd > 0 && jsonResponse[quoteEnd - 1] == '\\')
                {
                    quoteEnd = jsonResponse.IndexOf("\"", quoteEnd + 1);
                }

                if (quoteStart < 0 || quoteEnd < 0)
                    throw new FormatException("Cannot parse response content");

                var code = jsonResponse.Substring(quoteStart + 1, quoteEnd - quoteStart - 1);

                // Unescape newlines and tabs
                code = code.Replace("\\n", "\n").Replace("\\t", "\t").Replace("\\\"", "\"");

                return code;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[OpenAI] Failed to parse response: {ex.Message}\nResponse: {jsonResponse}");
                throw new FormatException($"Invalid API response format: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Handles HTTP error responses with appropriate logged context.
        /// </summary>
        private async Task HandleErrorResponse(HttpResponseMessage response, int attemptNumber)
        {
            var content = await response.Content.ReadAsStringAsync();
            var statusCode = (int)response.StatusCode;

            var message = response.StatusCode switch
            {
                System.Net.HttpStatusCode.Unauthorized => "Invalid API key",
                System.Net.HttpStatusCode.Forbidden => "Access forbidden - check API permissions",
                System.Net.HttpStatusCode.NotFound => "API endpoint not found",
                System.Net.HttpStatusCode.TooManyRequests => "Rate limited by OpenAI API",
                System.Net.HttpStatusCode.InternalServerError => "OpenAI server error (500)",
                System.Net.HttpStatusCode.BadGateway => "OpenAI service unavailable (502)",
                System.Net.HttpStatusCode.ServiceUnavailable => "OpenAI service overloaded (503)",
                _ => $"HTTP {statusCode} error"
            };

            Debug.LogError($"[OpenAI] {message}\nResponse: {content}");

            // Only retry on server errors and rate limiting
            bool isRetryable = statusCode >= 500 || statusCode == 429;
            if (!isRetryable && attemptNumber < RETRY_ATTEMPTS - 1)
            {
                throw new InvalidOperationException($"{message} - not retrying");
            }
        }

        private string BuildSystemPrompt(string context)
        {
            return $@"You are an expert C# game mechanic developer for Unity.

CRITICAL RULES:
1. Output ONLY compiler-ready C# code
2. NEVER include markdown, explanations, or comments
3. Always inherit MonoBehaviour
4. Include [RequireComponent] tags for all dependencies
5. Handle physics, input, and animation completely
6. Make code self-contained (no external dependencies)
7. Class name should be descriptive (PascalCase)

AVAILABLE CONTEXT:
{context}

Generate the mechanic code now. ONLY CODE, NO EXPLANATION.";
        }
    }
}
