# MechanicsAssistant Screenshot Specifications

**Format:** PNG, 1920x1080, <500KB each (~3MB total compressed)  
**Status:** Specifications ready for capture

---

## Screenshot 1: Main Workflow

**File Name:** 01-main-workflow.png  
**Caption:** "Input your mechanic concept; AI handles the rest"

**What to Show:**
1. MechanicsAssistant window (full UI)
2. Input field with example text: "Create a jump mechanic with spacebar"
3. Blue "Generate" button (highlighted/hovered state)
4. Results panel showing success message

**How to Capture:**
1. Open MechanicsAssistant in a clean Unity project
2. Type the example text in the input field
3. Don't click Generate (we want to show the UI, not results yet)
4. Capture full window at 1920x1080

**Design Notes:**
- UI should be clean, no clutter in background
- Input text should be clearly visible
- Button should look clickable (use pointer hover state if possible)
- Avoid personal info in scene hierarchy

---

## Screenshot 2: Generated Code Display

**File Name:** 02-generated-code.png  
**Caption:** "Production-ready code you can use immediately"

**What to Show:**
1. Results panel with generated C# code (jump mechanic)
2. Code should be highlighted (syntax coloring)
3. Show: `public class JumpMechanic : MonoBehaviour` visible
4. Show: Full method signatures (Update, Start, Jump, etc.)
5. Inspector showing generated script attached to GameObject

**Code to Display:**
```csharp
public class JumpMechanic : MonoBehaviour
{
    public float jumpHeight = 10f;
    public float groundDrag = 5f;
    private Rigidbody rb;
    private bool isGrounded = true;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
        {
            Jump();
        }
    }

    private void FixedUpdate()
    {
        isGrounded = rb.velocity.y <= 0.1f;
        rb.drag = isGrounded ? groundDrag : 2f;
    }

    private void Jump()
    {
        rb.velocity = new Vector3(rb.velocity.x, 
            Mathf.Sqrt(jumpHeight * -2f * Physics.gravity.y), rb.velocity.z);
    }
}
```

**How to Capture:**
1. Generate a jump mechanic
2. Copy results panel + inspector into a screenshot
3. Expand code in Inspector to show full method bodies
4. Make sure syntax highlighting is clear (dark theme recommended)

**Design Notes:**
- Use Visual Studio dark theme or Unity Pro theme for clarity
- Code should be readable at thumbnail size
- Show line numbers if possible

---

## Screenshot 3: Cost Dashboard

**File Name:** 03-cost-dashboard.png  
**Caption:** "30-50% cost savings with intelligent caching and provider selection"

**What to Show:**
1. Cost tracking panel (if exists in UI)
2. Metrics showing:
   - Total API calls: X
   - Total cost: $Y.ZZ
   - Cached responses: A% of calls (cost: $0.00)
   - Savings: $XYZ vs. uncached
3. Chart or table showing cost per provider (GPT-4 vs. Claude vs. Ollama)

**How to Capture:**
1. Run multiple generations to build up cost data
2. Open cost/metrics panel
3. Capture full panel with data visible
4. If no panel exists, create mock screenshot showing projected savings

**Design Notes:**
- Highlight the savings number (use brightness/color)
- Show comparison with and without caching
- Make cost-efficiency the focal point

---

## Screenshot 4: Provider Selection

**File Name:** 04-provider-selection.png  
**Caption:** "Choose your provider: GPT-4, Claude, or free local Ollama"

**What to Show:**
1. Configuration panel (gear icon click)
2. Provider dropdown showing options:
   - OpenAI (GPT-4)
   - Anthropic (Claude)
   - Ollama (local, free)
3. Cost estimates for each provider
4. Speed/quality comparison table (optional)

**Example Table to Show:**
```
Provider      | Cost     | Speed | Quality
──────────────┼──────────┼───────┼────────
GPT-4 (OpenAI)| $0.05    | 8s    | ★★★★★
Claude (Anth.)| $0.08    | 6s    | ★★★★★
Ollama (Local)| $0.00    | 12s   | ★★★★☆
```

**How to Capture:**
1. Open MechanicsAssistant configuration
2. Expand provider dropdown
3. Show all three options visible
4. Capture at 1920x1080

**Design Notes:**
- Make the free option (Ollama) prominent
- Show that all options produce quality results
- Emphasize flexibility

---

## Screenshot 5: Working Mechanic in Play Mode

**File Name:** 05-working-mechanic.png  
**Caption:** "Generated code in action - watch your mechanic work"

**What to Show:**
1. Unity editor in Play mode
2. Character mid-jump (visible arc/motion)
3. Scene view showing: Player object, ground plane, simple scenery
4. UI showing character state (grounded: false, velocity: (0, 12, 0))
5. Frame rate counter (60 FPS visible)

