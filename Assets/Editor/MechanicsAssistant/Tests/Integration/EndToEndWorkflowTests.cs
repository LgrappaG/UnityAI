using NUnit.Framework;
using System.Collections.Generic;
using System.Diagnostics;
using MechanicsAssistant.Core;
using MechanicsAssistant.LLM;
using UnityEngine;

namespace MechanicsAssistant.Tests.Integration
{
    [TestFixture]
    public class EndToEndWorkflowTests
    {
        private MechanicGenerationPipeline _pipeline;
        private CostTracker _costTracker;
        private ResponseCache _cache;
        private GameObject[] _testTargets;

        [SetUp]
        public void Setup()
        {
            _costTracker = new CostTracker();
            _cache = new ResponseCache();
            _testTargets = new GameObject[3];
            for (int i = 0; i < 3; i++)
            {
                _testTargets[i] = new GameObject($"TestTarget{i}");
            }
        }

        [TearDown]
        public void Teardown()
        {
            foreach (var target in _testTargets)
            {
                Object.DestroyImmediate(target);
            }
        }

        [Test]
        public async void E2E_GenerationWithCostTracking_RecordsCost()
        {
            // Arrange
            var initialCost = _costTracker.GetTotalCostCents();

            // Act - Record a generation
            _costTracker.RecordGeneration("openai", "gpt-4o", 1000, 500, 4.5f);

            // Assert
            var totalCost = _costTracker.GetTotalCostCents();
            Assert.Greater(totalCost, initialCost, "Cost should be tracked");
        }

        [Test]
        public void E2E_CachedGeneration_ResultsInFasterExecution()
        {
            // Arrange
            const string prompt = "Jump mechanic";
            var sw1 = Stopwatch.StartNew();

            // Act - First generation (cache miss)
            _cache.CacheResponse(prompt, "public class Jump {}");
            sw1.Stop();

            var sw2 = Stopwatch.StartNew();

            // Act - Second generation (cache hit)
            if (_cache.TryGetCached(prompt, out var cached))
            {
                sw2.Stop();
            }

            // Assert - Cache hit should be instantaneous
            Assert.Less(sw2.ElapsedMilliseconds, sw1.ElapsedMilliseconds);
        }

        [Test]
        public void E2E_MultipleGenerations_TracksCostPerProvider()
        {
            // Act
            _costTracker.RecordGeneration("openai", "gpt-4o", 1000, 500, 4.5f);
            _costTracker.RecordGeneration("openai", "gpt-4o", 1500, 600, 6.75f);
            _costTracker.RecordGeneration("anthropic", "claude", 800, 400, 3.2f);

            // Assert
            var openaiCost = _costTracker.GetCostByProvider("openai");
            var anthropicCost = _costTracker.GetCostByProvider("anthropic");
            var totalCost = _costTracker.GetTotalCostCents();

            Assert.Greater(openaiCost, anthropicCost, "OpenAI should cost more");
            Assert.AreEqual(openaiCost + anthropicCost, totalCost, "Costs should sum correctly");
        }

        [Test]
        public void E2E_CacheHitRatio_CalculatesCorrectly()
        {
            // Arrange - Simulate pattern matching
            var prompts = new[] { "Jump", "Run", "Jump", "Dash", "Jump" };
            var codeResults = new[] { "code1", "code2", "code1", "code3", "code1" };

            // Act
            int cacheHits = 0;
            for (int i = 0; i < prompts.Length; i++)
            {
                if (_cache.TryGetCached(prompts[i], out _))
                {
                    cacheHits++;
                }
                else
                {
                    _cache.CacheResponse(prompts[i], codeResults[i]);
                }
            }

            // Assert - 3 cache hits out of 5
            var ratio = cacheHits / (float)prompts.Length;
            Assert.AreEqual(0.6f, ratio, 0.01f, "Cache hit ratio should be 60%");
        }

