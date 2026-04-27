using System;
using System.Net.Http;
using System.Threading.Tasks;
using UnityEngine;
using Newtonsoft.Json;

namespace MechanicsAssistant.LLM
{
    /// <summary>
    /// Local LLM provider via Ollama API.
    /// Enables zero-cost generation using local models (Mistral, Llama2, etc).
    /// Requires Ollama to be running: ollama serve
    /// User runs locally on their machine - no API costs.
    /// </summary>
    public class OllamaProvider : ILLMProvider
    {
        private readonly string _endpointUrl;
        private string _modelName;
        private float _temperature = 0.7f;
        private long _lastLatencyMs;
        private static readonly HttpClient _client = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };

        public string ProviderName => "ollama";
        public string EndpointUrl => _endpointUrl;
        public string ModelName => _modelName;

        public OllamaProvider(string endpointUrl = "http://localhost:11434", string modelName = "mistral")
        {
            _endpointUrl = endpointUrl ?? "http://localhost:11434";
            _modelName = modelName ?? "mistral";
        }

        public void SetModel(string modelName)
        {
            _modelName = modelName;
        }

        public void SetTemperature(float temperature)
        {
            _temperature = Mathf.Clamp01(temperature);
        }

        public float GetTemperature() => _temperature;

        public long GetLastLatencyMs() => _lastLatencyMs;

        public async Task<bool> CheckConnectionAsync()
        {
            try
            {
                using (var cts = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(5)))
                using (var request = new HttpRequestMessage(HttpMethod.Get, $"{_endpointUrl}/api/tags"))
                {
                    var response = await _client.SendAsync(request, cts.Token);
                    return response.IsSuccessStatusCode;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[OllamaProvider] Connection check failed: {ex.Message}");
                return false;
            }
        }

        public async Task<string> GenerateMechanic(string enrichedPrompt, string category)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();

            try
            {
                var request = new OllamaRequest
                {
                    Model = _modelName,
                    Prompt = enrichedPrompt,
                    Temperature = _temperature,
                    Stream = false
                };

                var jsonContent = JsonConvert.SerializeObject(request);
                var content = new StringContent(jsonContent, System.Text.Encoding.UTF8, "application/json");

                var response = await _client.PostAsync($"{_endpointUrl}/api/generate", content);

                sw.Stop();
                _lastLatencyMs = sw.ElapsedMilliseconds;

                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception($"Ollama API error: {response.StatusCode}");
                }

                var responseText = await response.Content.ReadAsStringAsync();
                var ollamaResponse = JsonConvert.DeserializeObject<OllamaResponse>(responseText);

                // Extract code from markdown if present
                string rawResponse = ollamaResponse?.Response ?? "";
                string extractedCode = ExtractCodeFromMarkdown(rawResponse);

                Debug.Log($"[OllamaProvider] DIAGNOSTIC - Raw Ollama response:\n{rawResponse}");
                Debug.Log($"[OllamaProvider] DIAGNOSTIC - Extracted code:\n{extractedCode}");

                return string.IsNullOrEmpty(extractedCode) ? rawResponse : extractedCode;
            }
            catch (HttpRequestException ex)
            {
                throw new Exception($"[OllamaProvider] Connection failed. Is Ollama running? ({_endpointUrl}) - {ex.Message}");
            }
            catch (TaskCanceledException ex)
            {
                throw new Exception($"[OllamaProvider] Request timeout after {sw.ElapsedMilliseconds}ms");
            }
        }

        public int GetEstimatedCostCents(int tokenCount)
        {
            // Local Ollama = zero cost (runs on user's machine)
            return 0;
        }

        public async Task<bool> ValidateConnectionAsync()
        {
            return await CheckConnectionAsync();
        }

        public System.Collections.Generic.List<string> GetAvailableModels()
        {
            // Return the current model as available
            // In a full implementation, this would query Ollama's /api/tags endpoint
            return new System.Collections.Generic.List<string> { _modelName };
        }

        public string GetCurrentModel()
        {
            return _modelName;
        }

        [System.Serializable]
        private class OllamaRequest
        {
            [JsonProperty("model")]
            public string Model { get; set; }

            [JsonProperty("prompt")]
            public string Prompt { get; set; }

            [JsonProperty("temperature")]
            public float Temperature { get; set; }

            [JsonProperty("stream")]
            public bool Stream { get; set; }
        }

        [System.Serializable]
        private class OllamaResponse
        {
            [JsonProperty("response")]
            public string Response { get; set; }

            [JsonProperty("done")]
            public bool Done { get; set; }
        }

        private string ExtractCodeFromMarkdown(string text)
        {
            if (string.IsNullOrEmpty(text))
                return text;

            // Try to extract code from ```csharp ... ```
            var match = System.Text.RegularExpressions.Regex.Match(
                text,
                @"```csharp\s*\n(.*?)\n```",
                System.Text.RegularExpressions.RegexOptions.Singleline);

            if (match.Success)
            {
                return match.Groups[1].Value.Trim();
            }

            // Try without language specification: ``` ... ```
            match = System.Text.RegularExpressions.Regex.Match(
                text,
                @"```\s*\n(.*?)\n```",
                System.Text.RegularExpressions.RegexOptions.Singleline);

            if (match.Success)
            {
                return match.Groups[1].Value.Trim();
            }

            // No markdown found, return as-is
            return text;
        }
    }
}
