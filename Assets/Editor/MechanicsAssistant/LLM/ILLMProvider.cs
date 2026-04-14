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
        /// <param name="context">JSON context with skills, workflows, selected objects. Expected structure: { "skills": [...], "workflows": [...], "selectedObjects": [...] }</param>
        /// <returns>Markdown-wrapped C# code</returns>
        /// <remarks>Returns generated C# code wrapped in markdown code blocks. Empty response if API is unreachable.</remarks>
        Task<string> GenerateMechanic(string prompt, string context);

        /// <summary>
        /// Validate the connection asynchronously (test API key, check rate limits)
        /// </summary>
        /// <returns>True if connection is valid</returns>
        /// <remarks>Must be async to avoid blocking the Unity Editor UI during network operations.</remarks>
        Task<bool> ValidateConnectionAsync();

        /// <summary>
        /// Get list of available models for this provider
        /// </summary>
        /// <returns>List of model names</returns>
        /// <remarks>Returns empty list if API is unreachable or authentication fails. Common models: "gpt-4o" (OpenAI), "claude-opus-4-1" (Anthropic)</remarks>
        List<string> GetAvailableModels();

        /// <summary>
        /// Get current model being used
        /// </summary>
        /// <returns>Model name</returns>
        string GetCurrentModel();

        /// <summary>
        /// Set the model to use
        /// </summary>
        /// <param name="modelName">Model name to use (e.g., "gpt-4o" for OpenAI, "claude-opus-4-1" for Anthropic). Must match a model from GetAvailableModels().</param>
        /// <remarks>Invalid model names are silently ignored; current model remains unchanged if invalid name is provided.</remarks>
        void SetModel(string modelName);

        /// <summary>
        /// Provider name (e.g., "OpenAI", "Anthropic")
        /// </summary>
        string ProviderName { get; }
    }
}