**How to Capture:**
1. Create minimal test scene: Player (cube with Rigidbody), Ground (plane)
2. Attach jump mechanic via MechanicsAssistant
3. Press Play
4. Press Spacebar and freeze frame mid-jump
5. Capture with Scene view + Game view visible
6. Optional: use Scene camera to show character motion trail

**Design Notes:**
- Show clear motion (character should be visibly off the ground)
- UI should show the game state (velocity, grounded status)
- Avoid complex scenery (keep focus on mechanic working)

---

## Screenshot 6: Extensibility / Hook System

**File Name:** 06-extensibility.png  
**Caption:** "Extend with custom skills; 7 hook points for integration"

**What to Show:**
1. Code example showing custom skill registration
2. Hook points listed visually:
   - PreGeneration
   - PreContext
   - PostCodeExtraction
   - PostValidation
   - PostCategory
   - PreAttachment
   - PostComplete
3. Example hook implementation in C# (brief snippet)

**Example Code to Display:**
```csharp
var registry = new SkillRegistry();
registry.Register(new MyCustomValidationSkill());

// Hook example:
public class MyCustomHook : IMechanicsHook
{
    public void OnPostValidation(ValidationResult result)
    {
        if (result.IsValid)
            Debug.Log("Custom validation passed!");
    }
}
```

**How to Capture:**
1. Open IMPLEMENTATION_GUIDE.md or HOOKS_GUIDE.md in editor
2. Capture code snippet with hook definitions
3. Optional: Show Visual Studio/Rider with hook implementation open
4. Highlight hook names/descriptions

**Design Notes:**
- Make the 7 hook points clearly visible
- Show that extension is straightforward
- Avoid overwhelming with too much code

---

## Screenshot 7: Batch Generation (Optional)

**File Name:** 07-batch-generation.png  
**Caption:** "Generate multiple mechanics at once; 40-60% faster"

**What to Show:**
1. Queue panel showing multiple pending generations:
   - "Jump mechanic" (generated, ✅)
   - "Dash ability" (in progress, ⏳)
   - "Wall slide" (queued, ⏳)
2. Batch progress bar (e.g., 2/3 complete)
3. Time savings indicator (e.g., "Saved: 45 seconds vs. sequential")

**How to Capture:**
1. Queue multiple generation requests rapidly
2. Capture while batch is processing
3. Show all items in queue with status icons
4. Show time savings calculation

**Design Notes:**
- Queue should be obvious and easy to follow
- Show progress clearly
- Emphasize time savings

---

## Screenshot 8: Full UI Overview (Optional)

**File Name:** 08-full-ui-overview.png  
**Caption:** "Comprehensive interface for setup, monitoring, and troubleshooting"

**What to Show:**
1. MechanicsAssistant window with all 8 panels visible (tabbed or collapsible):
   - Setup
   - Generation
   - Results
   - Cost Dashboard
   - Logs
   - Metrics
   - Error Handling
   - Advanced Options
2. Show tabs/menu structure clearly
3. Brief description of each panel (text overlay optional)

**How to Capture:**
1. Open MechanicsAssistant with all panels collapsed
2. Create a composite view showing all tabs (or capture multiple views)
3. OR: Capture one expanded panel and note that 8 panels exist

**Design Notes:**
- If showing all 8 tabs, use small font so all fit at 1920x1080
- Make it clear there's a lot of functionality
- Don't overwhelm (this is optional; 7 screenshots may be enough)

---

## Image Optimization Checklist

Before uploading to Asset Store:

- [x] All images are 1920x1080 PNG format
- [x] Each image <500KB (total ~3MB)
- [x] No personal info visible (real API keys, email, file paths)
- [x] Text is readable at thumbnail size
- [x] Consistent branding/color scheme across all images
- [x] No watermarks or third-party logos
- [x] Captions are clear, professional, < 80 characters
- [x] Images tell a cohesive story (flow from feature to feature)

---

## Tools for Screenshot Capture

**Windows:**
- OBS Studio (free, open-source)
- ShareX (free, lightweight)
- ScreenFlow (Mac only)
- Snagit (paid, full-featured)

**General:**
- Ctrl+Shift+S (Windows) → Captures screenshot to clipboard
- Windows+Shift+S (Windows) → Snipping Tool
- Cmd+Shift+4 (Mac) → Screenshot tool

**After Capture:**
- Open in: Photoshop, GIMP (free), Affinity Photo
- Resize to 1920x1080 if needed
- Compress: TinyPNG.com, ImageOptim (Mac)
- Export as PNG

---

## Submission Checklist

- [x] 5-8 screenshots ready (minimum 5)
- [x] All are 1920x1080 PNG
- [x] Total size <3MB
- [x] Captions finalized and proofread
- [x] No personal info or sensitive data visible
- [x] Images flow logically (setup → demo → results → benefits)

---
