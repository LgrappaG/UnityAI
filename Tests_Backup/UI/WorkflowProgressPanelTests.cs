using NUnit.Framework;
using System.Threading;
using MechanicsAssistant.UI;
using MechanicsAssistant.Workflows;

namespace MechanicsAssistant.Tests.UI
{
    [TestFixture]
    public class WorkflowProgressPanelTests
    {
        private WorkflowProgressPanel _panel;

        [SetUp]
        public void Setup()
        {
            _panel = new WorkflowProgressPanel();
        }

        [Test]
        public void WorkflowProgressPanel_Creates_WithDefaults()
        {
            Assert.IsNotNull(_panel);
            Assert.AreEqual(0, _panel.CurrentStep);
            Assert.AreEqual("", _panel.StatusMessage);
            Assert.IsFalse(_panel.IsComplete);
        }

        [Test]
        public void WorkflowProgressPanel_UpdatesCurrentStep()
        {
            _panel.SetCurrentStep(2);
            Assert.AreEqual(2, _panel.CurrentStep);
        }

        [Test]
        public void WorkflowProgressPanel_UpdatesStatusMessage()
        {
            _panel.SetStatusMessage("Generating code...");
            Assert.AreEqual("Generating code...", _panel.StatusMessage);
        }

        [Test]
        public void WorkflowProgressPanel_TracksExecutionTime()
        {
            _panel.StartTimer();
            Thread.Sleep(50);
            var elapsed = _panel.GetElapsedTime();

            Assert.Greater(elapsed, 40);  // At least 40ms
        }

        [Test]
        public void WorkflowProgressPanel_TracksPerSkillTime()
        {
            _panel.RecordSkillTime("GenerateSkill", 1500);
            var time = _panel.GetSkillTime("GenerateSkill");

            Assert.AreEqual(1500, time);
        }

        [Test]
        public void WorkflowProgressPanel_UpdatesStepStatus()
        {
            _panel.SetStepStatus(1, "InProgress");
            Assert.AreEqual("InProgress", _panel.GetStepStatus(1));
        }

        [Test]
        public void WorkflowProgressPanel_MarkCompleted()
        {
            _panel.SetComplete(true);
            Assert.IsTrue(_panel.IsComplete);
        }

        [Test]
        public void WorkflowProgressPanel_MarkFailed_WithError()
        {
            _panel.SetFailed("Generate failed: API timeout");
            Assert.IsFalse(_panel.IsComplete);
            Assert.AreEqual("Generate failed: API timeout", _panel.ErrorMessage);
        }
    }
}
