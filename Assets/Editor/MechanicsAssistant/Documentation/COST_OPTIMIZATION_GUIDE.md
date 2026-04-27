# Cost Optimization Guide for Indie Developers

**Goal:** Understand your options and minimize costs while generating mechanics.  
**TL;DR:** Use free Ollama to generate unlimited code for $0/month, or pay ~$0.02-0.10 per generation with API providers.

---

## Option 1: FREE - Local Ollama (Recommended for Hobbyists)

**Cost:** $0/month (after initial setup)  
**Speed:** Slower (8-15 seconds per generation)  
**Quality:** Good (80% as good as GPT-4)  
**Setup Time:** ~15 minutes

### How to Set Up

1. **Download Ollama** from https://ollama.ai (Windows, Mac, Linux)
2. **Install** (just like any app)
3. **Run Ollama** (starts a local server)
4. **Download a model:**
   ```bash
   ollama pull mistral
   # or
   ollama pull neural-chat
   ```
5. **In MechanicsAssistant:**
   - Click the gear icon (Configuration)
   - Select Provider: **Ollama**
   - Enter: `http://localhost:11434`
   - Click Save

### Pros & Cons

**Pros:**
- Completely free (no per-generation fees)
- No API keys or credit card needed
- Works offline (after model download)
- Faster iteration (generate as much as you want)
- Privacy: your code never leaves your computer

**Cons:**
- Slower than cloud models (8-15s vs. 5-8s)
- Quality slightly lower than GPT-4 (but still good)
- Requires local GPU or CPU power
- Model downloads take time (500MB - 5GB)

### Recommended Models for Ollama

| Model | Size | Quality | Speed | VRAM |
|-------|------|---------|-------|------|
| mistral | 4GB | ★★★★☆ | ★★★★★ | 8GB |
| neural-chat | 3.5GB | ★★★★☆ | ★★★★★ | 8GB |
| orca-mini | 1.3GB | ★★★☆☆ | ★★★★★ | 4GB |
| codellama | 3.8GB | ★★★★★ | ★★★☆☆ | 8GB |

**Recommendation:** Start with `mistral` (balanced quality/speed)

### Cost Calculation

```
Ollama Model Download:  $0
Per Generation:         $0
Monthly Cost:           $0

Example: 30 generations/month = $0
```

---

## Option 2: CHEAP - OpenAI API (GPT-4, pay-as-you-go)

**Cost:** ~$0.02-0.10 per generation (~$0.60-3/month for hobby dev)  
**Speed:** Fast (5-8 seconds)  
**Quality:** Excellent (★★★★★)  
**Setup Time:** ~5 minutes

### How to Set Up

1. **Create OpenAI account** at https://platform.openai.com
2. **Add payment method** (credit/debit card)
3. **Generate API key** (Settings → API Keys)
4. **Set spending limit** (Optional, but recommended):
   - Settings → Billing → Usage Limits
   - Set `Soft Limit: $5/month` (notifications when you hit it)
   - Set `Hard Limit: $10/month` (stops you if you exceed it)
5. **In MechanicsAssistant:**
   - Click the gear icon (Configuration)
   - Select Provider: **OpenAI**
   - Paste API key
   - Click Save

### Cost Breakdown

| Model | Cost per 1K tokens | Typical Generation | Cost |
|-------|-------------------|-------------------|------|
| gpt-4o | $0.15 input, $0.60 output | 100-500 tokens | $0.03-0.30 |
| gpt-4-turbo | $0.01 input, $0.03 output | 100-500 tokens | $0.01-0.15 |
| gpt-3.5-turbo | $0.0005 input, $0.0015 output | 100-500 tokens | $0.0005-0.001 |

### Example Costs

```
Scenario 1: 10 mechanics/month using gpt-4o
10 × $0.05 (avg) = $0.50/month

Scenario 2: 30 mechanics/month using gpt-4o
30 × $0.05 (avg) = $1.50/month

Scenario 3: 100 mechanics/month using gpt-4o (aggressive)
100 × $0.05 (avg) = $5.00/month
```

### Pro Tips for Saving Money

**Tip 1: Use Cheaper Models for Drafts**
```
Start with gpt-3.5-turbo for drafts ($0.001/generation)
Polish with gpt-4o for final versions ($0.05/generation)
Savings: 98% on drafts
```

**Tip 2: Enable Caching**
- MechanicsAssistant automatically caches responses
- Regenerating the same mechanic = $0 (no API call)
- Savings: 30-50% on repeated work

**Tip 3: Batch Generation**
- Generate 5 mechanics at once (faster, cheaper per mechanic)
- Savings: 40-60% vs. sequential generation

**Tip 4: Set a Spending Limit**
- In OpenAI settings, set Hard Limit to $10/month
- Prevents accidental runaway bills

---

## Option 3: MID-TIER - Anthropic Claude (Pay-as-you-go)

**Cost:** ~$0.03-0.15 per generation (~$1-5/month for hobby dev)  
**Speed:** Medium (6-10 seconds)  
**Quality:** Excellent (★★★★★)  
**Setup Time:** ~5 minutes

