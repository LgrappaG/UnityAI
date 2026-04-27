using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;
using MechanicsAssistant.UI;

namespace MechanicsAssistant.Tests.UI
{
    [TestFixture]
    public class StepConfigurationTests
    {
        private StepConfigurationPanel _panel;

        [SetUp]
        public void Setup()
        {
            _panel = new StepConfigurationPanel();
        }

        [Test]
        public void StepConfigurationPanel_Creates_WithDefaults()
        {
            Assert.IsNotNull(_panel);
            var order = _panel.GetExecutionOrder();
            Assert.AreEqual(4, order.Count);
            Assert.AreEqual("GenerateSkill", order[0]);
            Assert.AreEqual("AttachSkill", order[3]);
        }

        [Test]
        public void StepConfigurationPanel_DisablesStep()
        {
            _panel.SetStepEnabled("OptimizeSkill", false);
            Assert.IsFalse(_panel.IsStepEnabled("OptimizeSkill"));
        }

        [Test]
        public void StepConfigurationPanel_ExecutionOrder_SkipsDisabled()
        {
            _panel.SetStepEnabled("OptimizeSkill", false);
            var order = _panel.GetExecutionOrder();

            Assert.AreEqual(3, order.Count);
            Assert.That(order, Has.No.Member("OptimizeSkill"));
        }

        [Test]
        public void StepConfigurationPanel_CustomOrder_Respects()
        {
            var custom = new List<string> { "ValidateSkill", "GenerateSkill", "AttachSkill" };
            _panel.SetCustomOrder(custom);

            var order = _panel.GetExecutionOrder();
            Assert.AreEqual(custom, order);
        }

        [Test]
        public void StepConfigurationPanel_CustomOrder_SkipsDisabled()
        {
            var custom = new List<string> { "GenerateSkill", "ValidateSkill", "OptimizeSkill", "AttachSkill" };
            _panel.SetCustomOrder(custom);
            _panel.SetStepEnabled("ValidateSkill", false);

            var order = _panel.GetExecutionOrder();
            Assert.AreEqual(3, order.Count);
            Assert.That(order, Has.No.Member("ValidateSkill"));
        }

        [Test]
        public void StepConfigurationPanel_DisableAllButOne()
        {
            _panel.SetStepEnabled("GenerateSkill", true);
            _panel.SetStepEnabled("ValidateSkill", false);
            _panel.SetStepEnabled("OptimizeSkill", false);
            _panel.SetStepEnabled("AttachSkill", false);

            var order = _panel.GetExecutionOrder();
            Assert.AreEqual(1, order.Count);
            Assert.AreEqual("GenerateSkill", order[0]);
        }

        [Test]
        public void StepConfigurationPanel_ResetToDefaults()
        {
            _panel.SetStepEnabled("GenerateSkill", false);
            _panel.SetStepEnabled("ValidateSkill", false);
            _panel.ResetToDefaults();

            var order = _panel.GetExecutionOrder();
            Assert.AreEqual(4, order.Count);
            Assert.IsTrue(_panel.IsStepEnabled("GenerateSkill"));
            Assert.IsTrue(_panel.IsStepEnabled("ValidateSkill"));
        }
    }
}
