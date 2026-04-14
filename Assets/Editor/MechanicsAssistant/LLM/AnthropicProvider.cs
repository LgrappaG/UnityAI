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
    /// Anthropic API provider for generating game mechanics using Claude models.
    /// Implements retry logic with exponential backoff and configurable timeout.
    /// </summary>
    public class AnthropicProvider : ILLMProvider
    {
        private const string API_ENDPOINT = "https://api.anthropic.com/v1/messages";
        private const string API_VERSION = "2024-06-01";
        private const string DEFAULT_MODEL = "claude-3-5-sonnet-20241022";
        private const int DEFAULT_TIMEOUT_SECONDS = 30;
        private const int MAX_TOKENS = 2000;
        private const int RETRY_ATTEMPTS = 3;

        private static readonly List<string> AVAILABLE_MODELS = new()
        {
            "claude-3-5-sonnet-20241022",
            "claude-opus-4-1-20250805",
            "claude-haiku-3-5-20241022"
        };

        private string _apiKey;
        private string _currentModel;
        private int _timeoutSeconds;
        private HttpClient _httpClient;

        public string ProviderName => "Anthropic";

        public AnthropicProvider(string apiKey, int timeoutSeconds = DEFAULT_TIMEOUT_SECONDS)
        {
            if (string.IsNullOrWhiteSpace(apiKey))
                throw new ArgumentNullException(nameof(apiKey), "API key cannot be null or empty");

            _apiKey = apiKey;
            _currentModel = DEFAULT_MODEL;
            _timeoutSeconds = timeoutSeconds;

            // Initialize HTTP client with timeout
            _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(_timeoutSeconds) };
            _httpClient.DefaultRequestHeaders.Add("x-api-key", _apiKey);
            _httpClient.DefaultRequestHeaders.Add("anthropic-version", API_VERSION);
        }

        /// <summary>
        /// Generates C# mechanic code using Anthropic API with retry logic.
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
                    Debug.Log($"[Anthropic] Attempt {attempt + 1}/{RETRY_ATTEMPTS} - Calling API with model {_currentModel}...");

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

                        Debug.Log($"[Anthropic] Successfully generated {generatedCode.Length} characters of code");
                        return generatedCode;
                    }
                }
                catch (HttpRequestException ex) when (attempt < RETRY_ATTEMPTS - 1)
                {
                    lastException = ex;
                    int delayMs = (int)Math.Pow(2, attempt) * 1000; // 1s, 2s, 4s
                    Debug.LogWarning($"[Anthropic] Network error on attempt {attempt + 1}: {ex.Message}. Retrying in {delayMs}ms...");
                    await Task.Delay(delayMs);
                }
                catch (OperationCanceledException ex) when (attempt < RETRY_ATTEMPTS - 1)
                {
                    lastException = ex;
                    int delayMs = (int)Math.Pow(2, attempt) * 1000;
                    Debug.LogWarning($"[Anthropic] Timeout on attempt {attempt + 1} (>{_timeoutSeconds}s). Retrying in {delayMs}ms...");
                    await Task.Delay(delayMs);
                }
                catch (Exception ex)
                {
                    lastException = ex;
                    Debug.LogError($"[Anthropic] Unexpected error on attempt {attempt + 1}: {ex.Message}");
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
        /// Validates connection to Anthropic API by checking API key and making a minimal request.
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
                    max_tokens = 10,
                    system = "You are a helpful assistant.",
                    messages = new[] { new { role = "user", content = "test" } }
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
                Debug.LogWarning($"[Anthropic] Validation failed: {ex.Message}");
                return false;
            }
        }

        public List<string> GetAvailableModels() => new List<string>(AVAILABLE_MODELS);

        public string GetCurrentModel() => _currentModel;

        public void SetModel(string modelName)
        {
            if (!AVAILABLE_MODELS.Contains(modelName))
            {
                Debug.LogWarning($"[Anthropic] Model '{modelName}' not recognized");
                return;
            }

            _currentModel = modelName;
            Debug.Log($"[Anthropic] Model changed to: {modelName}");
        }

        public void SetTimeout(int seconds)
        {
            _timeoutSeconds = Math.Max(5, seconds); // Minimum 5 seconds
            _httpClient.Timeout = TimeSpan.FromSeconds(_timeoutSeconds);
            Debug.Log($"[Anthropic] Timeout set to {_timeoutSeconds}s");
        }

        /// <summary>
        /// Builds the request object for Anthropic API (Messages format).
        /// </summary>
        private object BuildRequest(string systemPrompt, string userPrompt)
        {
            return new
            {
                model = _currentModel,
                max_tokens = MAX_TOKENS,
                system = systemPrompt,
                messages = new[]
                {
                    new { role = "user", content = userPrompt }
                }
            };
        }

        /// <summary>
        /// Extracts C# code from Anthropic API response.
        /// Expected format: { "content": [{ "type": "text", "text": "code" }] }
        /// </summary>
        private string ExtractCodeFromResponse(string jsonResponse)
        {
            try
            {
                // Look for "content" array and extract text field
                var contentStart = jsonResponse.IndexOf("\"content\":");
                if (contentStart < 0)
                    throw new FormatException("Response missing 'content' field");

                contentStart += 10; // Skip "content":
                var arrayStart = jsonResponse.IndexOf("[", contentStart);
                if (arrayStart < 0)
                    throw new FormatException("Content is not an array");

                // Find the text field
                var textStart = jsonResponse.IndexOf("\"text\":", arrayStart);
                if (textStart < 0)
                    throw new FormatException("No text content in response");

                textStart += 8; // Skip "text":
                var quoteStart = jsonResponse.IndexOf("\"", textStart);
                var quoteEnd = jsonResponse.IndexOf("\"", quoteStart + 1);

                // Handle escaped quotes
                while (quoteEnd > 0 && jsonResponse[quoteEnd - 1] == '\\')
                {
                    quoteEnd = jsonResponse.IndexOf("\"", quoteEnd + 1);
                }

                if (quoteStart < 0 || quoteEnd < 0)
                    throw new FormatException("Cannot parse text content");

                var code = jsonResponse.Substring(quoteStart + 1, quoteEnd - quoteStart - 1);

                // Unescape newlines and tabs
                code = code.Replace("\\n", "\n").Replace("\\t", "\t").Replace("\\\"", "\"");

                return code;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Anthropic] Failed to parse response: {ex.Message}\nResponse: {jsonResponse}");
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
                System.Net.HttpStatusCode.NotFound => "API endpoint not found or invalid model",
                System.Net.HttpStatusCode.TooManyRequests => "Rate limited by Anthropic API",
                System.Net.HttpStatusCode.InternalServerError => "Anthropic server error (500)",
                System.Net.HttpStatusCode.BadGateway => "Anthropic service unavailable (502)",
                System.Net.HttpStatusCode.ServiceUnavailable => "Anthropic service overloaded (503)",
                _ => $"HTTP {statusCode} error"
            };

            Debug.LogError($"[Anthropic] {message}\nResponse: {content}");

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
