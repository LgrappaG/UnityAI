# Phase 7B Implementation Plan: GOAP UI Integration

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Implement responsive UI layer for MechanicsWorkflow with constraint configuration, real-time progress display, and metrics visualization.

**Architecture:** Modular UI components (Constraints Panel, Progress Display, Metrics Viewer, Step Configuration) integrated into existing MechanicsAssistantWindow. Async-aware UI with no blocking operations. Separation: UI layer uses MechanicsWorkflow API, unaware of Phase 6 internals.

**Tech Stack:** Unity C# 9+, IMGUI/EditorGUI, async/await, unit tests for logic + integration tests for UI state transitions.

---

## File Structure - Phase 7B

```
Assets/Editor/MechanicsAssistant/
├── UI/
│   ├── WorkflowProgressPanel.cs (NEW - real-time execution display)
│   ├── ConstraintsPanel.cs (NEW - cost budget, provider, step config)
│   ├── MetricsDisplayPanel.cs (NEW - per-skill metrics visualization)
│   ├── StepConfigurationPanel.cs (NEW - drag-drop step ordering)
│   └── WorkflowIntegrationPanel.cs (NEW - main workflow UI container)
├── Windows/
│   └── MechanicsAssistantWindow.cs (MODIFY - integrate Phase 7B panels)
└── Tests/
    ├── UI/
    │   ├── ConstraintsPanelTests.cs (NEW - UI state management)
    │   ├── WorkflowProgressPanelTests.cs (NEW - progress tracking)
    │   ├── MetricsDisplayTests.cs (NEW - metrics visualization)
    │   ├── StepConfigurationTests.cs (NEW - step ordering)
    │   └── WorkflowUIIntegrationTests.cs (NEW - end-to-end UI flows)
```

---

## Task Overview

| Task | Component | Files | Tests | Status |
|------|-----------|-------|-------|--------|
| 1 | WorkflowProgressPanel | UI/WorkflowProgressPanel.cs | 8 tests | Pending |
| 2 | ConstraintsPanel | UI/ConstraintsPanel.cs | 10 tests | Pending |
| 3 | MetricsDisplayPanel | UI/MetricsDisplayPanel.cs | 6 tests | Pending |
| 4 | StepConfigurationPanel | UI/StepConfigurationPanel.cs | 8 tests | Pending |
| 5 | WorkflowIntegrationPanel | UI/WorkflowIntegrationPanel.cs | 5 tests | Pending |
| 6 | Window Integration | Windows/MechanicsAssistantWindow.cs | 10 tests | Pending |
| 7 | Full UI Testing | All panels integrated | 8 E2E tests | Pending |
| **Total** | | **6 UI files** | **55+ tests** | |

---

## Task 1: WorkflowProgressPanel

**Files:**
- Create: `Assets/Editor/MechanicsAssistant/UI/WorkflowProgressPanel.cs`
- Create: `Assets/Editor/MechanicsAssistant/Tests/UI/WorkflowProgressPanelTests.cs`

**Purpose:** Display real-time workflow execution progress with step indicators and status messages.

### Step 1: Write failing test

Create `Assets/Editor/MechanicsAssistant/Tests/UI/WorkflowProgressPanelTests.cs`:

