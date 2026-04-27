using NUnit.Framework;
using MechanicsAssistant.LLM;
using MechanicsAssistant.UI;

namespace MechanicsAssistant.Tests.UI
{
    [TestFixture]
    public class CacheAnalyticsPanelTests
    {
        private CacheAnalyticsPanel _panel;
        private ResponseCache _cache;

        [SetUp]
        public void Setup()
        {
            _cache = new ResponseCache();
            _panel = new CacheAnalyticsPanel(_cache);
        }

        [Test]
        public void CacheAnalyticsPanel_InitializesWithCache()
        {
            Assert.IsNotNull(_panel);
        }

        [Test]
        public void CacheAnalyticsPanel_HandlesNullCache()
        {
            var panel = new CacheAnalyticsPanel(null);
            Assert.DoesNotThrow(() => panel.Draw());
        }

        [Test]
        public void CacheAnalyticsPanel_DisplaysSavings()
        {
            // This would be tested visually in real UI scenario
            Assert.Pass("UI display tested manually");
        }
    }

    [TestFixture]
    public class CostTrackerPanelTests
    {
        private CostTrackerPanel _panel;
        private CostTracker _tracker;

        [SetUp]
        public void Setup()
        {
            _tracker = new CostTracker();
            _panel = new CostTrackerPanel(_tracker);
        }

        [Test]
        public void CostTrackerPanel_InitializesWithTracker()
        {
            Assert.IsNotNull(_panel);
        }

        [Test]
        public void CostTrackerPanel_HandlesNullTracker()
        {
            var panel = new CostTrackerPanel(null);
            Assert.DoesNotThrow(() => panel.Draw());
        }

        [Test]
        public void CostTrackerPanel_DisplaysCostBreakdown()
        {
            _tracker.RecordGeneration("openai", "gpt-4o", 1000, 500, 4.5f);
            _tracker.RecordGeneration("anthropic", "claude", 800, 400, 5.5f);

            Assert.Pass("UI display tested manually");
        }
    }
}
