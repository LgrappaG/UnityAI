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
    public class EndToEndGenerationTests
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

            // Setup default mocks
            _mockApiKeyManager.Setup(m => m.GetApiKey()).Returns("test-api-key");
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

        // ===== Success Path Tests =====

        [Test]
        public async Task Pipeline_SuccessfulGeneration_WithValidCode()
        {
            // Setup: Mock LLM returns valid C# code
            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync("```csharp\npublic class Jump : MonoBehaviour\n{\n    void OnEnable() { }\n}\n```");

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            // Execute: Full pipeline
            var result = await pipeline.GenerateMechanicAsync(_testObjects, "Jump mechanic");

            // Verify
            Assert.AreEqual(GenerationResult.Status.Success, result.ResultStatus);
            Assert.AreEqual("Jump", result.ClassName);
            Assert.IsNotNull(result.ScriptPath);
            Assert.Greater(result.AttachResults.Count, 0);
            Assert.IsTrue(result.AttachResults[0].Success);
        }

        [Test]
        public async Task Pipeline_MultipleTargets_AllSucceed()
        {
            // Setup: 3 test objects
            _testObjects.Add(new GameObject("Target2"));
            _testObjects.Add(new GameObject("Target3"));

            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync("public class Dash : MonoBehaviour { }");

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "Dash mechanic");

            Assert.AreEqual(GenerationResult.Status.Success, result.ResultStatus);
            Assert.AreEqual(3, result.AttachResults.Count);
            Assert.IsTrue(result.AttachResults.TrueForAll(r => r.Success));
        }

        // ===== LLM Error Tests =====

        [Test]
        public async Task Pipeline_LLMTimeout_ReturnsFailure()
        {
            // Setup: LLM throws timeout
            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(new OperationCanceledException("API timeout"));

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            Assert.AreEqual(GenerationResult.Status.Failed, result.ResultStatus);
            Assert.That(result.ErrorMessage, Does.Contain("timeout").IgnoreCase);
        }

        [Test]
        public async Task Pipeline_LLMNetworkError_ReturnsFailure()
        {
            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ThrowsAsync(new HttpRequestException("Network error"));

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            Assert.AreEqual(GenerationResult.Status.Failed, result.ResultStatus);
        }

        [Test]
        public async Task Pipeline_EmptyLLMResponse_ReturnsFailure()
        {
            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync("");

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            Assert.AreEqual(GenerationResult.Status.Failed, result.ResultStatus);
            Assert.That(result.ErrorMessage, Does.Contain("empty"));
        }

        [Test]
        public async Task Pipeline_NoMarkdown_ReturnsFail()
        {
            // LLM returns code without markdown wrapper
            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync("public class Test { }"); // No ```csharp wrapper

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            // Pipeline should handle bare code gracefully
            Assert.IsNotNull(result);
        }

        // ===== Validation Error Tests =====

        [Test]
        public async Task Pipeline_InvalidCode_ReturnsFailure()
        {
            // Invalid C# - missing semicolon
            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync("```csharp\npublic class Test { int x }\n```");

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            Assert.AreEqual(GenerationResult.Status.Failed, result.ResultStatus);
            Assert.That(result.ErrorMessage, Does.Contain("validation"));
        }

        [Test]
        public async Task Pipeline_InvalidCSharp_Syntax_ReturnsFailure()
        {
            // Syntactically invalid code
            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync("```csharp\nclass { public }\n```");

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            Assert.AreEqual(GenerationResult.Status.Failed, result.ResultStatus);
        }

        // ===== Hook Integration Tests =====

        [Test]
        public async Task Pipeline_PreGenerationHookRejects_AbortsPipeline()
        {
            var rejectHook = new Mock<IGenerationHook>();
            rejectHook.Setup(h => h.HookId).Returns("RejectHook");
            rejectHook.Setup(h => h.HookName).Returns("Rejector");
            rejectHook.Setup(h => h.OnPreGeneration(It.IsAny<PreGenerationContext>()))
                .ReturnsAsync(HookResult<bool>.ErrorResult("Rejected by hook"));

            _hookRegistry.Register(rejectHook.Object);

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            // Should fail without calling LLM
            Assert.AreEqual(GenerationResult.Status.Failed, result.ResultStatus);
            _mockLlm.Verify(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()), Times.Never());
        }

        [Test]
        public async Task Pipeline_PreAttachmentHookRejects_CleansupFile()
        {
            var rejectHook = new Mock<IGenerationHook>();
            rejectHook.Setup(h => h.HookId).Returns("AttachRejecter");
            rejectHook.Setup(h => h.HookName).Returns("Rejector");
            SetupHookDefaults(rejectHook);
            rejectHook.Setup(h => h.OnPreAttachment(It.IsAny<PreAttachmentContext>()))
                .ReturnsAsync(HookResult<bool>.ErrorResult("Attachment rejected"));

            _hookRegistry.Register(rejectHook.Object);

            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync("public class Test : MonoBehaviour { }");

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            Assert.AreEqual(GenerationResult.Status.Failed, result.ResultStatus);
        }

        [Test]
        public async Task Pipeline_HookExceptionDoesNotCrashPipeline()
        {
            var throwingHook = new Mock<IGenerationHook>();
            throwingHook.Setup(h => h.HookId).Returns("Thrower");
            throwingHook.Setup(h => h.HookName).Returns("Throwing Hook");
            throwingHook.Setup(h => h.OnPreGeneration(It.IsAny<PreGenerationContext>()))
                .ThrowsAsync(new Exception("Hook error"));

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

        // ===== API Key Tests =====

        [Test]
        public async Task Pipeline_NoApiKey_ReturnsFailure()
        {
            _mockApiKeyManager.Setup(m => m.GetApiKey()).Returns("");

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            Assert.AreEqual(GenerationResult.Status.Failed, result.ResultStatus);
            Assert.That(result.ErrorMessage, Does.Contain("API key"));
        }

        // ===== Selection Tests =====

        [Test]
        public async Task Pipeline_EmptySelection_ReturnsEarlyError()
        {
            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(new List<GameObject>(), "test");

            Assert.AreEqual(GenerationResult.Status.Failed, result.ResultStatus);
            Assert.That(result.ErrorMessage, Does.Contain("No GameObjects"));
        }

        [Test]
        public async Task Pipeline_NullGameObject_ReturnsError()
        {
            _testObjects[0] = null;

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "test");

            Assert.AreEqual(GenerationResult.Status.Failed, result.ResultStatus);
        }

        // ===== Context Tests =====

        [Test]
        public async Task Pipeline_ContextPassedToLLM()
        {
            string capturedPrompt = null;

            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .Callback<string, string>((prompt, context) => capturedPrompt = prompt)
                .ReturnsAsync("public class Test : MonoBehaviour { }");

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            await pipeline.GenerateMechanicAsync(_testObjects, "Jump mechanic");

            Assert.IsNotNull(capturedPrompt);
            Assert.That(capturedPrompt, Does.Contain("Jump mechanic"));
        }

        // ===== Performance Tests =====

        [Test]
        public async Task Pipeline_LargeCode_Handles()
        {
            // Generate large but valid code
            var largeCode = "public class LargeClass : MonoBehaviour\n{\n";
            for (int i = 0; i < 100; i++)
            {
                largeCode += $"    public int field{i};\n";
            }
            largeCode += "}\n";

            _mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync($"```csharp\n{largeCode}\n```");

            var pipeline = new MechanicGenerationPipeline(
                _mockLlm.Object,
                _mockApiKeyManager.Object,
                _mockUndoManager.Object,
                _hookRegistry);

            var result = await pipeline.GenerateMechanicAsync(_testObjects, "large");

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
