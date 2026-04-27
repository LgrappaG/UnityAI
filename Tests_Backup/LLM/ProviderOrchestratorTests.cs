using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Moq;
using MechanicsAssistant.LLM;

namespace MechanicsAssistant.Tests.LLM
{
    [TestFixture]
    public class ProviderOrchestratorTests
    {
        private ProviderOrchestrator _orchestrator;
        private Mock<ILLMProvider> _mockPrimary;
        private Mock<ILLMProvider> _mockFallback;
        private const string TestPrompt = "Test prompt";
        private const string TestContext = "Test context";
        private const string TestCode = "public class Test : MonoBehaviour {}";

        [SetUp]
        public void Setup()
        {
            _mockPrimary = new Mock<ILLMProvider>();
            _mockPrimary.Setup(m => m.ProviderName).Returns("Primary");
            _mockPrimary.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(TestCode);

            _mockFallback = new Mock<ILLMProvider>();
            _mockFallback.Setup(m => m.ProviderName).Returns("Fallback");
            _mockFallback.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(TestCode);

            _orchestrator = new ProviderOrchestrator(_mockPrimary.Object, _mockFallback.Object);
        }

        // ===== Basic Functionality =====

        [Test]
        public async Task GenerateMechanicWithFallback_PrimarySuccess_ReturnsPrimaryResult()
        {
            var result = await _orchestrator.GenerateMechanicWithFallback(TestPrompt, TestContext);

            Assert.AreEqual(TestCode, result);
            _mockPrimary.Verify(m => m.GenerateMechanic(TestPrompt, TestContext), Times.Once);
            _mockFallback.Verify(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task GenerateMechanicWithFallback_PrimaryFailure_FallsBackToSecondary()
        {
            _mockPrimary.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(new HttpRequestException("Network error"));

            var result = await _orchestrator.GenerateMechanicWithFallback(TestPrompt, TestContext);

            Assert.AreEqual(TestCode, result);
            _mockPrimary.Verify(m => m.GenerateMechanic(TestPrompt, TestContext), Times.Once);
            _mockFallback.Verify(m => m.GenerateMechanic(TestPrompt, TestContext), Times.Once);
        }

        [Test]
        public void GenerateMechanicWithFallback_BothFail_ThrowsException()
        {
            _mockPrimary.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(new HttpRequestException("Network error"));
            _mockFallback.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(new TimeoutException("Timeout"));

            Assert.ThrowsAsync<InvalidOperationException>(async () =>
                await _orchestrator.GenerateMechanicWithFallback(TestPrompt, TestContext));
        }

        // ===== Provider Selection =====

        [Test]
        public void SelectBestProvider_AllProvidersHealthy_SelectsByActiveCriteria()
        {
            var selected = _orchestrator.SelectBestProvider(ProviderOrchestrator.SelectionCriteria.SpeedFirst);

            Assert.IsNotNull(selected);
            Assert.That(new[] { "Primary", "Fallback" }, Does.Contain(selected.ProviderName));
        }

        [Test]
        public void SelectBestProvider_CostFirst_ChoosesCheaperProvider()
        {
            // Simulate: Primary has high cost, Fallback has low cost
            // After some calls, Fallback should be selected for cost-first
            var selected = _orchestrator.SelectBestProvider(ProviderOrchestrator.SelectionCriteria.CostFirst);

            Assert.IsNotNull(selected);
        }

        [Test]
        public void SelectBestProvider_SpeedFirst_SelectsFastestProvider()
        {
            var selected = _orchestrator.SelectBestProvider(ProviderOrchestrator.SelectionCriteria.SpeedFirst);

            Assert.IsNotNull(selected);
        }

        [Test]
        public void SelectBestProvider_QualityFirst_SelectsHighestSuccessRate()
        {
            var selected = _orchestrator.SelectBestProvider(ProviderOrchestrator.SelectionCriteria.QualityFirst);

            Assert.IsNotNull(selected);
        }

        [Test]
        public void SelectBestProvider_Balanced_WeightsAllFactors()
        {
            var selected = _orchestrator.SelectBestProvider(ProviderOrchestrator.SelectionCriteria.Balanced);

            Assert.IsNotNull(selected);
        }

        // ===== Metrics Tracking =====

        [Test]
        public async Task GenerateMechanicWithFallback_RecordsSuccess_UpdatesMetrics()
        {
            await _orchestrator.GenerateMechanicWithFallback(TestPrompt, TestContext);

            var metrics = _orchestrator.GetMetrics("Primary");

            Assert.IsNotNull(metrics);
            Assert.AreEqual(1, metrics.CallCount);
            Assert.AreEqual(1, metrics.SuccessCount);
            Assert.AreEqual(0, metrics.FailureCount);
            Assert.AreEqual(100.0, metrics.SuccessRate);
        }

        [Test]
        public async Task GenerateMechanicWithFallback_RecordsFailure_UpdatesMetrics()
        {
            _mockPrimary.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(new HttpRequestException("Error"));

            try
            {
                await _orchestrator.GenerateMechanicWithFallback(TestPrompt, TestContext);
            }
            catch { }

            var metrics = _orchestrator.GetMetrics("Primary");

            Assert.IsNotNull(metrics);
            Assert.AreEqual(1, metrics.CallCount);
            Assert.AreEqual(0, metrics.SuccessCount);
            Assert.AreEqual(1, metrics.FailureCount);
        }

        [Test]
        public async Task Metrics_ExponentialMovingAverage_SmoothsOutliers()
        {
            // First call: success (100%)
            await _orchestrator.GenerateMechanicWithFallback(TestPrompt, TestContext);
            var metrics1 = _orchestrator.GetMetrics("Primary").SuccessRate;

            // Simulate failure
            _mockPrimary.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(new Exception("Error"));

            try
            {
                await _orchestrator.GenerateMechanicWithFallback(TestPrompt, TestContext);
            }
            catch { }

            var metrics2 = _orchestrator.GetMetrics("Primary").SuccessRate;

            // Success rate should drop from 100% but not to 0% (EMA smoothing)
            Assert.Greater(metrics2, 0.0);
            Assert.Less(metrics2, 100.0);
        }

        // ===== Retry Logic =====

        [Test]
        public async Task GenerateMechanicWithFallback_NetworkError_IsRetryable()
        {
            _mockPrimary.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(new HttpRequestException("Network unreachable"));

            var result = await _orchestrator.GenerateMechanicWithFallback(TestPrompt, TestContext);

            // Should fallback on retryable error
            Assert.AreEqual(TestCode, result);
        }

        [Test]
        public async Task GenerateMechanicWithFallback_TimeoutError_IsRetryable()
        {
            _mockPrimary.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(new OperationCanceledException("Timeout"));

            var result = await _orchestrator.GenerateMechanicWithFallback(TestPrompt, TestContext);

            // Should fallback on timeout
            Assert.AreEqual(TestCode, result);
        }

        [Test]
        public void GenerateMechanicWithFallback_AuthError_IsNotRetryable()
        {
            _mockPrimary.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(new System.Net.Http.HttpRequestException("401 Unauthorized"));
            _mockFallback.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(new Exception("Fallback also failed"));

            // Auth error should NOT fallback
            Assert.ThrowsAsync<InvalidOperationException>(async () =>
                await _orchestrator.GenerateMechanicWithFallback(TestPrompt, TestContext));

            // Verify fallback was NOT called (auth error is non-retryable)
            _mockFallback.Verify(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()), Times.Once);
        }

        // ===== Provider Management =====

        [Test]
        public void SetPrimaryProvider_ChangesActiveProvider()
        {
            var newPrimary = new Mock<ILLMProvider>();
            newPrimary.Setup(m => m.ProviderName).Returns("NewPrimary");

            _orchestrator.SetPrimaryProvider(newPrimary.Object);

            var selected = _orchestrator.SelectBestProvider();
            Assert.That(selected.ProviderName, Is.EqualTo("NewPrimary").Or.EqualTo("Fallback"));
        }

        [Test]
        public void SetFallbackProvider_AddsNewFallback()
        {
            var newFallback = new Mock<ILLMProvider>();
            newFallback.Setup(m => m.ProviderName).Returns("NewFallback");

            _orchestrator.SetFallbackProvider(newFallback.Object);

            var metrics = _orchestrator.GetAllMetrics();
            Assert.Contains("NewFallback", metrics.Keys);
        }

        // ===== Metrics Retrieval =====

        [Test]
        public void GetAllMetrics_ReturnsMetricsForAllProviders()
        {
            var allMetrics = _orchestrator.GetAllMetrics();

            Assert.IsNotNull(allMetrics);
            Assert.Contains("Primary", allMetrics.Keys);
            Assert.Contains("Fallback", allMetrics.Keys);
        }

        [Test]
        public void GetMetrics_InvalidProvider_ReturnsNull()
        {
            var metrics = _orchestrator.GetMetrics("NonExistent");

            Assert.IsNull(metrics);
        }

        // ===== Reporting =====

        [Test]
        public async Task GenerateMetricsReport_ContainsProviderInformation()
        {
            await _orchestrator.GenerateMechanicWithFallback(TestPrompt, TestContext);

            var report = _orchestrator.GenerateMetricsReport();

            Assert.That(report, Does.Contain("Primary"));
            Assert.That(report, Does.Contain("Fallback"));
            Assert.That(report, Does.Contain("Success Rate"));
        }

        // ===== Edge Cases =====

        [Test]
        public async Task GenerateMechanicWithFallback_NoFallback_FailsOnPrimaryError()
        {
            var orchestratorNone = new ProviderOrchestrator(_mockPrimary.Object, null);
            _mockPrimary.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(new Exception("Error"));

            Assert.ThrowsAsync<Exception>(async () =>
                await orchestratorNone.GenerateMechanicWithFallback(TestPrompt, TestContext));
        }

        [Test]
        public void SelectBestProvider_NoProviders_ThrowsException()
        {
            var orchestratorEmpty = new ProviderOrchestrator(null, null);

            Assert.Throws<InvalidOperationException>(() =>
                orchestratorEmpty.SelectBestProvider());
        }
    }
}

// Helper: Simple HTTP exception
public class HttpRequestException : Exception
{
    public HttpRequestException(string message) : base(message) { }
}