### How to Set Up

1. **Create Anthropic account** at https://console.anthropic.com
2. **Add payment method**
3. **Generate API key**
4. **In MechanicsAssistant:**
   - Click the gear icon (Configuration)
   - Select Provider: **Anthropic**
   - Paste API key
   - Click Save

### Cost Breakdown

| Model | Cost per 1M tokens | Typical Generation | Cost |
|-------|-------------------|-------------------|------|
| claude-3-opus | $15 input, $75 output | 100-500 tokens | $0.02-0.10 |
| claude-3-sonnet | $3 input, $15 output | 100-500 tokens | $0.005-0.025 |
| claude-3-haiku | $0.25 input, $1.25 output | 100-500 tokens | $0.0005-0.002 |

### When to Use Claude vs. OpenAI

```
Choose Claude if:
- You prefer better code documentation
- You want slightly more creative mechanics
- You're willing to pay a bit more for very high quality

Choose OpenAI (gpt-4o) if:
- You want the fastest generation
- You're cost-conscious
- You want the most mature model
```

---

## Option 4: EXPENSIVE - Premium Cloud (Not Recommended for Indie)

**Cost:** >$1 per generation (not practical for hobby dev)  
**Speed:** Variable  
**Quality:** Overkill  

**Skip this unless your game studio has a large AI budget.**

---

## Cost Comparison Table

| Provider | Cost/Gen | Monthly (10 gens) | Monthly (50 gens) | Quality | Speed | Setup |
|----------|----------|-------------------|-------------------|---------|-------|-------|
| **Ollama** | $0.00 | $0 | $0 | ★★★★☆ | ★★★☆☆ | 15m |
| **OpenAI** | $0.05 | $0.50 | $2.50 | ★★★★★ | ★★★★★ | 5m |
| **Claude** | $0.08 | $0.80 | $4.00 | ★★★★★ | ★★★★☆ | 5m |

---

## Real-World Budgets

### Indie Dev (Hobby, $0/month)
```
Tool: Ollama
Setup: 15 minutes once
Cost: $0/month
Mechanics: Unlimited
Sustainability: Forever
```

### Indie Dev (Serious, $5/month)
```
Tool: OpenAI (gpt-4o)
Setup: 5 minutes once
Cost: $5/month spending limit
Mechanics: 100/month
Sustainability: Affordable during development
```

### Small Studio ($100/month AI budget)
```
Combo: OpenAI (gpt-4o) + Claude (for high-stakes mechanic polish)
Cost: $50-100/month
Mechanics: 1000+/month
Sustainability: Professional-grade
```

---

## Pro Tips for Cost Optimization

### 1. Combine Free + Paid
```
Workflow:
1. Prototype mechanics with Ollama (free)
2. Use OpenAI for final polish (cheap)
3. Total cost: Minimal
```

### 2. Reuse Generated Code
```
MechanicsAssistant caches responses automatically.
Regenerating the same mechanic = $0 (no API call)
Strategy: Generate once, iterate locally
```

### 3. Batch Similar Requests
```
Instead of: Jump, Dash, DoubleJump (3 calls, $0.15)
Try: "Create movement mechanics: jump, dash, double jump" (1 call, $0.05)
Savings: 67%
```

### 4. Use Cheaper Models for Drafts
```
Drafts with gpt-3.5-turbo: $0.001/gen
Polish with gpt-4o: $0.05/gen
Savings: 98% on drafts, polish only final versions
```

### 5. Version Control Your Generated Code
```
After generation, commit the code to git
Avoid regenerating the same mechanic twice
If you need to change it, edit the code directly (free)
Only regenerate if starting from scratch
```

---

## Monitoring Your Costs

### In OpenAI Console
1. Go to https://platform.openai.com/billing/usage
2. Check your monthly spend
3. Set alerts if you go over budget

### In MechanicsAssistant
- Open the Cost Dashboard panel
- See real-time API costs
- Track provider usage

---

## Frequently Asked Questions

**Q: Will OpenAI charge me if I don't use it?**  
A: No. You only pay when you call the API. No generation = no charge.

**Q: Can I switch providers mid-project?**  
A: Yes! Change the provider in Configuration, and all new generations use the new provider. Old generations stay cached.

**Q: What if I run out of my spending limit?**  
A: OpenAI will stop answering API calls. You can either:
- Wait for your monthly budget to reset
- Temporarily raise your limit
- Switch to Ollama (no limit)

**Q: Is Ollama safe? Does it send my code anywhere?**  
A: Yes, completely safe. Ollama runs locally on your machine. Your code never leaves your computer.

**Q: How long does a model download take?**  
A: 5-20 minutes depending on your internet speed (models are 1-5GB).

**Q: Can I use MechanicsAssistant without any API key?**  
A: Yes, if you set up Ollama first. After that, no API keys needed.

---

## Recommendation

**For most indie devs:** Start with free Ollama. If you need faster results, upgrade to OpenAI for ~$5/month.

**Cost:** $0-5/month  
**Quality:** Excellent  
**Sustainability:** Affordable for the lifetime of your project

---
