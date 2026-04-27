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
            private readonly string _providerName;
            private readonly string _modelName;
            private readonly float _inputCostPer1kTokens;
            private readonly float _outputCostPer1kTokens;

            public string ProviderName => _providerName;
            public string ModelName => _modelName;
            public float InputCostPer1kTokens => _inputCostPer1kTokens;
            public float OutputCostPer1kTokens => _outputCostPer1kTokens;

            public ProviderPricing(string providerName, string modelName, float inputCost, float outputCost)
            {
                _providerName = providerName;
                _modelName = modelName;
                _inputCostPer1kTokens = inputCost;
                _outputCostPer1kTokens = outputCost;
            }

            public float TotalCostCents(int inputTokens, int outputTokens)
                => ((inputTokens * InputCostPer1kTokens / 1000f) + (outputTokens * OutputCostPer1kTokens / 1000f)) * 100;
        }

        public static readonly ProviderPricing[] PRICING_TABLE = new[]
        {
            new ProviderPricing("OpenAI", "gpt-4o", 0.0015f, 0.006f),
            new ProviderPricing("OpenAI", "gpt-4", 0.003f, 0.012f),
            new ProviderPricing("OpenAI", "gpt-3.5-turbo", 0.0005f, 0.0015f),
            new ProviderPricing("Anthropic", "claude-3.5-sonnet", 0.003f, 0.015f),
            new ProviderPricing("Anthropic", "claude-3-opus", 0.015f, 0.075f),
            new ProviderPricing("Local", "ollama", 0f, 0f),
        };

        public static ProviderPricing? GetPricing(string provider, string model)
        {
            return PRICING_TABLE.FirstOrDefault(p =>
                p.ProviderName.Equals(provider, StringComparison.OrdinalIgnoreCase) &&
                p.ModelName.Equals(model, StringComparison.OrdinalIgnoreCase));
        }
    }
}
