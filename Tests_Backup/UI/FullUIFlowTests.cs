using NUnit.Framework;
using System.Collections.Generic;
using System.Threading.Tasks;
using MechanicsAssistant.UI;
using MechanicsAssistant.Workflows;

namespace MechanicsAssistant.Tests.UI
{
    [TestFixture]
    public class FullUIFlowTests
    {
        private WorkflowIntegrationPanel _panel;

        [SetUp]
        public void Setup()
        {
            _panel = new WorkflowIntegrationPanel();
        }

        [Test]
        public void FullFlow_DefaultConstraints_DisplaysResults()
        {
            // User starts with default constraints
            Assert.AreEqual(1000, _panel.ConstraintsPanel.MaxCostCents);

            // Update metrics as if workflow completed
            _panel.MetricsPanel.AddCost("GenerateSkill", 50);
            _panel.MetricsPanel.AddCost("ValidateSkill", 10);
            _panel.MetricsPanel.SetTotalExecutionTimeMs(2500);

            // Verify results displayed
            Assert.AreEqual(60, _panel.MetricsPanel.GetTotalCostCents());
            Assert.Less(_panel.MetricsPanel.GetTotalCostCents(), _panel.ConstraintsPanel.MaxCostCents);
        }

        [Test]
        public void FullFlow_CostConstraint_EnforcedOnResults()
        {
            // User sets cost budget
            _panel.ConstraintsPanel.SetMaxCostCents(100);

            // Workflow adds costs
            _panel.MetricsPanel.AddCost("GenerateSkill", 60);
            _panel.MetricsPanel.AddCost("ValidateSkill", 30);

            // Verify total cost within budget
            var totalCost = _panel.MetricsPanel.GetTotalCostCents();
            Assert.AreEqual(90, totalCost);
            Assert.LessOrEqual(totalCost, _panel.ConstraintsPanel.MaxCostCents);
        }

        [Test]
        public void FullFlow_ProviderSelection_RecordsUsage()
        {
            // User selects provider
            _panel.ConstraintsPanel.SetPreferredProvider("anthropic");

            // Workflow records provider usage
            _panel.MetricsPanel.RecordProviderUsage("anthropic", 5);

            // Verify provider tracking
            Assert.AreEqual(5, _panel.MetricsPanel.GetProviderUsageCount("anthropic"));
            Assert.AreEqual("anthropic", _panel.ConstraintsPanel.PreferredProvider);
        }

        [Test]
        public void FullFlow_StepSkipping_AffectsExecution()
        {
            // User disables optimize step
            _panel.StepPanel.SetStepEnabled("OptimizeSkill", false);

            // Get execution order
            var order = _panel.StepPanel.GetExecutionOrder();

            // Verify optimize skipped
            Assert.That(order, Has.No.Member("OptimizeSkill"));
            Assert.AreEqual(3, order.Count);
        }

        [Test]
        public void FullFlow_ErrorHandling_DisplaysMessage()
        {
            // Progress panel shows error during execution
            _panel.ProgressPanel.SetFailed("Generate failed: token limit exceeded");

            // User sees error immediately
            Assert.IsFalse(_panel.ProgressPanel.IsComplete);
            Assert.That(_panel.ProgressPanel.ErrorMessage, Does.Contain("token limit"));
        }

        [Test]
        public void FullFlow_ProgressUpdates_InRealTime()
        {
            // Workflow updates progress through stages
            _panel.ProgressPanel.StartTimer();
            _panel.ProgressPanel.SetStatusMessage("Initializing...");
            _panel.ProgressPanel.SetCurrentStep(1);

            Assert.AreEqual(1, _panel.ProgressPanel.CurrentStep);
            Assert.AreEqual("Initializing...", _panel.ProgressPanel.StatusMessage);

            // Progress continues
            _panel.ProgressPanel.SetCurrentStep(2);
            _panel.ProgressPanel.SetStatusMessage("Generating code...");
            _panel.ProgressPanel.RecordSkillTime("GenerateSkill", 1500);

            Assert.AreEqual(2, _panel.ProgressPanel.CurrentStep);
            Assert.AreEqual(1500, _panel.ProgressPanel.GetSkillTime("GenerateSkill"));
        }

        [Test]
        public void FullFlow_MetricsDisplay_ShowsCostAndTiming()
        {
            // Simulate workflow execution with detailed metrics
            _panel.MetricsPanel.SetSkillMetrics("GenerateSkill",
                new Dictionary<string, object> { { "tokens", 450 }, { "cost", 0.015 } });
            _panel.MetricsPanel.AddCost("GenerateSkill", 25);
            _panel.MetricsPanel.AddCost("ValidateSkill", 5);
            _panel.MetricsPanel.SetTotalExecutionTimeMs(1800);
            _panel.MetricsPanel.RecordProviderUsage("openai", 1);

            // Verify all metrics accessible
            var metrics = _panel.MetricsPanel.GetSkillMetrics("GenerateSkill");
            Assert.AreEqual(450, (int)metrics["tokens"]);
            Assert.AreEqual(30, _panel.MetricsPanel.GetTotalCostCents());
            Assert.AreEqual(1800, _panel.MetricsPanel.GetTotalExecutionTimeMs());
        }

        [Test]
        public void FullFlow_SequentialWorkflows_UIResetsCorrectly()
        {
            // First workflow
            _panel.ConstraintsPanel.SetMaxCostCents(100);
            _panel.MetricsPanel.AddCost("GenerateSkill", 50);
            _panel.ProgressPanel.SetComplete(true);

            // User resets for next workflow
            _panel.ResetUI();

            // Verify clean state for next workflow
            Assert.AreEqual(1000, _panel.ConstraintsPanel.MaxCostCents);
            Assert.AreEqual(0, _panel.MetricsPanel.GetTotalCostCents());
            Assert.IsFalse(_panel.ProgressPanel.IsComplete);
            Assert.IsFalse(_panel.IsExecuting);
        }
    }
}
