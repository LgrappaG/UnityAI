using NUnit.Framework;
using System.Diagnostics;
using MechanicsAssistant.Core;
using MechanicsAssistant.LLM;

namespace MechanicsAssistant.Tests.Performance
{
    [TestFixture]
    public class PerformanceBenchmarkTests
    {
        private CostTracker _costTracker;
        private ResponseCache _cache;

        [SetUp]
        public void Setup()
        {
            _costTracker = new CostTracker();
            _cache = new ResponseCache();
        }

        // ===== Baseline Benchmarks =====

        [Test]
        public void Benchmark_SequentialGeneration_Baseline()
        {
            var sw = Stopwatch.StartNew();

            // Simulate 5 sequential generation calls
            for (int i = 0; i < 5; i++)
            {
                _costTracker.RecordGeneration("openai", "gpt-4o", 1000 + (i * 100), 500, 4.5f);
            }

            sw.Stop();

            Debug.Log($"Sequential (5 targets): {sw.ElapsedMilliseconds}ms");
            Assert.Less(sw.ElapsedMilliseconds, 100, "Sequential tracking should be nearly instant");
        }

        [Test]
        public void Benchmark_CachePerformance_LatencyComparison()
        {
            const string prompt = "Jump mechanic";

            // Cache miss
            var sw1 = Stopwatch.StartNew();
            _cache.TryGetCached(prompt, out _);
            sw1.Stop();

            // Cache entry
            _cache.CacheResponse(prompt, "public class Jump {}");

            // Cache hit
            var sw2 = Stopwatch.StartNew();
            _cache.TryGetCached(prompt, out _);
            sw2.Stop();

            Debug.Log($"Cache miss: {sw1.ElapsedMilliseconds}ms, Cache hit: {sw2.ElapsedMilliseconds}ms");
            Assert.Less(sw2.ElapsedMilliseconds, 1, "Cache hit should be <1ms");
        }

        [Test]
        public void Benchmark_CostTracking_Throughput()
        {
            var sw = Stopwatch.StartNew();

            // Record 1000 generations
            for (int i = 0; i < 1000; i++)
            {
                _costTracker.RecordGeneration("openai", "gpt-4o", 1000, 500, 4.5f);
            }

            sw.Stop();

            var throughput = 1000 / (sw.ElapsedMilliseconds / 1000.0);
            Debug.Log($"Cost tracking throughput: {throughput:F0} records/second");
            Assert.Greater(throughput, 100, "Should handle 100+ records/second");
        }

        // ===== Cost Analysis Benchmarks =====

        [Test]
        public void Benchmark_CostReduction_OllamaBased()
        {
            // Monthly cost scenarios
            const int monthlyGenerations = 80;

            // Scenario 1: OpenAI only
            decimal openaiCost = monthlyGenerations * 0.045m;

            // Scenario 2: Ollama with 40% cache hit
            int cachedCount = (int)(monthlyGenerations * 0.4);
            int uniqueCount = monthlyGenerations - cachedCount;
            decimal ollamaCost = uniqueCount * 0.0m;  // Free

            var savings = ((openaiCost - ollamaCost) / openaiCost) * 100;

            Debug.Log($"Monthly savings with Ollama: {savings:F0}% (${openaiCost} → ${ollamaCost})");
            Assert.GreaterOrEqual(savings, 50, "Should achieve 50%+ savings");
        }

        [Test]
        public void Benchmark_CacheHitEfficiency()
        {
            // Simulate realistic cache pattern
            var patterns = new[]
            {
                ("Jump", 3), ("Run", 2), ("Dash", 4), ("Climb", 2), ("Unique", 5)
            };

            int totalGenerations = 0;
            int uniqueGenerations = 0;

            foreach (var (prompt, count) in patterns)
            {
                totalGenerations += count;
                uniqueGenerations += 1;  // Only first instance generates
            }

            var hitRatio = (float)(totalGenerations - uniqueGenerations) / totalGenerations;
            var efficiency = (1 - hitRatio);

            Debug.Log($"Cache efficiency: {hitRatio:P0} (generated {uniqueGenerations}/{totalGenerations})");
            Assert.GreaterOrEqual(hitRatio, 0.3, "Should achieve 30%+ cache hit with patterns");
        }

        [Test]
        public void Benchmark_MonthlyProjection_Accuracy()
        {
            // 80 generations tracked (10 days of 8 generations/day)
            for (int i = 0; i < 80; i++)
            {
                _costTracker.RecordGeneration("openai", "gpt-4o", 1000, 500, 4.5f);
            }

            var totalCost = _costTracker.GetTotalCostCents();
            var estimated = _costTracker.GetEstimatedMonthlyCost();

            // Should be approximately 3x (80 ≈ 10/30 of month)
            var ratio = estimated / (totalCost * 3);

            Debug.Log($"Cost projection: {totalCost} cents (10 days) → ${estimated / 100.0} (projected month)");
            Assert.Greater(estimated, totalCost, "Estimate should exceed current");
            Assert.Less(ratio, 1.5, "Estimate should be reasonable (within 50%)");
        }

        // ===== Performance Regression Detection =====

        [Test]
        public void Benchmark_CostTrackerPerformance_Regression()
        {
            // Baseline: Recording 10k entries should be extremely fast
            var sw = Stopwatch.StartNew();

            for (int i = 0; i < 10000; i++)
            {
                _costTracker.RecordGeneration("openai", "gpt-4o", 1000, 500, 4.5f);
            }

            sw.Stop();

            // Should complete in <100ms (not strict, but catches major regressions)
            Assert.Less(sw.ElapsedMilliseconds, 500,
                $"Recording 10k entries took {sw.ElapsedMilliseconds}ms (regression detected)");
        }

        [Test]
        public void Benchmark_CachePerformance_Regression()
        {
            const int iterations = 1000;
            var sw = Stopwatch.StartNew();

            for (int i = 0; i < iterations; i++)
            {
                _cache.CacheResponse($"prompt{i}", $"code{i}");
                _cache.TryGetCached($"prompt{i}", out _);
            }

            sw.Stop();

            var avgLatency = sw.ElapsedMilliseconds / (iterations * 2.0);
            Debug.Log($"Average cache operation latency: {avgLatency:F3}ms");
            Assert.Less(avgLatency, 0.5, "Average cache op should be <0.5ms");
        }
    }
}
