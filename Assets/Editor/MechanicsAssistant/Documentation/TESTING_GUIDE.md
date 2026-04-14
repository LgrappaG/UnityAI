# Testing & Contribution Guide

This guide explains how to run tests and contribute to MechanicsAssistant.

## Running Tests

### In Unity Editor

**Method 1: Test Runner Window**
1. Open: `Window → General → Test Runner`
2. Click **EditMode** tab
3. Select tests by right-clicking:
   - Run All Tests
   - Run Selected
   - Run Failed
4. Mark failures as "Expected" if documenting known issues

**Method 2: Command Line (CI/CD)**
```bash
# Run all tests
unity -projectPath . -runTests -testPlatform editmode

# Run specific assembly
unity -projectPath . -runTests -testAssembly "MechanicsAssistant.Tests"
```

### Test Organization

```
Assets/Editor/MechanicsAssistant/Tests/
├── Core/
│   ├── MechanicGenerationPipelineTests.cs
│   ├── EndToEndGenerationTests.cs        [22 tests]
│   ├── ErrorResilienceTests.cs           [28 tests]
│   ├── CodeValidatorTests.cs             [10 tests]
│   ├── CodeSaverTests.cs
│   └── ... (other core tests)
├── LLM/
│   ├── OpenAIProviderTests.cs            [17 tests]
│   └── AnthropicProviderTests.cs         [18 tests]
├── Editor/
│   └── ApiKeyManagerTests.cs
├── Hooks/
│   ├── HookInterfaceTests.cs             [40+ tests]
│   ├── HookRegistryTests.cs              [50+ tests]
│   └── PipelineHookIntegrationTests.cs   [14 tests]
├── Examples/
│   └── ExampleHooksTests.cs              [26+ tests]
└── UI/
    └── UIIntegrationTests.cs             [16 tests]
```

---

## Test Coverage Goals

| Component | Current | Target |
|-----------|---------|--------|
| Core Pipeline | 95% | 95%+ |
| Services | 90% | 90%+ |
| Hooks | 95% | 95%+ |
| UI | 85% | 85%+ |
| **Overall** | **180+ tests** | **190+ tests** |

---

## Writing Tests

### Test Template

```csharp
using NUnit.Framework;
using System;
using System.Threading.Tasks;

namespace MechanicsAssistant.Tests.Core
{
    [TestFixture]
    public class MyComponentTests
    {
        private MyComponent _target;

        [SetUp]
        public void Setup()
        {
            _target = new MyComponent();
        }

        [TearDown]
        public void Teardown()
        {
            // Cleanup
        }

        // ===== Success Path =====
        [Test]
        public void MyMethod_WithValidInput_ReturnsExpected()
        {
            var input = validData;
            var result = _target.MyMethod(input);

            Assert.AreEqual(expected, result);
        }

        // ===== Error Path =====
        [Test]
        public void MyMethod_WithInvalidInput_ThrowsException()
        {
            Assert.Throws<ArgumentException>(
                () => _target.MyMethod(invalidData));
        }

        // ===== Async Pattern =====
        [Test]
        public async Task MyMethod_Async_Completes()
        {
            var result = await _target.MyMethodAsync(data);
            
            Assert.IsNotNull(result);
        }
    }
}
```

### Test Naming Convention

`[Component]_[Scenario]_[ExpectedBehavior]`

Examples:
- ✅ `Pipeline_LLMTimeout_ReturnsFailureWithMessage`
- ✅ `HookRegistry_DuplicateRegistration_ThrowsException`
- ✅ `CodeValidator_InvalidSyntax_ReturnsError`

### Mock Usage (Moq)

```csharp
// Create mock
var mockLlm = new Mock<ILLMProvider>();

// Setup behavior
mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
    .ReturnsAsync("public class Test : MonoBehaviour { }");

// Use in test
var pipeline = new MechanicGenerationPipeline(
    mockLlm.Object,
    mockApiKeyManager,
    mockUndoManager,
    hookRegistry);

var result = await pipeline.GenerateMechanicAsync(targets, "test");

// Verify calls
mockLlm.Verify(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()), Times.Once);
```

### Test Parameters Pattern

```csharp
[TestCase(5, 10)]        // 5 should add to 10 (result: 15)
[TestCase(-5, -10)]      // Negative numbers
[TestCase(0, 100)]       // Zero case
public void Add_WithValues_Returns(int a, int b)
{
    var result = calculator.Add(a, b);
    Assert.AreEqual(a + b, result);
}
```

---

## E2E Test Patterns

### Full Pipeline Test

```csharp
[Test]
public async Task Pipeline_FullGeneration_SucceedsWithValidInput()
{
    // Setup: Mock LLM, services
    var mockLlm = new Mock<ILLMProvider>();
    mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
        .ReturnsAsync("public class Jump : MonoBehaviour { void Start() { } }");
    
    var pipeline = new MechanicGenerationPipeline(
        mockLlm.Object,
        mockApiKeyManager,
        mockUndoManager,
        hookRegistry);

    // Execute
    var result = await pipeline.GenerateMechanicAsync(targets, "Jump mechanic");

    // Assert
    Assert.AreEqual(GenerationResult.Status.Success, result.ResultStatus);
    Assert.AreEqual("Jump", result.ClassName);
    Assert.Greater(result.AttachResults.Count, 0);
    Assert.True(result.AttachResults[0].Success);
}
```

