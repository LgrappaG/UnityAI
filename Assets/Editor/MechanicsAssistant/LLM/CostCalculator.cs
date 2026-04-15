using System;
using System.Linq;

namespace MechanicsAssistant.LLM
{
    /// <summary>
    /// Real-time pricing data for LLM providers.
    /// Updated monthly to reflect provider pricing changes.
    /// Last updated: 2026-04-15
    /// </summary>
    public static class CostCalculator
    {
        public readonly struct ProviderPricing
        {
            public string ProviderName { get; set; }
            public string ModelName { get; set; }
            public float InputCostPer1kTokens { get; set; }
            public float OutputCostPer1kTokens { get; set; }

            public float TotalCostCents(int inputTokens, int outputTokens)
                => ((inputTokens * InputCostPer1kTokens / 1000f) + (outputTokens * OutputCostPer1kTokens / 1000f)) * 100;
        }

        public static readonly ProviderPricing[] PRICING_TABLE = new[]
        {
            new ProviderPricing { ProviderName = "OpenAI", ModelName = "gpt-4o", InputCostPer1kTokens = 0.0015f, OutputCostPer1kTokens = 0.006f },
            new ProviderPricing { ProviderName = "OpenAI", ModelName = "gpt-4", InputCostPer1kTokens = 0.003f, OutputCostPer1kTokens = 0.012f },
            new ProviderPricing { ProviderName = "OpenAI", ModelName = "gpt-3.5-turbo", InputCostPer1kTokens = 0.0005f, OutputCostPer1kTokens = 0.0015f },
            new ProviderPricing { ProviderName = "Anthropic", ModelName = "claude-3.5-sonnet", InputCostPer1kTokens = 0.003f, OutputCostPer1kTokens = 0.015f },
            new ProviderPricing { ProviderName = "Anthropic", ModelName = "claude-3-opus", InputCostPer1kTokens = 0.015f, OutputCostPer1kTokens = 0.075f },
            new ProviderPricing { ProviderName = "Local", ModelName = "ollama", InputCostPer1kTokens = 0f, OutputCostPer1kTokens = 0f },
        };

        public static ProviderPricing? GetPricing(string provider, string model)
        {
            return PRICING_TABLE.FirstOrDefault(p =>
                p.ProviderName.Equals(provider, StringComparison.OrdinalIgnoreCase) &&
                p.ModelName.Equals(model, StringComparison.OrdinalIgnoreCase));
        }
    }
}
