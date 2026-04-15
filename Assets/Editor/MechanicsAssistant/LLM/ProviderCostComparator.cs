using System;
using System.Collections.Generic;
using System.Linq;
using MechanicsAssistant.LLM;

namespace MechanicsAssistant.LLM
{
    /// <summary>
    /// Intelligently selects best provider based on cost, speed, or quality.
    /// Auto-selects cheapest provider per request.
    /// Compares across OpenAI, Anthropic, and Ollama (local).
    /// </summary>
    public class ProviderCostComparator
    {
        private List<ILLMProvider> _providers;
        private TokenPredictor _tokenPredictor;

        public ProviderCostComparator(params ILLMProvider[] providers)
        {
            _providers = providers.ToList();
            _tokenPredictor = new TokenPredictor();
        }

        public ILLMProvider SelectCheapestProvider(int estimatedInputTokens, int estimatedOutputTokens)
        {
            if (_providers.Count == 0)
                throw new Exception("No providers available for selection");

            var costMap = _providers
                .ToDictionary(p => p,
                    p => _tokenPredictor.EstimateCostCents(p.ProviderName, estimatedInputTokens, estimatedOutputTokens));

            return costMap.OrderBy(kvp => kvp.Value).First().Key;
        }

        public Dictionary<string, (string Name, float CostDollars)> GetCostComparison(int inputTokens, int outputTokens)
        {
            var result = new Dictionary<string, (string, float)>();

            foreach (var provider in _providers)
            {
                var costCents = _tokenPredictor.EstimateCostCents(provider.ProviderName, inputTokens, outputTokens);
                var costDollars = costCents / 100f;
                result[provider.ProviderName] = (provider.ProviderName, costDollars);
            }

            return result;
        }

        public (string Provider, float CostDollars) GetCheapestOption(int inputTokens, int outputTokens)
        {
            var comparison = GetCostComparison(inputTokens, outputTokens);
            var cheapest = comparison.OrderBy(kvp => kvp.Value.CostDollars).First();
            return (cheapest.Value.Name, cheapest.Value.CostDollars);
        }

        public void AddProvider(ILLMProvider provider)
        {
            if (!_providers.Any(p => p.ProviderName == provider.ProviderName))
                _providers.Add(provider);
        }

        public List<ILLMProvider> GetProviders() => _providers.ToList();
    }
}