### Error Scenario Test

```csharp
[Test]
public async Task Pipeline_WithTimeout_ReturnsGracefulError()
{
    // Setup: LLM times out
    var mockLlm = new Mock<ILLMProvider>();
    mockLlm.Setup(m => m.GenerateMechanic(It.IsAny<string>(), It.IsAny<string>()))
        .ThrowsAsync(new OperationCanceledException("Timeout"));
    
    var pipeline = new MechanicGenerationPipeline(
        mockLlm.Object,
        mockApiKeyManager,
        mockUndoManager,
        hookRegistry);

    // Execute
    var result = await pipeline.GenerateMechanicAsync(targets, "test");

    // Assert: Graceful failure
    Assert.AreEqual(GenerationResult.Status.Failed, result.ResultStatus);
    Assert.NotNull(result.ErrorMessage);
    Assert.DoesNotContain("Exception", result.ErrorMessage);  // User-friendly
}
```

---

## Coverage Measurement

### View Coverage in Visual Studio
1. Analyze → Run Code Analysis → Analyze and Generate Code Coverage
2. Review coverage reports

### Maintain >85% Coverage
- Run coverage reports locally
- Aim for 95% on core components
- Document exclusions (e.g., UI-specific code)

---

## Before Submitting Changes

### Code Review Checklist

- [ ] Tests pass locally (Edit Mode)
- [ ] New tests added for new functionality
- [ ] No warnings in compilation
- [ ] Following naming conventions
- [ ] Comments on non-obvious logic
- [ ] No hardcoded test data or credentials
- [ ] Error messages are user-friendly

### Quick Pre-Commit Tests

```bash
# Check code compiles
unity -projectPath . -buildTarget StandaloneWindows -executeMethod Build.StartBuild

# Run tests
unity -projectPath . -runTests -testPlatform editmode

# Check formatting
# (Use Visual Studio's Format Document)
```

---

## Common Test Scenarios

### Testing Async Methods

```csharp
[Test]
public async Task MyMethod_WithValidInput_CompletesSuccessfully()
{
    var result = await _target.MyMethodAsync(input);
    Assert.NotNull(result);
}
```

### Testing Exception Throwing

```csharp
[Test]
public void MyMethod_WithBadInput_ThrowsSyntacticallyRightException()
{
    var ex = Assert.Throws<ArgumentNullException>(
        () => _target.MyMethod(null));
    
    Assert.That(ex.ParamName, Is.EqualTo("input"));
}
```

### Testing Collections

```csharp
[Test]
public void GetItems_ReturnsNonEmptyList()
{
    var items = _target.GetItems();
    
    Assert.NotNull(items);
    Assert.Greater(items.Count, 0);
    Assert.That(items, Does.Contain(expectedItem));
}
```

### Testing with Setup/Teardown

```csharp
[SetUp]
public void Setup()
{
    // Run before each test
    _mockLlm = new Mock<ILLMProvider>();
    _pipeline = new MechanicGenerationPipeline(...);
}

[TearDown]
public void Teardown()
{
    // Run after each test
    // Cleanup resources
}
```

---

## Debugging Tests

### Add Console Output

```csharp
[Test]
public void MyTest()
{
    Debug.Log("Before operation");
    var result = _operation();
    Debug.Log($"Result: {result}");
    
    Assert.That(result, Is.EqualTo(expected));
}
```

### Step Through Test

1. Open Test Runner
2. Right-click test
3. Debug Selected
4. Set breakpoints in code
5. Step through execution

---

## CI/CD Integration

### GitHub Actions Example

```yaml
name: Tests
on: [push, pull_request]
jobs:
  test:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v2
      - uses: actions/setup-dotnet@v1
      - run: unity -projectPath . -runTests -testPlatform editmode
```

---

## Contribution Workflow

1. **Fork repository**
2. **Create feature branch**: `git checkout -b feature/my-feature`
3. **Write tests first** (TDD recommended)
4. **Implement feature** to pass tests
5. **Run all tests** locally
6. **Commit with clear message**: `git commit -m "feat: add my feature with tests"`
7. **Push and create pull request**
8. **Address review feedback**
9. **Merge when approved**

---

## Performance Testing

### Benchmark Template

```csharp
[Test]
public async Task Performance_GenerationTime_IsAcceptable()
{
    var sw = System.Diagnostics.Stopwatch.StartNew();
    
    var result = await pipeline.GenerateMechanicAsync(targets, "test");
    
    sw.Stop();
    
    // Should complete in <20 seconds (typical is 5-15s)
    Assert.Less(sw.ElapsedMilliseconds, 20000);
    Debug.Log($"Generation completed in {sw.ElapsedMilliseconds}ms");
}
```

---

## Resources

- **NUnit Framework**: https://docs.nunit.org/
- **Moq Library**: https://github.com/moq/moq4/wiki/Quickstart
- **Unity Test Framework**: https://docs.unity3d.com/Packages/com.unity.test-framework@latest

---

Questions? See [HOOKS_GUIDE.md](HOOKS_GUIDE.md) and [IMPLEMENTATION_GUIDE.md](IMPLEMENTATION_GUIDE.md) for more context.
