# Phase 7A Design: GOAP Planning + Thin Skills Architecture

**Date**: 2026-04-15  
**Phase**: 7A (Core Logic & Skills)  
**Scope**: GOAP planner + 4 thin skills for workflow orchestration  
**Status**: Design approved, ready for implementation  

---

## 1. Executive Summary

Phase 7A transforms MechanicsAssistant from **isolated code generator** into **orchestrated workflow system** using GOAP (Goal-Oriented Action Planning).

**Key Innovation**: Thin skills that compose with Phase 6 optimization systems (caching, provider selection, metrics, rate-limiting).

**Outcome**: Deterministic, cost-controlled, user-customizable workflow for mechanic generation.

---

## 2. Problem Statement

**Current (Phase 6)**: MechanicsAssistant generates code in linear sequence:
- Generate → Validate → Attach (sequential, forced)
- No planning or optimization orchestration
- User has no control over workflow steps
- No cost tracking or constraints

**Desired (Phase 7A)**: Intelligent workflow orchestration:
- GOAP planner decides execution order based on goals & constraints
- User can specify: cost budget, provider preference, skip optional steps
- Workflow is deterministic & cost-predictable
- Integrates Phase 6 optimization systems seamlessly

---

## 3. Architecture

### 3.1 High-Level Flow

```
┌─────────────────────────────────────────────────────────────┐
│ USER INPUT                                                  │
│ - Prompt: "Create jump mechanic"                            │
│ - Constraints (optional): cost=$0.05, provider=anthropic   │
│ - Step config (optional): skip optimize, custom order      │
└────────────────────────┬────────────────────────────────────┘
                         ↓
┌─────────────────────────────────────────────────────────────┐
│ GOAP PLANNER                                                │
│ - Parse user input → UserConstraints                       │
│ - Define goal: {codeValid: true, attached: true}           │
│ - Search plan: [GenerateSkill → ValidateSkill → ...]      │
│ - Apply constraints: skip optimize, cost budget, providers │
└────────────────────────┬────────────────────────────────────┘
                         ↓
┌─────────────────────────────────────────────────────────────┐
│ PLAN EXECUTOR (Sequential)                                 │
│ - Execute each skill in order                              │
│ - Track state changes (code generated, validated, etc)     │
│ - Error handling: Fail-fast (critical), skip (optional)   │
│ - Provider fallback on transient failures                 │
└────────────────────────┬────────────────────────────────────┘
                         ↓
┌─────────────────────────────────────────────────────────────┐
│ RESULT                                                      │
│ - Success/Failure status                                   │
│ - Generated code + metadata                                │
│ - Per-skill metrics (time, cost, provider used)           │
└─────────────────────────────────────────────────────────────┘
```

### 3.2 GOAP Components

#### 3.2.1 GoalState

```csharp
public class GoalState
{
    // Required for success
    public bool CodeGenerated { get; set; }
    public bool CodeValidated { get; set; }
    public bool CodeAttached { get; set; }
    
    // Optional (based on user config)
    public bool CodeOptimized { get; set; }
    
    // Is this goal state satisfied?
    public bool IsSatisfied() => CodeGenerated && CodeValidated && CodeAttached;
}
```

#### 3.2.2 GoalPlanner

Searches for action sequence to reach goal:

```csharp
public class GoalPlanner
{
    // Input: user constraints + available skills
    // Output: ordered list of skills to execute
    public List<ISkill> Plan(
        GoalState goal,
        UserConstraints constraints,
        List<ISkill> availableSkills)
    {
        // BFS search (simple but effective)
        // Respects constraints:
        //   - Skip optional skills if user disables
        //   - Reorder if user specifies custom order
        // Returns: plan (ordered skills)
    }
}
```

#### 3.2.3 PlanExecutor

Executes planned skills sequentially with error handling:

```csharp
public class PlanExecutor
{
    // Input: plan (ordered skills) + context (code, targets, etc)
    // Output: result (success/failure + metrics)
    public async Task<WorkflowResult> ExecuteAsync(
        List<ISkill> plan,
        SkillContext context)
    {
        // Execute each skill in order
        // Track: state changes, metrics, errors
        // Error handling model (A+C):
        //   Critical skills fail-fast
        //   Optional skills can be skipped
        //   Provider fallback on transient errors
        // Return: complete result with per-skill metrics
    }
}
```

---

## 4. Thin Skills Design

### 4.1 Skill Interface

Each skill is independent, testable, composable:

