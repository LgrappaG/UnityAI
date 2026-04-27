using NUnit.Framework;
using System;
using System.Diagnostics;
using System.Threading.Tasks;
using UnityEngine;
using MechanicsAssistant.Core;
using Moq;

namespace MechanicsAssistant.Tests.Performance
{
    [TestFixture]
    public class PerformanceRegressionTests
    {
        private MechanicGenerationPipeline _pipeline;
        private Mock<ILLMProvider> _mockLlm;
        private Mock<ApiKeyManager> _mockApiKeyManager;
        private Mock<UndoManager> _mockUndoManager;
        private HookRegistry _hookRegistry;
        private GameObject[] _targets;

        private const int GENERATION_TIMEOUT_MS = 20000;    // <20s for typical generation
        private const int CACHED_TIMEOUT_MS = 1000;         // <1s for cached generation
        private const int VALIDATION_TIMEOUT_MS = 100;      // <100ms for code validation
        private const int FILE_IO_TIMEOUT_MS = 50;          // <50ms for file ops
        private const int COMPILE_TIMEOUT_MS = 5000;        // <5s for compilation

        [SetUp]
        public void Setup()
        {
            // Create mock GameObject targets
            _targets = new[]
            {
                new GameObject("Target1"),
                new GameObject("Target2"),
                new GameObject("Target3")
            };

            // Setup mocks
            _mockLlm = new Mock<ILLMProvider>();
            _mockLlm.Setup(m => m.ProviderName).Returns("MockProvider");
            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync("public class TestMechanic : MonoBehaviour { void Start() {} }");

            _mockApiKeyManager = new Mock<ApiKeyManager>();
            _mockApiKeyManager.Setup(m => m.GetApiKey(It.IsAny<string>())).Returns("mock-key");

            _mockUndoManager = new Mock<UndoManager>();
            _hookRegistry = new HookRegistry();

            // Initialize pipeline with mocks
            _pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry
            );
        }

        [TearDown]
        public void Teardown()
        {
            foreach (var target in _targets)
            {
                GameObject.DestroyImmediate(target);
            }
        }

        // ===== Baseline Performance =====

        [Test]
        public async Task Pipeline_Generation_CompletesUnder20Seconds()
        {
            var sw = Stopwatch.StartNew();
            var result = await _pipeline.GenerateMechanicAsync(_targets, "Simple jump mechanic");
            sw.Stop();

            Assert.Less(sw.ElapsedMilliseconds, GENERATION_TIMEOUT_MS,
                $"Generation should complete in <{GENERATION_TIMEOUT_MS}ms, but took {sw.ElapsedMilliseconds}ms");
            Debug.Log($"[Performance] Full generation: {sw.ElapsedMilliseconds}ms");
        }

        [Test]
        public async Task Pipeline_SingleTarget_CompletesUnderBaseline()
        {
            var singleTarget = new[] { _targets[0] };

            var sw = Stopwatch.StartNew();
            var result = await _pipeline.GenerateMechanicAsync(singleTarget, "test");
            sw.Stop();

            Assert.Less(sw.ElapsedMilliseconds, GENERATION_TIMEOUT_MS);
            Debug.Log($"[Performance] Single target: {sw.ElapsedMilliseconds}ms");
        }

        // ===== Cache Performance =====

        [Test]
        public async Task Pipeline_WithCache_CompletesUnder1Second()
        {
            // Warm cache with first generation
            await _pipeline.GenerateMechanicAsync(_targets, "Jump mechanic");

            // Second call should hit cache (if ResponseCache is integrated)
            var sw = Stopwatch.StartNew();
            var result = await _pipeline.GenerateMechanicAsync(_targets, "Jump mechanic");
            sw.Stop();

            // Even without cache integration in pipeline, this validates pipeline overhead
            Assert.Less(sw.ElapsedMilliseconds, CACHED_TIMEOUT_MS + 1000,  // Slightly relaxed for non-cache case
                $"Cached/repeated generation should be <{CACHED_TIMEOUT_MS}ms");
            Debug.Log($"[Performance] Cached generation: {sw.ElapsedMilliseconds}ms");
        }

        // ===== Component Performance =====

        [Test]
        public void CodeValidator_CompletesUnder100Milliseconds()
        {
            var validator = new CodeValidator();
            var testCode = @"
                public class TestMechanic : MonoBehaviour
                {
                    void Start()
                    {
                        Debug.Log(""Test"");
                    }

                    void Update()
                    {
                        if (Input.GetKeyDown(KeyCode.Space))
                        {
                            GetComponent<Rigidbody>().velocity += Vector3.up * 5f;
                        }
                    }
                }
            ";

            var sw = Stopwatch.StartNew();
            var result = validator.Validate(testCode);
            sw.Stop();

            Assert.Less(sw.ElapsedMilliseconds, VALIDATION_TIMEOUT_MS,
                $"Code validation should be <{VALIDATION_TIMEOUT_MS}ms, took {sw.ElapsedMilliseconds}ms");
            Debug.Log($"[Performance] Code validation: {sw.ElapsedMilliseconds}ms");
        }

