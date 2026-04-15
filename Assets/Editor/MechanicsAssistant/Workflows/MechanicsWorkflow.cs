using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using MechanicsAssistant.GOAP;
using MechanicsAssistant.Skills;

namespace MechanicsAssistant.Workflows
{
    /// <summary>
    /// High-level workflow API combining GOAP planner + executor + skills.
    /// Simple entry point for users: GenerateAsync(targets, prompt, [constraints]).
    /// </summary>
    public class MechanicsWorkflow
    {
        private readonly GoalPlanner _planner = new();
        private readonly PlanExecutor _executor = new();
        private readonly List<ISkill> _skills = new();

        public class WorkflowResult
        {
            public bool Success { get; set; }
            public string GeneratedCode { get; set; }
            public int TotalCostCents { get; set; }
            public float ExecutionTimeMs { get; set; }
            public Dictionary<string, Dictionary<string, object>> PerSkillMetrics { get; set; } = new();
            public string ErrorMessage { get; set; }
        }

        public MechanicsWorkflow()
        {
            InitializeSkills();
        }

        /// <summary>Generate mechanic code for targets with optional constraints.</summary>
        public async Task<WorkflowResult> GenerateAsync(
            List<GameObject> targets,
            string userPrompt,
            UserConstraints constraints = null)
        {
            var startTime = DateTime.UtcNow;
            constraints ??= new UserConstraints();

            try
            {
                // 1. Create shared context
                var context = new SkillContext
                {
                    UserPrompt = userPrompt,
                    Constraints = constraints,
                    Targets = targets
                };

                // 2. Plan workflow
                var goal = new GoalState
                {
                    CodeGenerated = true,
                    CodeValidated = true,
                    CodeOptimized = !constraints.SkipOptimize,
                    CodeAttached = true
                };

                var plan = _planner.Plan(goal, constraints, _skills);

                if (plan.Count == 0)
                {
                    return new WorkflowResult
                    {
                        Success = false,
                        ErrorMessage = "Could not plan workflow for given constraints"
                    };
                }

                // 3. Execute plan
                var executionResult = await _executor.ExecuteAsync(plan, context);

                // 4. Convert to user-friendly result
                return new WorkflowResult
                {
                    Success = executionResult.Success,
                    GeneratedCode = context.GeneratedCode,
                    TotalCostCents = executionResult.TotalCostCents,
                    ExecutionTimeMs = executionResult.ExecutionTimeMs,
                    PerSkillMetrics = executionResult.PerSkillMetrics,
                    ErrorMessage = executionResult.ErrorMessage
                };
            }
            catch (Exception ex)
            {
                return new WorkflowResult
                {
                    Success = false,
                    ErrorMessage = $"Workflow execution failed: {ex.Message}",
                    ExecutionTimeMs = (float)(DateTime.UtcNow - startTime).TotalMilliseconds
                };
            }
        }

        private void InitializeSkills()
        {
            _skills.Add(new GenerateSkill(null, null, null));
            _skills.Add(new ValidateSkill());
            _skills.Add(new OptimizeSkill());
            _skills.Add(new AttachSkill());
        }
    }
}
