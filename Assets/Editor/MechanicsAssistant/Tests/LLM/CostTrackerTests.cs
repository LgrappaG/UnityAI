using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using MechanicsAssistant.LLM;

namespace MechanicsAssistant.Tests.LLM
{
    [TestFixture]
    public class CostTrackerTests
    {
        private CostTracker _tracker;

        [SetUp]
        public void Setup()
        {
            _tracker = new CostTracker();
        }

        [Test]
        public void CostTracker_InitalizesEmpty()
        {
            Assert.AreEqual(0, _tracker.GetTotalCostCents());
            Assert.AreEqual(0, _tracker.GetCallCount("openai"));
        }

        [Test]
        public void CostTracker_RecordsGeneration()
        {
            _tracker.RecordGeneration("openai", "gpt-4o", 1000, 500, 4.5f, false);

            Assert.AreEqual(4, (int)_tracker.GetTotalCostCents());
            Assert.AreEqual(1, _tracker.GetCallCount("openai"));
        }

        [Test]
        public void CostTracker_AggregatesByCostProvider()
        {
            _tracker.RecordGeneration("openai", "gpt-4o", 1000, 500, 4.5f, false);
            _tracker.RecordGeneration("openai", "gpt-3.5", 500, 200, 1.0f, false);
            _tracker.RecordGeneration("anthropic", "claude", 800, 400, 5.5f, false);

            Assert.Greater(_tracker.GetCostByProvider("openai"), 0);
            Assert.Greater(_tracker.GetCostByProvider("anthropic"), 0);
            Assert.AreEqual(1, _tracker.GetCallCount("anthropic"));
        }

        [Test]
        public void CostTracker_CacheHitsCost_Zero()
        {
            _tracker.RecordGeneration("openai", "gpt-4o", 1000, 500, 4.5f, false);
            _tracker.RecordGeneration("openai", "gpt-4o", 1000, 500, 4.5f, true);  // Cache hit

            var total = _tracker.GetTotalCostCents();
            Assert.AreEqual(4, (int)total, "Only first call should be charged");
        }

        [Test]
        public void CostTracker_CalculatesCacheHitRatio()
        {
            _tracker.RecordGeneration("openai", "gpt-4o", 100, 50, 1.0f, false);
            _tracker.RecordGeneration("openai", "gpt-4o", 100, 50, 1.0f, true);
            _tracker.RecordGeneration("openai", "gpt-4o", 100, 50, 1.0f, true);

            var ratio = _tracker.GetCacheHitRatio();
            Assert.AreEqual(0.666f, ratio, 0.01f, "2 out of 3 were cache hits");
        }

        [Test]
        public void CostTracker_ProjectsMonthly()
        {
            _tracker.RecordGeneration("openai", "gpt-4o", 1000, 500, 10.0f, false);

            var monthly = _tracker.GetEstimatedMonthlyCost();
            Assert.Greater(monthly, 0);
        }

        [Test]
        public void CostTracker_TracksCostHistory()
        {
            for (int i = 0; i < 5; i++)
            {
                _tracker.RecordGeneration("openai", "gpt-4o", 100, 50, 1.0f, false);
            }

            var history = _tracker.GetCostHistory(10);
            Assert.AreEqual(5, history.Count);
        }

        [Test]
        public void CostTracker_TracksTimestamps()
        {
            _tracker.RecordGeneration("openai", "gpt-4o", 100, 50, 1.0f, false);
            var history = _tracker.GetCostHistory();

            Assert.IsNotNull(history[0].Timestamp);
            Assert.Greater((DateTime.UtcNow - history[0].Timestamp).TotalSeconds, 0);
        }

        [Test]
        public void CostTracker_MultipleProvidersTracked()
        {
            _tracker.RecordGeneration("openai", "gpt-4o", 100, 50, 1.5f, false);
            _tracker.RecordGeneration("anthropic", "claude", 150, 75, 3.0f, false);
            _tracker.RecordGeneration("ollama", "mistral", 100, 50, 0f, false);

            Assert.AreEqual(1, _tracker.GetCallCount("openai"));
            Assert.AreEqual(1, _tracker.GetCallCount("anthropic"));
            Assert.AreEqual(1, _tracker.GetCallCount("ollama"));

            var total = _tracker.GetTotalCostCents();
            Assert.AreEqual(450, (int)total);
        }

        [Test]
        public void CostTracker_CanReset()
        {
            _tracker.RecordGeneration("openai", "gpt-4o", 100, 50, 1.0f, false);
            Assert.Greater(_tracker.GetTotalCostCents(), 0);

            _tracker.Reset();
            Assert.AreEqual(0, _tracker.GetTotalCostCents());
        }

        [Test]
        public void CostTracker_OllamaGenerationsAreFree()
        {
            _tracker.RecordGeneration("ollama", "mistral", 1000, 500, 0, false);
            _tracker.RecordGeneration("openai", "gpt-4o", 1000, 500, 4.5f, false);

            var ollamaCost = _tracker.GetCostByProvider("ollama");
            var openaiCost = _tracker.GetCostByProvider("openai");

            Assert.AreEqual(0, ollamaCost);
            Assert.Greater(openaiCost, 0);
        }

        [Test]
        public void CostTracker_HistoryLimited()
        {
            for (int i = 0; i < 200; i++)
            {
                _tracker.RecordGeneration("openai", "gpt-4o", 100, 50, 1.0f, false);
            }

            var history = _tracker.GetCostHistory(50);
            Assert.AreEqual(50, history.Count);
        }
    }
}
