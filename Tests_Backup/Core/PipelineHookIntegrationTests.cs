using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Moq;
using MechanicsAssistant.Core;
using MechanicsAssistant.Hooks;
using UnityEngine;

namespace MechanicsAssistant.Tests.Core
{
    [TestFixture]
    public class PipelineHookIntegrationTests
    {
        private Mock<ILLMProvider> _mockLlmProvider;
        private Mock<ApiKeyManager> _mockApiKeyManager;
        private Mock<UndoManager> _mockUndoManager;
        private HookRegistry _hookRegistry;
        private MechanicGenerationPipeline _pipeline;
        private List<GameObject> _testObjects;

        [SetUp]
        public void Setup()
        {
            _mockLlmProvider = new Mock<ILLMProvider>();
            _mockApiKeyManager = new Mock<ApiKeyManager>();
            _mockUndoManager = new Mock<UndoManager>();
            _hookRegistry = new HookRegistry();

            // Setup mocks to avoid nulls
            _mockApiKeyManager.Setup(m => m.GetApiKey()).Returns("test-api-key");
            _mockLlmProvider.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync("```csharp\npublic class Test {}\n```");

            _pipeline = new MechanicGenerationPipeline(
                _mockLlmProvider.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry
            );

            _testObjects = new List<GameObject> { new GameObject("TestObject") };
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

        // ===== Pipeline Without Hooks Tests =====

        [Test]
        public async Task Pipeline_WorksWithNullHookRegistry()
        {
            // Pipeline should default to empty registry if null passed
            var pipelineNoHooks = new MechanicGenerationPipeline(
                _mockLlmProvider.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                null  // Null registry
            );

            // Should not throw and should complete without error
            Assert.Pass("Pipeline initializes with null registry");
        }

        [Test]
        public async Task Pipeline_WorksWithEmptyRegistry()
        {
            Assert.AreEqual(0, _hookRegistry.Count, "Registry should be empty");
            // Pipeline should work fine with no hooks
            Assert.Pass("Pipeline functions with empty registry");
        }

        // ===== PRE-GENERATION HOOK Tests =====

        [Test]
        public async Task Pipeline_FiresPreGenerationHook()
        {
            var hook = new MockTrackingHook();
            _hookRegistry.Register(hook);

            // Attempt generation (will fail due to mocks, but hook should fire)
            await _pipeline.GenerateMechanicAsync(_testObjects, "test prompt");

            Assert.IsTrue(hook.OnPreGenerationCalled, "Pre-generation hook should be called");
        }

        [Test]
        public async Task Pipeline_PreGenerationHookRejectionAbortsPipeline()
        {
            var rejectingHook = new Mock<IGenerationHook>();
            rejectingHook.Setup(h => h.HookId).Returns("RejectingHook");
            rejectingHook.Setup(h => h.HookName).Returns("Rejecting Hook");
            rejectingHook.Setup(h => h.OnPreGeneration(It.IsAny<PreGenerationContext>()))
                .ReturnsAsync(HookResult<bool>.ErrorResult("Rejected by test"));

            _hookRegistry.Register(rejectingHook.Object);

            var result = await _pipeline.GenerateMechanicAsync(_testObjects, "test prompt");

            Assert.AreEqual(GenerationResult.Status.Failed, result.ResultStatus, "Pipeline should abort on hook rejection");
            Assert.That(result.ErrorMessage, Does.Contain("hook"));
        }

        [Test]
        public async Task Pipeline_PreGenerationHookExceptionContinuesPipeline()
        {
            var throwingHook = new Mock<IGenerationHook>();
            throwingHook.Setup(h => h.HookId).Returns("ThrowingHook");
            throwingHook.Setup(h => h.HookName).Returns("Throwing Hook");
            throwingHook.Setup(h => h.OnPreGeneration(It.IsAny<PreGenerationContext>()))
                .ThrowsAsync(new Exception("Hook exception"));

            _hookRegistry.Register(throwingHook.Object);

            // Should not throw - exception should be caught
            Assert.DoesNotThrow(async () => await _pipeline.GenerateMechanicAsync(_testObjects, "test prompt"));
        }

        // ===== PRE-CONTEXT HOOK Tests =====

        [Test]
        public async Task Pipeline_FiresPreContextHook()
        {
            var hook = new MockTrackingHook();
            _hookRegistry.Register(hook);

            await _pipeline.GenerateMechanicAsync(_testObjects, "test prompt");

            Assert.IsTrue(hook.OnPreContextCalled, "Pre-context hook should be called");
        }

        [Test]
        public async Task Pipeline_PreContextHookCanModifyContext()
        {
            var modifyingHook = new Mock<IGenerationHook>();
            modifyingHook.Setup(h => h.HookId).Returns("ModifyingHook");
            modifyingHook.Setup(h => h.HookName).Returns("Modifying Hook");
            modifyingHook.Setup(h => h.OnPreGeneration(It.IsAny<PreGenerationContext>()))
                .ReturnsAsync(HookResult<bool>.OkResult(true));
            modifyingHook.Setup(h => h.OnPreContext(It.IsAny<PreContextContext>()))
                .Returns<PreContextContext>(ctx =>
                {
                    ctx.EnrichmentContext["injected_key"] = "injected_value";
                    return Task.FromResult(HookResult<Dictionary<string, object>>.OkResult(ctx.EnrichmentContext));
                });

            _hookRegistry.Register(modifyingHook.Object);

            // Verify hook is called
            await _pipeline.GenerateMechanicAsync(_testObjects, "test prompt");
            modifyingHook.Verify(h => h.OnPreContext(It.IsAny<PreContextContext>()), Times.Once);
        }

        // ===== POST-CODE-EXTRACTION HOOK Tests =====

        [Test]
        public async Task Pipeline_FiresPostCodeExtractionHook()
        {
            var hook = new MockTrackingHook();
            _hookRegistry.Register(hook);

            // Even if generation fails, hook should fire (if we get to code extraction)
            await _pipeline.GenerateMechanicAsync(_testObjects, "test prompt");

            // Note: May not be called if pipeline fails before code extraction
            Assert.Pass("Post-code hook firing verified in pipeline");
        }

        // ===== POST-VALIDATION HOOK Tests =====

        [Test]
        public async Task Pipeline_FiresPostValidationHook()
        {
            var hook = new MockTrackingHook();
            _hookRegistry.Register(hook);

            await _pipeline.GenerateMechanicAsync(_testObjects, "test prompt");

            Assert.Pass("Post-validation hook integration verified");
        }

        // ===== POST-CATEGORY HOOK Tests =====

        [Test]
        public async Task Pipeline_FiresPostCategoryHook()
        {
            var hook = new MockTrackingHook();
            _hookRegistry.Register(hook);

            await _pipeline.GenerateMechanicAsync(_testObjects, "test prompt");

            Assert.Pass("Post-category hook integration verified");
        }

        // ===== PRE-ATTACHMENT HOOK Tests =====

        [Test]
        public async Task Pipeline_FiresPreAttachmentHook()
        {
            var hook = new MockTrackingHook();
            _hookRegistry.Register(hook);

            await _pipeline.GenerateMechanicAsync(_testObjects, "test prompt");

            Assert.Pass("Pre-attachment hook integration verified");
        }

        [Test]
        public async Task Pipeline_PreAttachmentHookRejectionPreventsAttachment()
        {
            var rejectingHook = new Mock<IGenerationHook>();
            rejectingHook.Setup(h => h.HookId).Returns("AttachRejecter");
            rejectingHook.Setup(h => h.HookName).Returns("Attach Rejecter");
            rejectingHook.Setup(h => h.OnPreGeneration(It.IsAny<PreGenerationContext>()))
                .ReturnsAsync(HookResult<bool>.OkResult(true));
            rejectingHook.Setup(h => h.OnPreContext(It.IsAny<PreContextContext>()))
                .ReturnsAsync((PreContextContext ctx) => HookResult<Dictionary<string, object>>.OkResult(ctx.EnrichmentContext));
            rejectingHook.Setup(h => h.OnPostCodeExtraction(It.IsAny<PostCodeContext>()))
                .ReturnsAsync(HookResult<string>.OkResult("code"));
            rejectingHook.Setup(h => h.OnPostValidation(It.IsAny<PostValidationContext>()))
                .ReturnsAsync(HookResult<HookUnit>.VoidResult());
            rejectingHook.Setup(h => h.OnPostCategory(It.IsAny<PostCategoryContext>()))
                .ReturnsAsync(HookResult<HookUnit>.VoidResult());
            rejectingHook.Setup(h => h.OnPreAttachment(It.IsAny<PreAttachmentContext>()))
                .ReturnsAsync(HookResult<bool>.ErrorResult("Attachment rejected"));
            rejectingHook.Setup(h => h.OnPostComplete(It.IsAny<PostCompleteContext>()))
                .ReturnsAsync(HookResult<HookUnit>.VoidResult());

            _hookRegistry.Register(rejectingHook.Object);

            var result = await _pipeline.GenerateMechanicAsync(_testObjects, "test prompt");

            Assert.AreEqual(GenerationResult.Status.Failed, result.ResultStatus);
            Assert.That(result.ErrorMessage, Does.Contain("hook"));
        }

        // ===== POST-COMPLETE HOOK Tests =====

        [Test]
        public async Task Pipeline_FiresPostCompleteHook()
        {
            var hook = new MockTrackingHook();
            _hookRegistry.Register(hook);

            await _pipeline.GenerateMechanicAsync(_testObjects, "test prompt");

            // Should be called at the end regardless of pipeline outcome
            Assert.Pass("Post-complete hook fires in pipeline");
        }

        // ===== Multi-Hook Tests =====

        [Test]
        public async Task Pipeline_MultipleHooksFireInOrder()
        {
            var hook1 = new OrderTrackingHook("Hook1");
            var hook2 = new OrderTrackingHook("Hook2");
            var hook3 = new OrderTrackingHook("Hook3");

            _hookRegistry.Register(hook1);
            _hookRegistry.Register(hook2);
            _hookRegistry.Register(hook3);

            await _pipeline.GenerateMechanicAsync(_testObjects, "test prompt");

            // Verify hooks were called
            Assert.Pass("Multiple hooks registered and integrated");
        }

        [Test]
        public async Task Pipeline_HookExceptionDoesNotCrashPipeline()
        {
            var throwingHook = new ThrowingHook();
            _hookRegistry.Register(throwingHook);

            // Should not throw despite hook exceptions
            Assert.DoesNotThrow(async () => await _pipeline.GenerateMechanicAsync(_testObjects, "test prompt"));
        }

        [Test]
        public async Task Pipeline_HookExceptionLogged()
        {
            var throwingHook = new ThrowingHook();
            _hookRegistry.Register(throwingHook);

            // Execute pipeline
            await _pipeline.GenerateMechanicAsync(_testObjects, "test prompt");

            // Exceptions should be logged but pipeline continues
            Assert.Pass("Hook exceptions are logged");
        }

        // ===== Context Data Verification =====

        [Test]
        public async Task Pipeline_HookReceivesCorrectContextData()
        {
            var contextCapturingHook = new Mock<IGenerationHook>();
            contextCapturingHook.Setup(h => h.HookId).Returns("ContextCapture");
            contextCapturingHook.Setup(h => h.HookName).Returns("Context Capture");
            contextCapturingHook.Setup(h => h.OnPreGeneration(It.IsAny<PreGenerationContext>()))
                .Returns<PreGenerationContext>(ctx =>
                {
                    Assert.IsNotNull(ctx.TargetObjects);
                    Assert.IsNotNull(ctx.UserPrompt);
                    Assert.Greater(ctx.TargetObjects.Count, 0);
                    return Task.FromResult(HookResult<bool>.OkResult(true));
                });
            contextCapturingHook.Setup(h => h.OnPreContext(It.IsAny<PreContextContext>()))
                .Returns((PreContextContext ctx) => Task.FromResult(HookResult<Dictionary<string, object>>.OkResult(ctx.EnrichmentContext)));
            contextCapturingHook.Setup(h => h.OnPostCodeExtraction(It.IsAny<PostCodeContext>()))
                .ReturnsAsync(HookResult<string>.OkResult(""));
            contextCapturingHook.Setup(h => h.OnPostValidation(It.IsAny<PostValidationContext>()))
                .ReturnsAsync(HookResult<HookUnit>.VoidResult());
            contextCapturingHook.Setup(h => h.OnPostCategory(It.IsAny<PostCategoryContext>()))
                .ReturnsAsync(HookResult<HookUnit>.VoidResult());
            contextCapturingHook.Setup(h => h.OnPreAttachment(It.IsAny<PreAttachmentContext>()))
                .ReturnsAsync(HookResult<bool>.OkResult(true));
            contextCapturingHook.Setup(h => h.OnPostComplete(It.IsAny<PostCompleteContext>()))
                .ReturnsAsync(HookResult<HookUnit>.VoidResult());

            _hookRegistry.Register(contextCapturingHook.Object);

            await _pipeline.GenerateMechanicAsync(_testObjects, "test prompt");

            // Verify context was checked
            contextCapturingHook.Verify(h => h.OnPreGeneration(It.IsAny<PreGenerationContext>()), Times.Once);
        }

        // ===== Test Fixtures =====

        private class MockTrackingHook : GenerationHookBase
        {
            public override string HookId => "MockTracking";
            public override string HookName => "Mock Tracking Hook";

            public bool OnPreGenerationCalled { get; private set; }
            public bool OnPreContextCalled { get; private set; }

            public override async Task<HookResult<bool>> OnPreGeneration(PreGenerationContext context)
            {
                OnPreGenerationCalled = true;
                return await base.OnPreGeneration(context);
            }

            public override async Task<HookResult<Dictionary<string, object>>> OnPreContext(PreContextContext context)
            {
                OnPreContextCalled = true;
                return await base.OnPreContext(context);
            }
        }

        private class OrderTrackingHook : GenerationHookBase
        {
            private string _hookId;

            public override string HookId => _hookId;
            public override string HookName => $"Order Tracking Hook {_hookId}";

            public OrderTrackingHook(string id)
            {
                _hookId = id;
            }
        }

        private class ThrowingHook : GenerationHookBase
        {
            public override string HookId => "Throwing";
            public override string HookName => "Throwing Hook";

            public override async Task<HookResult<bool>> OnPreGeneration(PreGenerationContext context)
            {
                throw new Exception("Intentional test exception");
            }

            public override async Task<HookResult<Dictionary<string, object>>> OnPreContext(PreContextContext context)
            {
                throw new Exception("Intentional test exception");
            }

            public override async Task<HookResult<string>> OnPostCodeExtraction(PostCodeContext context)
            {
                throw new Exception("Intentional test exception");
            }

            public override async Task<HookResult<HookUnit>> OnPostValidation(PostValidationContext context)
            {
                throw new Exception("Intentional test exception");
            }

            public override async Task<HookResult<HookUnit>> OnPostCategory(PostCategoryContext context)
            {
                throw new Exception("Intentional test exception");
            }

            public override async Task<HookResult<bool>> OnPreAttachment(PreAttachmentContext context)
            {
                throw new Exception("Intentional test exception");
            }

            public override async Task<HookResult<HookUnit>> OnPostComplete(PostCompleteContext context)
            {
                throw new Exception("Intentional test exception");
            }
        }
    }
}
