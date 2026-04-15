using System;
using System.Collections.Generic;
using UnityEngine;
using MechanicsAssistant.GOAP;

namespace MechanicsAssistant.Skills
{
    /// <summary>
    /// Shared mutable state across skill execution.
    /// All skills read/write to this context.
    /// </summary>
    public class SkillContext
    {
        /// <summary>User's generation request prompt.</summary>
        public string UserPrompt { get; set; }

        /// <summary>User constraints (cost, provider, step ordering).</summary>
        public UserConstraints Constraints { get; set; }

        /// <summary>Generated C# code (populated by GenerateSkill).</summary>
        public string GeneratedCode { get; set; }

        /// <summary>Target GameObjects for attachment.</summary>
        public List<GameObject> Targets { get; set; } = new();

        /// <summary>Accumulated cost in cents across all executed skills.</summary>
        public int AccumulatedCostCents { get; set; }

        /// <summary>Per-skill metrics (time, cost, provider, etc).</summary>
        public Dictionary<string, Dictionary<string, object>> SkillMetrics { get; set; } = new();

        /// <summary>Validation errors (if ValidateSkill fails).</summary>
        public List<string> ValidationErrors { get; set; } = new();

        /// <summary>Optimization notes from OptimizeSkill.</summary>
        public List<string> OptimizationNotes { get; set; } = new();

        /// <summary>Attachment results per target.</summary>
        public List<object> AttachResults { get; set; } = new();

        /// <summary>Arbitrary metadata dictionary.</summary>
        public Dictionary<string, object> Metadata { get; set; } = new();
    }
}