```csharp
using NUnit.Framework;
using MechanicsAssistant.UI;
using MechanicsAssistant.Workflows;

namespace MechanicsAssistant.Tests.UI
{
    [TestFixture]
    public class WorkflowProgressPanelTests
    {
        private WorkflowProgressPanel _panel;

        [SetUp]
        public void Setup()
        {
            _panel = new WorkflowProgressPanel();
        }

        [Test]
        public void WorkflowProgressPanel_Creates_WithDefaults()
        {
            Assert.IsNotNull(_panel);
            Assert.AreEqual(0, _panel.CurrentStep);
            Assert.AreEqual("", _panel.StatusMessage);
        }

        [Test]
        public void WorkflowProgressPanel_UpdatesCurrentStep()
        {
            _panel.SetCurrentStep(2);
            Assert.AreEqual(2, _panel.CurrentStep);
        }

        [Test]
        public void WorkflowProgressPanel_UpdatesStatusMessage()
        {
            _panel.SetStatusMessage("Generating code...");
            Assert.AreEqual("Generating code...", _panel.StatusMessage);
        }

        [Test]
        public void WorkflowProgressPanel_TracksExecutionTime()
        {
            _panel.StartTimer();
            System.Threading.Thread.Sleep(50);
            var elapsed = _panel.GetElapsedTime();
            
            Assert.Greater(elapsed, 40);  // At least 40ms
        }

        [Test]
        public void WorkflowProgressPanel_TracksPerSkillTime()
        {
            _panel.RecordSkillTime("GenerateSkill", 1500);
            var time = _panel.GetSkillTime("GenerateSkill");
            
            Assert.AreEqual(1500, time);
        }

        [Test]
        public void WorkflowProgressPanel_UpdatesStepStatus()
        {
            _panel.SetStepStatus(1, "InProgress");
            Assert.AreEqual("InProgress", _panel.GetStepStatus(1));
        }

        [Test]
        public void WorkflowProgressPanel_MarkCompleted()
        {
            _panel.SetComplete(true);
            Assert.IsTrue(_panel.IsComplete);
        }

        [Test]
        public void WorkflowProgressPanel_MarkFailed_WithError()
        {
            _panel.SetFailed("Generate failed: API timeout");
            Assert.IsFalse(_panel.IsComplete);
            Assert.AreEqual("Generate failed: API timeout", _panel.ErrorMessage);
        }
    }
}
```

### Step 2: Run test (expect FAIL)

```bash
cd /c/Users/idris/Desktop/.UnityAI
dotnet test Assets/Editor/MechanicsAssistant/Tests/UI/WorkflowProgressPanelTests.cs -v
```

Expected: FAIL with "namespace 'MechanicsAssistant.UI' does not exist"

### Step 3: Write minimal implementation

Create `Assets/Editor/MechanicsAssistant/UI/WorkflowProgressPanel.cs`:

```csharp
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace MechanicsAssistant.UI
{
    /// <summary>
    /// Displays real-time workflow execution progress with step indicators and timing.
    /// </summary>
    public class WorkflowProgressPanel
    {
        private int _currentStep;
        private string _statusMessage = "";
        private bool _isComplete;
        private string _errorMessage = "";
        private Stopwatch _timer;
        private Dictionary<string, long> _skillTimes = new();
        private Dictionary<int, string> _stepStatus = new();

        public int CurrentStep => _currentStep;
        public string StatusMessage => _statusMessage;
        public bool IsComplete => _isComplete;
        public string ErrorMessage => _errorMessage;

        public void SetCurrentStep(int step)
        {
            _currentStep = step;
        }

        public void SetStatusMessage(string message)
        {
            _statusMessage = message;
        }

        public void StartTimer()
        {
            _timer = Stopwatch.StartNew();
        }

        public long GetElapsedTime()
        {
            if (_timer == null)
                return 0;
            return _timer.ElapsedMilliseconds;
        }

        public void RecordSkillTime(string skillName, long milliseconds)
        {
            _skillTimes[skillName] = milliseconds;
        }

        public long GetSkillTime(string skillName)
        {
            return _skillTimes.TryGetValue(skillName, out var time) ? time : 0;
        }

        public void SetStepStatus(int stepIndex, string status)
        {
            _stepStatus[stepIndex] = status;
        }

        public string GetStepStatus(int stepIndex)
        {
            return _stepStatus.TryGetValue(stepIndex, out var status) ? status : "";
        }

        public void SetComplete(bool complete)
        {
            _isComplete = complete;
        }

        public void SetFailed(string errorMessage)
        {
            _isComplete = false;
            _errorMessage = errorMessage;
        }
    }
}
```

### Step 4: Run test (expect PASS)

```bash
cd /c/Users/idris/Desktop/.UnityAI
dotnet test Assets/Editor/MechanicsAssistant/Tests/UI/WorkflowProgressPanelTests.cs -v
```

Expected: PASS (8/8 tests)

### Step 5: Commit

```bash
git add Assets/Editor/MechanicsAssistant/UI/WorkflowProgressPanel.cs Assets/Editor/MechanicsAssistant/Tests/UI/WorkflowProgressPanelTests.cs
git commit -m "feat(phase7b): add WorkflowProgressPanel for real-time execution tracking"
```

---

