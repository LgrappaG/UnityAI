using NUnit.Framework;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using MechanicsAssistant.GOAP;
using MechanicsAssistant.Skills;

namespace MechanicsAssistant.Tests.GOAP
{
    [TestFixture]
    public class GoalPlannerTests
    {
        private GoalPlanner _planner;
        private List<ISkill> _allSkills;

        [SetUp]
        public void Setup()
        {
            _planner = new GoalPlanner();
            _allSkills = new List<ISkill>
            {
                new MockGenerateSkill(),
                new MockValidateSkill(),
                new MockOptimizeSkill(),
                new MockAttachSkill()
            };
        }

        [Test]
        public void GoalPlanner_BasicPlan_ReturnsSkillSequence()
        {
            var goal = new GoalState { CodeGenerated = true, CodeValidated = true, CodeAttached = true };
            var constraints = new UserConstraints();

            var plan = _planner.Plan(goal, constraints, _allSkills);

            Assert.Greater(plan.Count, 0);
            Assert.AreEqual("GenerateSkill", plan[0].SkillName);
            Assert.AreEqual("ValidateSkill", plan[1].SkillName);
        }

        [Test]
        public void GoalPlanner_SkipOptimize_ExcludesOptimizeSkill()
        {
            var goal = new GoalState { CodeGenerated = true, CodeValidated = true, CodeAttached = true };
            var constraints = new UserConstraints { SkipOptimize = true };

            var plan = _planner.Plan(goal, constraints, _allSkills);

            foreach (var skill in plan)
                Assert.AreNotEqual("OptimizeSkill", skill.SkillName);
        }

        [Test]
        public void GoalPlanner_CustomOrder_RespectsPlan()
        {
            var goal = new GoalState { CodeGenerated = true, CodeValidated = true, CodeAttached = true };
            var constraints = new UserConstraints
            {
                CustomStepOrder = new[] { "ValidateSkill", "GenerateSkill", "AttachSkill" }
            };

            var plan = _planner.Plan(goal, constraints, _allSkills);

            Assert.AreEqual("ValidateSkill", plan[0].SkillName);
        }

        [Test]
        public void GoalPlanner_WithCostBudget_CouldLimitExecution()
        {
            var goal = new GoalState { CodeGenerated = true, CodeValidated = true };
            var constraints = new UserConstraints { MaxCostCents = 1 };

            var plan = _planner.Plan(goal, constraints, _allSkills);

            Assert.IsNotNull(plan);
        }

        [Test]
        public void PlanExecutor_ExecuteAsync_RunsSkillsInOrder()
        {
            var goal = new GoalState { CodeGenerated = true, CodeValidated = true, CodeAttached = true };
            var constraints = new UserConstraints();
            var skills = _planner.Plan(goal, constraints, _allSkills);
            var context = new SkillContext { Constraints = constraints };

            var executor = new PlanExecutor();
            var result = executor.ExecuteAsync(skills, context).Result;

            Assert.IsTrue(result.Success);
        }

        [Test]
        public void GoalState_IsSatisfied_ChecksAllRequirements()
        {
            var goal = new GoalState
            {
                CodeGenerated = true,
                CodeValidated = true,
                CodeAttached = true
            };

            Assert.IsTrue(goal.IsSatisfied());
        }

        [Test]
        public void GoalState_IsSatisfied_FailsOnMissing()
        {
            var goal = new GoalState
            {
                CodeGenerated = true,
                CodeValidated = false,
                CodeAttached = true
            };

            Assert.IsFalse(goal.IsSatisfied());
        }

        [Test]
        public void PlanExecutor_FailOnCriticalSkill_StopsExecution()
        {
            var skills = new List<ISkill> { new MockGenerateSkillFailure() };
            var context = new SkillContext();

            var executor = new PlanExecutor();
            var result = executor.ExecuteAsync(skills, context).Result;

            Assert.IsFalse(result.Success);
        }

