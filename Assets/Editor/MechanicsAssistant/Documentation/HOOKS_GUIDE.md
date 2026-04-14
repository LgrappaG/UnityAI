# MechanicsAssistant Hooks System Guide

## Overview

The MechanicsAssistant hooks system provides **extensibility without core modification**. Hooks are callback points that allow external systems to:

- **Validate** requests before generation starts
- **Inject context** to improve code generation quality
- **Monitor** pipeline execution for debugging/analytics
- **Gate** critical operations (accept/reject before mutation)
- **React** to pipeline events for integration

---

## Hook Architecture

### 7 Hook Stages

The pipeline fires hooks at 7 natural checkpoint stages, divided into **PRE** (validation/gating) and **POST** (informational/reactive) categories:

| Stage | Type | When | Purpose | Can Abort? |
|-------|------|------|---------|-----------|
| **1. PreGeneration** | PRE | Before LLM call | Validate request early | ✓ Yes |
| **2. PreContext** | PRE | Before prompt building | Inject/modify context | ✗ No (informational) |
| **3. PostCodeExtraction** | POST | After code parsing | React to extracted code | ✗ No |
| **4. PostValidation** | POST | After syntax check | React to validation result | ✗ No |
| **5. PostCategory** | POST | After categorization | React to detected category | ✗ No |
| **6. PreAttachment** | PRE | Before attaching script | Final validation before mutation | ✓ Yes |
| **7. PostComplete** | POST | After pipeline ends | Cleanup/logging/integration | ✗ No |

**Key distinction:**
- **PRE hooks** control pipeline flow: returning `false` aborts the pipeline
- **POST hooks** are purely informational: failures don't affect pipeline

---

## Implementing Custom Hooks

### 1. Inherit from GenerationHookBase

```csharp
using MechanicsAssistant.Hooks;

public class MyCustomHook : GenerationHookBase
{
    public override string HookId => "MyCustomHook";
    public override string HookName => "My Custom Hook";
    
    // Implement any/all of 7 hook methods
}
```

### 2. Implement Hook Methods

Override any/all of these methods in your hook class:

```csharp
// Stage 1: Validate early
public override async Task<HookResult<bool>> OnPreGeneration(PreGenerationContext context)
{
    // Return false to reject:
    if (someValidationFails)
        return HookResult<bool>.ErrorResult("Validation failed: reason here");
    
    return HookResult<bool>.OkResult(true);
}

// Stage 2: Inject/modify context
public override async Task<HookResult<Dictionary<string, object>>> OnPreContext(PreContextContext context)
{
    context.EnrichmentContext["myCustomKey"] = "myValue";
    return HookResult<Dictionary<string, object>>.OkResult(context.EnrichmentContext);
}

// Stage 3: React to extracted code
public override async Task<HookResult<string>> OnPostCodeExtraction(PostCodeContext context)
{
    var code = context.ExtractedCode;  // Parse/analyze code here
    return HookResult<string>.OkResult(code);  // Or ErrorResult() if issue detected
}

// Stage 4: React to validation
public override async Task<HookResult<HookUnit>> OnPostValidation(PostValidationContext context)
{
    if (!context.IsValid)
        Debug.LogWarning($"Code has errors: {context.ValidationErrors}");
    return HookResult<HookUnit>.VoidResult();
}

// Stage 5: React to categorization
public override async Task<HookResult<HookUnit>> OnPostCategory(PostCategoryContext context)
{
    Debug.Log($"Categorized as: {context.DetectedCategory}");
    return HookResult<HookUnit>.VoidResult();
}

// Stage 6: Final validation before mutation
public override async Task<HookResult<bool>> OnPreAttachment(PreAttachmentContext context)
{
    // Last chance to reject before GameObjects are modified
    if (shouldPreventAttachment)
        return HookResult<bool>.ErrorResult("Cannot attach due to X");
    
    return HookResult<bool>.OkResult(true);
}

// Stage 7: React to completion
public override async Task<HookResult<HookUnit>> OnPostComplete(PostCompleteContext context)
{
    if (context.Status == PostCompleteContext.CompletionStatus.Success)
        Debug.Log($"Successfully created {context.ClassName}");
    
    return HookResult<HookUnit>.VoidResult();
}
```

