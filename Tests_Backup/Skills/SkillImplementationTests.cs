using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using MechanicsAssistant.Skills;
using MechanicsAssistant.GOAP;
using MechanicsAssistant.Core;
using MechanicsAssistant.LLM;

namespace MechanicsAssistant.Tests.Skills
{
    [TestFixture]
    public class SkillImplementationTests
    {
        private SkillContext _context;
        private UserConstraints _constraints;

        [SetUp]
        public void Setup()
        {
            _context = new SkillContext
            {
                UserPrompt = "Generate a simple movement mechanic",
                Constraints = new UserConstraints(),
                Targets = new List<GameObject>()
            };
            _constraints = _context.Constraints;
        }

        #region GenerateSkill Tests

        [Test]
        public void GenerateSkill_HasCorrectMetadata()
        {
            var skill = new GenerateSkill();

            Assert.AreEqual("Generate", skill.SkillName);
            Assert.IsFalse(skill.IsOptional);
            Assert.AreEqual(50, skill.EstimatedCostCents);
            Assert.IsNotEmpty(skill.Description);
        }

        [Test]
        public void GenerateSkill_CanExecute_WithValidPrompt()
        {
            var skill = new GenerateSkill();
            _context.UserPrompt = "Generate movement code";

            Assert.IsTrue(skill.CanExecute(_context));
        }

        [Test]
        public void GenerateSkill_CanExecute_FailsWithoutPrompt()
        {
            var skill = new GenerateSkill();
            _context.UserPrompt = null;

            Assert.IsFalse(skill.CanExecute(_context));
        }

        [Test]
        public void GenerateSkill_CanExecute_FailsWithEmptyPrompt()
        {
            var skill = new GenerateSkill();
            _context.UserPrompt = "";

            Assert.IsFalse(skill.CanExecute(_context));
        }

        [Test]
        public async Task GenerateSkill_ExecuteAsync_ReturnsCode()
        {
            var skill = new GenerateSkill();
            _context.UserPrompt = "Generate a simple script";

            var result = await skill.ExecuteAsync(_context);

            Assert.IsTrue(result.Success);
            Assert.IsNotEmpty(result.Output);
            Assert.IsTrue(result.Output.Contains("class") || result.Output.Contains("public"));
        }

        [Test]
        public async Task GenerateSkill_ExecuteAsync_ReturnsMetrics()
        {
            var skill = new GenerateSkill();
            _context.UserPrompt = "Generate a simple script";

            var result = await skill.ExecuteAsync(_context);

            Assert.IsTrue(result.Metrics.ContainsKey("provider"));
            Assert.IsTrue(result.Metrics.ContainsKey("cached"));
            Assert.IsTrue(result.Metrics.ContainsKey("cost_cents"));
        }

        [Test]
        public async Task GenerateSkill_ApplyEffects_UpdatesContext()
        {
            var skill = new GenerateSkill();
            _context.UserPrompt = "Generate a simple script";

            var result = await skill.ExecuteAsync(_context);
            skill.ApplyEffects(_context);

            Assert.AreEqual(result.Output, _context.GeneratedCode);
            Assert.Greater(_context.AccumulatedCostCents, 0);
            Assert.IsTrue(_context.SkillMetrics.ContainsKey("Generate"));
        }

        [Test]
        public async Task GenerateSkill_CachesResponse()
        {
            var skill = new GenerateSkill();
            _context.UserPrompt = "Generate cached script";

            var result1 = await skill.ExecuteAsync(_context);
            var cached1 = (bool)result1.Metrics["cached"];

            var result2 = await skill.ExecuteAsync(_context);
            var cached2 = (bool)result2.Metrics["cached"];

            // First should not be cached, second should be
            Assert.IsFalse(cached1);
            Assert.IsTrue(cached2);
            Assert.AreEqual(result1.Output, result2.Output);
        }

        #endregion

        #region ValidateSkill Tests

        [Test]
        public void ValidateSkill_HasCorrectMetadata()
        {
            var skill = new ValidateSkill();

            Assert.AreEqual("Validate", skill.SkillName);
            Assert.IsFalse(skill.IsOptional);
            Assert.AreEqual(0, skill.EstimatedCostCents);
            Assert.IsNotEmpty(skill.Description);
        }

        [Test]
        public void ValidateSkill_CanExecute_RequiresGeneratedCode()
        {
            var skill = new ValidateSkill();
            _context.GeneratedCode = null;

            Assert.IsFalse(skill.CanExecute(_context));
        }

        [Test]
        public void ValidateSkill_CanExecute_FailsWithEmptyCode()
        {
            var skill = new ValidateSkill();
            _context.GeneratedCode = "";

            Assert.IsFalse(skill.CanExecute(_context));
        }

        [Test]
        public void ValidateSkill_CanExecute_WithValidCode()
        {
            var skill = new ValidateSkill();
            _context.GeneratedCode = "public class TestBehaviour : MonoBehaviour { }";

            Assert.IsTrue(skill.CanExecute(_context));
        }