        [Test]
        public void PlanExecutor_SkipOnOptionalSkill_ContinuesExecution()
        {
            var skills = new List<ISkill>
            {
                new MockGenerateSkill(),
                new MockOptimizeSkillFailure(),
                new MockValidateSkill()
            };
            var context = new SkillContext();

            var executor = new PlanExecutor();
            var result = executor.ExecuteAsync(skills, context).Result;

            Assert.IsTrue(result.Success);
        }

        [Test]
        public void PlanExecutor_TracksCumulativeCost()
        {
            var skills = new List<ISkill>
            {
                new MockGenerateSkill(),
                new MockValidateSkill(),
            };
            var context = new SkillContext();

            var executor = new PlanExecutor();
            var result = executor.ExecuteAsync(skills, context).Result;

            Assert.Greater(context.AccumulatedCostCents, 0);
        }

        // Mock skills for testing
        private class MockGenerateSkill : ISkill
        {
            public string SkillName => "GenerateSkill";
            public string Description => "Generate code";
            public bool IsOptional => false;
            public int EstimatedCostCents => 10;

            public bool CanExecute(SkillContext context) => true;
            public async Task<SkillResult> ExecuteAsync(SkillContext context)
            {
                await Task.Delay(10);
                return new SkillResult { Success = true, Output = "test code" };
            }
            public void ApplyEffects(SkillContext context)
            {
                context.GeneratedCode = "test code";
                context.AccumulatedCostCents += EstimatedCostCents;
            }
        }

        private class MockValidateSkill : ISkill
        {
            public string SkillName => "ValidateSkill";
            public string Description => "Validate code";
            public bool IsOptional => false;
            public int EstimatedCostCents => 0;

            public bool CanExecute(SkillContext context) => !string.IsNullOrEmpty(context.GeneratedCode);
            public async Task<SkillResult> ExecuteAsync(SkillContext context)
            {
                await Task.Delay(5);
                return new SkillResult { Success = true, Output = "valid" };
            }
            public void ApplyEffects(SkillContext context) { }
        }

        private class MockOptimizeSkill : ISkill
        {
            public string SkillName => "OptimizeSkill";
            public string Description => "Optimize code";
            public bool IsOptional => true;
            public int EstimatedCostCents => 5;

            public bool CanExecute(SkillContext context) => !string.IsNullOrEmpty(context.GeneratedCode);
            public async Task<SkillResult> ExecuteAsync(SkillContext context)
            {
                await Task.Delay(5);
                return new SkillResult { Success = true, Output = "optimized" };
            }
            public void ApplyEffects(SkillContext context) { context.GeneratedCode = "optimized"; }
        }

        private class MockOptimizeSkillFailure : ISkill
        {
            public string SkillName => "OptimizeSkill";
            public string Description => "Optimize code";
            public bool IsOptional => true;
            public int EstimatedCostCents => 5;

            public bool CanExecute(SkillContext context) => true;
            public async Task<SkillResult> ExecuteAsync(SkillContext context)
            {
                await Task.Delay(5);
                return new SkillResult { Success = false, ErrorMessage = "Optimization failed" };
            }
            public void ApplyEffects(SkillContext context) { }
        }

        private class MockAttachSkill : ISkill
        {
            public string SkillName => "AttachSkill";
            public string Description => "Attach code";
            public bool IsOptional => false;
            public int EstimatedCostCents => 0;

            public bool CanExecute(SkillContext context) => !string.IsNullOrEmpty(context.GeneratedCode);
            public async Task<SkillResult> ExecuteAsync(SkillContext context)
            {
                await Task.Delay(5);
                return new SkillResult { Success = true, Output = "attached" };
            }
            public void ApplyEffects(SkillContext context) { }
        }

        private class MockGenerateSkillFailure : ISkill
        {
            public string SkillName => "GenerateSkill";
            public string Description => "Generate code";
            public bool IsOptional => false;
            public int EstimatedCostCents => 10;

            public bool CanExecute(SkillContext context) => true;
            public async Task<SkillResult> ExecuteAsync(SkillContext context)
            {
                await Task.Delay(10);
                return new SkillResult { Success = false, ErrorMessage = "Generate failed" };
            }
            public void ApplyEffects(SkillContext context) { }
        }
    }
}
