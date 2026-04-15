# Getting Started with MechanicsAssistant

## Overview

MechanicsAssistant is an AI-powered Unity Editor plugin that generates game mechanics code using:
- **Your own API keys** (OpenAI, Anthropic)
- **Local Ollama** for free generation
- **Smart cost optimization** to reduce API spending

## Installation

1. Copy `Assets/Editor/MechanicsAssistant/` into your project
2. Open Window → MechanicsAssistant
3. Enter your API keys in Settings (or skip for local-only mode)

## First Generation

1. Select a GameObject in hierarchy
2. Type mechanic description: "Jump with velocity boost on double-press"
3. Click Generate
4. Script attaches to selected object automatically

## Cost Tracking

All generations are tracked in real-time:
- **Basic Mode:** See total cost at bottom of window
- **Advanced Mode:** Click Settings → Advanced → Cost Dashboard tab

## Key Features

- **Local Generation:** Use Ollama for free, unlimited mechanics generation
- **Cost Visibility:** See exactly what you're spending before you generate
- **Intelligent Selection:** Auto-picks cheapest provider (Ollama > Anthropic > OpenAI)
- **Batch Optimization:** Generate 5+ mechanics 40-60% faster
- **Cache Hits:** Identical prompts return instantly from cache at zero cost

## Next Steps

- [Enable Ollama](03-OllamaSetup.md) for free local generation
- [Understand Cost Dashboard](04-CostDashboard.md) for spending insights
- [Use Batch Mode](05-BatchGeneration.md) to generate multiple mechanics efficiently
