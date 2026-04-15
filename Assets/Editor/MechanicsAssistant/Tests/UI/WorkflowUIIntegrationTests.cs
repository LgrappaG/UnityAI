using NUnit.Framework;
using System.Collections.Generic;
using System.Threading.Tasks;
using MechanicsAssistant.UI;
using MechanicsAssistant.Workflows;

namespace MechanicsAssistant.Tests.UI
{
    [TestFixture]
    public class WorkflowUIIntegrationTests
    {
        private WorkflowIntegrationPanel _panel;

        [SetUp]
        public void Setup()
        {
            _panel = new WorkflowIntegrationPanel();
        }

        [Test]
        public void WorkflowIntegrationPanel_Creates_WithAllSubPanels()
        {
            Assert.IsNotNull(_panel);
            Assert.IsNotNull(_panel.ProgressPanel);
            Assert.IsNotNull(_panel.ConstraintsPanel);
            Assert.IsNotNull(_panel.MetricsPanel);
            Assert.IsNotNull(_panel.StepPanel);
        }

        [Test]
        public void WorkflowIntegrationPanel_InitiallyNotExecuting()
        {
            Assert.IsFalse(_panel.IsExecuting);
        }

        [Test]
        public void WorkflowIntegrationPanel_ConfiguresConstraints()
        {
            _panel.ConfigureConstraints(500, "anthropic", true);

            var constraints = _panel.ConstraintsPanel.GetConstraints();
            Assert.AreEqual(500, constraints.MaxCostCents);
            Assert.AreEqual("anthropic", constraints.PreferredProvider);
            Assert.IsTrue(constraints.SkipOptimize);
        }

        [Test]
        public void WorkflowIntegrationPanel_ProgressPanelAccessible()
        {
            _panel.ProgressPanel.SetStatusMessage("Test message");
            Assert.AreEqual("Test message", _panel.ProgressPanel.StatusMessage);
        }

        [Test]
        public void WorkflowIntegrationPanel_ResetUI_ClearsState()
        {
            _panel.ProgressPanel.SetStatusMessage("Error state");
            _panel.ConstraintsPanel.SetMaxCostCents(100);

            _panel.ResetUI();

            Assert.AreEqual(1000, _panel.ConstraintsPanel.MaxCostCents);
            Assert.IsFalse(_panel.IsExecuting);
        }
    }
}
