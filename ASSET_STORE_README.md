# MechanicsAssistant - Unity Asset Store Package

**Version:** 1.0.0  
**Unity Version:** 2021.3 LTS+  
**License:** Proprietary  

---

## Overview

MechanicsAssistant is an **AI-powered code generation plugin** for Unity that streamlines game mechanic implementation. Using advanced GOAP (Goal-Oriented Action Planning) and intelligent LLM selection, it generates production-ready C# code while respecting cost and performance constraints.

**Key Innovation:** Deterministic workflow orchestration with user-customizable execution (cost budgeting, provider selection, step skipping).

---

## Features

### Phase 7A: GOAP + Thin Skills (Latest)
- **Intelligent Workflow Orchestration** — Goal-oriented planning with constraint respect
- **4 Composable Skills** — Generate, Validate, Optimize, Attach
- **User Constraints** — Cost budgets, provider preferences, custom execution order
- **Phase 6 Integration** — Caching, profiling, rate-limiting, batch optimization
- **Fail-fast + Skip-optional + Fallback** — Robust error handling
- **50+ Tests** — Comprehensive coverage

### Phase 6: Performance Optimization
- **Response Caching** — 30-50% API cost reduction
- **Intelligent Provider Selection** — Cost/Speed/Quality routing
- **Rate-Limit Management** — 429 handling with adaptive backoff
- **Batch Optimization** — 40-60% faster multi-target workflows
- **75+ Tests** — Performance regression protection

### Phase 5: Production Hardening
- **Real LLM Providers** — OpenAI (GPT-4) and Anthropic (Claude)
- **101+ Tests** — Real API integration testing
- **Error Resilience** — Timeout/retry/fallback strategies

### Phases 1-4: Core Foundation
- **Code Generation Pipeline** — 12-step production workflow
- **UI System** — 8 panels for setup, results, metrics, logs
- **Categorization** — Auto-folder organization
- **Undo/Redo** — Full workflow reversibility
- **Hook System** — 7 extension points

---

## Quick Start

**Simple:**
```csharp
var workflow = new MechanicsWorkflow();
var result = await workflow.GenerateAsync(targets, "Create a jump mechanic");
```

**Advanced (with constraints):**
```csharp
var constraints = new UserConstraints
{
    MaxCostCents = 50,
    PreferredProvider = "anthropic",
    SkipOptimize = false
};
var result = await workflow.GenerateAsync(targets, "Jump mechanic", constraints);
```

---

## Performance & Cost

| Operation | Time | Cost |
|-----------|------|------|
| Generate (uncached) | 5-20s | $0.02-0.10 |
| Generate (cached) | <1s | $0.00 |
| Full Workflow | ~6-21s | ~$0.02 |

**Cost Optimization:** 30-50% reduction via caching + smart provider selection.

---

## Testing

**305+ tests across all phases:**
- Phase 7A: 50+ GOAP + Skills tests
- Phase 6: 75+ Optimization tests
- Phase 5: 101+ Real provider tests
- Phases 1-4: 79+ Core tests

---

## Extensibility

**Custom Skills:**
```csharp
var registry = new SkillRegistry();
registry.Register(new MyCustomSkill());
```

**7 Hook Points:** Setup, validation, transformation, attachment, etc.

---

## API Support

- **OpenAI** — GPT-4 (gpt-4o, gpt-4-turbo)
- **Anthropic** — Claude (claude-3-opus, claude-3-sonnet)

---

## Version 1.0.0 - Asset Store Ready

✅ Phases 1-7A complete  
✅ 305+ tests  
✅ Production quality  
✅ Real LLM integration  
✅ Performance optimized  
✅ Enterprise-grade error handling  

**Status: READY FOR DISTRIBUTION**
