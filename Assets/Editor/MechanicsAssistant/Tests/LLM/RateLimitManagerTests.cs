using NUnit.Framework;
using System;
using System.Threading.Tasks;
using UnityEngine;
using MechanicsAssistant.LLM;

namespace MechanicsAssistant.Tests.LLM
{
    [TestFixture]
    public class RateLimitManagerTests
    {
        private RateLimitManager _manager;
        private const string TestCode = "public class Test : MonoBehaviour {}";

        [SetUp]
        public void Setup()
        {
            _manager = new RateLimitManager();
        }

        // ===== Basic Functionality =====

        [Test]
        public async Task ExecuteWithRateLimitHandling_NoLimit_ExecutesImmediately()
        {
            var executions = 0;
            Func<Task<string>> func = async () =>
            {
                executions++;
                return await Task.FromResult(TestCode);
            };

            var result = await _manager.ExecuteWithRateLimitHandling(func);

            Assert.AreEqual(TestCode, result);
            Assert.AreEqual(1, executions);
        }

        [Test]
        public void ExecuteWithRateLimitHandling_RateLimitError_PropagatesException()
        {
            var exception = new System.Net.Http.HttpRequestException("429 Too Many Requests")
            {
                HResult = (int)System.Net.HttpStatusCode.TooManyRequests
            };
            Func<Task<string>> func = async () =>
            {
                throw exception;
            };

            Assert.ThrowsAsync<System.Net.Http.HttpRequestException>(async () =>
                await _manager.ExecuteWithRateLimitHandling(func));
        }

        // ===== Retry-After Header Parsing =====

        [Test]
        public void ParseRetryAfterHeader_WithSeconds_ParsesCorrectly()
        {
            var exception = new System.Net.Http.HttpRequestException("60");

            var result = _manager.ParseRetryAfterHeader(exception);

            Assert.AreEqual(60, result);
        }

        [Test]
        public void ParseRetryAfterHeader_WithSmallValue_AppliesMinimum()
        {
            var exception = new System.Net.Http.HttpRequestException("0");

            var result = _manager.ParseRetryAfterHeader(exception);

            Assert.GreaterOrEqual(result, 1);
        }

        [Test]
        public void ParseRetryAfterHeader_WithLargeValue_AppliesCap()
        {
            var exception = new System.Net.Http.HttpRequestException("9999");

            var result = _manager.ParseRetryAfterHeader(exception);

            Assert.LessOrEqual(result, 300);  // 5 minute cap
        }

        [Test]
        public void ParseRetryAfterHeader_NoHeader_FallsBackToExponentialBackoff()
        {
            var exception = new System.Net.Http.HttpRequestException("");

            var result = _manager.ParseRetryAfterHeader(exception);

            Assert.Greater(result, 0);
            Assert.LessOrEqual(result, 300);
        }

        // ===== Queue Management =====

        [Test]
        public void GetQueueSize_Empty_ReturnsZero()
        {
            var size = _manager.GetQueueSize();

            Assert.AreEqual(0, size);
        }

        [Test]
        public async Task QueueRequest_Queues_IncreasesQueueSize()
        {
            Func<Task<string>> func = async () => await Task.FromResult(TestCode);

            _manager.QueueRequest(func);

            Assert.Greater(_manager.GetQueueSize(), 0);
        }

        [Test]
        public async Task QueueRequest_ProcessesQueue_EventuallyCompletes()
        {
            Func<Task<string>> func = async () =>
            {
                await Task.Delay(10);
                return TestCode;
            };

            var task = _manager.QueueRequest(func);
            var result = await task;

            Assert.AreEqual(TestCode, result);
        }

        // ===== Rate Limit State =====

        [Test]
        public void GetSecondsUntilAllowed_NoLimit_ReturnsZero()
        {
            var seconds = _manager.GetSecondsUntilAllowed();

            Assert.AreEqual(0.0, seconds, 0.1);  // Allow small variance
        }

        [Test]
        public void GetConsecutiveRateLimitCount_Initial_ReturnsZero()
        {
            var count = _manager.GetConsecutiveRateLimitCount();

            Assert.AreEqual(0, count);
        }

        // ===== Reset & Management =====

        [Test]
        public void Reset_ClearsState()
        {
            _manager.Reset();

            Assert.AreEqual(0, _manager.GetQueueSize());
            Assert.AreEqual(0, _manager.GetConsecutiveRateLimitCount());
            Assert.AreEqual(0.0, _manager.GetSecondsUntilAllowed(), 0.1);
        }

        [Test]
        public void GetStatusReport_ContainsRelevantInfo()
        {
            var report = _manager.GetStatusReport();

            Assert.That(report, Does.Contain("Rate Limit Status"));
            Assert.That(report, Does.Contain("Consecutive Limits"));
            Assert.That(report, Does.Contain("Queued Requests"));
        }

        [Test]
        public void GetNextAllowedTime_NoLimit_IsNowOrSoon()
        {
            var time = _manager.GetNextAllowedTime();
            var now = DateTime.UtcNow;

            Assert.LessOrEqual(time, now.AddSeconds(1)); // Should be now or very soon
        }
    }
}
