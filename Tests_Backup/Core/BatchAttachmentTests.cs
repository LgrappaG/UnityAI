using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using MechanicsAssistant.Core;

namespace MechanicsAssistant.Tests.Core
{
    [TestFixture]
    public class BatchAttachmentTests
    {
        private List<GameObject> _testTargets;
        private const string TestClassName = "TestMechanic";

        [SetUp]
        public void Setup()
        {
            _testTargets = new List<GameObject>();
            for (int i = 0; i < 5; i++)
            {
                var go = new GameObject($"Target{i}");
                _testTargets.Add(go);
            }
        }

        [TearDown]
        public void Teardown()
        {
            foreach (var target in _testTargets)
            {
                GameObject.DestroyImmediate(target);
            }
        }

        // ===== Single Target (No Optimization) =====

        [Test]
        public async Task AttachToTargetsBatchAsync_SingleTarget_AttachesSuccessfully()
        {
            var targets = new List<GameObject> { _testTargets[0] };
            var resultsList = new List<AttachResult>();

            Func<GameObject, Type, string, AttachResult> attachFunc = (target, type, name) =>
            {
                return new AttachResult
                {
                    Target = target,
                    Success = true,
                    ErrorMessage = null
                };
            };

            var results = await BatchAttachmentOptimizer.AttachToTargetsBatchAsync(
                targets, typeof(MonoBehaviour), TestClassName, attachFunc);

            Assert.AreEqual(1, results.Count);
            Assert.IsTrue(results[0].Success);
            Assert.AreEqual(targets[0], results[0].Target);
        }

        // ===== Multi-Target (Batch Optimization) =====

        [Test]
        public async Task AttachToTargetsBatchAsync_MultipleTargets_AttachesAll()
        {
            var targets = new List<GameObject> { _testTargets[0], _testTargets[1], _testTargets[2] };

            Func<GameObject, Type, string, AttachResult> attachFunc = (target, type, name) =>
            {
                return new AttachResult
                {
                    Target = target,
                    Success = true,
                    ErrorMessage = null
                };
            };

            var results = await BatchAttachmentOptimizer.AttachToTargetsBatchAsync(
                targets, typeof(MonoBehaviour), TestClassName, attachFunc);

            Assert.AreEqual(3, results.Count);
            Assert.That(results, Has.All.Property("Success").EqualTo(true));
        }

        [Test]
        public async Task AttachToTargetsBatchAsync_MultipleTargets_PreserveOriginalOrder()
        {
            var targets = new List<GameObject> { _testTargets[4], _testTargets[1], _testTargets[3] };
            var attachOrder = new List<int>();

            Func<GameObject, Type, string, AttachResult> attachFunc = (target, type, name) =>
            {
                var index = _testTargets.IndexOf(target);
                attachOrder.Add(index);

                return new AttachResult
                {
                    Target = target,
                    Success = true,
                    ErrorMessage = null
                };
            };

            var results = await BatchAttachmentOptimizer.AttachToTargetsBatchAsync(
                targets, typeof(MonoBehaviour), TestClassName, attachFunc);

            // Results should be in original order
            Assert.AreEqual(_testTargets.IndexOf(targets[0]), _testTargets.IndexOf(results[0].Target));
            Assert.AreEqual(_testTargets.IndexOf(targets[1]), _testTargets.IndexOf(results[1].Target));
            Assert.AreEqual(_testTargets.IndexOf(targets[2]), _testTargets.IndexOf(results[2].Target));
        }

        // ===== Error Handling =====

        [Test]
        public async Task AttachToTargetsBatchAsync_WithMixedSuccess_ReturnsPartialResults()
        {
            var targets = new List<GameObject> { _testTargets[0], _testTargets[1], _testTargets[2] };
            var successCount = 0;

            Func<GameObject, Type, string, AttachResult> attachFunc = (target, type, name) =>
            {
                // First one succeeds, others fail
                var success = successCount++ == 0;
                return new AttachResult
                {
                    Target = target,
                    Success = success,
                    ErrorMessage = success ? null : "Simulated error"
                };
            };

            var results = await BatchAttachmentOptimizer.AttachToTargetsBatchAsync(
                targets, typeof(MonoBehaviour), TestClassName, attachFunc);

            Assert.AreEqual(3, results.Count);
            Assert.AreEqual(1, results.Count(r => r.Success));
            Assert.AreEqual(2, results.Count(r => !r.Success));
        }

        [Test]
        public async Task AttachToTargetsBatchAsync_WithAllFailures_ReturnsAllFailed()
        {
            var targets = new List<GameObject> { _testTargets[0], _testTargets[1], _testTargets[2] };

            Func<GameObject, Type, string, AttachResult> attachFunc = (target, type, name) =>
            {
                return new AttachResult
                {
                    Target = target,
                    Success = false,
                    ErrorMessage = "All failed"
                };
            };

            var results = await BatchAttachmentOptimizer.AttachToTargetsBatchAsync(
                targets, typeof(MonoBehaviour), TestClassName, attachFunc);

            Assert.That(results, Has.All.Property("Success").EqualTo(false));
        }