## Task 2: ConstraintsPanel

**Files:**
- Create: `Assets/Editor/MechanicsAssistant/UI/ConstraintsPanel.cs`
- Create: `Assets/Editor/MechanicsAssistant/Tests/UI/ConstraintsPanelTests.cs`

**Purpose:** UI for setting cost budget, provider selection, skip toggles, and viewing constraint status.

### Step 1: Write failing test

Create `Assets/Editor/MechanicsAssistant/Tests/UI/ConstraintsPanelTests.cs`:

```csharp
using NUnit.Framework;
using MechanicsAssistant.UI;
using MechanicsAssistant.GOAP;

namespace MechanicsAssistant.Tests.UI
{
    [TestFixture]
    public class ConstraintsPanelTests
    {
        private ConstraintsPanel _panel;

        [SetUp]
        public void Setup()
        {
            _panel = new ConstraintsPanel();
        }

        [Test]
        public void ConstraintsPanel_Creates_WithDefaults()
        {
            Assert.IsNotNull(_panel);
            Assert.AreEqual(1000, _panel.MaxCostCents);  // $10 default
            Assert.IsNull(_panel.PreferredProvider);
            Assert.IsFalse(_panel.SkipOptimize);
        }

        [Test]
        public void ConstraintsPanel_UpdatesCostBudget()
        {
            _panel.SetMaxCostCents(500);
            Assert.AreEqual(500, _panel.MaxCostCents);
        }

        [Test]
        public void ConstraintsPanel_UpdatesProviderSelection()
        {
            _panel.SetPreferredProvider("anthropic");
            Assert.AreEqual("anthropic", _panel.PreferredProvider);
        }

        [Test]
        public void ConstraintsPanel_ToggleSkipOptimize()
        {
            _panel.SetSkipOptimize(true);
            Assert.IsTrue(_panel.SkipOptimize);
        }

        [Test]
        public void ConstraintsPanel_CreatesUserConstraints()
        {
            _panel.SetMaxCostCents(500);
            _panel.SetPreferredProvider("openai");
            _panel.SetSkipOptimize(true);

            var constraints = _panel.GetConstraints();

            Assert.AreEqual(500, constraints.MaxCostCents);
            Assert.AreEqual("openai", constraints.PreferredProvider);
            Assert.IsTrue(constraints.SkipOptimize);
        }

        [Test]
        public void ConstraintsPanel_ValidatesCostBudget()
        {
            _panel.SetMaxCostCents(-1);
            Assert.IsFalse(_panel.IsValid());
        }

        [Test]
        public void ConstraintsPanel_AllowsZeroCost()
        {
            _panel.SetMaxCostCents(0);
            Assert.IsTrue(_panel.IsValid());
        }

        [Test]
        public void ConstraintsPanel_UpdatesCustomStepOrder()
        {
            var order = new[] { "Validate", "Generate", "Attach" };
            _panel.SetCustomStepOrder(order);

            var constraints = _panel.GetConstraints();
            Assert.AreEqual(order, constraints.CustomStepOrder);
        }

        [Test]
        public void ConstraintsPanel_ResetToDefaults()
        {
            _panel.SetMaxCostCents(100);
            _panel.SetSkipOptimize(true);
            _panel.ResetToDefaults();

            Assert.AreEqual(1000, _panel.MaxCostCents);
            Assert.IsFalse(_panel.SkipOptimize);
        }
    }
}
```

### Step 2: Run test (expect FAIL)

```bash
cd /c/Users/idris/Desktop/.UnityAI
dotnet test Assets/Editor/MechanicsAssistant/Tests/UI/ConstraintsPanelTests.cs -v
```

Expected: FAIL

### Step 3: Write minimal implementation

Create `Assets/Editor/MechanicsAssistant/UI/ConstraintsPanel.cs`:

