using NUnit.Framework;
using System.Collections.Generic;
using MechanicsAssistant.UI;
using MechanicsAssistant.Workflows;

namespace MechanicsAssistant.Tests.UI
{
    [TestFixture]
    public class MetricsDisplayTests
    {
        private MetricsDisplayPanel _panel;

        [SetUp]
        public void Setup()
        {
            _panel = new MetricsDisplayPanel();
        }

        [Test]
        public void MetricsDisplayPanel_Creates_WithEmpty()
        {
            Assert.IsNotNull(_panel);
            Assert.AreEqual(0, _panel.GetTotalCostCents());
            Assert.AreEqual(0, _panel.GetTotalExecutionTimeMs());
        }

        [Test]
        public void MetricsDisplayPanel_StoresPerSkillMetrics()
        {
            var metrics = new Dictionary<string, object> { { "time_ms", 1000 }, { "cost_cents", 10 } };
            _panel.SetSkillMetrics("GenerateSkill", metrics);

            var stored = _panel.GetSkillMetrics("GenerateSkill");
            Assert.AreEqual(metrics, stored);
        }

        [Test]
        public void MetricsDisplayPanel_CalculatesTotalCost()
        {
            _panel.AddCost("GenerateSkill", 25);
            _panel.AddCost("ValidateSkill", 5);

            Assert.AreEqual(30, _panel.GetTotalCostCents());
        }

        [Test]
        public void MetricsDisplayPanel_TracksCostPerSkill()
        {
            _panel.AddCost("GenerateSkill", 20);
            Assert.AreEqual(20, _panel.GetCostForSkill("GenerateSkill"));
        }

        [Test]
        public void MetricsDisplayPanel_UpdatesTotalTime()
        {
            _panel.SetTotalExecutionTimeMs(5432);
            Assert.AreEqual(5432, _panel.GetTotalExecutionTimeMs());
        }

        [Test]
        public void MetricsDisplayPanel_RecordsProviderUsage()
        {
            _panel.RecordProviderUsage("openai", 3);
            _panel.RecordProviderUsage("anthropic", 1);

            Assert.AreEqual(3, _panel.GetProviderUsageCount("openai"));
            Assert.AreEqual(1, _panel.GetProviderUsageCount("anthropic"));
        }
    }
}
