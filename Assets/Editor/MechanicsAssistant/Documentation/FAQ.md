# Frequently Asked Questions (FAQ)

**Last Updated:** 2026-04-20  
**Questions Answered:** 15

---

## General Questions

### Q1: What is MechanicsAssistant?
**A:** MechanicsAssistant is a Unity Editor plugin that generates game mechanics from natural language descriptions using AI. You describe what you want ("Jump mechanic"), and it generates production-ready C# code in 5-20 seconds.

---

### Q2: Is this free or paid?
**A:** The **plugin is FREE**. However, AI providers charge for their services:
- **Ollama:** Free (runs locally on your computer)
- **Gemini:** Very cheap (~$0.10 per 1M tokens, ~$0.00007 per generation)
- **OpenAI:** ~$0.03-0.10 per generation
- **Anthropic:** ~$0.05-0.15 per generation

Most indie devs use Ollama (free) or Gemini (ultra-cheap) and spend $0-2/month.

---

### Q3: Do I need an internet connection?
**A:** 
- **Ollama (free):** No, after model download. Runs entirely on your computer.
- **OpenAI/Anthropic:** Yes, requires internet to call their APIs.

---

### Q4: What code quality can I expect?
**A:** Production-ready. Every generated script:
- Passes syntax validation
- Follows C# best practices
- Has proper error handling
- Is tested against 305+ unit tests

You can use the generated code directly in a shipped game.

---

### Q5: Can I customize the generated code?
**A:** Absolutely. Generated code is just C# in a `.cs` file. Edit it like any other script:
- Change variable names
- Adjust values (jumpHeight, dashSpeed, etc.)
- Add your own logic on top
- MechanicsAssistant supports full undo/redo if you change your mind

---

### Q6: What if the code doesn't do what I want?
**A:** Try one of these:
1. **Be more specific:** "Jump mechanic with Input.GetKeyDown(KeyCode.Space) and 10 unit height"
2. **Regenerate:** Use the same prompt again (with or without tweaks)
3. **Edit manually:** The code is yours; edit it directly
4. **Check the error:** Look at the Console for error messages

---

## Installation & Setup

### Q7: How do I install MechanicsAssistant?
**A:** 
1. Import the `.unitypackage` file (Assets → Import Package → Custom Package)
2. Click the gear icon to configure your AI provider (Ollama, OpenAI, or Anthropic)
3. Add your API key (or leave blank if using local Ollama)
4. Click Save

That's it! You're ready to generate mechanics.

---

### Q8: I'm getting an error during installation. What do I do?
**A:** 
- **Import error?** Make sure you're using Unity 2021.3 or later
- **Compilation error?** Check the Console for specific errors
- **Missing files?** Re-download the package and reimport

If problems persist, check [ERROR_HANDLING_GUIDE.md](ERROR_HANDLING_GUIDE.md).

---

### Q9: What Unity versions does this support?
**A:** 
- **Minimum:** Unity 2021.3 LTS
- **Tested:** Up to Unity 2024.1 LTS

Older versions may work but aren't officially supported.

---

## API Providers & Configuration

