using System.Collections.Generic;

namespace MechanicsAssistant.Skills
{
    /// <summary>
    /// Immutable result from skill execution.
    /// </summary>
    public class SkillResult
    {
        /// <summary>Did the skill succeed?</summary>
        public bool Success { get; set; }

        /// <summary>Output (generated code, validation results, etc).</summary>
        public string Output { get; set; }

        /// <summary>Error message if failed.</summary>
        public string ErrorMessage { get; set; }

        /// <summary>Metrics from this execution (time_ms, cost_cents, provider, etc).</summary>
        public Dictionary<string, object> Metrics { get; set; } = new();

        /// <summary>Was this skill skipped (not executed)?</summary>
        public bool Skipped { get; set; }
    }
}
