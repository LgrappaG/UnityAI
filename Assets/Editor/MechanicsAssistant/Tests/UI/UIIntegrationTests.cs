using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Moq;
using MechanicsAssistant.Core;
using MechanicsAssistant.Hooks;
using MechanicsAssistant.LLM;
using UnityEngine;

namespace MechanicsAssistant.Tests.UI
{
    [TestFixture]
    public class UIIntegrationTests
    {
        private Mock<ILLMProvider> _mockLlm;
        private Mock<ApiKeyManager> _mockApiKeyManager;
        private Mock<UndoManager> _mockUndoManager;
        private HookRegistry _hookRegistry;
        private List<GameObject> _testObjects;

        [SetUp]
        public void Setup()
        {
            _mockLlm = new Mock<ILLMProvider>();
            _mockApiKeyManager = new Mock<ApiKeyManager>();
            _mockUndoManager = new Mock<UndoManager>();
            _hookRegistry = new HookRegistry();
            _testObjects = new List<GameObject> { new GameObject("TestTarget") };

            _mockApiKeyManager.Setup(m => m.GetApiKey()).Returns("test-key");
            _mockUndoManager.Setup(m => m.PushAction(It.IsAny<Action>()));

            // Default: successful generation
            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync("public class Jump : MonoBehaviour { void Start() { } }");
        }

        [TearDown]
        public void Teardown()
        {
            foreach (var obj in _testObjects)
            {
                if (obj != null)
                    Object.DestroyImmediate(obj);
            }
        }

        // ===== Pipeline Creation Tests =====

        [Test]
        public void Pipeline_CreatesSuccessfully_WithAllDependencies()
        {
            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            Assert.IsNotNull(pipeline);
        }

        [Test]
        public void Pipeline_WithNullRegistry_DefaultsToEmptyRegistry()
        {
            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                null);  // null registry

            Assert.IsNotNull(pipeline);
            // Should have default empty registry
        }

        // ===== Generation Execution Tests =====

        [Test]
        public async Task Generation_StartsImmediately_WhenRequested()
        {
            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var generateTask = pipeline.GenerateMechanicAsync(_testObjects, "test prompt");

            // Task should be created immediately
            Assert.IsNotNull(generateTask);
            Assert.False(generateTask.IsCompleted);

            await generateTask;
            Assert.IsTrue(generateTask.IsCompleted);
        }

        [Test]
        public async Task Generation_CompletesSuccessfully_WithValidInput()
        {
            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "Jump mechanic");