```csharp
public interface ISkill
{
    string SkillName { get; }
    string Description { get; }
    bool IsOptional { get; }  // Can skip if user requests
    int EstimatedCostCents { get; }  // For planning
    
    // Preconditions: what must be true before executing
    bool CanExecute(SkillContext context);
    
    // Execute the skill
    Task<SkillResult> ExecuteAsync(SkillContext context);
    
    // What state changes after success
    void ApplyEffects(SkillContext context);
}

public class SkillResult
{
    public bool Success { get; set; }
    public string Output { get; set; }  // Generated code, validation errors, etc
    public string ErrorMessage { get; set; }
    public Dictionary<string, object> Metrics { get; set; }  // Time, cost, provider, etc
}

public class SkillContext
{
    // Shared state across all skills
    public string UserPrompt { get; set; }
    public UserConstraints Constraints { get; set; }
    public string GeneratedCode { get; set; }
    public List<GameObject> Targets { get; set; }
    public Dictionary<string, object> Metadata { get; set; }
}
```

### 4.2 Skill: GenerateSkill

**Purpose**: Call LLM via ProviderOrchestrator, apply caching, track cost.

**Inputs**:
- UserPrompt
- UserConstraints (provider preference, cost budget)

**Uses Phase 6**:
- ProviderOrchestrator (intelligent provider selection)
- ResponseCache (avoid duplicate API calls)
- RateLimitManager (handle 429 errors)

**Output**:
- GeneratedCode
- Metadata: { provider, cached, cost_cents, response_time_ms, tokens }

**Error Handling**:
- Provider fails → try fallback provider (ProviderOrchestrator handles)
- Rate-limited (429) → RateLimitManager queues & retries
- Timeout → fail fast (non-retryable after exhaustion)

**Example**:
```csharp
public class GenerateSkill : ISkill
{
    private readonly ProviderOrchestrator _orchestrator;
    private readonly ResponseCache _cache;
    
    public async Task<SkillResult> ExecuteAsync(SkillContext context)
    {
        // 1. Check cache
        var hash = HashPrompt(context.UserPrompt);
        if (_cache.TryGetCached(context.UserPrompt, out var code, out var className))
        {
            return new SkillResult
            {
                Success = true,
                Output = code,
                Metrics = new { cached = true, provider = "cache" }
            };
        }
        
        // 2. Generate via orchestrator
        var result = await _orchestrator.GenerateMechanicWithFallback(
            context.UserPrompt,
            context.Constraints.PreferredProvider
        );
        
        // 3. Cache result
        _cache.CacheResponse(context.UserPrompt, result);
        
        // 4. Return with metrics
        return new SkillResult { Success = true, Output = result, ... };
    }
}
```

### 4.3 Skill: ValidateSkill

**Purpose**: Syntax & inheritance validation, fail-fast on invalid code.

**Inputs**:
- GeneratedCode (from GenerateSkill output)

**Uses**:
- CodeValidator (existing Phase 5 component)

**Output**:
- IsValid (true/false)
- ValidationErrors (list of issues if invalid)

**Error Handling**:
- Validation fails → Fail fast (no retry, code is invalid)
- Not recoverable → stop workflow

**Example**:
```csharp
public class ValidateSkill : ISkill
{
    private readonly CodeValidator _validator = new();
    
    public async Task<SkillResult> ExecuteAsync(SkillContext context)
    {
        var validationResult = _validator.Validate(context.GeneratedCode);
        
        if (validationResult.IsValid)
            return new SkillResult { Success = true, ... };
        
        return new SkillResult
        {
            Success = false,
            ErrorMessage = $"Validation failed: {string.Join(", ", validationResult.Errors)}",
            ...
        };
    }
}
```

### 4.4 Skill: OptimizeSkill (OPTIONAL)

**Purpose**: Profile code using GenerationMetrics, suggest optimizations.

**Inputs**:
- GeneratedCode (from ValidateSkill)
- MetricsTarget (user preference: "performance", "memory", "readability")

**Uses**:
- GenerationMetrics (per-stage profiling from Phase 6)
- Suggests: loop optimizations, memory usage, complexity reduction

**Output**:
- OptimizedCode (or original if no improvements)
- OptimizationNotes (what was improved)

**Error Handling**:
- IsOptional = true (can be skipped)
- If fails: skip & continue with original code
- No user impact on cost/schedule