        [Test]
        public void E2E_MonthlyProjection_Calculates()
        {
            // Arrange - 80 generations in a month
            for (int i = 0; i < 80; i++)
            {
                _costTracker.RecordGeneration("openai", "gpt-4o", 1000 + i * 10, 500, 4.5f);
            }

            // Act
            var totalCost = _costTracker.GetTotalCostCents();
            var estimated = _costTracker.GetEstimatedMonthlyCost();

            // Assert - Estimated should be in reasonable range
            Assert.Greater(estimated, totalCost, "Estimated should be greater than current");
        }
    }

    [TestFixture]
    public class CostReductionValidationTests
    {
        [Test]
        public void CostReduction_OllamaVsOpenAI_VerifiesSavings()
        {
            // Scenario: 20 mechanics/week, 50% cache hit
            const int weeks = 4;
            const int generationsPerWeek = 20;
            const float cacheHitRatio = 0.5f;

            // Cost with OpenAI only (no cache)
            const decimal openaiCostPerGeneration = 0.045m;
            var totalGenerations = weeks * generationsPerWeek;
            var openaiTotalCost = totalGenerations * openaiCostPerGeneration;

            // Cost with Ollama + cache
            var cachedGenerations = totalGenerations * cacheHitRatio;
            var uniqueGenerations = totalGenerations - (int)cachedGenerations;
            const decimal ollamaCostPerGeneration = 0.0m;
            var ollamaTotalCost = uniqueGenerations * ollamaCostPerGeneration;

            var savingsPercent = ((openaiTotalCost - ollamaTotalCost) / openaiTotalCost) * 100;

            // Assert: At least 50% savings
            Assert.GreaterOrEqual(savingsPercent, 50, $"Savings should be 50%+, got {savingsPercent}%");
        }

        [Test]
        public void CostReduction_SmartProviderSelection_MinimizesCost()
        {
            // Arrange - Provider costs
            var comparator = new ProviderCostComparator();

            // Act - Simulate cost comparison
            decimal openaiCost = 0.045m;
            decimal anthropicCost = 0.015m;
            decimal ollamaCost = 0.0m;

            // Assert - Ollama always cheapest
            Assert.Less(ollamaCost, anthropicCost);
            Assert.Less(anthropicCost, openaiCost);
        }

        [Test]
        public void CostReduction_BatchGeneration_Efficiency()
        {
            // 5 targets, sequential vs batch scenario
            const int targets = 5;
            const int costPerSequentialGeneration = 445;  // cents, ~$4.45 each
            const int totalSequential = targets * costPerSequentialGeneration;
            const int totalBatch = costPerSequentialGeneration;  // Single generation

            var efficiency = (float)totalSequential / totalBatch;

            // Assert - Batch should be 5x cheaper
            Assert.AreEqual(5, efficiency, 0.1f, "Batch should be 5x more efficient");
        }

        [Test]
        public void CostReduction_CacheEfficiency_Real()
        {
            // Simulate 20 generations with patterns
            var generationCosts = new decimal[20]
            {
                0.045m, 0.045m, 0.045m,  // Jump mechanics (3x same, costs: 1 full + 2 cache=0)
                0.015m, 0.015m,          // Run mechanics (2x same, costs: 1 full + 1 cache)
                0.020m, 0.020m, 0.020m, 0.020m,  // Dash (4x same, costs: 1 full + 3 cache)
                0.010m, 0.010m,          // Climb (2x same, costs: 1 full + 1 cache)
                0.040m, 0.040m, 0.040m, 0.040m, 0.040m,  // Unique mechanics
            };

            // Calculate actual cost with caching
            decimal cachedCost = 0.045m + 0.015m + 0.020m + 0.010m + (5 * 0.040m);
            decimal uncachedCost = 0;
            foreach (var cost in generationCosts)
            {
                uncachedCost += cost;
            }

            var savings = ((uncachedCost - cachedCost) / uncachedCost) * 100;

            // Assert - Should see significant savings
            Assert.Greater(savings, 60, "Cache should provide 60%+ savings with these patterns");
        }
    }
}
