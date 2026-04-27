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
    /// Google Gemini API provider for generating game mechanics using Gemini models.
    /// Implements retry logic with exponential backoff and configurable timeout.
    /// </summary>
    public class GeminiProvider : ILLMProvider
    {
        private const string API_ENDPOINT = "https://generativelanguage.googleapis.com/v1beta/models";
        private const string DEFAULT_MODEL = "gemini-2.0-flash";
        private const int DEFAULT_TIMEOUT_SECONDS = 30;
        private const int MAX_TOKENS = 2000;
        private const int RETRY_ATTEMPTS = 3;

        private static readonly List<string> AVAILABLE_MODELS = new()
        {
            "gemini-2.0-flash",
            "gemini-1.5-pro",
            "gemini-1.5-flash"
        };

        private string _apiKey;
        private string _currentModel;
        private int _timeoutSeconds;
        private HttpClient _httpClient;

        public string ProviderName => "Gemini";

        public GeminiProvider(string apiKey, int timeoutSeconds = DEFAULT_TIMEOUT_SECONDS)
        {
            if (string.IsNullOrWhiteSpace(apiKey))
                throw new ArgumentNullException(nameof(apiKey), "API key cannot be null or empty");

            _apiKey = apiKey;
            _currentModel = DEFAULT_MODEL;
            _timeoutSeconds = timeoutSeconds;

            // Initialize HTTP client with timeout
            _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(_timeoutSeconds) };
        }

        /// <summary>
        /// Generates C# mechanic code using Gemini API with retry logic.
        /// Implements exponential backoff: 1s, 2s, 4s delays between retries.
        /// </summary>
        public async Task<string> GenerateMechanic(string prompt, string context)
        {
            if (string.IsNullOrWhiteSpace(prompt))
                throw new ArgumentException("Prompt cannot be null or empty", nameof(prompt));

            var systemPrompt = BuildSystemPrompt(context);
            var fullPrompt = $"{systemPrompt}\n\nUser Request:\n{prompt}";
            Exception lastException = null;

            // Retry logic with exponential backoff
            for (int attempt = 0; attempt < RETRY_ATTEMPTS; attempt++)
            {
                try
                {
                    Debug.Log($"[Gemini] Attempt {attempt + 1}/{RETRY_ATTEMPTS} - Calling API with model {_currentModel}...");

                    var jsonRequest = BuildJsonRequest(fullPrompt);

                    var endpoint = $"{API_ENDPOINT}/{_currentModel}:generateContent?key={_apiKey}";

                    using (var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json"))
                    {
                        var response = await _httpClient.PostAsync(endpoint, content);

                        if (!response.IsSuccessStatusCode)
                        {
                            await HandleErrorResponse(response, attempt);
                            continue; // Try next attempt for retryable errors
                        }

                        var responseContent = await response.Content.ReadAsStringAsync();
                        var generatedCode = ExtractCodeFromResponse(responseContent);

                        Debug.Log($"[Gemini] Successfully generated {generatedCode.Length} characters of code");
                        return generatedCode;
                    }
                }
                catch (HttpRequestException ex) when (attempt < RETRY_ATTEMPTS - 1)
                {
                    lastException = ex;
                    int delayMs = (int)Math.Pow(2, attempt) * 1000; // 1s, 2s, 4s
                    Debug.LogWarning($"[Gemini] Network error on attempt {attempt + 1}: {ex.Message}. Retrying in {delayMs}ms...");
                    await Task.Delay(delayMs);
                }
                catch (OperationCanceledException ex) when (attempt < RETRY_ATTEMPTS - 1)
                {
                    lastException = ex;
                    int delayMs = (int)Math.Pow(2, attempt) * 1000;
                    Debug.LogWarning($"[Gemini] Timeout on attempt {attempt + 1}. Retrying in {delayMs}ms...");
                    await Task.Delay(delayMs);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[Gemini] Unexpected error: {ex.Message}");
                    lastException = ex;
                    break;
                }
            }

            Debug.LogError($"[Gemini] Failed after {RETRY_ATTEMPTS} attempts. Last error: {lastException?.Message}");
            return "";
        }

        /// <summary>
        /// Validates API key and connection to Gemini API
        /// </summary>
        public async Task<bool> ValidateConnectionAsync()
        {
            try
            {
                var testPrompt = "Say 'OK'";
                var jsonRequest = BuildJsonRequest(testPrompt);

                var endpoint = $"{API_ENDPOINT}/{_currentModel}:generateContent?key={_apiKey}";

                using (var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json"))
                {
                    var response = await _httpClient.PostAsync(endpoint, content);
                    bool isValid = response.IsSuccessStatusCode;

                    if (isValid)
                    {
                        Debug.Log("[Gemini] Connection validated successfully");
                    }
                    else
                    {
                        Debug.LogWarning($"[Gemini] Connection validation failed: {response.StatusCode}");
                    }

                    return isValid;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Gemini] Connection validation error: {ex.Message}");
                return false;
            }
        }

        public List<string> GetAvailableModels()
        {
            return new List<string>(AVAILABLE_MODELS);
        }

        public string GetCurrentModel()
        {
            return _currentModel;
        }

        public void SetModel(string modelName)
        {
            if (AVAILABLE_MODELS.Contains(modelName))
            {
                _currentModel = modelName;
                Debug.Log($"[Gemini] Model set to {modelName}");
            }
            else
            {
                Debug.LogWarning($"[Gemini] Model {modelName} not available. Available: {string.Join(", ", AVAILABLE_MODELS)}");
            }
        }

        private string BuildSystemPrompt(string context)
        {
            return $@"You are an expert Unity C# game developer creating game mechanics scripts.
Your task is to generate production-ready C# code for a game mechanic component.

Context:
{context}

Requirements:
- Generate complete, compilable C# code
- Include proper error handling
- Add XML documentation comments
- Follow C# naming conventions
- Inherit from MonoBehaviour if needed
- Include all necessary using statements
- Wrap the code in markdown code blocks (```csharp ... ```)

Generate only valid C# code that can be immediately compiled and used in Unity.";
        }

        [System.Serializable]
        private class GeminiRequest
        {
            public Content[] contents;

            public GeminiRequest(string prompt)
            {
                contents = new[]
                {
                    new Content
                    {
                        parts = new[] { new Part { text = prompt } }
                    }
                };
            }
        }

        [System.Serializable]
        private class Content
        {
            public Part[] parts;
        }

        [System.Serializable]
        private class Part
        {
            public string text;
        }

        private string BuildJsonRequest(string prompt)
        {
            // Escape the prompt for JSON
            var escapedPrompt = EscapeJsonString(prompt);

            // Manually build JSON using explicit string concatenation
            var json = "{\"contents\":[{\"parts\":[{\"text\":\"" + escapedPrompt + "\"}]}]}";
            return json;
        }

        private string EscapeJsonString(string str)
        {
            if (string.IsNullOrEmpty(str))
                return string.Empty;

            var sb = new System.Text.StringBuilder();
            foreach (char c in str)
            {
                switch (c)
                {
                    case '"':
                        sb.Append("\\\"");
                        break;
                    case '\\':
                        sb.Append("\\\\");
                        break;
                    case '\b':
                        sb.Append("\\b");
                        break;
                    case '\f':
                        sb.Append("\\f");
                        break;
                    case '\n':
                        sb.Append("\\n");
                        break;
                    case '\r':
                        sb.Append("\\r");
                        break;
                    case '\t':
                        sb.Append("\\t");
                        break;
                    case '/':
                        sb.Append("\\/");
                        break;
                    default:
                        if (c < 32 || c > 126)
                        {
                            sb.Append(string.Format("\\u{0:X4}", (int)c));
                        }
                        else
                        {
                            sb.Append(c);
                        }
                        break;
                }
            }
            return sb.ToString();
        }

        private string ExtractCodeFromResponse(string responseJson)
        {
            try
            {
                // Parse the response to extract generated text
                // Gemini API returns text in candidates[0].content.parts[0].text
                var response = JsonUtility.FromJson<GeminiResponse>(responseJson);

                if (response?.candidates != null && response.candidates.Length > 0)
                {
                    var candidate = response.candidates[0];
                    if (candidate?.content?.parts != null && candidate.content.parts.Length > 0)
                    {
                        var text = candidate.content.parts[0].text;

                        // Extract code from markdown blocks
                        var codeMatch = System.Text.RegularExpressions.Regex.Match(text, @"```csharp\n(.*?)\n```", System.Text.RegularExpressions.RegexOptions.Singleline);
                        if (codeMatch.Success)
                        {
                            return codeMatch.Groups[1].Value;
                        }

                        // If no markdown block, return the text as-is
                        return text;
                    }
                }

                Debug.LogWarning("[Gemini] Unable to extract code from response");
                return "";
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Gemini] Error parsing response: {ex.Message}");
                return "";
            }
        }

        [System.Serializable]
        private class GeminiResponse
        {
            public Candidate[] candidates;
        }

        [System.Serializable]
        private class Candidate
        {
            public Content content;
        }

        private async Task HandleErrorResponse(HttpResponseMessage response, int attemptNumber)
        {
            try
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                Debug.LogWarning($"[Gemini] API error on attempt {attemptNumber + 1}: {response.StatusCode} - {errorContent}");
            }
            catch
            {
                Debug.LogWarning($"[Gemini] API error on attempt {attemptNumber + 1}: {response.StatusCode}");
            }
        }
    }
}
