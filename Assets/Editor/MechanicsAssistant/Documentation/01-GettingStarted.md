# Getting Started with MechanicsAssistant

## Overview

MechanicsAssistant is an AI-powered Unity Editor plugin that generates game mechanics code using:
- **Your own API keys** (OpenAI, Anthropic, Google Gemini)
- **Local Ollama** for free generation
- **Smart cost optimization** to reduce API spending

## Installation

1. Copy `Assets/Editor/MechanicsAssistant/` into your project
2. Open Window → MechanicsAssistant → Code Generator
3. Click ⚙️ API Settings to configure provider and API keys

## Supported LLM Providers

| Provider | Cost | Speed | Quality | Setup |
|----------|------|-------|---------|-------|
| **Ollama** | Free | Fast | Good | Local |
| **Gemini** | Low (~$0.10/1M tokens) | Very Fast | Excellent | API key |
| **Anthropic** | Medium (~$3/1M tokens) | Medium | Excellent | API key |
| **OpenAI** | Medium-High (~$15/1M tokens) | Medium | Excellent | API key |

## First Generation

1. Select a GameObject in hierarchy
2. Click ⚙️ API Settings and select provider (or use Ollama for free)
3. For cloud providers, enter API key and click "Save API Key"
4. Type mechanic description: "Jump with velocity boost on double-press"
5. Click Generate
6. Script attaches to selected object automatically

## Cost Tracking

All generations are tracked in real-time:
- **Basic Mode:** See total cost at bottom of window
- **Advanced Mode:** Click Settings → Advanced → Cost Dashboard tab

## Key Features

- **Local Generation:** Use Ollama for free, unlimited mechanics generation
- **Multiple Providers:** Switch between Ollama, Gemini, Anthropic, OpenAI
- **Cost Visibility:** See exactly what you're spending before you generate
- **Intelligent Selection:** Auto-picks cheapest provider (Ollama > Gemini > Anthropic > OpenAI)
- **Batch Optimization:** Generate 5+ mechanics 40-60% faster
- **Cache Hits:** Identical prompts return instantly from cache at zero cost

## API Setup Guide

### Gemini (Recommended for Cost)
1. Go to https://aistudio.google.com/app/apikeys
2. Click "Create API Key"
3. Copy the key
4. In MechanicsAssistant, select Gemini provider
5. Paste key in API Key field → "Save API Key"

### OpenAI
1. Go to https://platform.openai.com/api-keys
2. Create new API key
3. Copy and paste in MechanicsAssistant
4. Select provider: OpenAI

### Anthropic
1. Go to https://console.anthropic.com/
2. Create new API key
3. Copy and paste in MechanicsAssistant
4. Select provider: Anthropic

### Ollama (Local)
1. Download from https://ollama.ai
2. Run: `ollama serve`
3. In separate terminal: `ollama pull mistral` (or your preferred model)
4. MechanicsAssistant auto-connects to localhost:11434

## Next Steps

- [Setup Gemini for low-cost generation](04-GeminiSetup.md)
- [Enable Ollama](03-OllamaSetup.md) for free local generation
- [Understand Cost Dashboard](05-CostDashboard.md) for spending insights
- [Use Batch Mode](06-BatchGeneration.md) to generate multiple mechanics efficiently