```csharp
using MechanicsAssistant.GOAP;

namespace MechanicsAssistant.UI
{
    /// <summary>
    /// UI panel for configuring workflow execution constraints.
    /// Cost budget, provider selection, optional step skipping, custom ordering.
    /// </summary>
    public class ConstraintsPanel
    {
        private int _maxCostCents = 1000;  // $10 default
        private string _preferredProvider;
        private bool _skipOptimize;
        private string[] _customStepOrder;

        public int MaxCostCents => _maxCostCents;
        public string PreferredProvider => _preferredProvider;
        public bool SkipOptimize => _skipOptimize;

        public void SetMaxCostCents(int cents)
        {
            _maxCostCents = cents;
        }

        public void SetPreferredProvider(string provider)
        {
            _preferredProvider = provider;
        }

        public void SetSkipOptimize(bool skip)
        {
            _skipOptimize = skip;
        }

        public void SetCustomStepOrder(string[] order)
        {
            _customStepOrder = order;
        }

        public UserConstraints GetConstraints()
        {
            return new UserConstraints
            {
                MaxCostCents = _maxCostCents,
                PreferredProvider = _preferredProvider,
                SkipOptimize = _skipOptimize,
                CustomStepOrder = _customStepOrder
            };
        }

        public bool IsValid()
        {
            return _maxCostCents >= 0;
        }

        public void ResetToDefaults()
        {
            _maxCostCents = 1000;
            _preferredProvider = null;
            _skipOptimize = false;
            _customStepOrder = null;
        }
    }
}
```

### Step 4: Run test (expect PASS)

```bash
cd /c/Users/idris/Desktop/.UnityAI
dotnet test Assets/Editor/MechanicsAssistant/Tests/UI/ConstraintsPanelTests.cs -v
```

Expected: PASS (10/10 tests)

### Step 5: Commit

```bash
git add Assets/Editor/MechanicsAssistant/UI/ConstraintsPanel.cs Assets/Editor/MechanicsAssistant/Tests/UI/ConstraintsPanelTests.cs
git commit -m "feat(phase7b): add ConstraintsPanel for workflow configuration"
```

---

## Task 3: MetricsDisplayPanel

**Files:**
- Create: `Assets/Editor/MechanicsAssistant/UI/MetricsDisplayPanel.cs`
- Create: `Assets/Editor/MechanicsAssistant/Tests/UI/MetricsDisplayTests.cs`

**Purpose:** Display workflow metrics: per-skill execution time, cost breakdown, provider usage, success/failure stats.

### Step 1: Write failing test

Create `Assets/Editor/MechanicsAssistant/Tests/UI/MetricsDisplayTests.cs`:

```csharp
using NUnit.Framework;
using System.Collections.Generic;
using MechanicsAssistant.UI;
using MechanicsAssistant.Workflows;

namespace MechanicsAssistant.Tests.UI
{
    [TestFixture]
    public class MetricsDisplayTests
    {
        private MetricsDisplayPanel _panel;

        [SetUp]
        public void Setup()
        {
            _panel = new MetricsDisplayPanel();
        }

        [Test]
        public void MetricsDisplayPanel_Creates_WithEmpty()
        {
            Assert.IsNotNull(_panel);
            Assert.AreEqual(0, _panel.GetTotalCostCents());
            Assert.AreEqual(0, _panel.GetTotalExecutionTimeMs());
        }

        [Test]
        public void MetricsDisplayPanel_StoresPerSkillMetrics()
        {
            var metrics = new Dictionary<string, object> { { "time_ms", 1000 }, { "cost_cents", 10 } };
            _panel.SetSkillMetrics("GenerateSkill", metrics);

            var stored = _panel.GetSkillMetrics("GenerateSkill");
            Assert.AreEqual(metrics, stored);
        }

        [Test]
        public void MetricsDisplayPanel_CalculatesTotalCost()
        {
            _panel.AddCost("GenerateSkill", 25);
            _panel.AddCost("ValidateSkill", 5);

            Assert.AreEqual(30, _panel.GetTotalCostCents());
        }

        [Test]
        public void MetricsDisplayPanel_TracksCostPerSkill()
        {
            _panel.AddCost("GenerateSkill", 20);
            Assert.AreEqual(20, _panel.GetCostForSkill("GenerateSkill"));
        }

        [Test]
        public void MetricsDisplayPanel_UpdatesTotalTime()
        {
            _panel.SetTotalExecutionTimeMs(5432);
            Assert.AreEqual(5432, _panel.GetTotalExecutionTimeMs());
        }

        [Test]
        public void MetricsDisplayPanel_RecordsProviderUsage()
        {
            _panel.RecordProviderUsage("openai", 3);
            _panel.RecordProviderUsage("anthropic", 1);

            Assert.AreEqual(3, _panel.GetProviderUsageCount("openai"));
            Assert.AreEqual(1, _panel.GetProviderUsageCount("anthropic"));
        }
    }
}
```