        // ===== Performance Characteristics =====

        [Test]
        public async Task AttachToTargetsBatchAsync_Performance_CompletesFasterWithBatch()
        {
            var targets = new List<GameObject> { _testTargets[0], _testTargets[1], _testTargets[2] };
            var attachmentDelayMs = 100;
            var callTimes = new List<long>();

            Func<GameObject, Type, string, AttachResult> attachFunc = (target, type, name) =>
            {
                System.Threading.Thread.Sleep(attachmentDelayMs);
                return new AttachResult { Target = target, Success = true };
            };

            var sw = Stopwatch.StartNew();
            var results = await BatchAttachmentOptimizer.AttachToTargetsBatchAsync(
                targets, typeof(MonoBehaviour), TestClassName, attachFunc);
            sw.Stop();

            // Batch: should be ~100ms for 3 targets (parallel)
            // Sequential: would be ~300ms
            Assert.Less(sw.ElapsedMilliseconds, 200,
                $"Batch with {targets.Count} targets should be faster; took {sw.ElapsedMilliseconds}ms");
        }

        // ===== Optimization Decision Logic =====

        [Test]
        [TestCase(1, false)]  // Single target: no optimization
        [TestCase(2, true)]   // Two targets: optimize
        [TestCase(3, true)]   // Three targets: optimize
        [TestCase(5, true)]   // Five targets: optimize
        public void ShouldUseBatchOptimization_DecisionsCorrect(int targetCount, bool shouldOptimize)
        {
            var result = BatchAttachmentOptimizer.ShouldUseBatchOptimization(targetCount);

            Assert.AreEqual(shouldOptimize, result);
        }

        // ===== Performance Improvement Estimation =====

        [Test]
        [TestCase(1, 0)]     // Single: 0% improvement
        [TestCase(2, 35)]    // Two: ~35% improvement
        [TestCase(3, 50)]    // Three: ~50% improvement
        [TestCase(4, 60)]    // Four: ~60% improvement
        [TestCase(5, 70)]    // Five: ~70% improvement
        public void EstimatePerformanceImprovement_ReturnsAccurateValues(int targetCount, int expectedMinImprovement)
        {
            var improvement = BatchAttachmentOptimizer.EstimatePerformanceImprovement(targetCount);

            Assert.GreaterOrEqual(improvement, expectedMinImprovement);
        }

        // ===== Concurrency Control =====

        [Test]
        public async Task AttachToTargetsBatchAsync_WithMaxConcurrency_RespectLimit()
        {
            var targets = new List<GameObject> { _testTargets[0], _testTargets[1], _testTargets[2] };
            var concurrentCount = 0;
            var maxConcurrentObserved = 0;
            var lockObj = new object();

            Func<GameObject, Type, string, AttachResult> attachFunc = (target, type, name) =>
            {
                lock (lockObj)
                {
                    concurrentCount++;
                    maxConcurrentObserved = Math.Max(maxConcurrentObserved, concurrentCount);
                }

                System.Threading.Thread.Sleep(10);

                lock (lockObj)
                {
                    concurrentCount--;
                }

                return new AttachResult { Target = target, Success = true };
            };

            var results = await BatchAttachmentOptimizer.AttachToTargetsBatchAsync(
                targets, typeof(MonoBehaviour), TestClassName, attachFunc, maxConcurrency: 2);

            Assert.LessOrEqual(maxConcurrentObserved, 2,
                $"Concurrency should be limited to 2; observed: {maxConcurrentObserved}");
        }

        // ===== Exception Handling =====

        [Test]
        public async Task AttachToTargetsBatchAsync_WithExceptions_ContinuesAndReturnsErrors()
        {
            var targets = new List<GameObject> { _testTargets[0], _testTargets[1], _testTargets[2] };

            Func<GameObject, Type, string, AttachResult> attachFunc = (target, type, name) =>
            {
                // Every other target throws
                if (_testTargets.IndexOf(target) % 2 == 0)
                    throw new Exception("Simulated error");

                return new AttachResult { Target = target, Success = true };
            };

            var results = await BatchAttachmentOptimizer.AttachToTargetsBatchAsync(
                targets, typeof(MonoBehaviour), TestClassName, attachFunc);

            Assert.AreEqual(3, results.Count);
            // Should have mix of successes and failures
            Assert.That(results, Has.Some.Property("Success").EqualTo(false));
        }

        // ===== Empty Input =====

        [Test]
        public async Task AttachToTargetsBatchAsync_EmptyList_ReturnsEmptyResults()
        {
            var targets = new List<GameObject>();

            Func<GameObject, Type, string, AttachResult> attachFunc = (target, type, name) =>
            {
                return new AttachResult { Target = target, Success = true };
            };

            var results = await BatchAttachmentOptimizer.AttachToTargetsBatchAsync(
                targets, typeof(MonoBehaviour), TestClassName, attachFunc);

            Assert.AreEqual(0, results.Count);
        }
    }
}