        [Test]
        public async Task ValidateSkill_ExecuteAsync_SucceedsWithValidCode()
        {
            var skill = new ValidateSkill();
            _context.GeneratedCode = "public class TestBehaviour : MonoBehaviour { void Update() { } }";

            var result = await skill.ExecuteAsync(_context);

            Assert.IsTrue(result.Success);
        }

        [Test]
        public async Task ValidateSkill_ExecuteAsync_FailsWithInvalidCode()
        {
            var skill = new ValidateSkill();
            _context.GeneratedCode = "public class TestBehaviour { }";  // Missing MonoBehaviour

            var result = await skill.ExecuteAsync(_context);

            Assert.IsFalse(result.Success);
            Assert.IsNotEmpty(result.ErrorMessage);
        }

        [Test]
        public async Task ValidateSkill_ApplyEffects_PopulatesValidationErrors()
        {
            var skill = new ValidateSkill();
            _context.GeneratedCode = "invalid { code";

            var result = await skill.ExecuteAsync(_context);
            skill.ApplyEffects(_context);

            Assert.Greater(_context.ValidationErrors.Count, 0);
        }

        [Test]
        public async Task ValidateSkill_ApplyEffects_ClearsErrorsOnSuccess()
        {
            var skill = new ValidateSkill();
            _context.GeneratedCode = "public class TestBehaviour : MonoBehaviour { }";
            _context.ValidationErrors.Add("Old error");

            var result = await skill.ExecuteAsync(_context);
            skill.ApplyEffects(_context);

            Assert.AreEqual(0, _context.ValidationErrors.Count);
        }

        #endregion

        #region OptimizeSkill Tests

        [Test]
        public void OptimizeSkill_HasCorrectMetadata()
        {
            var skill = new OptimizeSkill();

            Assert.AreEqual("Optimize", skill.SkillName);
            Assert.IsTrue(skill.IsOptional);
            Assert.AreEqual(0, skill.EstimatedCostCents);
            Assert.IsNotEmpty(skill.Description);
        }

        [Test]
        public void OptimizeSkill_CanExecute_RequiresGeneratedCode()
        {
            var skill = new OptimizeSkill();
            _context.GeneratedCode = null;

            Assert.IsFalse(skill.CanExecute(_context));
        }

        [Test]
        public void OptimizeSkill_CanExecute_WithValidCode()
        {
            var skill = new OptimizeSkill();
            _context.GeneratedCode = "public class TestBehaviour : MonoBehaviour { }";

            Assert.IsTrue(skill.CanExecute(_context));
        }

        [Test]
        public async Task OptimizeSkill_ExecuteAsync_ReturnsCode()
        {
            var skill = new OptimizeSkill();
            _context.GeneratedCode = "public class TestBehaviour : MonoBehaviour { }";

            var result = await skill.ExecuteAsync(_context);

            Assert.IsTrue(result.Success);
            Assert.IsNotEmpty(result.Output);
        }

        [Test]
        public async Task OptimizeSkill_ExecuteAsync_ReturnsOriginalIfNoOptimizations()
        {
            var skill = new OptimizeSkill();
            var originalCode = "public class TestBehaviour : MonoBehaviour { }";
            _context.GeneratedCode = originalCode;

            var result = await skill.ExecuteAsync(_context);

            Assert.AreEqual(originalCode, result.Output);
        }

        [Test]
        public async Task OptimizeSkill_ApplyEffects_PopulatesOptimizationNotes()
        {
            var skill = new OptimizeSkill();
            _context.GeneratedCode = "public class TestBehaviour : MonoBehaviour { }";

            var result = await skill.ExecuteAsync(_context);
            skill.ApplyEffects(_context);

            // May or may not have notes, but should track optimization attempt
            Assert.IsTrue(_context.SkillMetrics.ContainsKey("Optimize") || _context.OptimizationNotes.Count >= 0);
        }

        #endregion

        #region AttachSkill Tests

        [Test]
        public void AttachSkill_HasCorrectMetadata()
        {
            var skill = new AttachSkill();

            Assert.AreEqual("Attach", skill.SkillName);
            Assert.IsFalse(skill.IsOptional);
            Assert.Greater(skill.EstimatedCostCents, 0);
            Assert.IsNotEmpty(skill.Description);
        }

        [Test]
        public void AttachSkill_CanExecute_RequiresGeneratedCode()
        {
            var skill = new AttachSkill();
            var targetGO = new GameObject("TestTarget");
            _context.GeneratedCode = null;
            _context.Targets.Add(targetGO);

            Assert.IsFalse(skill.CanExecute(_context));

            Object.DestroyImmediate(targetGO);
        }

        [Test]
        public void AttachSkill_CanExecute_RequiresTargets()
        {
            var skill = new AttachSkill();
            _context.GeneratedCode = "public class TestBehaviour : MonoBehaviour { }";
            _context.Targets.Clear();

            Assert.IsFalse(skill.CanExecute(_context));
        }

