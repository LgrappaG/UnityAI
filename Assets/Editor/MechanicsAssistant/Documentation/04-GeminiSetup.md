# Google Gemini Setup Guide

## Quick Start (2 minutes)

### Step 1: Get Free API Key
1. Go to [https://aistudio.google.com/app/apikeys](https://aistudio.google.com/app/apikeys)
2. Sign in with your Google account (or create one - free)
3. Click **"Create API Key"**
4. Select or create a Google Cloud project
5. Copy the API key (you'll need this in 30 seconds)

### Step 2: Add to MechanicsAssistant
1. Open your Unity project
2. Go to **Tools → MechanicsAssistant → Code Generator**
3. Click **⚙️ API Settings** (top of window)
4. Select **"Gemini"** from the LLM Provider dropdown
5. Paste your API key in the **"API Key"** field
6. Click **"Save API Key"** (stores securely in Windows Credential Manager)

### Step 3: Start Generating
1. Select a GameObject in the hierarchy
2. Enter a mechanic description
3. Click **Generate**
4. Done! Your first Gemini-powered generation is live

## Why Gemini?

| Feature | Benefit |
|---------|---------|
| **Cost** | ~$0.10 per 1M tokens (75% cheaper than OpenAI) |
| **Speed** | Very fast response times (Gemini 2.0 Flash is blazing fast) |
| **Quality** | Production-grade code generation |
| **Free Tier** | 60 requests/minute free tier available |
| **No Credit Card** | Create API key instantly with Google account |

## Available Gemini Models

MechanicsAssistant supports:
- **gemini-2.0-flash** (Recommended) - Fastest, great for code
- **gemini-1.5-pro** - Most capable, slightly slower
- **gemini-1.5-flash** - Budget option

The default is `gemini-2.0-flash`, which is excellent for code generation.

## Cost Calculator

Typical code generation costs with Gemini:

| Task | Tokens | Cost |
|------|--------|------|
| Simple mechanic | 500 input + 800 output | ~$0.00007 |
| Complex mechanic | 1000 input + 2000 output | ~$0.0002 |
| 100 mechanics | ~150K tokens | ~$0.015 |

**For comparison:**
- OpenAI GPT-4: ~$0.0015/1K input tokens ($150/1M)
- Anthropic Claude: ~$0.003/1K input tokens ($300/1M)
- Gemini: ~$0.000075/1K input tokens ($7.50/1M)

## Troubleshooting

### "Invalid API Key"
- Double-check your key is copied completely (no extra spaces)
- Keys are case-sensitive
- Verify the key still exists in [https://aistudio.google.com/app/apikeys](https://aistudio.google.com/app/apikeys)

### "Rate limit exceeded"
- Free tier: 60 requests/minute
- Upgrade to paid plan at [https://makersuite.google.com/app/billing](https://makersuite.google.com/app/billing)

### "Connection timeout"
- Check your internet connection
- Gemini API endpoint: `generativelanguage.googleapis.com`
- Try with Ollama locally while investigating

### "No valid credentials"
- Visit [https://aistudio.google.com/app/apikeys](https://aistudio.google.com/app/apikeys)
- Create a new key if the old one is deleted
- Clear the key in MechanicsAssistant and re-enter

## Advanced: Multiple API Keys

You can't store multiple Gemini keys simultaneously in MechanicsAssistant (uses one API Key Manager). However:

1. For different projects: Use different Google accounts for different API keys
2. For testing: Create multiple keys in the same Google Cloud project and swap them

## Free Tier Limits

Google's free tier for Gemini API includes:
- **60 requests per minute** (quota resets hourly)
- **Up to 1500 requests per day**
- **No credit card required**

If you need more:
1. Enable billing in [https://makersuite.google.com/app/billing](https://makersuite.google.com/app/billing)
2. Paid tier: $0.075/1M input tokens, $0.30/1M output tokens

## Next Steps

- [Batch Generation with Gemini](06-BatchGeneration.md) - Generate 10+ mechanics efficiently
- [Cost Optimization Guide](02-CostOptimization.md) - Mix Gemini with Ollama for maximum savings
- [Switching Between Providers](07-ProviderSwitching.md) - Use multiple providers for different tasks
