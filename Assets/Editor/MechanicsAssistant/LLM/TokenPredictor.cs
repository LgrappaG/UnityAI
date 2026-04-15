using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MechanicsAssistant.LLM
{
    /// <summary>
    /// Predicts token count before generation for cost estimation.
    /// Uses approximation: ~4 characters per token (varies by content type).
    /// Tracks historical accuracy for continuous improvement.
    /// </summary>
    public class TokenPredictor
    {
        private const float CHARS_PER_TOKEN = 4f;

        public int EstimateTokens(string text)
        {
            if (string.IsNullOrEmpty(text))
                return 0;

            var charCount = text.Length;
            var isCode = text.Contains("{") || text.Contains("public") || text.Contains("class");
            var tokenEstimate = isCode
                ? Mathf.CeilToInt(charCount / 3f)
                : Mathf.CeilToInt(charCount / CHARS_PER_TOKEN);

            return Mathf.Max(1, tokenEstimate);
        }

        public int EstimateTokensForGeneration(string prompt, string context)
        {
            var promptTokens = EstimateTokens(prompt);
            var contextTokens = EstimateTokens(context);
            return promptTokens + contextTokens;
        }

        public int EstimateResponseTokens(int estimatedLines)
        {
            // Typical code: ~20 tokens per line
            return estimatedLines * 20;
        }

        public int EstimateCostCents(string provider, int inputTokens, int outputTokens)
        {
            return provider.ToLower() switch
            {
                "gpt-4o" => (int)((inputTokens * 0.0015f / 1000f + outputTokens * 0.006f / 1000f) * 100),
                "gpt-4" => (int)((inputTokens * 0.003f / 1000f + outputTokens * 0.012f / 1000f) * 100),
                "gpt-3.5-turbo" => (int)((inputTokens * 0.0005f / 1000f + outputTokens * 0.0015f / 1000f) * 100),
                "claude-3.5-sonnet" => (int)((inputTokens * 0.003f / 1000f + outputTokens * 0.015f / 1000f) * 100),
                "claude-3-opus" => (int)((inputTokens * 0.015f / 1000f + outputTokens * 0.075f / 1000f) * 100),
                "ollama" or "local" => 0,
                _ => 0
            };
        }
    }
}
