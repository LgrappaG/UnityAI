using NUnit.Framework;
using System;
using System.Threading.Tasks;
using UnityEngine;
using MechanicsAssistant.Core;

namespace MechanicsAssistant.Tests.Core
{
    [TestFixture]
    public class ResponseCacheTests
    {
        private ResponseCache _cache;
        private const string TestPrompt = "Create a jump mechanic with spacebar control";
        private const string TestCode = "public class JumpMechanic : MonoBehaviour { void Start() {} }";
        private const string TestClassName = "JumpMechanic";

        [SetUp]
        public void Setup()
        {
            _cache = new ResponseCache(ttlHours: 24);
        }

        [TearDown]
        public void Teardown()
        {
            _cache?.Clear();
        }

        // ===== Basic Cache Operations =====

        [Test]
        public void TryGetCached_OnEmptyCache_ReturnsFalse()
        {
            var result = _cache.TryGetCached(TestPrompt, out var code, out var className);

            Assert.IsFalse(result);
            Assert.IsNull(code);
            Assert.IsNull(className);
        }

        [Test]
        public void CacheResponse_StoresCode_AndTryGetCachedReturnsTrue()
        {
            _cache.CacheResponse(TestPrompt, TestCode, TestClassName);

            var result = _cache.TryGetCached(TestPrompt, out var code, out var className);

            Assert.IsTrue(result);
            Assert.AreEqual(TestCode, code);
            Assert.AreEqual(TestClassName, className);
        }

        [Test]
        public void CacheResponse_WithIdenticalPrompt_ReturnsSameCode()
        {
            var prompt = "Jump mechanic";
            var code = "public class Jump : MonoBehaviour {}";

            _cache.CacheResponse(prompt, code, "Jump");
            _cache.CacheResponse(prompt, code, "Jump");

            var result = _cache.TryGetCached(prompt, out var cachedCode, out _);

            Assert.IsTrue(result);
            Assert.AreEqual(code, cachedCode);
        }

        // ===== Differentiation Tests =====

        [Test]
        public void TryGetCached_WithDifferentPrompt_ReturnsFalse()
        {
            var prompt1 = "Dash mechanic";
            var prompt2 = "Dash ability";

            _cache.CacheResponse(prompt1, TestCode, TestClassName);

            var result = _cache.TryGetCached(prompt2, out var code, out _);

            Assert.IsFalse(result);
            Assert.IsNull(code);
        }

        [Test]
        public void CacheResponse_WithVariantPrompt_CreatesSepaateCacheEntry()
        {
            var prompt1 = "Jump mechanic";
            var prompt2 = "Jump mechanic with higher force";
            var code1 = "class Jump1 {}";
            var code2 = "class Jump2 {}";

            _cache.CacheResponse(prompt1, code1, "Jump1");
            _cache.CacheResponse(prompt2, code2, "Jump2");

            var result1 = _cache.TryGetCached(prompt1, out var cached1, out _);
            var result2 = _cache.TryGetCached(prompt2, out var cached2, out _);

            Assert.IsTrue(result1);
            Assert.IsTrue(result2);
            Assert.AreEqual(code1, cached1);
            Assert.AreEqual(code2, cached2);
        }

        // ===== TTL & Expiration Tests =====

        [Test]
        public void TryGetCached_AfterExpiry_ReturnsFalse()
        {
            var cache = new ResponseCache(ttlHours: 0);  // Expire immediately
            cache.CacheResponse(TestPrompt, TestCode, TestClassName);

            // Wait a tick to ensure time has passed
            System.Threading.Thread.Sleep(10);

            var result = cache.TryGetCached(TestPrompt, out var code, out _);

            Assert.IsFalse(result);
            Assert.IsNull(code);
        }

        [Test]
        public void CacheResponse_WithLongTTL_RemainsCachedAfterShortTime()
        {
            var cache = new ResponseCache(ttlHours: 24);
            cache.CacheResponse(TestPrompt, TestCode, TestClassName);

            System.Threading.Thread.Sleep(50);

            var result = cache.TryGetCached(TestPrompt, out var code, out _);

            Assert.IsTrue(result);
            Assert.AreEqual(TestCode, code);
        }

        // ===== Hit/Miss Ratio Tests =====

        [Test]
        public void GetHitRatio_OnInitial_ReturnsZero()
        {
            var ratio = _cache.GetHitRatio();
            Assert.AreEqual(0.0, ratio);
        }

        [Test]
        public void GetHitRatio_AfterHit_ReturnsPositiveValue()
        {
            _cache.CacheResponse(TestPrompt, TestCode, TestClassName);
            _cache.TryGetCached(TestPrompt, out _, out _);  // Hit

            var ratio = _cache.GetHitRatio();

            Assert.Greater(ratio, 0.0);
            Assert.AreEqual(1.0, ratio);  // 1 hit, 0 misses = 100%
        }

