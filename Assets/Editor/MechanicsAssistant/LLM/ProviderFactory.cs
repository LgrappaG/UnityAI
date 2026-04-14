using System;
using UnityEngine;

namespace MechanicsAssistant.LLM
{
    /// <summary>
    /// Factory for creating LLM provider instances
    /// </summary>
    public static class ProviderFactory
    {
        /// <summary>
        /// Create an LLM provider instance
        /// </summary>
        /// <param name="providerName">Provider name ("OpenAI" or "Anthropic")</param>
        /// <param name="apiKey">API key for the provider</param>
        /// <returns>Configured ILLMProvider instance</returns>
        /// <exception cref="ArgumentException">Thrown if provider unknown or API key empty</exception>
        public static ILLMProvider CreateProvider(string providerName, string apiKey)
        {
            if (string.IsNullOrEmpty(apiKey))
                throw new ArgumentException("API key cannot be empty");

            return providerName switch
            {
                "OpenAI" => new OpenAIProvider(apiKey),
                "Anthropic" => new AnthropicProvider(apiKey),
                _ => throw new ArgumentException($"Unknown provider: {providerName}")
            };
        }

        /// <summary>
        /// Get list of available provider names
        /// </summary>
        /// <returns>Array of provider names</returns>
        public static string[] GetAvailableProviders()
        {
            return new[] { "OpenAI", "Anthropic" };
        }
    }
}
