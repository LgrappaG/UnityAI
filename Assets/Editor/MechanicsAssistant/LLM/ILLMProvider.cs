using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MechanicsAssistant.LLM
{
    /// <summary>
    /// Abstract interface for LLM providers (OpenAI, Anthropic, etc.)
    /// </summary>
    public interface ILLMProvider
    {
        /// <summary>
        /// Generate a mechanic from a prompt with context
        /// </summary>
        /// <param name="prompt">The user's mechanic description</param>
        /// <param name="context">JSON context with skills, workflows, selected objects</param>
        /// <returns>Markdown-wrapped C# code</returns>
        Task<string> GenerateMechanic(string prompt, string context);

        /// <summary>
        /// Validate the connection (test API key, check rate limits)
        /// </summary>
        /// <returns>True if connection is valid</returns>
        bool ValidateConnection();

        /// <summary>
        /// Get list of available models for this provider
        /// </summary>
        /// <returns>List of model names</returns>
        List<string> GetAvailableModels();

        /// <summary>
        /// Get current model being used
        /// </summary>
        /// <returns>Model name</returns>
        string GetCurrentModel();

        /// <summary>
        /// Set the model to use
        /// </summary>
        void SetModel(string modelName);

        /// <summary>
        /// Provider name (e.g., "OpenAI", "Anthropic")
        /// </summary>
        string ProviderName { get; }
    }
}
