# Your First Mechanic in 5 Minutes

**Goal:** Create a working Jump mechanic without writing a single line of code.  
**Time Required:** ~5 minutes  
**Prior Knowledge:** None required!

---

## Step 1: Install the Plugin (1 min)

**What you're doing:** Adding MechanicsAssistant to your Unity project.

1. Download the `.unitypackage` file
2. In Unity, go to **Assets → Import Package → Custom Package**
3. Select the downloaded `.unitypackage`
4. Click **Import** (accept all files)
5. Wait for compilation (~30-60 seconds)

✅ **You should see:** No errors in the console, and a new menu item `Windows → AI → MechanicsAssistant`

---

## Step 2: Open MechanicsAssistant Window (30 sec)

**What you're doing:** Launching the plugin interface.

1. Click the menu: **Windows → AI → MechanicsAssistant**
2. A new window appears on the right side (or wherever you dock it)

✅ **You should see:** A window with:
- A configuration button (gear icon) at the top
- An input field saying "Describe your mechanic..."
- A blue **Generate** button

---

## Step 3: Configure Your API Provider (1 min)

**What you're doing:** Telling the plugin which AI model to use.

**Option A: Use Free Local AI (Ollama)**
1. First, [install Ollama](https://ollama.ai)
2. Run: `ollama pull mistral` (or `neural-chat`)
3. In MechanicsAssistant, click the gear icon
4. Set Provider to **Ollama**
5. Enter: `http://localhost:11434`
6. Click **Save**

**Option B: Use OpenAI (Paid ~$0.01-0.10 per generation)**
1. Get an API key from [platform.openai.com](https://platform.openai.com)
2. In MechanicsAssistant, click the gear icon
3. Set Provider to **OpenAI**
4. Paste your API key
5. Click **Save**

**Option C: Use Anthropic Claude (Paid ~$0.02-0.15 per generation)**
1. Get an API key from [console.anthropic.com](https://console.anthropic.com)
2. In MechanicsAssistant, click the gear icon
3. Set Provider to **Anthropic**
4. Paste your API key
5. Click **Save**

✅ **You should see:** "Configuration saved" message (no red errors)

---

## Step 4: Select Your Test GameObject (30 sec)

**What you're doing:** Picking where to attach the generated mechanic.

1. In your scene, create a new **Empty GameObject** (Ctrl+Shift+N or right-click in Hierarchy)
2. Name it **PlayerCharacter** (or any name you like)
3. Click on it to select it

✅ **You should see:** The object highlighted in the Hierarchy

---

## Step 5: Generate Your First Mechanic (1 min)

**What you're doing:** Telling the AI what you want, and letting it generate code.

1. Click in the MechanicsAssistant input field (where it says "Describe your mechanic...")
2. Type: **Jump mechanic with spacebar input and 5 unit height**
3. Press **Enter** or click the blue **Generate** button
4. Wait for the magic... (typically 5-15 seconds)

✅ **You should see:** A green success message saying "Code generated and attached!"

---

## Step 6: View Your Generated Code (1 min)

**What you're doing:** Checking what the AI created for you.

1. Look at your **PlayerCharacter** in the Inspector (right side)
2. You should see a new script component attached (something like `JumpMechanic`)
3. Click on it to expand and see the code
4. Read through it — it's real C# code, ready to use!

✅ **You should see:**
```csharp
public class JumpMechanic : MonoBehaviour
{
    public float jumpHeight = 5f;
    private Rigidbody rb;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            rb.velocity = new Vector3(rb.velocity.x, Mathf.Sqrt(jumpHeight * -2f * Physics.gravity.y), rb.velocity.z);
        }
    }
}
```

---

## Step 7: Test Your Mechanic in Play Mode (1 min)

**What you're doing:** Seeing your generated code in action.

1. Make sure your **PlayerCharacter** GameObject has a **Rigidbody** component
   - If not: Click **Add Component** in the Inspector, search for "Rigidbody", add it
2. Click the Play button (▶) at the top of Unity
3. Press **Spacebar** in the game window
4. Watch your character jump! 🎉

✅ **You should see:** Your character moves upward when you press spacebar, then falls back down (gravity).

---

## Congratulations! 🎉

You just generated production-ready game code using AI in under 5 minutes.

### What's Next?

- **Try another mechanic:** Dash, wall-slide, double-jump, anything you can imagine
- **Customize the code:** Edit the generated script directly in the Inspector
- **Undo changes:** MechanicsAssistant supports full undo/redo
- **Learn more:** Check out [EXAMPLES.md](EXAMPLES.md) for intermediate mechanics

### Common Questions?

See [FAQ.md](FAQ.md) for troubleshooting and deeper explanations.

### Want to Understand More?

- [COST_OPTIMIZATION_GUIDE.md](COST_OPTIMIZATION_GUIDE.md) — How to save money on API calls
- [IMPLEMENTATION_GUIDE.md](IMPLEMENTATION_GUIDE.md) — For advanced users who want to customize

---

**That's it! You're officially a MechanicsAssistant power user.** 💪