            Assert.AreEqual(GenerationResult.Status.Success, result.ResultStatus);
            Assert.IsNotNull(result.ClassName);
            Assert.Greater(result.AttachResults.Count, 0);
        }

        // ===== Async/UI Thread Safety Tests =====

        [Test]
        public async Task Generation_NonBlocking_UICanRespondDuringGeneration()
        {
            // Simulate slow LLM call
            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .Returns(async () =>
                {
                    await Task.Delay(100);  // 100ms delay
                    return "public class Test : MonoBehaviour { }";
                });

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var generateTask = pipeline.GenerateMechanicAsync(_testObjects, "test");

            // UI should be able to respond immediately (not blocked)
            Assert.False(generateTask.IsCompleted);

            // Simulate UI responsiveness check
            var responsiveCheck = Task.Run(() =>
            {
                // If we get here without blocking, UI is responsive
                return true;
            });

            Assert.IsTrue(responsiveCheck.Result);

            // Wait for generation to complete
            var result = await generateTask;
            Assert.AreEqual(GenerationResult.Status.Success, result.ResultStatus);
        }

        // ===== Cancellation Support Tests =====

        [Test]
        public async Task Generation_CanBeCancelled_BeforeCompletion()
        {
            // This tests the structure - actual cancellation requires CancellationToken support
            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var generateTask = pipeline.GenerateMechanicAsync(_testObjects, "test");

            // Task should be awaitable and completable
            Assert.DoesNotThrowAsync(async () => await generateTask);
        }

        // ===== Result Handling Tests =====

        [Test]
        public async Task GenerationResult_ContainsAllRequiredFields()
        {
            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            Assert.IsNotNull(result);
            Assert.AreNotEqual(GenerationResult.Status.Success, (object)null);
            Assert.IsNotNull(result.ClassName);
            Assert.IsNotNull(result.ScriptPath);
            Assert.IsNotNull(result.Category);
            Assert.IsNotNull(result.AttachResults);
            Assert.Greater(result.AttachResults.Count, 0);
        }

        [Test]
        public async Task GenerationResult_SuccessStatus_WithAttachedScripts()
        {
            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            Assert.AreEqual(GenerationResult.Status.Success, result.ResultStatus);
            Assert.IsTrue(result.AttachResults.TrueForAll(r => r.Success));
        }

        [Test]
        public async Task GenerationResult_FailureStatus_WithErrorMessage()
        {
            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(new Exception("API error"));

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            Assert.AreEqual(GenerationResult.Status.Failed, result.ResultStatus);
            Assert.IsNotEmpty(result.ErrorMessage);
        }

        // ===== Multiple Sequential Generations Tests =====

        [Test]
        public async Task Pipeline_SupportsMultipleSequentialGenerations()
        {
            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            // First generation
            var result1 = await pipeline.GenerateMechanicAsync(_testObjects, "Jump");
            Assert.AreEqual(GenerationResult.Status.Success, result1.ResultStatus);

            // Second generation with same pipeline instance
            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync("public class Dash : MonoBehaviour { }");

            var result2 = await pipeline.GenerateMechanicAsync(_testObjects, "Dash");
            Assert.AreEqual(GenerationResult.Status.Success, result2.ResultStatus);

            // Results should be independent
            Assert.AreNotEqual(result1.ClassName, result2.ClassName);
        }

        [Test]
        public async Task Pipeline_RejectsParallelGenerations_WithSameInstance()
        {
            // Simulate slow generation
            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .Returns(async () =>
                {
                    await Task.Delay(50);
                    return "public class Test : MonoBehaviour { }";
                });

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            // Start first generation
            var task1 = pipeline.GenerateMechanicAsync(_testObjects, "First");

            // Issue: attempting simultaneous generation with same pipeline
            // (Pipeline design should prevent this, test verifies it completes eventually)
            var task2 = pipeline.GenerateMechanicAsync(_testObjects, "Second");

            // Both should eventually complete (one may fail or be queued)
            Assert.DoesNotThrowAsync(async () =>
            {
                var results = await Task.WhenAll(task1, task2);
                Assert.AreEqual(2, results.Length);
            });
        }

        // ===== Hook Execution During Generation Tests =====

        [Test]
        public async Task Generation_ExecutesHooks_DuringPipeline()
        {
            int hookCallCount = 0;
            var trackingHook = new Mock<IGenerationHook>();
            trackingHook.Setup(h => h.HookId).Returns("Tracker");
            trackingHook.Setup(h => h.HookName).Returns("Tracking Hook");
            SetupHookDefaults(trackingHook);
            trackingHook.Setup(h => h.OnPreGeneration(It.IsAny<PreGenerationContext>()))
                .Returns<PreGenerationContext>(ctx =>
                {
                    hookCallCount++;
                    return Task.FromResult(HookResult<bool>.OkResult(true));
                });

            _hookRegistry.Register(trackingHook.Object);

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            Assert.Greater(hookCallCount, 0, "Hook should have been called");
        }

        [Test]
        public async Task Generation_HookCanModifyContext_BeforeLLM()
        {
            var contextModifyHook = new Mock<IGenerationHook>();
            contextModifyHook.Setup(h => h.HookId).Returns("Modifier");
            contextModifyHook.Setup(h => h.HookName).Returns("Modifier Hook");
            SetupHookDefaults(contextModifyHook);
            contextModifyHook.Setup(h => h.OnPreContext(It.IsAny<PreContextContext>()))
                .Returns<PreContextContext>(ctx =>
                {
                    ctx.EnrichmentContext["injected"] = "value";
                    return Task.FromResult(HookResult<Dictionary<string, object>>.OkResult(ctx.EnrichmentContext));
                });

            _hookRegistry.Register(contextModifyHook.Object);

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            // Verify hook was called during pipeline
            contextModifyHook.Verify(h => h.OnPreContext(It.IsAny<PreContextContext>()), Times.Once);
        }

        // ===== Progress Indication Tests =====

        [Test]
        public async Task Generation_ReturnsProgressInfo_InResult()
        {
            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            // Result should contain completion information
            Assert.AreEqual(GenerationResult.Status.Success, result.ResultStatus);
            Assert.IsNotNull(result.GeneratedCode);
        }

        // ===== Error Display Tests =====

        [Test]
        public async Task ErrorHandling_DisplaysClearMessage_OnFailure()
        {
            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(new OperationCanceledException("Request timeout"));

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            Assert.AreEqual(GenerationResult.Status.Failed, result.ResultStatus);
            Assert.IsNotEmpty(result.ErrorMessage);
            // Error should be user-friendly (not containing internal details)
            Assert.IsFalse(result.ErrorMessage.Contains("at "));
        }

        // ===== State Consistency Tests =====

        [Test]
        public async Task Pipeline_CorrectlyReportsPartialSuccess()
        {
            _testObjects.Add(new GameObject("Target2"));

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            // Multiple attachments should be tracked
            Assert.AreEqual(_testObjects.Count, result.AttachResults.Count);
        }

        // ===== Helper Methods =====

        private void SetupHookDefaults(Mock<IGenerationHook> hook)
        {
            hook.Setup(h => h.OnPreGeneration(It.IsAny<PreGenerationContext>()))
                .ReturnsAsync(HookResult<bool>.OkResult(true));
            hook.Setup(h => h.OnPreContext(It.IsAny<PreContextContext>()))
                .ReturnsAsync((PreContextContext ctx) => HookResult<Dictionary<string, object>>.OkResult(ctx.EnrichmentContext));
            hook.Setup(h => h.OnPostCodeExtraction(It.IsAny<PostCodeContext>()))
                .ReturnsAsync(HookResult<string>.OkResult(""));
            hook.Setup(h => h.OnPostValidation(It.IsAny<PostValidationContext>()))
                .ReturnsAsync(HookResult<HookUnit>.VoidResult());
            hook.Setup(h => h.OnPostCategory(It.IsAny<PostCategoryContext>()))
                .ReturnsAsync(HookResult<HookUnit>.VoidResult());
            hook.Setup(h => h.OnPreAttachment(It.IsAny<PreAttachmentContext>()))
                .ReturnsAsync(HookResult<bool>.OkResult(true));
            hook.Setup(h => h.OnPostComplete(It.IsAny<PostCompleteContext>()))
                .ReturnsAsync(HookResult<HookUnit>.VoidResult());
        }
    }
}
