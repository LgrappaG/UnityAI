using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace MechanicsAssistant.LLM
{
    public class OpenAIProvider : ILLMProvider
    {
        private const string DEFAULT_MODEL = "gpt-4o";
        private string _apiKey;
        private string _currentModel;

        public string ProviderName => "OpenAI";

        public OpenAIProvider(string apiKey)
        {
            _apiKey = apiKey;
            _currentModel = DEFAULT_MODEL;
        }

        public async Task<string> GenerateMechanic(string prompt, string context)
        {
            try
            {
                var systemPrompt = BuildSystemPrompt(context);

                // This is a placeholder implementation that demonstrates the structure.
                // In production, this would call the OpenAI API using the SDK.
                // For now, we'll return a placeholder response for testing purposes.

                if (string.IsNullOrEmpty(_apiKey))
                {
                    throw new InvalidOperationException("API key is not set");
                }

                // Simulate async operation
                await Task.Delay(10);

                // Placeholder response - in production this would call OpenAI SDK
                return "// Generated mechanic code would appear here\npublic class GeneratedMechanic : MonoBehaviour\n{\n    // Placeholder\n}";
            }
            catch (Exception ex)
            {
                Debug.LogError($"OpenAI API error: {ex.Message}");
                throw;
            }
        }

        public async Task<bool> ValidateConnectionAsync()
        {
            try
            {
                // Simple validation: check if API key is not empty
                // In production, would make a minimal API call to verify the key
                await Task.Delay(10); // Simulate async operation
                return !string.IsNullOrEmpty(_apiKey);
            }
            catch
            {
                return false;
            }
        }

        public List<string> GetAvailableModels()
        {
            return new List<string>
            {
                "gpt-4o",
                "gpt-4-turbo",
                "gpt-4"
            };
        }

        public string GetCurrentModel() => _currentModel;

        public void SetModel(string modelName)
        {
            if (GetAvailableModels().Contains(modelName))
            {
                _currentModel = modelName;
            }
            else
            {
                Debug.LogWarning($"Model {modelName} not available for OpenAI");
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