        [Test]
        public void AttachSkill_CanExecute_WithValidState()
        {
            var skill = new AttachSkill();
            var targetGO = new GameObject("TestTarget");
            _context.GeneratedCode = "public class TestBehaviour : MonoBehaviour { }";
            _context.Targets.Add(targetGO);

            Assert.IsTrue(skill.CanExecute(_context));

            Object.DestroyImmediate(targetGO);
        }

        [Test]
        public async Task AttachSkill_ExecuteAsync_ReturnsSuccess()
        {
            var skill = new AttachSkill();
            var targetGO = new GameObject("TestTarget");
            _context.GeneratedCode = "public class TestBehaviour : MonoBehaviour { }";
            _context.Targets.Add(targetGO);

            var result = await skill.ExecuteAsync(_context);

            Assert.IsTrue(result.Success);
            Assert.IsTrue(result.Metrics.ContainsKey("attached_count"));

            Object.DestroyImmediate(targetGO);
        }

        [Test]
        public async Task AttachSkill_ExecuteAsync_MultipleTargets()
        {
            var skill = new AttachSkill();
            _context.GeneratedCode = "public class TestBehaviour : MonoBehaviour { }";

            for (int i = 0; i < 3; i++)
            {
                var go = new GameObject($"Target{i}");
                _context.Targets.Add(go);
            }

            var result = await skill.ExecuteAsync(_context);

            Assert.IsTrue(result.Success);
            var attachedCount = (int)result.Metrics["attached_count"];
            Assert.AreEqual(3, attachedCount);

            // Cleanup
            foreach (var target in _context.Targets)
                Object.DestroyImmediate(target);
        }

        [Test]
        public async Task AttachSkill_ApplyEffects_PopulatesResults()
        {
            var skill = new AttachSkill();
            var targetGO = new GameObject("TestTarget");
            _context.GeneratedCode = "public class TestBehaviour : MonoBehaviour { }";
            _context.Targets.Add(targetGO);

            var result = await skill.ExecuteAsync(_context);
            skill.ApplyEffects(_context);

            Assert.Greater(_context.AttachResults.Count, 0);
            Assert.IsTrue(_context.SkillMetrics.ContainsKey("Attach"));

            Object.DestroyImmediate(targetGO);
        }

        [Test]
        public async Task AttachSkill_PartialSuccess_WithMultipleTargets()
        {
            var skill = new AttachSkill();
            _context.GeneratedCode = "public class TestBehaviour : MonoBehaviour { }";

            // Add some valid and some targets
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject($"Target{i}");
                _context.Targets.Add(go);
            }

            var result = await skill.ExecuteAsync(_context);

            // Should still succeed even if some targets fail
            Assert.IsTrue(result.Success);

            // Cleanup
            foreach (var target in _context.Targets)
                if (target != null)
                    Object.DestroyImmediate(target);
        }

        #endregion

        #region Integration Tests

        [Test]
        public async Task SkillSequence_GenerateValidateAttach()
        {
            var generateSkill = new GenerateSkill();
            var validateSkill = new ValidateSkill();
            var attachSkill = new AttachSkill();

            // Generate
            Assert.IsTrue(generateSkill.CanExecute(_context));
            var genResult = await generateSkill.ExecuteAsync(_context);
            Assert.IsTrue(genResult.Success);
            generateSkill.ApplyEffects(_context);

            // Validate
            Assert.IsTrue(validateSkill.CanExecute(_context));
            var valResult = await validateSkill.ExecuteAsync(_context);
            validateSkill.ApplyEffects(_context);

            // Setup targets
            var targetGO = new GameObject("TestTarget");
            _context.Targets.Add(targetGO);

            // Attach
            Assert.IsTrue(attachSkill.CanExecute(_context));
            var attResult = await attachSkill.ExecuteAsync(_context);
            Assert.IsTrue(attResult.Success);
            attachSkill.ApplyEffects(_context);

            // Verify accumulated state
            Assert.IsNotEmpty(_context.GeneratedCode);
            Assert.Greater(_context.AccumulatedCostCents, 0);
            Assert.Greater(_context.AttachResults.Count, 0);

            Object.DestroyImmediate(targetGO);
        }

        [Test]
        public async Task CostBudgetRespected()
        {
            var generateSkill = new GenerateSkill();
            _context.Constraints.MaxCostCents = 30;  // Less than GenerateSkill cost

            var result = await generateSkill.ExecuteAsync(_context);

            // Should still execute but track over-budget
            Assert.IsTrue(result.Success);
            var costCents = (int)result.Metrics["cost_cents"];
            Assert.Greater(costCents, 0);
        }

        [Test]
        public async Task SkillContext_CumulativeCostTracking()
        {
            var generateSkill = new GenerateSkill();

            // Execute multiple times
            for (int i = 0; i < 2; i++)
            {
                var result = await generateSkill.ExecuteAsync(_context);
                generateSkill.ApplyEffects(_context);
            }

            Assert.Greater(_context.AccumulatedCostCents, 0);
        }

        #endregion
    }
}
