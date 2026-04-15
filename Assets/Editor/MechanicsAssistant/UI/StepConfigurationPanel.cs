using System.Collections.Generic;
using System.Linq;

namespace MechanicsAssistant.UI
{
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
