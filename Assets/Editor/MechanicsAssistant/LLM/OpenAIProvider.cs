using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace MechanicsAssistant.LLM
{
    public class OpenAIProvider : ILLMProvider
    {
        private const string DEFAULT_MODEL = "gpt-4o";
        private static readonly List<string> AVAILABLE_MODELS = new()
        {
            "gpt-4o",
            "gpt-4-turbo",
            "gpt-4"
        };

        private string _apiKey;
        private string _currentModel;

        /// <summary>
        /// Gets the provider name.
        /// </summary>
        public string ProviderName => "OpenAI";

        public OpenAIProvider(string apiKey)
        {
            _apiKey = apiKey;
            _currentModel = DEFAULT_MODEL;
        }

        /// <summary>
        /// Generates C# mechanic code using the OpenAI API.
        /// </summary>
        /// <param name="prompt">The user's mechanic description</param>
        /// <param name="context">Additional context about the game</param>
        /// <returns>Generated C# code</returns>
        /// <exception cref="InvalidOperationException">Thrown when API key is not set</exception>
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

        /// <summary>
        /// Validates the connection to the OpenAI API.
        /// </summary>
        /// <returns>True if the API key is valid and connection is possible</returns>
        public async Task<bool> ValidateConnectionAsync()
        {
            try
            {
                // Simple validation: check if API key is not empty
                // In production, would make a minimal API call to verify the key
                await Task.Delay(10); // Simulate async operation
                return !string.IsNullOrEmpty(_apiKey);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Validation failed: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Gets the list of available models for this provider.
        /// </summary>
        /// <returns>List of available model names</returns>
        public List<string> GetAvailableModels()
        {
            return AVAILABLE_MODELS;
        }

        /// <summary>
        /// Gets the currently selected model.
        /// </summary>
        /// <returns>The current model name</returns>
        public string GetCurrentModel() => _currentModel;

        /// <summary>
        /// Sets the current model if it's available.
        /// </summary>
        /// <param name="modelName">The name of the model to set</param>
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