        [Test]
        public void GetHitRatio_AfterMixedAccess_CalculatesCorrectly()
        {
            _cache.CacheResponse(TestPrompt, TestCode, TestClassName);

            // 2 hits
            _cache.TryGetCached(TestPrompt, out _, out _);
            _cache.TryGetCached(TestPrompt, out _, out _);

            // 1 miss
            _cache.TryGetCached("Different prompt", out _, out _);

            var ratio = _cache.GetHitRatio();

            Assert.AreEqual(2.0 / 3.0, ratio, 0.01);  // 2 hits / 3 total
        }

        // ===== Edge Cases =====

        [Test]
        public void CacheResponse_WithNullPrompt_DoesNotThrow()
        {
            Assert.DoesNotThrow(() =>
            {
                _cache.CacheResponse(null, TestCode, TestClassName);
            });
        }

        [Test]
        public void CacheResponse_WithNullCode_DoesNotThrow()
        {
            Assert.DoesNotThrow(() =>
            {
                _cache.CacheResponse(TestPrompt, null, TestClassName);
            });
        }

        [Test]
        public void TryGetCached_WithEmptyPrompt_ReturnsFalse()
        {
            var result = _cache.TryGetCached("", out var code, out _);

            Assert.IsFalse(result);
            Assert.IsNull(code);
        }

        // ===== Clear & Management =====

        [Test]
        public void Clear_RemovesAllCachedEntries()
        {
            _cache.CacheResponse(TestPrompt, TestCode, TestClassName);
            _cache.Clear();

            var result = _cache.TryGetCached(TestPrompt, out var code, out _);

            Assert.IsFalse(result);
            Assert.IsNull(code);
        }

        [Test]
        public void Clear_ResetsHitMissCounters()
        {
            _cache.CacheResponse(TestPrompt, TestCode, TestClassName);
            _cache.TryGetCached(TestPrompt, out _, out _);  // Hit
            _cache.TryGetCached("miss", out _, out _);       // Miss

            _cache.Clear();

            var ratio = _cache.GetHitRatio();
            Assert.AreEqual(0.0, ratio);
        }

        [Test]
        public void CleanupExpired_RemovesOnlyExpiredEntries()
        {
            var cache = new ResponseCache(ttlHours: 0);  // Short TTL
            cache.CacheResponse("prompt1", TestCode, TestClassName);

            System.Threading.Thread.Sleep(10);

            cache.CacheResponse("prompt2", TestCode, TestClassName);  // This one won't be expired yet

            var cleaned = cache.CleanupExpired();

            Assert.Greater(cleaned, 0);
            var result = cache.TryGetCached("prompt2", out _, out _);
            Assert.IsTrue(result);  // prompt2 should still be there
        }

        // ===== Performance & Statistics =====

        [Test]
        public void GetApproximateMemoryMB_WithMultipleEntries_ReturnsPositiveValue()
        {
            for (int i = 0; i < 5; i++)
            {
                _cache.CacheResponse($"prompt{i}", TestCode, $"Class{i}");
            }

            var memory = _cache.GetApproximateMemoryMB();

            Assert.Greater(memory, 0.0);
        }

        [Test]
        public void GetStatistics_ReturnsAllMetrics()
        {
            _cache.CacheResponse(TestPrompt, TestCode, TestClassName);
            var stats = _cache.GetStatistics();

            Assert.IsNotNull(stats);
            Assert.Contains("EntryCount", stats.Keys);
            Assert.Contains("Hits", stats.Keys);
            Assert.Contains("Misses", stats.Keys);
            Assert.Contains("HitRatio", stats.Keys);
            Assert.Contains("ApproximateMemoryMB", stats.Keys);
            Assert.Contains("TTLSeconds", stats.Keys);
        }

        [Test]
        public void CacheResponse_Performance_LookupUnder1MillisecondOnSmallCache()
        {
            _cache.CacheResponse(TestPrompt, TestCode, TestClassName);

            var sw = System.Diagnostics.Stopwatch.StartNew();
            _cache.TryGetCached(TestPrompt, out _, out _);
            sw.Stop();

            Assert.Less(sw.ElapsedMilliseconds, 1, "Cache lookup should be <1ms");
        }

        [Test]
        public void CacheResponse_WithLargeCode_StoresAndRetrievesCorrectly()
        {
            var largeCode = new string('a', 50000);  // 50KB of code

            _cache.CacheResponse(TestPrompt, largeCode, "LargeClass");

            var result = _cache.TryGetCached(TestPrompt, out var retrieved, out _);

            Assert.IsTrue(result);
            Assert.AreEqual(largeCode.Length, retrieved.Length);
        }
    }
}
