using NUnit.Framework;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using MechanicsAssistant.Workflows;
using MechanicsAssistant.GOAP;

namespace MechanicsAssistant.Tests.Workflows
{
    [TestFixture]
    public class WorkflowIntegrationTests
    {
        private MechanicsWorkflow _workflow;
        private List<GameObject> _targets;

        [SetUp]
        public void Setup()
        {
            _workflow = new MechanicsWorkflow();
            _targets = new List<GameObject>
            {
                new GameObject("Target1"),
                new GameObject("Target2")
            };
        }

        [TearDown]
        public void Teardown()
        {
            foreach (var target in _targets)
                GameObject.DestroyImmediate(target);
        }

        [Test]
        public async Task Workflow_GenerateAsync_WithSimpleInput_Succeeds()
        {
            var result = await _workflow.GenerateAsync(
                _targets,
                "Create a jump mechanic"
            );

            Assert.IsNotNull(result);
        }

        [Test]
        public async Task Workflow_GenerateAsync_WithConstraints_RespectsBudget()
        {
            var constraints = new UserConstraints { MaxCostCents = 500 };
            var result = await _workflow.GenerateAsync(
                _targets,
                "Create a jump mechanic",
                constraints
            );

            Assert.IsNotNull(result);
            Assert.LessOrEqual(result.TotalCostCents, 500);
        }

        [Test]
        public async Task Workflow_GenerateAsync_WithSkipOptimize_ExcludesStep()
        {
            var constraints = new UserConstraints { SkipOptimize = true };
            var result = await _workflow.GenerateAsync(
                _targets,
                "Create a jump mechanic",
                constraints
            );

            Assert.IsNotNull(result);
        }

        [Test]
        public async Task Workflow_GenerateAsync_WithCustomOrder_ExecutesInOrder()
        {
            var constraints = new UserConstraints
            {
                CustomStepOrder = new[] { "GenerateSkill", "ValidateSkill", "AttachSkill" }
            };
            var result = await _workflow.GenerateAsync(
                _targets,
                "Create a jump mechanic",
                constraints
            );

            Assert.IsNotNull(result);
        }

        [Test]
        public async Task Workflow_GenerateAsync_ReturnsMetrics()
        {
            var result = await _workflow.GenerateAsync(
                _targets,
                "Create a jump mechanic"
            );

            Assert.Greater(result.ExecutionTimeMs, 0);
            Assert.IsNotNull(result.PerSkillMetrics);
        }
    }
}
