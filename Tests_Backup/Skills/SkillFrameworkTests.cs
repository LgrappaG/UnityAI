using NUnit.Framework;
using System;
using System.Collections.Generic;
using UnityEngine;
using MechanicsAssistant.Skills;
using MechanicsAssistant.GOAP;

namespace MechanicsAssistant.Tests.Skills
{
    [TestFixture]
    public class SkillFrameworkTests
    {
        [Test]
        public void SkillContext_CreatesWithDefaults()
        {
            var context = new SkillContext();

            Assert.IsNull(context.UserPrompt);
            Assert.IsNull(context.GeneratedCode);
            Assert.IsEmpty(context.Targets);
            Assert.AreEqual(0, context.AccumulatedCostCents);
        }

        [Test]
        public void SkillContext_StoresMetadata()
        {
            var context = new SkillContext();
            context.Metadata["key"] = "value";

            Assert.AreEqual("value", context.Metadata["key"]);
        }

        [Test]
        public void SkillResult_Success_CreatesWithOutput()
        {
            var result = new SkillResult
            {
                Success = true,
                Output = "test output"
            };

            Assert.IsTrue(result.Success);
            Assert.AreEqual("test output", result.Output);
        }

        [Test]
        public void SkillResult_Failure_StoresError()
        {
            var result = new SkillResult
            {
                Success = false,
                ErrorMessage = "Test error"
            };

            Assert.IsFalse(result.Success);
            Assert.AreEqual("Test error", result.ErrorMessage);
        }

        [Test]
        public void SkillResult_StoresMetrics()
        {
            var metrics = new Dictionary<string, object> { { "time_ms", 100.5 } };
            var result = new SkillResult { Metrics = metrics };

            Assert.AreEqual(100.5, result.Metrics["time_ms"]);
        }

        [Test]
        public void ISkill_Interface_HasRequiredMembers()
        {
            var skillType = typeof(ISkill);

            Assert.IsNotNull(skillType.GetProperty("SkillName"));
            Assert.IsNotNull(skillType.GetProperty("IsOptional"));
            Assert.IsNotNull(skillType.GetMethod("CanExecute"));
            Assert.IsNotNull(skillType.GetMethod("ExecuteAsync"));
            Assert.IsNotNull(skillType.GetMethod("ApplyEffects"));
        }

        [Test]
        public void SkillContext_TracksCumulativeCost()
        {
            var context = new SkillContext();
            context.AccumulatedCostCents += 10;
            context.AccumulatedCostCents += 5;

            Assert.AreEqual(15, context.AccumulatedCostCents);
        }
    }
}
