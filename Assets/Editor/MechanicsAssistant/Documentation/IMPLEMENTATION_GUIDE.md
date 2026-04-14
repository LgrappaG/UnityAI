# Implementation Guide

This guide explains how to extend MechanicsAssistant with custom features and integrations.

## Table of Contents

1. [Custom Hooks](#custom-hooks)
2. [LLM Providers](#llm-providers)
3. [Code Validation Rules](#code-validation-rules)
4. [Services Integration](#services-integration)

---

## Custom Hooks

### Why Hooks?

Hooks allow you to:
- **Validate** generation requests before expensive API calls
- **Inject** custom context (component info, scene data, etc.)
- **Monitor** generation pipeline for analytics/logging
- **Gate** operations (prevent attachment, trigger workflows)
- **React** to generation events for integration

### 7 Hook Stages

| Stage | Type | Use Case |
|-------|------|----------|
| **PreGeneration** | PRE | Validate prompt quality, reject invalid requests |
| **PreContext** | PRE | Inject scene/game-specific data |
| **PostCodeExtraction** | POST | Log/analyze extracted code |
| **PostValidation** | POST | React to code validity |
| **PostCategory** | POST | Organize code by custom categories |
| **PreAttachment** | PRE | Final validation before mutation |
| **PostComplete** | POST | Send metrics, trigger workflows |

### Implementing a Hook

```csharp
using MechanicsAssistant.Hooks;

public class MyCustomHook : GenerationHookBase
{
    public override string HookId => "MyHookId";
    public override string HookName => "My Custom Hook";

    // Called before LLM generation (can abort pipeline)
    public override async Task<HookResult<bool>> OnPreGeneration(PreGenerationContext context)
    {
        // Validate request
        if (context.UserPrompt.Length < 10)
            return HookResult<bool>.ErrorResult("Prompt too short");
        
        return HookResult<bool>.OkResult(true);
    }

    // Called before context building (can modify context)
    public override async Task<HookResult<Dictionary<string, object>>> OnPreContext(PreContextContext context)
    {
        // Inject our own context
        context.EnrichmentContext["customData"] = GetCustomData();
        
        return HookResult<Dictionary<string, object>>.OkResult(context.EnrichmentContext);
    }

    // ... implement other hook methods
}
```

### Registering Your Hook

```csharp
var hook = new MyCustomHook();
var registry = new HookRegistry();
registry.Register(hook);

var pipeline = new MechanicGenerationPipeline(
    llmProvider,
    apiKeyManager,
    undoManager,
    registry);  // Pass your registry with custom hooks
```

### Hook Best Practices

1. **PRE-Hooks**: Validate early and return false to reject
2. **POST-Hooks**: Never throw exceptions, always return success
3. **Context**: Never erase existing context, only add to it
4. **Performance**: Don't block on slow operations
5. **Logging**: Use Debug.Log for troubleshooting

See [HOOKS_GUIDE.md](HOOKS_GUIDE.md) for detailed examples.

---

## LLM Providers

### Implementing a New Provider

```csharp
using MechanicsAssistant.LLM;

public class MyLLMProvider : ILLMProvider
{
    private string _apiKey;

    public string ProviderName => "MyLLM";

    public MyLLMProvider(string apiKey)
    {
        _apiKey = apiKey;
    }

    public async Task<string> GenerateMechanic(string prompt, string context)
    {
        // Call your LLM API
        // Handle timeouts and retries
        // Return C# code as string
        
        var response = await CallYourLLMAPI(prompt);
        return ExtractCodeFromResponse(response);
    }

    public async Task<bool> ValidateConnectionAsync()
    {
        // Test API connectivity
        try
        {
            await CallYourLLMAPI("test");
            return true;
        }
        catch
        {
            return false;
        }
    }

    public List<string> GetAvailableModels()
    {
        return new List<string> { "model-1", "model-2" };
    }

    public string GetCurrentModel() => _currentModel;
    public void SetModel(string modelName) { _currentModel = modelName; }
    public void SetTimeout(int seconds) { _timeout = seconds; }
}
```

### Requirements

- Implement `ILLMProvider` interface
- Handle API timeouts (default 30s)
- Implement retry logic (recommended: exponential backoff)
- Return plain C# code (no markdown wrapper)
- Classify errors (auth, rate-limit, server, network)

### Using Custom Provider

```csharp
var myProvider = new MyLLMProvider(apiKey);
var pipeline = new MechanicGenerationPipeline(
    myProvider,  // Use your provider
    apiKeyManager,
    undoManager,
    hookRegistry);
```

---

## Code Validation Rules

### Adding Custom Validation

```csharp
// In CodeValidator.cs, add to Validate() method:

// Check for your custom constraint
if (code.Contains("Application.Quit"))
{
    errors.Add("Code contains Application.Quit");
    return new CodeValidationResult { IsValid = false, Errors = errors };
}
```

### Validation Checklist

- ✓ Must inherit from MonoBehaviour
- ✓ Must be public class
- ✓ Must have balanced braces
- ✓ Must not use Destroy in Update (performance)
- ✓ Must not use hardcoded string animator parameters
- ✓ Add your domain-specific rules here

---

## Services Integration

### Code Categorization

Extend `CategoryDetector` to support your game's categories:

```csharp
public static MechanicCategory DetectCategory(string code)
{
    if (code.Contains("Physics.gravity"))
        return MechanicCategory.Gravity;
    
    if (code.Contains("myGame.CustomEvent"))
        return MechanicCategory.CustomCategory;
    
    // ... add your categories
}
```

### Asset Organization

Customize code generation folder structure in `CodeSaver`:

```csharp
public static string GetCategoryFolder(MechanicCategory category)
{
    return category switch
    {
        MechanicCategory.Movement => "Assets/Generated/Movement",
        MechanicCategory.MyCategory => "Assets/Generated/MyCategory",
        _ => "Assets/Generated/Other"
    };
}
```

### Undo/Redo Integration

Track generation actions for undo:

```csharp
_undoManager.PushAction(() =>
{
    // Cleanup: remove generated file and detach component
    AssetDatabase.DeleteAsset(scriptPath);
    foreach (var target in targets)
        Object.DestroyImmediate(target.GetComponent(scriptType));
});
```

---

## Testing Your Extensions

### Unit Test Template

```csharp
[TestFixture]
public class MyExtensionTests
{
    [Test]
    public void MyFeature_WithValidInput_ReturnsExpectedResult()
    {
        var target = new MyExtension();
        var result = target.DoSomething(validInput);
        
        Assert.AreEqual(expected, result);
    }

    [Test]
    public void MyFeature_WithInvalidInput_ReturnsError()
    {
        var target = new MyExtension();
        Assert.Throws<ArgumentException>(
            () => target.DoSomething(invalidInput));
    }
}
```

### Integration Test with Pipeline

```csharp
[Test]
public async Task Pipeline_WithMyExtension_Works()
{
    var hook = new MyHook();
    var registry = new HookRegistry();
    registry.Register(hook);

    var pipeline = new MechanicGenerationPipeline(
        mockLlm,
        mockApiKeyManager,
        mockUndoManager,
        registry);

    var result = await pipeline.GenerateMechanicAsync(targets, "prompt");

    Assert.AreEqual(GenerationResult.Status.Success, result.ResultStatus);
}
```

---

## Performance Considerations

- **LLM Timeout**: Default 30s, configurable
- **Code Generation**: <100ms (excluding API)
- **File Operations**: Keep atomic and resilient
- **Memory**: Hooks shouldn't store large arrays
- **Network**: Implement retry with backoff

---

## Security Guidelines

1. **API Keys**: Never hardcode, use secure storage
2. **Code Validation**: Always validate generated code before attachment
3. **File Operations**: Verify paths before read/write
4. **Network**: Use HTTPS only
5. **Logging**: Don't log API keys or credentials

---

## API Reference

### Core Classes

**MechanicGenerationPipeline**
- `GenerateMechanicAsync(targets, prompt)` - Main entry point
- Constructor: `(llmProvider, apiKeyManager, undoManager, hookRegistry)`

**HookRegistry**
- `Register(hook)` - Add custom hook
- `Unregister(hook)` - Remove hook
- `GetAll()` - Get all registered hooks

**ILLMProvider**
- `GenerateMechanic(prompt, context)` - Generate code
- `ValidateConnectionAsync()` - Test connectivity
- `GetAvailableModels()` - List models
- `SetModel(name)` - Select model
- `SetTimeout(seconds)` - Set timeout

---

For detailed examples, see [HOOKS_GUIDE.md](HOOKS_GUIDE.md) and test files in `Assets/Editor/MechanicsAssistant/Tests/`.
