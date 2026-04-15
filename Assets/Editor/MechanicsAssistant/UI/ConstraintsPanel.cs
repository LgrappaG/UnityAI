using System;
using System.Collections.Generic;
using System.Linq;
using MechanicsAssistant.GOAP;

namespace MechanicsAssistant.UI
{
    /// <summary>
    /// UI panel for configuring workflow constraints (cost, provider, step skipping, ordering).
    /// </summary>
    public class ConstraintsPanel
    {
        private int _maxCostCents = 1000;
        private string _preferredProvider;
        private bool _skipOptimize;
        private string[] _customStepOrder;

        public int MaxCostCents => _maxCostCents;
        public string PreferredProvider => _preferredProvider;
        public bool SkipOptimize => _skipOptimize;

        public void SetMaxCostCents(int cents) => _maxCostCents = cents;
        public void SetPreferredProvider(string provider) => _preferredProvider = provider;
        public void SetSkipOptimize(bool skip) => _skipOptimize = skip;
        public void SetCustomStepOrder(string[] order) => _customStepOrder = order;

        public UserConstraints GetConstraints() => new()
        {
            MaxCostCents = _maxCostCents,
            PreferredProvider = _preferredProvider,
            SkipOptimize = _skipOptimize,
            CustomStepOrder = _customStepOrder
        };

        public bool IsValid() => _maxCostCents >= 0;
        public void ResetToDefaults()
        {
            _maxCostCents = 1000;
            _preferredProvider = null;
            _skipOptimize = false;
            _customStepOrder = null;
        }
    }

    /// <summary>
    /// Displays workflow execution metrics: timing, cost, provider usage.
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

    /// <summary>
    /// Configure workflow steps: enable/disable, reordering, execution control.
    /// </summary>
    public class StepConfigurationPanel
    {
        private Dictionary<string, bool> _stepEnabled = new()
        {
            { "GenerateSkill", true },
            { "ValidateSkill", true },
            { "OptimizeSkill", true },
            { "AttachSkill", true }
        };
        private List<string> _customOrder;

        public void SetStepEnabled(string skillName, bool enabled) => _stepEnabled[skillName] = enabled;
        public bool IsStepEnabled(string skillName) => _stepEnabled.TryGetValue(skillName, out var e) ? e : false;
        public void SetCustomOrder(List<string> order) => _customOrder = order;

        public List<string> GetExecutionOrder()
        {
            if (_customOrder != null && _customOrder.Count > 0)
                return _customOrder.Where(s => IsStepEnabled(s)).ToList();
            return new List<string> { "GenerateSkill", "ValidateSkill", "OptimizeSkill", "AttachSkill" }
                .Where(s => IsStepEnabled(s)).ToList();
        }

        public void ResetToDefaults()
        {
            foreach (var key in new[] { "GenerateSkill", "ValidateSkill", "OptimizeSkill", "AttachSkill" })
                _stepEnabled[key] = true;
            _customOrder = null;
        }
    }
}