### 3. Register Your Hook

```csharp
// Create instance
var myHook = new MyCustomHook();

// Register with pipeline
var pipeline = new MechanicGenerationPipeline(llmProvider, apiKeyManager, undoManager);
pipeline.HookRegistry.Register(myHook);

// Generate - hook will fire during pipeline
await pipeline.GenerateMechanicAsync(selectedObjects, userPrompt);
```

---

## Context Classes

Each hook receives a context object with pipeline data relevant to that stage:

### PreGenerationContext
```csharp
public List<GameObject> TargetObjects { get; }      // GameObjects to attach to
public string UserPrompt { get; }                    // Natural language request
public DateTime StartTime { get; }                   // When generation started
```

### PreContextContext
```csharp
public List<GameObject> TargetObjects { get; }      // Same targets
public string UserPrompt { get; }                    // Same prompt
public Dictionary<string, object> EnrichmentContext { get; }  // Context to be injected - MODIFIABLE
```

### PostCodeContext
```csharp
public string ExtractedCode { get; }                // Parsed C# code
public string OriginalLlmResponse { get; }          // Raw LLM response
public string LlmProvider { get; }                  // "OpenAI", etc.
public DateTime ExtractionTime { get; }             // When code was extracted
```

### PostValidationContext
```csharp
public string Code { get; }                         // Generated code
public bool IsValid { get; }                        // Validation passed?
public string ValidationErrors { get; }             // Error details if invalid
```

### PostCategoryContext
```csharp
public string DetectedCategory { get; }             // "Movement", "Combat", etc.
public string Code { get; }                         // Generated code
public string ClassName { get; }                    // Extracted class name
```

### PreAttachmentContext
```csharp
public List<GameObject> TargetObjects { get; }      // Targets to attach to
public Type GeneratedScriptType { get; }            // Compiled script type
public string ScriptPath { get; }                   // Where script was saved
public string ClassName { get; }                    // Class name
```

### PostCompleteContext
```csharp
public CompletionStatus Status { get; }             // Success/PartialSuccess/Failed
public string ClassName { get; }                    // Generated class name
public string ScriptPath { get; }                   // Save location
public int SuccessfulAttachments { get; }           // Attach count
public int TotalAttachments { get; }                // Total targets
public string ErrorMessage { get; }                 // Error if failed
public TimeSpan TotalDuration { get; }              // Total generation time
```

---

## HookResult<T>

All hook methods return `HookResult<T>` - a generic wrapper with three forms:

### Factory Methods

```csharp
// Success result with value
var result = HookResult<string>.OkResult("my value");

// Error result (aborts PRE-hooks)
var result = HookResult<bool>.ErrorResult("Reason for rejection");

// Void result (for hooks returning no value)
var result = HookResult<HookUnit>.VoidResult();

// Error void result
var result = HookResult<HookUnit>.VoidErrorResult("Error message");
```

### Properties

```csharp
result.Success;       // true/false
result.Value;         // T value (or HookUnit for void-like returns)
result.ErrorMessage;  // error string (empty if successful)
```

---

## Best Practices

### 1. Hook IDs Must Be Unique

```csharp
// ✓ Good
public override string HookId => "MyUniqueHookId";

// ✗ Bad - will throw InvalidOperationException
public override string HookId => "Logger";  // Too generic
```

### 2. PRE-Hooks: Reject Early

PRE-hooks should be gatekeeping - validate and reject invalid requests before expensive operations:

```csharp
public override async Task<HookResult<bool>> OnPreGeneration(PreGenerationContext context)
{
    // ✓ Good - reject early with clear error
    if (context.TargetObjects.Count > 50)
        return HookResult<bool>.ErrorResult("Too many targets (max 50)");
    
    // ✗ Bad - allow bad request, try to fix downstream
    return HookResult<bool>.OkResult(true);  // Then log warning in PostComplete
}
```