### Step 2-5: Implementation & Commit

Create `Assets/Editor/MechanicsAssistant/UI/MetricsDisplayPanel.cs`:

```csharp
using System.Collections.Generic;
using System.Linq;

namespace MechanicsAssistant.UI
{
    /// <summary>
    /// Displays workflow execution metrics: timing, cost, provider usage, statistics.
    /// </summary>
    public class MetricsDisplayPanel
    {
        private Dictionary<string, Dictionary<string, object>> _skillMetrics = new();
        private Dictionary<string, int> _skillCosts = new();
        private Dictionary<string, int> _providerUsage = new();
        private long _totalExecutionTimeMs;

        public void SetSkillMetrics(string skillName, Dictionary<string, object> metrics)
        {
            _skillMetrics[skillName] = metrics;
        }

        public Dictionary<string, object> GetSkillMetrics(string skillName)
        {
            return _skillMetrics.TryGetValue(skillName, out var metrics) ? metrics : new();
        }

        public void AddCost(string skillName, int cents)
        {
            if (!_skillCosts.ContainsKey(skillName))
                _skillCosts[skillName] = 0;
            _skillCosts[skillName] += cents;
        }

        public int GetCostForSkill(string skillName)
        {
            return _skillCosts.TryGetValue(skillName, out var cost) ? cost : 0;
        }

        public int GetTotalCostCents()
        {
            return _skillCosts.Values.Sum();
        }

        public void SetTotalExecutionTimeMs(long ms)
        {
            _totalExecutionTimeMs = ms;
        }

        public long GetTotalExecutionTimeMs()
        {
            return _totalExecutionTimeMs;
        }

        public void RecordProviderUsage(string providerName, int count)
        {
            _providerUsage[providerName] = count;
        }

        public int GetProviderUsageCount(string providerName)
        {
            return _providerUsage.TryGetValue(providerName, out var count) ? count : 0;
        }
    }
}
```

Commit:
```bash
git add Assets/Editor/MechanicsAssistant/UI/MetricsDisplayPanel.cs Assets/Editor/MechanicsAssistant/Tests/UI/MetricsDisplayTests.cs
git commit -m "feat(phase7b): add MetricsDisplayPanel for workflow metrics visualization"
```

---

## Task 4: StepConfigurationPanel

**Files:**
- Create: `Assets/Editor/MechanicsAssistant/UI/StepConfigurationPanel.cs`
- Create: `Assets/Editor/MechanicsAssistant/Tests/UI/StepConfigurationTests.cs`

**Purpose:** Configure workflow step execution: enable/disable toggles, drag-drop reordering, visibility.

### Test & Implementation (8 tests)

