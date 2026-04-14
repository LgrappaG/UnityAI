using NUnit.Framework;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using MechanicsAssistant.Core;
using Moq;

namespace MechanicsAssistant.Tests.Core
{
    [TestFixture]
    public class MechanicGenerationPipelineTests
    {
        private MechanicGenerationPipeline _pipeline;
        private Mock<ILLMProvider> _mockLlmProvider;
        private Mock<ApiKeyManager> _mockApiKeyManager;
        private UndoManager _undoManager;
        private List<GameObject> _testObjects;

        [SetUp]
        public void Setup()
        {
            // Create mock providers
            _mockLlmProvider = new Mock<ILLMProvider>();
            _mockApiKeyManager = new Mock<ApiKeyManager>();
            _undoManager = new UndoManager(5);

            // Create test GameObjects
            _testObjects = new List<GameObject>
            {
                new GameObject("TestObject1"),
                new GameObject("TestObject2")
            };

            // Initialize pipeline
            _pipeline = new MechanicGenerationPipeline(
                _mockLlmProvider.Object,
                _mockApiKeyManager.Object,
                _undoManager
            );
        }

        [TearDown]
        public void Cleanup()
        {
            foreach (var obj in _testObjects)
            {
                if (obj != null)
                    Object.DestroyImmediate(obj);
            }
        }

        [Test]
        public async Task GenerateMechanicAsync_ValidInput_ReturnsSuccessResult()
        {
            // Arrange
            string userPrompt = "Create a simple test mechanic";
            var generatedCode = @"
using UnityEngine;

public class TestMechanic : MonoBehaviour
{
    void Start() { Debug.Log(""Ready""); }
}";

            _mockApiKeyManager.Setup(m => m.GetApiKey()).Returns("test-key");
            _mockLlmProvider.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync($"```csharp\n{generatedCode}\n```");

            // Act
            var result = await _pipeline.GenerateMechanicAsync(_testObjects, userPrompt);

            // Assert
            Assert.AreEqual(MechanicGenerationPipeline.GenerationResult.Status.Success, result.ResultStatus, "Should return Success");
            Assert.IsNotNull(result.ClassName, "Should extract class name");
            Assert.AreEqual("TestMechanic", result.ClassName, "Class name should match");
            Assert.IsNotNull(result.ScriptPath, "Should have script path");
            Assert.IsNotEmpty(result.AttachResults, "Should have attach results");
        }

        [Test]
        public async Task GenerateMechanicAsync_NoSelection_ReturnsFailed()
        {
            // Arrange
            var emptySelection = new List<GameObject>();
            string userPrompt = "Create a mechanic";

            // Act
            var result = await _pipeline.GenerateMechanicAsync(emptySelection, userPrompt);

            // Assert
            Assert.AreEqual(MechanicGenerationPipeline.GenerationResult.Status.Failed, result.ResultStatus, "Should return Failed");
            Assert.That(
                result.ErrorMessage,
                Contains.Substring("selected"),
                "Error message should mention selection"
            );
        }

        [Test]
        public async Task GenerateMechanicAsync_NoApiKey_ReturnsFailed()
        {
            // Arrange
            _mockApiKeyManager.Setup(m => m.GetApiKey()).Returns((string)null);
            string userPrompt = "Create a mechanic";

            // Act
            var result = await _pipeline.GenerateMechanicAsync(_testObjects, userPrompt);

            // Assert
            Assert.AreEqual(MechanicGenerationPipeline.GenerationResult.Status.Failed, result.ResultStatus, "Should return Failed");
            Assert.That(
                result.ErrorMessage,
                Contains.Substring("API key"),
                "Error message should mention API key"
            );
        }

        [Test]
        public async Task GenerateMechanicAsync_EmptyLlmResponse_ReturnsFailed()
        {
            // Arrange
            _mockApiKeyManager.Setup(m => m.GetApiKey()).Returns("test-key");
            _mockLlmProvider.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync("");

            // Act
            var result = await _pipeline.GenerateMechanicAsync(_testObjects, "Create a mechanic");

            // Assert
            Assert.AreEqual(MechanicGenerationPipeline.GenerationResult.Status.Failed, result.ResultStatus, "Should return Failed");
            Assert.That(
                result.ErrorMessage,
                Contains.Substring("empty"),
                "Error message should mention empty response"
            );
        }

        [Test]
        public async Task GenerateMechanicAsync_InvalidCode_ReturnsFailed()
        {
            // Arrange
            _mockApiKeyManager.Setup(m => m.GetApiKey()).Returns("test-key");
            // Return code without class declaration (invalid)
            _mockLlmProvider.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync("```csharp\nint x = 5;\n```");

            // Act
            var result = await _pipeline.GenerateMechanicAsync(_testObjects, "Create a mechanic");

            // Assert
            Assert.AreEqual(MechanicGenerationPipeline.GenerationResult.Status.Failed, result.ResultStatus, "Should return Failed");
            Assert.That(
                result.ErrorMessage,
                Contains.Substring("validation"),
                "Error message should mention validation failure"
            );
        }

