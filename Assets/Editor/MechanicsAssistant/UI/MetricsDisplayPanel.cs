using System.Collections.Generic;
using System.Linq;

namespace MechanicsAssistant.UI
{
    /// <summary>
    /// Displays workflow execution metrics: timing, cost, provider usage, statistics.
    /// </summary>
    public class MetricsDisplayPanel
    {
        private Dictionary<string, Dictionary<string, object>> _skillMetrics = new();
        private Dictionary<string, int> _skillCosts = new();
        private Dictionary<string, int> _providerUsage = new();
        private long _totalExecutionTimeMs;

        public void SetSkillMetrics(string skillName, Dictionary<string, object> metrics) => _skillMetrics[skillName] = metrics;
        public Dictionary<string, object> GetSkillMetrics(string skillName) => _skillMetrics.TryGetValue(skillName, out var m) ? m : new();
        public void AddCost(string skillName, int cents)
        {
            if (!_skillCosts.ContainsKey(skillName)) _skillCosts[skillName] = 0;
            _skillCosts[skillName] += cents;
        }
        public int GetCostForSkill(string skillName) => _skillCosts.TryGetValue(skillName, out var c) ? c : 0;
        public int GetTotalCostCents() => _skillCosts.Values.Sum();
        public void SetTotalExecutionTimeMs(long ms) => _totalExecutionTimeMs = ms;
        public long GetTotalExecutionTimeMs() => _totalExecutionTimeMs;
        public void RecordProviderUsage(string provider, int count) => _providerUsage[provider] = count;
        public int GetProviderUsageCount(string provider) => _providerUsage.TryGetValue(provider, out var c) ? c : 0;
    }
}