**Example**:
```csharp
public class OptimizeSkill : ISkill
{
    public bool IsOptional => true;  // Can be skipped
    
    public async Task<SkillResult> ExecuteAsync(SkillContext context)
    {
        // Profile the code
        var metrics = ProfileCode(context.GeneratedCode);
        
        // Suggest optimizations
        var suggestions = AnalyzeForOptimizations(metrics);
        
        if (suggestions.Any())
        {
            var optimized = ApplyOptimizations(context.GeneratedCode, suggestions);
            return new SkillResult
            {
                Success = true,
                Output = optimized,
                Metrics = new { optimizations_applied = suggestions.Count }
            };
        }
        
        // No optimizations needed
        return new SkillResult { Success = true, Output = context.GeneratedCode };
    }
}
```

### 4.5 Skill: AttachSkill

**Purpose**: Attach script to GameObjects using Phase 6 BatchAttachmentOptimizer.

**Inputs**:
- GeneratedCode (from ValidateSkill or OptimizeSkill)
- Targets (List<GameObject>)

**Uses**:
- BatchAttachmentOptimizer (parallel attachment, 40-60% speedup)
- Preserves per-target success/failure results

**Output**:
- AttachResults (per-target: success, error, component attached)

**Error Handling**:
- Partial success: Return results, mark as PartialSuccess
- All fail: Fail fast
- Per-target errors don't stop other targets

**Example**:
```csharp
public class AttachSkill : ISkill
{
    private readonly BatchAttachmentOptimizer _optimizer = new();
    
    public async Task<SkillResult> ExecuteAsync(SkillContext context)
    {
        var attachResults = await _optimizer.AttachToTargetsBatchAsync(
            context.Targets,
            typeof(MonoBehaviour),
            "GeneratedMechanic",
            AttachmentFunc
        );
        
        var allSuccess = attachResults.All(r => r.Success);
        var someSuccess = attachResults.Any(r => r.Success);
        
        return new SkillResult
        {
            Success = allSuccess,
            Output = JsonConvert.SerializeObject(attachResults),
            Metrics = new
            {
                total_targets = context.Targets.Count,
                successful = attachResults.Count(r => r.Success),
                failed = attachResults.Count(r => !r.Success)
            }
        };
    }
}
```

---

## 5. User Constraints & Configuration

### 5.1 Simple Input (Option A)

```csharp
var workflow = new MechanicsWorkflow();
var result = await workflow.GenerateAsync(
    selectedObjects: targets,
    userPrompt: "Create a jump mechanic"
    // Defaults: standard provider, optimize enabled, all steps
);
```

### 5.2 Constrained Input (Option B)

```csharp
var constraints = new UserConstraints
{
    MaxCostCents = 5,  // $0.05 budget
    PreferredProvider = "anthropic",  // Claude instead of GPT-4
    SkipOptimize = true,  // Skip optimization step
    CustomStepOrder = new[] { "Generate", "Validate", "Attach" }  // Reorder
};

var workflow = new MechanicsWorkflow();
var result = await workflow.GenerateAsync(
    selectedObjects: targets,
    userPrompt: "Create a jump mechanic",
    constraints: constraints
);
```

### 5.3 Flexible Execution Order

```csharp
// User can reorder steps
constraints.CustomStepOrder = new[]
{
    "Validate",      // Validate first? (would use last generation)
    "Generate",      // Then generate
    "Optimize",      // Then optimize
    "Attach"         // Finally attach
};

// Or skip steps
constraints.DisabledSteps = new[] { "Optimize" };  // Skip optimization
```

---

## 6. Error Handling Model (A + C Hybrid)

### 6.1 Fail-Fast (Critical Skills)

Skills that cannot be skipped fail immediately on errors:

```
GenerateSkill fails
  → User sees "Failed to generate code: ..."
  → Workflow stops
  → No cost charged (or only partial)

ValidateSkill fails
  → User sees "Generated code is invalid: ..."
  → Workflow stops
  → Original code + error details shown

AttachSkill fails (partial or all)
  → Show per-target results
  → If some success: Mark as PartialSuccess
  → If all fail: Mark as Failed
```

### 6.2 Skip Optional Skills (Optional Skills)

```
OptimizeSkill fails
  → Skip & continue with unoptimized code
  → Log: "Optimization skipped, using original"
  → No user notice (transparent)
```

### 6.3 Provider Fallback (Transient Errors)

```
GenerateSkill gets transient error (timeout, rate-limit, network)
  → ProviderOrchestrator automatically tries fallback provider
  → RateLimitManager handles 429 with backoff
  → If fallback succeeds: Workflow continues
  → If all providers fail: Fail fast with error
```