### Q10: How do I set up Ollama (free option)?
**A:** 
1. [Download Ollama](https://ollama.ai)
2. Install and run it
3. Open Terminal/Command Prompt and run: `ollama pull mistral`
4. In MechanicsAssistant, select Provider: **Ollama**, enter `http://localhost:11434`
5. Click Save

Done! You now have unlimited free code generation (locally).

---

### Q11: How do I set up OpenAI?
**A:** 
1. Go to [platform.openai.com](https://platform.openai.com)
2. Sign up (requires credit card)
3. Create an API key (Settings → API Keys)
4. Set a spending limit (Settings → Billing → Usage Limits) — e.g., $10/month hard limit
5. In MechanicsAssistant, select Provider: **OpenAI**, paste your API key
6. Click Save

---

### Q12: How do I set up Anthropic Claude?
**A:** 
1. Go to [console.anthropic.com](https://console.anthropic.com)
2. Sign up (requires credit card)
3. Create an API key
4. In MechanicsAssistant, select Provider: **Anthropic**, paste your API key
5. Click Save

---

### Q12b: How do I set up Google Gemini (Recommended)?
**A:** 
1. Go to [aistudio.google.com/app/apikeys](https://aistudio.google.com/app/apikeys)
2. Sign in with Google (or create account - free)
3. Click "Create API Key"
4. Copy the key (no credit card needed for free tier)
5. In MechanicsAssistant, select Provider: **Gemini**, paste your API key
6. Click Save

**Why Gemini?**
- Costs only $0.10 per 1M tokens (75% cheaper than OpenAI)
- Very fast responses (Gemini 2.0 Flash is blazing fast)
- Free tier: 60 requests/minute, no credit card required
- See [04-GeminiSetup.md](04-GeminiSetup.md) for detailed guide

### Q13: What if I accidentally spend too much money?
**A:** 
- **OpenAI:** Set a Hard Limit in Settings → Billing (e.g., $10/month). It stops you if you exceed it.
- **Anthropic:** Monitor your spend in the console dashboard
- **Ollama:** Can't overspend (it's free)

**Prevention:** Start with Ollama or set a low spending limit while testing.

---

## Troubleshooting

### Q14: "Plugin window doesn't appear"
**A:** 
- Make sure you imported the package (check the console for errors)
- Try: Windows → AI → MechanicsAssistant
- If it still doesn't appear, check that no compiler errors exist (Console window)
- Restart Unity if needed

---

### Q15: "Generation timeout (>30 seconds)"
**A:** 
- Check your internet connection
- The AI provider might be rate-limiting you (try again in 1 minute)
- Try a faster model:
  - OpenAI: Use `gpt-3.5-turbo` instead of `gpt-4`
  - Anthropic: Use `claude-haiku` instead of `claude-opus`
  - Ollama: Already the local speed

---

## Advanced Questions

### Q16: Can I integrate MechanicsAssistant into my own tools?
**A:** Yes! See [IMPLEMENTATION_GUIDE.md](IMPLEMENTATION_GUIDE.md) and [HOOKS_GUIDE.md](HOOKS_GUIDE.md) for details on:
- Custom skill registration
- Hook points for integration
- API reference

---

### Q17: What's the difference between providers (Ollama, OpenAI, Anthropic)?
**A:** 
| Provider | Speed | Cost | Quality | Privacy | Setup |
|----------|-------|------|---------|---------|-------|
| Ollama (local) | Medium | Free | Good | Excellent | Easy |
| Gemini | Very Fast | $0.10/1M (~$0.00007/gen) | Excellent | Good | Very Easy |
| OpenAI (GPT-4) | Fast | $15/1M (~$0.05/gen) | Excellent | Good | Medium |
| Anthropic (Claude) | Medium | $3/1M (~$0.08/gen) | Excellent | Good | Medium |

**Recommendation:** 
1. For **free/offline:** Use Ollama
2. For **best cost:** Use Gemini (no credit card needed, free tier available)
3. For **maximum quality:** Use OpenAI or Anthropic if budget allows

---

### Q18: Can I run multiple generations at once?
**A:** Yes, MechanicsAssistant supports batch generation:
1. Queue multiple generation requests
2. They run in parallel (40-60% faster than sequential)
3. Check the Queue panel to see progress

---

## Cost Questions

### Q19: How much will this cost me per month?
**A:** 
- **Ollama:** $0/month
- **Gemini (light use, 10 gens/month):** ~$0.001/month (essentially free)
- **Gemini (heavy use, 100 gens/month):** ~$0.007/month
- **OpenAI (light use, 10 gens/month):** ~$0.50/month
- **OpenAI (moderate use, 50 gens/month):** ~$2.50/month
- **OpenAI (heavy use, 100 gens/month):** ~$5.00/month

**Gemini is 100-500x cheaper than OpenAI while offering similar quality.**

See [COST_OPTIMIZATION_GUIDE.md](COST_OPTIMIZATION_GUIDE.md) and [04-GeminiSetup.md](04-GeminiSetup.md) for details.

---

### Q20: How can I save money?
**A:** 
1. **Use Ollama** (free, local, no API costs)
2. **Enable caching** (MechanicsAssistant does this automatically; rerunning the same prompt costs $0)
3. **Use cheaper models** for drafts (gpt-3.5-turbo is 50x cheaper than gpt-4)
4. **Batch similar requests** (combine multiple mechanics into one prompt)
5. **Set spending limits** (prevents surprise bills)

---

## Still Have Questions?

- Check [QUICK_START_5_MIN.md](QUICK_START_5_MIN.md) for beginner help
- Review [EXAMPLES.md](EXAMPLES.md) to see it in action
- See [ERROR_HANDLING_GUIDE.md](ERROR_HANDLING_GUIDE.md) for troubleshooting
- Check [IMPLEMENTATION_GUIDE.md](IMPLEMENTATION_GUIDE.md) for advanced usage

---

**Last Updated:** 2026-04-20  
**Status:** Complete
