# MechanicsAssistant - AI Code Generator for Game Mechanics

[![License: Proprietary](https://img.shields.io/badge/License-Proprietary-blue.svg)](LICENSE)
[![Unity: 2021.3+](https://img.shields.io/badge/Unity-2021.3%2B-blue.svg)](https://unity.com)
[![Tests: 305+ Passing](https://img.shields.io/badge/Tests-305%2B%20Passing-brightgreen.svg)](#testing)
[![Status: Production Ready](https://img.shields.io/badge/Status-Production%20Ready-brightgreen.svg)](#status)

---

## What is MechanicsAssistant?

**MechanicsAssistant is an AI-powered code generation plugin for Unity.** Describe game mechanics in plain English, and the plugin generates production-ready C# code in 5-20 seconds.

**Example:**
```
Input:  "Jump mechanic with spacebar input and 10 unit height"
Output: Production-ready JumpMechanic.cs script
Time:   ~8 seconds
Cost:   ~$0.03-0.10 (or FREE with Ollama)
```

---

## Why Use It?

| Benefit | Impact |
|---------|--------|
| **Speed** | Prototype game mechanics in seconds, not hours |
| **Cost** | 30-50% API savings via caching + smart provider selection |
| **Quality** | 305+ unit tests validate production-grade code |
| **Flexibility** | Choose providers: free Ollama, OpenAI GPT-4, or Claude |
| **Extensibility** | Custom skills + 7 hook points for integration |

---

## Quick Links

- **[Getting Started (5 Minutes)](Assets/Editor/MechanicsAssistant/Documentation/QUICK_START_5_MIN.md)** — First-time users
- **[Examples (3 Complete Mechanics)](Assets/Editor/MechanicsAssistant/Documentation/EXAMPLES.md)** — See it in action
- **[Cost Guide](Assets/Editor/MechanicsAssistant/Documentation/COST_OPTIMIZATION_GUIDE.md)** — Indie-friendly pricing
- **[FAQ](Assets/Editor/MechanicsAssistant/Documentation/FAQ.md)** — Common questions answered
- **[Full Documentation](Assets/Editor/MechanicsAssistant/Documentation/README.md)** — Comprehensive reference

---

## Features

✅ **5-20 Second Generation** — From concept to code  
✅ **Production-Ready Output** — 305+ unit tests validate quality  
✅ **Cost-Optimized** — 30-50% savings via caching + provider selection  
✅ **Flexible Providers** — OpenAI GPT-4, Anthropic Claude, or free Ollama  
✅ **Extensible** — Custom skills + 7 hook points for integration  
✅ **Cost Dashboard** — Track spending in real-time  
✅ **Batch Generation** — 40-60% faster for multiple mechanics  
✅ **Undo/Redo** — Full workflow reversibility

---

## Installation

### Quick (2 minutes)

1. **Import the package**
   - Download the `.unitypackage` file
   - In Unity: Assets → Import Package → Custom Package
   - Select all files, click Import

2. **Configure API (choose one)**
   - **Option A: Free Ollama** (recommended for hobbyists)
     - [Install Ollama](https://ollama.ai)
     - Run: `ollama pull mistral`
     - In MechanicsAssistant, set Provider to Ollama
   
   - **Option B: OpenAI** (fast, ~$0.05 per generation)
     - Get API key from [platform.openai.com](https://platform.openai.com)
     - In MechanicsAssistant, set Provider to OpenAI, paste key
   
   - **Option C: Anthropic Claude** (high quality, ~$0.08 per generation)
     - Get API key from [console.anthropic.com](https://console.anthropic.com)
     - In MechanicsAssistant, set Provider to Anthropic, paste key

3. **Start generating!**
   - Open: Windows → AI → MechanicsAssistant
   - Type: "Jump mechanic with spacebar input"
   - Click Generate
   - Watch it work!

---

## Usage Example

### Step 1: Describe Your Mechanic
```
"Create a dash mechanic with 50 unit range, 1 second duration, and 2 second cooldown"
```

### Step 2: Generate
Click the blue **Generate** button and wait 5-15 seconds.

### Step 3: Use Immediately
The generated script attaches to your selected GameObject(s). It's ready to use right now.

```csharp
// Generated code looks like this:
public class DashMechanic : MonoBehaviour
{
    public float dashSpeed = 50f;
    public float dashDuration = 1f;
    public float dashCooldown = 2f;
    // ... full implementation ...
}
```

---

## Supported Mechanics

Any game mechanic you can describe:

- **Movement:** Jump, dash, sprint, slide, climb
- **Combat:** Attack, block, combo, knockback
- **UI:** Button effects, fade transitions, menu navigation
- **Physics:** Gravity zones, bounce mechanics, friction areas
- **Game Systems:** Inventory, dialogue, state machines

---

## Requirements

- **Unity:** 2021.3 LTS or later
- **Platform:** Windows, macOS, Linux
- **Internet:** Required for API providers (optional for Ollama after model download)
- **.NET Framework:** 4.7.1 or higher

---

## Supported AI Providers

| Provider | Model | Speed | Cost | Quality |
|----------|-------|-------|------|---------|
| **OpenAI** | GPT-4, GPT-4 Turbo, GPT-3.5 | Fast | $0.001-0.30/gen | ★★★★★ |
| **Anthropic** | Claude 3 (Opus, Sonnet, Haiku) | Medium | $0.0005-0.10/gen | ★★★★★ |
| **Ollama** | Mistral, Neural-Chat, CodeLlama | Medium | FREE | ★★★★☆ |

---

## Documentation

### For Beginners
- [QUICK_START_5_MIN.md](Assets/Editor/MechanicsAssistant/Documentation/QUICK_START_5_MIN.md) — Your first mechanic in 5 minutes
- [EXAMPLES.md](Assets/Editor/MechanicsAssistant/Documentation/EXAMPLES.md) — 3 complete, tested mechanics
- [FAQ.md](Assets/Editor/MechanicsAssistant/Documentation/FAQ.md) — Common questions

### For Cost-Conscious Devs
- [COST_OPTIMIZATION_GUIDE.md](Assets/Editor/MechanicsAssistant/Documentation/COST_OPTIMIZATION_GUIDE.md) — Free and cheap options

### For Advanced Users
- [IMPLEMENTATION_GUIDE.md](Assets/Editor/MechanicsAssistant/Documentation/IMPLEMENTATION_GUIDE.md) — Extending the system
- [HOOKS_GUIDE.md](Assets/Editor/MechanicsAssistant/Documentation/HOOKS_GUIDE.md) — Custom hooks
- [ERROR_HANDLING_GUIDE.md](Assets/Editor/MechanicsAssistant/Documentation/ERROR_HANDLING_GUIDE.md) — Troubleshooting

### Full Reference
- [Full Documentation](Assets/Editor/MechanicsAssistant/Documentation/README.md) — Complete technical reference

---

## Testing

**305+ unit tests** covering all functionality:

```bash
# Run tests in Unity
Windows → Test Runner → EditMode / PlayMode

# Run via command line
unity -projectPath . -runTests -testPlatform editmode
```

All tests pass on:
- ✅ Unity 2021.3 LTS
- ✅ Unity 2024.1 LTS (latest)
- ✅ Windows, macOS, Linux

---

## Performance

| Metric | Value |
|--------|-------|
| **Generation Time** | 5-20 seconds |
| **Caching Speedup** | <1 second (reuse cached results) |
| **Cost Savings** | 30-50% via caching |
| **Plugin Init** | <500ms |
| **Memory Footprint** | ~10-20MB |
| **UI Responsiveness** | 60 FPS stable |

---

## Cost Examples

### Hobby Developer ($0/month)
```
Tool: Ollama (free, local)
Mechanics: Unlimited
Monthly Cost: $0
Setup: 15 minutes (one-time)
```

### Serious Indie ($5/month)
```
Tool: OpenAI GPT-4o (~$0.05 per generation)
Mechanics: 100 per month
Monthly Cost: ~$5
Setup: 5 minutes (one-time)
```

### Professional Studio ($100+/month)
```
Tool: OpenAI + Claude (custom workflow)
Mechanics: 1000+ per month
Monthly Cost: $100+
Setup: Custom integration
```

---

## License

See [LICENSE](LICENSE) file. MechanicsAssistant is proprietary software with a clear usage license.

---

## Contributing

**Bug Reports & Suggestions:**
- Check [FAQ.md](Assets/Editor/MechanicsAssistant/Documentation/FAQ.md) first
- Review [ERROR_HANDLING_GUIDE.md](Assets/Editor/MechanicsAssistant/Documentation/ERROR_HANDLING_GUIDE.md)
- Open an issue with reproducible steps

---

## Changelog

### v1.0.0 (Current)
- ✅ AI-powered code generation
- ✅ 305+ comprehensive unit tests
- ✅ OpenAI and Anthropic provider support
- ✅ Free Ollama support (local generation)
- ✅ 7-stage hook extensibility system
- ✅ Cost optimization with caching
- ✅ Batch generation support
- ✅ Full undo/redo
- ✅ Production-ready error handling

---

## Support

**Before contacting support:**
1. Check [FAQ.md](Assets/Editor/MechanicsAssistant/Documentation/FAQ.md)
2. Review [QUICK_START_5_MIN.md](Assets/Editor/MechanicsAssistant/Documentation/QUICK_START_5_MIN.md)
3. Check [ERROR_HANDLING_GUIDE.md](Assets/Editor/MechanicsAssistant/Documentation/ERROR_HANDLING_GUIDE.md)

**For issues:**
- Check logs in Unity Console window
- Verify API configuration
- Try with a minimal test scene

---

## Roadmap

- Enhanced UI dashboard
- More AI provider integrations
- Community skill library
- Advanced analytics
- IDE plugins (VSCode integration)

---

## Credits

Built with ❤️ for game developers.

**MechanicsAssistant v1.0.0** — Production Ready

---
