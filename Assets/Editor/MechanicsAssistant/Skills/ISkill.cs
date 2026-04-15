using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MechanicsAssistant.Skills
{
    /// <summary>
    /// Contract for all skills in workflow.
    /// Each skill is independent, testable, and composable.
    /// </summary>
    public interface ISkill
    {
        /// <summary>Unique skill identifier.</summary>
        string SkillName { get; }

        /// <summary>Human-readable skill description.</summary>
        string Description { get; }

        /// <summary>If true, skill can be skipped if it fails.</summary>
        bool IsOptional { get; }

        /// <summary>Estimated cost in cents for planning.</summary>
        int EstimatedCostCents { get; }

        /// <summary>Check if preconditions are met to execute this skill.</summary>
        bool CanExecute(SkillContext context);

        /// <summary>Execute the skill and return result.</summary>
        Task<SkillResult> ExecuteAsync(SkillContext context);

        /// <summary>Apply state changes from successful execution.</summary>
        void ApplyEffects(SkillContext context);
    }
}