        [Test]
        public async Task GenerateMechanicAsync_MultipleTargets_RecordsUndoActions()
        {
            // Arrange
            var generatedCode = @"
using UnityEngine;

public class MultiTargetMechanic : MonoBehaviour
{
    void Start() { }
}";

            _mockApiKeyManager.Setup(m => m.GetApiKey()).Returns("test-key");
            _mockLlmProvider.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync($"```csharp\n{generatedCode}\n```");

            int initialHistoryCount = _undoManager.GetHistoryCount();

            // Act
            var result = await _pipeline.GenerateMechanicAsync(_testObjects, "Create mechanic");

            // Assert - Should record undo actions for each successful attachment
            int finalHistoryCount = _undoManager.GetHistoryCount();
            Assert.Greater(
                finalHistoryCount,
                initialHistoryCount,
                "Should record undo actions for attachments"
            );
        }

        [Test]
        public async Task GenerateMechanicAsync_IncludesContextInPrompt_CallsLlmWithEnrichedPrompt()
        {
            // Arrange
            var generatedCode = @"
using UnityEngine;

public class ContextualMechanic : MonoBehaviour
{
    void Start() { }
}";

            _mockApiKeyManager.Setup(m => m.GetApiKey()).Returns("test-key");
            _mockLlmProvider.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync($"```csharp\n{generatedCode}\n```");

            string userPrompt = "Create a mechanic";

            // Act
            await _pipeline.GenerateMechanicAsync(_testObjects, userPrompt);

            // Assert - Verify LLM was called with enriched prompt containing context
            _mockLlmProvider.Verify(
                m => m.GenerateMechanic(It.Is<string>(p => p.Contains("TestObject1") || p.Contains("context")), It.IsAny<string>()),
                Times.Once,
                "LLM should be called with enriched prompt containing object context"
            );
        }

        [Test]
        public async Task GenerateMechanicAsync_GeneratedCodeIsPreserved()
        {
            // Arrange
            var generatedCode = @"
using UnityEngine;

public class CodePreserveMechanic : MonoBehaviour
{
    void Start() { Debug.Log(""Test""); }
}";

            _mockApiKeyManager.Setup(m => m.GetApiKey()).Returns("test-key");
            _mockLlmProvider.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync($"```csharp\n{generatedCode}\n```");

            // Act
            var result = await _pipeline.GenerateMechanicAsync(_testObjects, "Create mechanic");

            // Assert
            Assert.IsNotNull(result.GeneratedCode, "Generated code should be preserved");
            Assert.That(
                result.GeneratedCode,
                Contains.Substring("CodePreserveMechanic"),
                "Generated code should contain the actual code"
            );
        }

        [Test]
        public async Task GenerateMechanicAsync_CategoryDetectionWorks()
        {
            // Arrange - Code with physics keywords
            var generatedCode = @"
using UnityEngine;

public class PhysicsMechanic : MonoBehaviour
{
    void FixedUpdate()
    {
        GetComponent<Rigidbody>().AddForce(Vector3.up * 10f);
    }
}";

            _mockApiKeyManager.Setup(m => m.GetApiKey()).Returns("test-key");
            _mockLlmProvider.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync($"```csharp\n{generatedCode}\n```");

            // Act
            var result = await _pipeline.GenerateMechanicAsync(_testObjects, "Create physics mechanic");

            // Assert
            Assert.AreEqual("Physics", result.Category, "Should detect Physics category from code");
        }

        [Test]
        public async Task GenerateMechanicAsync_ConstructorValidation_ThrowsOnNullProvider()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => new MechanicGenerationPipeline(null, _mockApiKeyManager.Object, _undoManager),
                "Constructor should throw when LLM provider is null"
            );
        }

        [Test]
        public async Task GenerateMechanicAsync_ConstructorValidation_ThrowsOnNullApiKeyManager()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => new MechanicGenerationPipeline(_mockLlmProvider.Object, null, _undoManager),
                "Constructor should throw when API key manager is null"
            );
        }

        [Test]
        public async Task GenerateMechanicAsync_ConstructorValidation_ThrowsOnNullUndoManager()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => new MechanicGenerationPipeline(_mockLlmProvider.Object, _mockApiKeyManager.Object, null),
                "Constructor should throw when undo manager is null"
            );
        }

        [Test]
        public async Task GenerateMechanicAsync_ProperErrorMessageOnCompilationFailure()
        {
            // Arrange - Return code that won't compile (syntax error)
            var badCode = @"
public class BadSyntax : MonoBehaviour
{
    void Start( // Missing closing paren
    {
    }
}";

            _mockApiKeyManager.Setup(m => m.GetApiKey()).Returns("test-key");
            _mockLlmProvider.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync($"```csharp\n{badCode}\n```");

            // Act
            var result = await _pipeline.GenerateMechanicAsync(_testObjects, "Create mechanic");

            // Assert
            Assert.AreEqual(MechanicGenerationPipeline.GenerationResult.Status.Failed, result.ResultStatus, "Should return Failed");
            Assert.That(
                result.ErrorMessage,
                Contains.Substring("valid"),
                "Error message should address validation issue"
            );
        }
    }
}