---

## 7. Workflow Execution State Machine

```
START
  ↓
[Parse Input] → create UserConstraints + plan
  ↓
[Generate] → create code (cache hit or API call)
  ✗ Fail? → ERROR
  ✓ Success? → continue
  ↓
[Validate] → check syntax & inheritance
  ✗ Fail? → ERROR (code invalid)
  ✓ Success? → continue
  ↓
[Optimize?] (if enabled)
  ✗ Fail? → LOG & SKIP (optional)
  ✓ Success? → continue
  ↓
[Attach] → batch attach to targets
  ✗ All fail? → ERROR
  ✗ Some fail? → PARTIAL_SUCCESS
  ✓ All succeed? → SUCCESS
  ↓
END (return WorkflowResult)
```

---

## 8. Integration with Phase 6

### 8.1 GenerateSkill ↔ Phase 6 Systems

```
GenerateSkill
  ├─ Calls ProviderOrchestrator.GenerateMechanicWithFallback()
  │  └─ Gets provider selection, fallback, metrics
  ├─ Checks ResponseCache before API call
  │  └─ Avoids duplicate calls (30-50% cost savings)
  └─ Uses RateLimitManager for 429 handling
     └─ Automatic backoff & queue on rate-limit
```

### 8.2 OptimizeSkill ↔ Phase 6 Systems

```
OptimizeSkill
  └─ Uses GenerationMetrics for profiling
     └─ Identifies slow stages, suggests improvements
```

### 8.3 AttachSkill ↔ Phase 6 Systems

```
AttachSkill
  └─ Uses BatchAttachmentOptimizer
     └─ Parallel attachment (40-60% speedup for 3+ targets)
```

---

## 9. Data Flow & Context

### 9.1 Shared Context (SkillContext)

```
Initial State:
{
  UserPrompt: "Create jump mechanic",
  Constraints: { maxCost: 0.05, provider: "anthropic", ... },
  GeneratedCode: null,
  Targets: [GameObject1, GameObject2, ...],
  Metadata: {}
}

After GenerateSkill:
{
  ...,
  GeneratedCode: "public class Jump : MonoBehaviour { ... }",
  Metadata: { generated_by: "anthropic", cached: false, cost: 0.02, ... }
}

After ValidateSkill:
{
  ...,
  Metadata: { ..., validated: true, errors: [] }
}

After OptimizeSkill:
{
  ...,
  GeneratedCode: "// optimized version",
  Metadata: { ..., optimized: true, optimizations: ["loop unrolling", ...] }
}

After AttachSkill:
{
  ...,
  Metadata: { ..., attached: true, targets_succeeded: 2, targets_failed: 0 }
}
```

---

## 10. Testing Strategy

### 10.1 Unit Tests (Per-Skill)

```
GenerateSkillTests
  - Cache hit returns cached code
  - Cache miss calls ProviderOrchestrator
  - Provider fallback on transient error
  - Cost tracking correct
  - Metadata populated

ValidateSkillTests
  - Valid code returns success
  - Invalid code returns failure with errors
  - Error messages are clear

OptimizeSkillTests
  - Identifies optimization opportunities
  - Applies changes correctly
  - Handles no-optimization case
  - Skippable on error

AttachSkillTests
  - Attaches to single target
  - Parallel attachment (multiple targets)
  - Per-target error handling
  - Partial success scenarios
```

### 10.2 Integration Tests

```
WorkflowIntegrationTests
  - Full workflow: Generate → Validate → Attach
  - With optimization: Generate → Validate → Optimize → Attach
  - Error scenarios: Generate fails, Validate fails, Attach fails
  - Partial success: Some targets attach, some fail
  - Custom step order: Reordered execution
  - Cost tracking: Total cost calculated correctly
```

### 10.3 GOAP Tests

```
GoalPlannerTests
  - Plan basic workflow
  - Plan respects user constraints (skip steps, custom order)
  - Plan handles optional skills correctly
  - Plan finds valid sequence to goal
```

---

## 11. File Structure