### 3. POST-Hooks: Never Crash

POST-hooks are purely informational. Errors should be caught and logged, not propagated:

```csharp
public override async Task<HookResult<HookUnit>> OnPostValidation(PostValidationContext context)
{
    try
    {
        // Expensive operation that might fail
        var analytics = PerformDeepAnalysis(context.Code);
    }
    catch (Exception ex)
    {
        // ✓ Good - log and continue (pipeline still succeeds)
        Debug.LogWarning($"Analytics failed: {ex.Message}");
    }
    
    // Always return success for POST-hooks
    return HookResult<HookUnit>.VoidResult();
}
```

### 4. Context Modification Is Additive

PreContext hook can **add/modify** context, but should respect existing entries:

```csharp
public override async Task<HookResult<Dictionary<string, object>>> OnPreContext(PreContextContext context)
{
    // ✓ Good - add new keys, don't erase existing
    context.EnrichmentContext["myKey"] = "myValue";
    
    // ✗ Bad - destroys context from other hooks
    context.EnrichmentContext.Clear();  // DON'T DO THIS
    context.EnrichmentContext = new Dictionary<string, object>();  // DON'T DO THIS
    
    return HookResult<Dictionary<string, object>>.OkResult(context.EnrichmentContext);
}
```

### 5. Don't Block/Await Long Operations

Hooks run synchronously with the pipeline. Long operations will block the UI:

```csharp
// ✗ Bad - will freeze UI for 10 seconds
public override async Task<HookResult<bool>> OnPreGeneration(PreGenerationContext context)
{
    System.Threading.Thread.Sleep(10000);  // BLOCKS!
    return HookResult<bool>.OkResult(true);
}

// ✓ Good - emit event and return immediately
public override async Task<HookResult<bool>> OnPreGeneration(PreGenerationContext context)
{
    // Fire off async work, don't wait
    _ = SendTelemetryAsync(context);  // Fire and forget
    return HookResult<bool>.OkResult(true);
}
```

### 6. Thread Safety

If accessing shared state, use locks:

```csharp
private readonly object _lockObject = new object();

public override async Task<HookResult<HookUnit>> OnPostComplete(PostCompleteContext context)
{
    lock (_lockObject)
    {
        _completionCount++;  // Protect shared state
    }
    
    return HookResult<HookUnit>.VoidResult();
}
```

---

## Example Implementations

### Example 1: Logging Hook

See `LoggingHook.cs` - demonstrates:
- Implementing all 7 hook methods
- Tracking events during pipeline execution
- Logging at each stage with context data
- Safe to use in production

### Example 2: Validation Hook

See `ValidationHook.cs` - demonstrates:
- PRE-hook validation gating
- Custom validation rules (prompt length, target count, naming)
- Early rejection with clear error messages
- How to control pipeline execution

### Example 3: Context Enricher Hook

See `ContextEnricherHook.cs` - demonstrates:
- Injecting custom context data into enrichment dictionary
- Collecting component metadata
- Hierarchy analysis
- Improving LLM prompt quality through rich context

---

## Testing Hooks

### Unit Testing

```csharp
[Test]
public async Task MyHook_RejectsInvalidInput()
{
    var hook = new MyCustomHook();
    var context = new PreGenerationContext(new List<GameObject>(), "");
    
    var result = await hook.OnPreGeneration(context);
    
    Assert.IsFalse(result.Success);
    Assert.That(result.ErrorMessage, Does.Contain("expected error"));
}
```

### Integration Testing

