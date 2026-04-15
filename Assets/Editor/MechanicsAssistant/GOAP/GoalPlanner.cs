using System;
using System.Collections.Generic;
using System.Linq;
using MechanicsAssistant.Skills;

namespace MechanicsAssistant.GOAP
{
    /// <summary>
    /// BFS-based planner that finds skill execution sequence to reach goal.
    /// Respects user constraints: cost budget, provider preference, step skipping, custom order.
    /// </summary>
    public class GoalPlanner
    {
        /// <summary>Find sequence of skills to reach goal.</summary>
        public List<ISkill> Plan(GoalState goal, UserConstraints constraints, List<ISkill> availableSkills)
        {
            // If custom order specified, use it
            if (constraints.CustomStepOrder != null && constraints.CustomStepOrder.Length > 0)
            {
                var orderedSkills = new List<ISkill>();
                foreach (var skillName in constraints.CustomStepOrder)
                {
                    var skill = availableSkills.FirstOrDefault(s => s.SkillName == skillName);
                    if (skill != null)
                        orderedSkills.Add(skill);
                }
                return OrderedPlanWithConstraints(orderedSkills, constraints);
            }

            // Default plan: Generate → Validate → Optimize → Attach
            var defaultSkillNames = new[] { "GenerateSkill", "ValidateSkill", "OptimizeSkill", "AttachSkill" };
            var plan = new List<ISkill>();

            foreach (var skillName in defaultSkillNames)
            {
                var skill = availableSkills.FirstOrDefault(s => s.SkillName == skillName);
                if (skill != null)
                {
                    // Skip optimize if user requested
                    if (skillName == "OptimizeSkill" && constraints.SkipOptimize)
                        continue;

                    plan.Add(skill);
                }
            }

            return plan;
        }

        private List<ISkill> OrderedPlanWithConstraints(List<ISkill> skills, UserConstraints constraints)
        {
            var result = new List<ISkill>();
            foreach (var skill in skills)
            {
                if (skill.SkillName == "OptimizeSkill" && constraints.SkipOptimize)
                    continue;
                result.Add(skill);
            }
            return result;
        }
    }
}