```
Assets/Editor/MechanicsAssistant/
├── GOAP/
│   ├── GoalState.cs
│   ├── GoalPlanner.cs
│   ├── PlanExecutor.cs
│   └── UserConstraints.cs
├── Skills/
│   ├── ISkill.cs
│   ├── SkillContext.cs
│   ├── SkillResult.cs
│   ├── GenerateSkill.cs
│   ├── ValidateSkill.cs
│   ├── OptimizeSkill.cs
│   ├── AttachSkill.cs
│   └── SkillRegistry.cs
├── Workflows/
│   └── MechanicsWorkflow.cs (orchestrator)
├── Tests/
│   ├── GOAP/
│   │   └── GoalPlannerTests.cs
│   ├── Skills/
│   │   ├── GenerateSkillTests.cs
│   │   ├── ValidateSkillTests.cs
│   │   ├── OptimizeSkillTests.cs
│   │   ├── AttachSkillTests.cs
│   │   └── SkillContextTests.cs
│   └── Workflows/
│       └── WorkflowIntegrationTests.cs (E2E)
```

---

## 12. Quality Checklist - Phase 7A

- [ ] GOAP planner generates correct plans
- [ ] 4 skills implement ISkill correctly
- [ ] GenerateSkill integrates with Phase 6 (caching, orchestrator, rate-limit)
- [ ] ValidateSkill uses CodeValidator correctly
- [ ] OptimizeSkill is truly optional (skippable)
- [ ] AttachSkill uses BatchAttachmentOptimizer
- [ ] Error handling: fail-fast + optional skip + provider fallback
- [ ] User constraints respected (cost budget, provider pref, step order)
- [ ] Shared SkillContext maintains state correctly across skills
- [ ] Per-skill metrics collected (time, cost, provider)
- [ ] Total cost tracked and reported
- [ ] 50+ tests covering all scenarios
- [ ] Workflow E2E tests (happy path + error scenarios)
- [ ] No hardcoded values (all configurable)

---

## 13. Success Criteria

Phase 7A is complete when:

✅ GOAP planner works: plans goal-reaching sequences  
✅ 4 skills execute: each skill does its job independently  
✅ Integration works: skills compose correctly, Phase 6 systems are used  
✅ Error handling works: fail-fast + skip optional + provider fallback  
✅ User constraints work: cost budget, provider pref, custom order  
✅ Cost tracking works: per-skill + total  
✅ 50+ tests pass: unit + integration + E2E  
✅ Production code quality: no hardcoded values, clear error messages  

---

## 14. Post-Phase 7A (Phase 7B - UI)

Phase 7B (future) will add:
- Workflow visualization (step-by-step progress)
- User constraint UI
- Step reordering UI
- Metrics display (cost, time per step)
- Custom order/skip configuration

---

## 15. Appendix: Skill Lifecycle Example

```
User: "Generate jump mechanic, max $0.05, use anthropic"
        ↓
[GoalPlanner.Plan()]
  Input: goal={code valid, attached}
         constraints={maxCost: 5, provider: anthropic, skipOptimize: true}
         skills=[Generate, Validate, Optimize, Attach]
  Output: [GenerateSkill, ValidateSkill, AttachSkill]  // Optimize skipped
        ↓
[PlanExecutor.ExecuteAsync()]
  
  Step 1: GenerateSkill.ExecuteAsync()
    - Check ResponseCache → miss
    - Call ProviderOrchestrator → use Anthropic
    - API call → "public class Jump : MonoBehaviour { }"
    - Cache result
    - Return: { Success: true, Output: code, Metrics: {provider: anthropic, cost: 2} }
    - SkillContext: GeneratedCode = "public class Jump..."
  
  Step 2: ValidateSkill.ExecuteAsync()
    - Call CodeValidator.Validate(GeneratedCode)
    - Parse class name → "Jump"
    - Check inheritance → MonoBehaviour ✓
    - Return: { Success: true, Output: "valid", Metrics: {} }
    - SkillContext: unchanged
  
  Step 3: AttachSkill.ExecuteAsync()  (Optimize was skipped)
    - Call BatchAttachmentOptimizer.AttachToTargetsBatchAsync()
    - Attach "Jump" to [GameObject1, GameObject2]
    - Both succeed
    - Return: { Success: true, Output: results, Metrics: {targets: 2, succeeded: 2} }
    - SkillContext: unchanged
  
  Final Result: 
  {
    Status: Success,
    TotalCost: 2 cents,
    ExecutionTime: 2.3s,
    PerSkillMetrics: { Generate: {...}, Validate: {...}, Attach: {...} },
    GeneratedCode: "public class Jump : MonoBehaviour { }",
    AttachResults: [...]
  }
```

---

## END OF SPEC

**Ready for implementation?** This spec is complete and ready to transition to writing-plans skill for Phase 7A implementation plan.