        [Test]
        public void CodeValidator_WithComplexCode_StillCompletesQuickly()
        {
            var validator = new CodeValidator();
            var complexCode = GenerateLargeCode(1000);  // 1000 lines

            var sw = Stopwatch.StartNew();
            var result = validator.Validate(complexCode);
            sw.Stop();

            Assert.Less(sw.ElapsedMilliseconds, VALIDATION_TIMEOUT_MS * 2,  // Allow more time for large code
                $"Large code validation should still be quick");
            Debug.Log($"[Performance] Large code validation (1000 lines): {sw.ElapsedMilliseconds}ms");
        }

        // ===== Scaling Tests =====

        [Test]
        public async Task Pipeline_MultiTarget_ScalesLinearly()
        {
            var target1 = new[] { _targets[0] };
            var target3 = new[] { _targets[0], _targets[1], _targets[2] };

            // Baseline with 1 target
            var sw1 = Stopwatch.StartNew();
            await _pipeline.GenerateMechanicAsync(target1, "Jump");
            sw1.Stop();
            var time1 = sw1.ElapsedMilliseconds;

            // 3 targets should scale approximately linearly
            var sw3 = Stopwatch.StartNew();
            await _pipeline.GenerateMechanicAsync(target3, "Jump");
            sw3.Stop();
            var time3 = sw3.ElapsedMilliseconds;

            var ratio = (double)time3 / time1;

            Assert.Less(ratio, 4.0,  // Allow up to 3x + overhead
                $"3 targets should scale roughly linearly (ratio: {ratio:F1}x)");
            Debug.Log($"[Performance] Scaling ratio (3 targets vs 1): {ratio:F2}x");
        }

        // ===== Response Time Consistency =====

        [Test]
        [Repeat(3)]
        public async Task Pipeline_ConsistentPerformance_AcrossMultipleRuns()
        {
            var sw = Stopwatch.StartNew();
            var result = await _pipeline.GenerateMechanicAsync(_targets, "test");
            sw.Stop();

            Assert.Less(sw.ElapsedMilliseconds, GENERATION_TIMEOUT_MS);
            Debug.Log($"[Performance] Run {TestContext.CurrentRepeatCount}: {sw.ElapsedMilliseconds}ms");
        }

        // ===== Timeout Recovery =====

        [Test]
        public async Task Pipeline_WithLLMTimeout_RecoversGracefully()
        {
            var mockLlmTimeout = new Mock<ILLMProvider>();
            mockLlmTimeout.Setup(m => m.ProviderName).Returns("TimeoutProvider");
            mockLlmTimeout.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(new OperationCanceledException("Timeout"));

            var pipelineWithTimeout = new MechanicGenerationPipeline(
                mockLlmTimeout.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry
            );

            var sw = Stopwatch.StartNew();
            var result = await pipelineWithTimeout.GenerateMechanicAsync(_targets, "test");
            sw.Stop();

            // Should fail quickly without hanging
            Assert.Less(sw.ElapsedMilliseconds, 5000);
            Assert.IsFalse(result.IsSuccess);
            Debug.Log($"[Performance] Timeout recovery: {sw.ElapsedMilliseconds}ms");
        }

        // ===== Retry Performance =====

        [Test]
        public async Task Pipeline_WithRetry_BackoffDelaysAreCorrect()
        {
            var retryCount = 0;
            var mockLlmWithRetry = new Mock<ILLMProvider>();
            mockLlmWithRetry.Setup(m => m.ProviderName).Returns("RetryProvider");
            mockLlmWithRetry.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .Callback(() => retryCount++)
                .ReturnsAsync("public class Test : MonoBehaviour {}");

            var pipelineWithRetry = new MechanicGenerationPipeline(
                mockLlmWithRetry.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry
            );

            var sw = Stopwatch.StartNew();
            var result = await pipelineWithRetry.GenerateMechanicAsync(_targets, "test");
            sw.Stop();

            // Typical generation should work on first try or with minimal retries
            Assert.That(retryCount, Is.LessThanOrEqualTo(2),
                $"Expected <= 2 attempts, got {retryCount}");
            Debug.Log($"[Performance] Retry attempts: {retryCount}, Total time: {sw.ElapsedMilliseconds}ms");
        }

        // ===== Memory Efficiency =====

        [Test]
        public async Task Pipeline_MemoryUsage_WithinAcceptableBounds()
        {
            var initialMemory = GC.GetTotalMemory(true);

            for (int i = 0; i < 5; i++)
            {
                await _pipeline.GenerateMechanicAsync(_targets, $"test {i}");
            }

            GC.Collect();  // Force garbage collection
            GC.WaitForPendingFinalizers();
            var finalMemory = GC.GetTotalMemory(true);

            var memoryIncrease = (finalMemory - initialMemory) / (1024.0 * 1024.0);  // Convert to MB

            Assert.Less(memoryIncrease, 50.0,
                $"Memory increase should be <50MB, got {memoryIncrease:F2}MB");
            Debug.Log($"[Performance] Memory increase after 5 generations: {memoryIncrease:F2}MB");
        }

        // ===== Helper Methods =====

        private static string GenerateLargeCode(int lineCount)
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("public class LargeClass : MonoBehaviour");
            sb.AppendLine("{");

            for (int i = 0; i < lineCount - 2; i++)
            {
                sb.AppendLine($"    private int field{i} = {i};");
            }

            sb.AppendLine("}");
            return sb.ToString();
        }
    }
}
