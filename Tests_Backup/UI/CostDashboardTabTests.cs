using NUnit.Framework;
using MechanicsAssistant.LLM;
using MechanicsAssistant.Core;
using MechanicsAssistant.UI;

namespace MechanicsAssistant.Tests.UI
{
    [TestFixture]
    public class CostDashboardTabTests
    {
        private CostDashboardTab _tab;
        private CostTracker _tracker;
        private ResponseCache _cache;

        [SetUp]
        public void Setup()
        {
            _tracker = new CostTracker();
            _cache = new ResponseCache();
            _tab = new CostDashboardTab(_tracker, _cache);
        }

        [Test]
        public void CostDashboardTab_InitializesWithServices()
        {
            Assert.IsNotNull(_tab);
            Assert.IsNotNull(_tab.GetTracker());
            Assert.IsNotNull(_tab.GetCache());
        }

        [Test]
        public void CostDashboardTab_DrawsWithoutErrors()
        {
            Assert.DoesNotThrow(() => _tab.Draw());
        }

        [Test]
        public void CostDashboardTab_DisplaysCostTrackerPanel()
        {
            _tracker.RecordGeneration("openai", "gpt-4o", 1000, 500, 4.5f);
            Assert.DoesNotThrow(() => _tab.Draw());
        }

        [Test]
        public void CostDashboardTab_DisplaysCacheAnalyticsPanel()
        {
            _cache.CacheResponse("test prompt", "cached code");
            Assert.DoesNotThrow(() => _tab.Draw());
        }

        [Test]
        public void CostDashboardTab_HandleNullServices()
        {
            var tabWithNulls = new CostDashboardTab(null, null);
            Assert.DoesNotThrow(() => tabWithNulls.Draw());
        }
    }
}