Create tests similar to Tasks 1-3. Key test cases:
- Create with default step order (Generate → Validate → Optimize → Attach)
- Enable/disable individual steps
- Reorder steps
- Get configured order
- Validate step dependencies (e.g., can't attach before validate)
- Reset to defaults

### Implementation
```csharp
public class StepConfigurationPanel
{
    private Dictionary<string, bool> _stepEnabled = new()
    {
        { "GenerateSkill", true },
        { "ValidateSkill", true },
        { "OptimizeSkill", true },
        { "AttachSkill", true }
    };
    private List<string> _customOrder;

    public void SetStepEnabled(string skillName, bool enabled)
    public bool IsStepEnabled(string skillName)
    public void SetCustomOrder(List<string> order)
    public List<string> GetExecutionOrder()
    public void ResetToDefaults()
}
```

Commit:
```bash
git add Assets/Editor/MechanicsAssistant/UI/StepConfigurationPanel.cs Assets/Editor/MechanicsAssistant/Tests/UI/StepConfigurationTests.cs
git commit -m "feat(phase7b): add StepConfigurationPanel for workflow step control"
```

---

## Task 5: WorkflowIntegrationPanel

**Files:**
- Create: `Assets/Editor/MechanicsAssistant/UI/WorkflowIntegrationPanel.cs`
- Create: `Assets/Editor/MechanicsAssistant/Tests/UI/WorkflowUIIntegrationTests.cs`

**Purpose:** Main container combining all UI panels. Coordinates progress, constraints, metrics, and step config.

### Test & Implementation (5 tests)

Key functionality:
- Initialize with all sub-panels
- Execute workflow from UI state
- Update progress during execution
- Display results
- Handle errors gracefully

### Implementation
```csharp
public class WorkflowIntegrationPanel
{
    private WorkflowProgressPanel _progressPanel;
    private ConstraintsPanel _constraintsPanel;
    private MetricsDisplayPanel _metricsPanel;
    private StepConfigurationPanel _stepPanel;
    private MechanicsWorkflow _workflow;

    public async Task<bool> ExecuteWorkflowAsync()
    public void UpdateUIFromResult(MechanicsWorkflow.WorkflowResult result)
    public void ResetUI()
}
```

Commit:
```bash
git add Assets/Editor/MechanicsAssistant/UI/WorkflowIntegrationPanel.cs Assets/Editor/MechanicsAssistant/Tests/UI/WorkflowUIIntegrationTests.cs
git commit -m "feat(phase7b): add WorkflowIntegrationPanel coordinating all UI components"
```

---

## Task 6: MechanicsAssistantWindow Integration

**Files:**
- Modify: `Assets/Editor/MechanicsAssistant/Windows/MechanicsAssistantWindow.cs`
- Create: `Assets/Editor/MechanicsAssistant/Tests/UI/WindowIntegrationTests.cs`

**Purpose:** Integrate Phase 7B UI panels into existing window. Add workflow tab, update UI flow.

### Key Changes
1. Add `WorkflowIntegrationPanel _workflowPanel`
2. Add workflow execution button
3. Display progress during execution
4. Show results/metrics after completion
5. Handle UI state transitions
6. Tests: 10 unit tests verifying UI state, async handling, error display

Commit:
```bash
git add Assets/Editor/MechanicsAssistant/Windows/MechanicsAssistantWindow.cs Assets/Editor/MechanicsAssistant/Tests/UI/WindowIntegrationTests.cs
git commit -m "feat(phase7b): integrate Phase 7B UI panels into MechanicsAssistantWindow"
```

---

## Task 7: Full UI Integration Testing

**Files:**
- Create: `Assets/Editor/MechanicsAssistant/Tests/UI/FullUIFlowTests.cs`

**Purpose:** End-to-end testing: user sets constraints → hits generate → sees progress → views results.

### Test Cases (8 E2E tests)
1. Simple workflow (default constraints, see results)
2. Cost-constrained workflow (set budget, verify total cost)
3. Provider selection (select provider, verify usage)
4. Step skipping (disable optimize, verify execution)
5. Error handling (failed generation shows error message)
6. Progress updates (real-time step tracking)
7. Metrics display (verify costs and timings shown)
8. Multiple workflows (sequential generation, UI resets properly)

Commit:
```bash
git add Assets/Editor/MechanicsAssistant/Tests/UI/FullUIFlowTests.cs
git commit -m "test(phase7b): add comprehensive end-to-end UI integration tests"
```

---

## Summary

**Total Phase 7B Deliverables:**
- 6 UI component files (~500 LOC)
- 6 test files (55+ tests)
- 7 focused commits
- All components independently testable
- Production-ready error handling
- Responsive async-aware UI

**Quality Checklist:**
- ✅ No blocking operations (all async)
- ✅ No hardcoded values (all configurable)
- ✅ Proper error messages
- ✅ Comprehensive test coverage
- ✅ Clear separation: UI ↔ MechanicsWorkflow API
- ✅ Phase 6 systems only accessed via Workflow

**Integration Points:**
- Phase 7A: MechanicsWorkflow API
- Phase 6: Via Workflow (no direct UI-Phase 6 coupling)
- Phase 5 & Below: Working seamlessly

---

## Execution Choice

**Plan complete and saved to** `docs/superpowers/plans/2026-04-15-phase7b-ui-integration.md`

**Two execution options:**

**1. Subagent-Driven (recommended)** - Fresh subagent per task, review between tasks, fast iteration

**2. Inline Execution** - Execute tasks in this session using executing-plans, batch execution with checkpoints

**Which approach would you prefer?**