```csharp
[Test]
public async Task Pipeline_WithMyHook_ProducesExpectedResult()
{
    var hook = new MyCustomHook();
    var registry = new HookRegistry();
    registry.Register(hook);
    
    var pipeline = new MechanicGenerationPipeline(
        mockLlmProvider, mockApiKey, mockUndo, registry);
    
    var result = await pipeline.GenerateMechanicAsync(targets, "Jump mechanic");
    
    Assert.AreEqual(GenerationResult.Status.Success, result.ResultStatus);
}
```

---

## Common Patterns

### Pattern 1: Conditional Generation

```csharp
public class GateKeeperHook : GenerationHookBase
{
    public override string HookId => "GateKeeperHook";
    public override string HookName => "Gate Keeper";

    private bool _allowGeneration = true;

    public override async Task<HookResult<bool>> OnPreGeneration(PreGenerationContext context)
    {
        if (!_allowGeneration)
            return HookResult<bool>.ErrorResult("Generation disabled");
        
        return HookResult<bool>.OkResult(true);
    }
}
```

### Pattern 2: Analytics Collection

```csharp
public class AnalyticsHook : GenerationHookBase
{
    public override string HookId => "AnalyticsHook";
    public override string HookName => "Analytics Collector";

    public override async Task<HookResult<HookUnit>> OnPostComplete(PostCompleteContext context)
    {
        var analyticsData = new
        {
            className = context.ClassName,
            status = context.Status.ToString(),
            duration = context.TotalDuration.TotalMilliseconds,
            attachmentCount = context.SuccessfulAttachments,
            timestamp = DateTime.UtcNow
        };
        
        await SendToAnalyticsService(analyticsData);
        return HookResult<HookUnit>.VoidResult();
    }

    private async Task SendToAnalyticsService(object data)
    {
        // Send to external service
    }
}
```

### Pattern 3: Context Injection

```csharp
public class DatabaseContextHook : GenerationHookBase
{
    public override string HookId => "DatabaseContextHook";
    public override string HookName => "Database Context Injector";

    private readonly IDatabase _db;

    public override async Task<HookResult<Dictionary<string, object>>> OnPreContext(PreContextContext context)
    {
        var existingMechanics = await _db.GetExistingMechanicsAsync();
        context.EnrichmentContext["existingMechanics"] = existingMechanics;
        
        return HookResult<Dictionary<string, object>>.OkResult(context.EnrichmentContext);
    }
}
```

---

## Troubleshooting

### "Hook with ID 'X' is already registered"

**Cause:** You're registering the same hook instance twice, or two different hooks with the same HookId.

**Solution:** Ensure each hook has unique `HookId` and register only once:
```csharp
// ✓ Correct
registry.Register(hook1);  // Once

// ✗ Wrong
registry.Register(hook1);  // First registration
registry.Register(hook1);  // Throws - duplicate
```

### "Hook threw exception during OnPreGeneration"

**Cause:** Your hook code threw an exception. The pipeline caught it and logged it.

**Solution:** Add try-catch in your hook:
```csharp
public override async Task<HookResult<bool>> OnPreGeneration(PreGenerationContext context)
{
    try
    {
        // Your code
    }
    catch (Exception ex)
    {
        Debug.LogError($"Hook error: {ex}");
        return HookResult<bool>.ErrorResult(ex.Message);
    }
}
```

### Hook not firing

**Cause:** Hook not registered before generation starts.

**Solution:** Register before calling `GenerateMechanicAsync`:
```csharp
var registry = new HookRegistry();
registry.Register(myHook);  // Register FIRST

var pipeline = new MechanicGenerationPipeline(..., registry);
var result = await pipeline.GenerateMechanicAsync(...);  // Hook fires here
```

---

## Summary

The hooks system provides **7 extendable checkpoint stages** where you can:
1. **Validate** (PRE-hooks can abort)
2. **Inject context** (modify enrichment before prompt)
3. **Monitor** (reaction hooks for all stages)
4. **Gate** (final validation before mutation)

Hooks are **isolated from the pipeline** - their failures don't crash generation. They fire in **registration order** (FIFO), and all operations are **async/await safe**.

Start with example hooks and adapt them to your integration needs.
