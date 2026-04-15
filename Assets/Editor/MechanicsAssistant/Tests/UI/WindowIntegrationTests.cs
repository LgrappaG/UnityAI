using NUnit.Framework;
using System.Threading.Tasks;
using MechanicsAssistant.UI;
using MechanicsAssistant.Windows;

namespace MechanicsAssistant.Tests.UI
{
    [TestFixture]
    public class WindowIntegrationTests
    {
        private WorkflowIntegrationPanel _workflowPanel;

        [SetUp]
        public void Setup()
        {
            _workflowPanel = new WorkflowIntegrationPanel();
        }

        [Test]
        public void Window_Initialize_ShowsDefaultState()
        {
            Assert.IsFalse(_workflowPanel.IsExecuting);
            Assert.AreEqual("", _workflowPanel.ProgressPanel.StatusMessage);
        }

        [Test]
        public void Window_ProgressPanel_UpdatesStatusDuringSetup()
        {
            _workflowPanel.ProgressPanel.SetStatusMessage("Configuration complete");
            Assert.AreEqual("Configuration complete", _workflowPanel.ProgressPanel.StatusMessage);
        }

        [Test]
        public void Window_ConstraintsPanel_AllowsUserInput()
        {
            _workflowPanel.ConstraintsPanel.SetMaxCostCents(250);
            _workflowPanel.ConstraintsPanel.SetPreferredProvider("openai");

            var constraints = _workflowPanel.ConstraintsPanel.GetConstraints();
            Assert.AreEqual(250, constraints.MaxCostCents);
            Assert.AreEqual("openai", constraints.PreferredProvider);
        }

        [Test]
        public void Window_StepPanel_AllowsConfigurationChange()
        {
            _workflowPanel.StepPanel.SetStepEnabled("OptimizeSkill", false);
            var order = _workflowPanel.StepPanel.GetExecutionOrder();

            Assert.AreEqual(3, order.Count);
            Assert.That(order, Has.No.Member("OptimizeSkill"));
        }

        [Test]
        public void Window_MetricsPanel_DisplaysResults()
        {
            _workflowPanel.MetricsPanel.AddCost("GenerateSkill", 50);
            _workflowPanel.MetricsPanel.SetTotalExecutionTimeMs(3000);

            Assert.AreEqual(50, _workflowPanel.MetricsPanel.GetTotalCostCents());
            Assert.AreEqual(3000, _workflowPanel.MetricsPanel.GetTotalExecutionTimeMs());
        }

        [Test]
        public void Window_ProgressPanel_TracksMultipleSteps()
        {
            _workflowPanel.ProgressPanel.SetCurrentStep(1);
            _workflowPanel.ProgressPanel.SetStatusMessage("Generating...");
            _workflowPanel.ProgressPanel.RecordSkillTime("GenerateSkill", 1500);

            Assert.AreEqual(1, _workflowPanel.ProgressPanel.CurrentStep);
            Assert.AreEqual("Generating...", _workflowPanel.ProgressPanel.StatusMessage);
            Assert.AreEqual(1500, _workflowPanel.ProgressPanel.GetSkillTime("GenerateSkill"));
        }

        [Test]
        public void Window_Reset_ClearsAllPanels()
        {
            _workflowPanel.ConstraintsPanel.SetMaxCostCents(100);
            _workflowPanel.ProgressPanel.SetCurrentStep(3);
            _workflowPanel.MetricsPanel.AddCost("ValidateSkill", 25);

            _workflowPanel.ResetUI();

            Assert.AreEqual(1000, _workflowPanel.ConstraintsPanel.MaxCostCents);
            Assert.AreEqual(0, _workflowPanel.ProgressPanel.CurrentStep);
            Assert.AreEqual(0, _workflowPanel.MetricsPanel.GetTotalCostCents());
        }

        [Test]
        public void Window_ErrorDisplay_ShowsFailureMessage()
        {
            _workflowPanel.ProgressPanel.SetFailed("API timeout");
            Assert.AreEqual("API timeout", _workflowPanel.ProgressPanel.ErrorMessage);
            Assert.IsFalse(_workflowPanel.ProgressPanel.IsComplete);
        }

        [Test]
        public void Window_CompletionDisplay_ShowsSuccess()
        {
            _workflowPanel.ProgressPanel.SetComplete(true);
            _workflowPanel.ProgressPanel.SetStatusMessage("Workflow finished");

            Assert.IsTrue(_workflowPanel.ProgressPanel.IsComplete);
            Assert.AreEqual("Workflow finished", _workflowPanel.ProgressPanel.StatusMessage);
        }
    }
}
