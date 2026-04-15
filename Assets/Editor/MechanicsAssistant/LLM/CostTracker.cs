using System;
using System.Collections.Generic;
using System.Linq;

namespace MechanicsAssistant.LLM
{
    /// <summary>
    /// Real-time cost tracking for all generations.
    /// Persists generation history with provider, model, tokens, costs.
    /// Calculates metrics: total cost, per-provider cost, cache hit ratio, monthly projection.
    /// </summary>
    public class CostTracker
    {
        [System.Serializable]
        public class GenerationCost
        {
            public string Provider { get; set; }
            public string Model { get; set; }
            public int InputTokens { get; set; }
            public int OutputTokens { get; set; }
            public float CostCents { get; set; }
            public DateTime Timestamp { get; set; }
            public bool UsedCache { get; set; }
        }

        private List<GenerationCost> _costs = new();
        private Dictionary<string, float> _costByProvider = new();
        private Dictionary<string, int> _callCountByProvider = new();

        public void RecordGeneration(string provider, string model, int inputTokens, int outputTokens, float costCents, bool usedCache = false)
        {
            var cost = new GenerationCost
            {
                Provider = provider,
                Model = model,
                InputTokens = inputTokens,
                OutputTokens = outputTokens,
                CostCents = usedCache ? 0 : costCents,
                Timestamp = DateTime.UtcNow,
                UsedCache = usedCache
            };

            _costs.Add(cost);

            if (!_costByProvider.ContainsKey(provider))
                _costByProvider[provider] = 0;
            if (!_callCountByProvider.ContainsKey(provider))
                _callCountByProvider[provider] = 0;

            _costByProvider[provider] += cost.CostCents;
            _callCountByProvider[provider]++;
        }

        public float GetTotalCostCents() => _costs.Sum(c => c.CostCents);

        public float GetCostByProvider(string provider) =>
            _costByProvider.TryGetValue(provider, out var cost) ? cost : 0;

        public int GetCallCount(string provider) =>
            _callCountByProvider.TryGetValue(provider, out var count) ? count : 0;

        public float GetCacheHitRatio()
        {
            if (_costs.Count == 0) return 0;
            var cacheHits = _costs.Count(c => c.UsedCache);
            return cacheHits / (float)_costs.Count;
        }

        public float GetEstimatedMonthlyCost()
        {
            if (_costs.Count == 0) return 0;

            var firstTimestamp = _costs.First().Timestamp;
            var lastTimestamp = _costs.Last().Timestamp;
            var daysTracked = (lastTimestamp - firstTimestamp).TotalDays;

            if (daysTracked < 1) daysTracked = 1;  // Prevent division by zero

            var dailyAverage = GetTotalCostCents() / (float)daysTracked;
            return dailyAverage * 30;  // Project to 30 days
        }

        public List<GenerationCost> GetCostHistory(int limit = 100) =>
            _costs.TakeLast(limit).ToList();

        public List<string> GetProviders() =>
            _costByProvider.Keys.ToList();

        public void Reset()
        {
            _costs.Clear();
            _costByProvider.Clear();
            _callCountByProvider.Clear();
        }
    }
}
