using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MechanicsAssistant.Skills;
using UnityEngine;

namespace MechanicsAssistant.GOAP
{
    /// <summary>
    /// Executes planned skills sequentially with error handling.
    /// - Critical skills: Fail-fast
    /// - Optional skills: Skip on error
    /// </summary>
    public class PlanExecutor
    {
        public class WorkflowResult
        {
            public bool Success { get; set; }
            public int TotalCostCents { get; set; }
            public float ExecutionTimeMs { get; set; }
            public Dictionary<string, Dictionary<string, object>> PerSkillMetrics { get; set; } = new();
            public string ErrorMessage { get; set; }
        }

        public async Task<WorkflowResult> ExecuteAsync(List<ISkill> plan, SkillContext context)
        {
            var result = new WorkflowResult { Success = true };
            var startTime = DateTime.UtcNow;

            foreach (var skill in plan)
            {
                if (!skill.CanExecute(context))
                    continue;

                var skillStartTime = DateTime.UtcNow;
                var skillResult = await skill.ExecuteAsync(context);
                var skillElapsed = (DateTime.UtcNow - skillStartTime).TotalMilliseconds;

                if (skillResult.Metrics == null)
                    skillResult.Metrics = new Dictionary<string, object>();
                skillResult.Metrics["execution_time_ms"] = skillElapsed;

                result.PerSkillMetrics[skill.SkillName] = skillResult.Metrics;

                if (!skillResult.Success)
                {
                    if (skill.IsOptional)
                    {
                        Debug.LogWarning($"[PlanExecutor] Skipping {skill.SkillName}: {skillResult.ErrorMessage}");
                        continue;
                    }
                    else
                    {
                        result.Success = false;
                        result.ErrorMessage = $"Critical skill {skill.SkillName} failed: {skillResult.ErrorMessage}";
                        return result;
                    }
                }

                skill.ApplyEffects(context);
            }

            result.TotalCostCents = context.AccumulatedCostCents;
            result.ExecutionTimeMs = (float)(DateTime.UtcNow - startTime).TotalMilliseconds;

            return result;
        }
    }
}
