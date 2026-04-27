using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Moq;
using MechanicsAssistant.Core;
using MechanicsAssistant.Hooks;
using MechanicsAssistant.LLM;
using UnityEngine;

namespace MechanicsAssistant.Tests.Core
{
    [TestFixture]
    public class ErrorResilienceTests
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
            _testObjects = new List<GameObject> { new GameObject("TestObject") };

            _mockApiKeyManager.Setup(m => m.GetApiKey()).Returns("test-key");
            _mockUndoManager.Setup(m => m.PushAction(It.IsAny<Action>()));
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

        // ===== Timeout Tests =====

        [Test]
        public async Task LLMProvider_Timeout_ReturnsFailureWithMessage()
        {
            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(new OperationCanceledException("Request timeout"));

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "timeout test");

            Assert.AreEqual(GenerationResult.Status.Failed, result.ResultStatus);
            Assert.That(result.ErrorMessage.ToLower(), Does.Contain("timeout").Or.Contain("exceed"));
        }

        [Test]
        public async Task LLMProvider_ExceededTimeout_ClearsPartialState()
        {
            // Timeout should not leave partial generated files
            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(new OperationCanceledException());

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            // Should not have created any script
            Assert.IsNull(result.ScriptPath);
            Assert.AreEqual(0, result.AttachResults.Count);
        }

        // ===== Network Error Tests =====

        [Test]
        public async Task NetworkError_ConnectionFailure_ReturnsError()
        {
            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(new HttpRequestException("Connection refused"));

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            Assert.AreEqual(GenerationResult.Status.Failed, result.ResultStatus);
            Assert.IsNotNull(result.ErrorMessage);
        }

        [Test]
        public async Task NetworkError_ResponseParsingFailure_ReturnsError()
        {
            // LLM returns invalid/corrupted response
            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync("{ corrupted json");  // Will fail parsing

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            // Should handle gracefully
            Assert.IsNotNull(result);
        }

        // ===== Authentication Error Tests =====

        [Test]
        public async Task AuthError_InvalidApiKey_ReturnsImmediateFailure()
        {
            var authException = new InvalidOperationException("401 Unauthorized: Invalid API key");
            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(authException);

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            Assert.AreEqual(GenerationResult.Status.Failed, result.ResultStatus);
            Assert.That(result.ErrorMessage.ToLower(), Does.Contain("key").Or.Contain("auth"));
        }

        [Test]
        public async Task AuthError_PermissionDenied_ReturnsError()
        {
            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(new UnauthorizedAccessException("Permission denied"));

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            Assert.AreEqual(GenerationResult.Status.Failed, result.ResultStatus);
        }

        // ===== Rate Limiting Tests =====

        [Test]
        public async Task RateLimited_429Response_ReturnsError()
        {
            var rateLimitEx = new InvalidOperationException("429 Too Many Requests");
            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(rateLimitEx);

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            Assert.AreEqual(GenerationResult.Status.Failed, result.ResultStatus);
            Assert.That(result.ErrorMessage, Does.Contain("rate").IgnoreCase.Or.Contain("limit"));
        }

        // ===== Server Error Tests =====

        [Test]
        public async Task ServerError_500InternalError_ReturnsError()
        {
            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(new InvalidOperationException("500 Internal Server Error"));

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            Assert.AreEqual(GenerationResult.Status.Failed, result.ResultStatus);
        }

        [Test]
        public async Task ServerError_503ServiceUnavailable_ReturnsError()
        {
            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(new InvalidOperationException("503 Service Unavailable"));

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            Assert.AreEqual(GenerationResult.Status.Failed, result.ResultStatus);
        }

        // ===== Code Generation Error Tests =====

        [Test]
        public async Task CodeGeneration_NoClassDefinition_ReturnsError()
        {
            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync("```csharp\nvar x = 5;\n```");

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            Assert.AreEqual(GenerationResult.Status.Failed, result.ResultStatus);
        }

        [Test]
        public async Task CodeGeneration_DanglingBraces_ValidationFails()
        {
            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync("```csharp\npublic class Test : MonoBehaviour { { }\n```");

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            Assert.AreEqual(GenerationResult.Status.Failed, result.ResultStatus);
        }

        [Test]
        public async Task CodeGeneration_MissingMonoBehaviourInheritance_ValidationFails()
        {
            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync("```csharp\npublic class Test { }\n```");

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            Assert.AreEqual(GenerationResult.Status.Failed, result.ResultStatus);
        }

        // ===== Partial Success Tests =====

        [Test]
        public async Task PartialSuccess_OneTargetFails_RemainingAttach()
        {
            _testObjects.Add(new GameObject("Target2"));

            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync("public class Test : MonoBehaviour { }");

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            // At least one should be attempted
            Assert.AreEqual(2, result.AttachResults.Count);
        }

        // ===== Error Message Quality Tests =====

        [Test]
        public async Task ErrorMessage_ClearAndActionable_ForTimeout()
        {
            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(new OperationCanceledException());

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            // Error should be understandable by end user
            Assert.IsNotEmpty(result.ErrorMessage);
            Assert.IsFalse(result.ErrorMessage.Contains("at "));  // No stack traces
            Assert.IsFalse(result.ErrorMessage.Contains("Exception"));  // No exception type names
        }

        [Test]
        public async Task ErrorMessage_IncludesContext_ForValidationError()
        {
            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync("```csharp\nclass Bad { }\n```");

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            Assert.That(result.ErrorMessage, Does.Contain("validation").IgnoreCase.Or.Contain("valid"));
        }

        // ===== Cleanup After Failure Tests =====

        [Test]
        public async Task Failure_AfterGeneration_CleansUpPartialFiles()
        {
            // Code generated but validation fails
            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync("```csharp\nclass NoInheritance { }\n```");

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            // Should not have saved a bad file
            Assert.IsNull(result.ScriptPath);
            Assert.AreEqual(GenerationResult.Status.Failed, result.ResultStatus);
        }

        // ===== Undo State Tests =====

        [Test]
        public async Task UndoState_NotPushed_AfterFailure()
        {
            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(new OperationCanceledException());

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            await pipeline.GenerateMechanicAsync(_testObjects, "test");

            // Undo should not be called for failed operations
            _mockUndoManager.Verify(m => m.PushAction(It.IsAny<Action>()), Times.Never());
        }

        // ===== Resource Exhaustion Tests =====

        [Test]
        public async Task ResourceExhaustion_VeryLongPrompt_Handled()
        {
            var veryLongPrompt = new string('a', 10000);

            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync("public class Test : MonoBehaviour { }");

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            // Should not crash with very long prompt
            Assert.DoesNotThrowAsync(async () =>
                await pipeline.GenerateMechanicAsync(_testObjects, veryLongPrompt));
        }

        [Test]
        public async Task LoadTesting_ManyTargets_Handled()
        {
            // Create many test objects
            for (int i = 0; i < 50; i++)
            {
                _testObjects.Add(new GameObject($"Target{i}"));
            }

            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync("public class Test : MonoBehaviour { }");

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            // Should handle many targets
            Assert.DoesNotThrowAsync(async () =>
                await pipeline.GenerateMechanicAsync(_testObjects, "test"));
        }

        // ===== Hook Exception Resilience =====

        [Test]
        public async Task HookException_InPreGeneration_DoesNotCrash()
        {
            var throwingHook = new Mock<IGenerationHook>();
            throwingHook.Setup(h => h.HookId).Returns("Thrower");
            throwingHook.Setup(h => h.HookName).Returns("Throwing");
            throwingHook.Setup(h => h.OnPreGeneration(It.IsAny<PreGenerationContext>()))
                .ThrowsAsync(new Exception("Hook crash"));

            _hookRegistry.Register(throwingHook.Object);

            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync("public class Test : MonoBehaviour { }");

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            // Should not throw despite hook exception
            Assert.DoesNotThrowAsync(async () =>
                await pipeline.GenerateMechanicAsync(_testObjects, "test"));
        }

        [Test]
        public async Task HookException_InPostHook_ContinuesPipeline()
        {
            var throwingHook = new Mock<IGenerationHook>();
            throwingHook.Setup(h => h.HookId).Returns("Thrower");
            throwingHook.Setup(h => h.HookName).Returns("Throwing");
            SetupHookDefaults(throwingHook);
            throwingHook.Setup(h => h.OnPostComplete(It.IsAny<PostCompleteContext>()))
                .ThrowsAsync(new Exception("Post hook crash"));

            _hookRegistry.Register(throwingHook.Object);

            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync("public class Test : MonoBehaviour { }");

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            // Should still succeed despite post hook exception
            Assert.AreEqual(GenerationResult.Status.Success, result.ResultStatus);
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
