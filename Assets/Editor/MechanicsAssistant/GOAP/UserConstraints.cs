using System;
using System.Collections.Generic;
using System.Linq;

namespace MechanicsAssistant.GOAP
{
    /// <summary>
    /// Encapsulates user constraints for workflow execution.
    /// Allows control over: cost budget, provider preference, optional step skipping, custom execution order.
    /// </summary>
    public class UserConstraints
    {
        /// <summary>
        /// Maximum cost in cents ($) for workflow execution.
        /// int.MaxValue = unlimited.
        /// </summary>
        public int MaxCostCents { get; set; } = int.MaxValue;

        /// <summary>
        /// Preferred LLM provider name (e.g., "openai", "anthropic").
        /// null = use default.
        /// </summary>
        public string PreferredProvider { get; set; }

        /// <summary>
        /// Skip optimization step if true.
        /// </summary>
        public bool SkipOptimize { get; set; }

        /// <summary>
        /// Custom execution order of skills.
        /// null = use default order.
        /// </summary>
        public string[] CustomStepOrder { get; set; }

        /// <summary>
        /// Validate constraints are sensible.
        /// </summary>
        public bool IsValid()
        {
            if (MaxCostCents < 0)
                return false;

            return true;
        }

        /// <summary>
        /// Check if a cost budget is set.
        /// </summary>
        public bool HasCostBudget => MaxCostCents < int.MaxValue;

        /// <summary>
        /// Get effective execution order (custom or default).
        /// </summary>
        public string[] GetEffectiveStepOrder()
        {
            if (CustomStepOrder != null && CustomStepOrder.Length > 0)
                return CustomStepOrder;

            // Default order
            return new[] { "Generate", "Validate", "Optimize", "Attach" };
        }
    }
}
