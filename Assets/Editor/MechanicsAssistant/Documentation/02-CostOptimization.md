# Cost Optimization Guide

## Problem

If you generate many mechanics with OpenAI:
- **20 mechanics/week** = ~$90/week = ~$360/month
- High cost for iteration, testing, prototyping

## Solution: Three Strategies

### 1. Local Ollama (Fastest/Cheapest)
- Download [Ollama](https://ollama.ai)
- Run `ollama pull mistral` or `ollama pull llama2`
- In MechanicsAssistant: Settings → Provider → Ollama
- **Cost:** Free (runs on your computer)
- **Speed:** 5-15 seconds per generation
- **Quality:** Good for iteration, testing

### 2. Smart Provider Selection
- Enable Advanced Mode → Provider Selection tab
- Choose "Cost First" to always use cheapest option
- System automatically picks: Ollama > Anthropic Claude > OpenAI GPT-4
- **Savings:** 40-60% by switching providers automatically

### 3. Cache & Batch Mode
- Same prompt? → Response cached instantly (0 cost)
- Generate 5 similar mechanics? → Use Batch Mode (single API call)
- **Savings:** 30-50% from cache hits

## Monthly Savings Calculator

| Use Case | Before | After | Savings |
|----------|--------|-------|---------|
| 20 mechanics/week (OpenAI only) | $360 | $45-90 | 75-87% |
| Studio with 3 devs (daily work) | $900 | $225-450 | 75% |
| Rapid prototyping (same prompts) | $500 | $50-100 | 80-90% |

## Expected Results After Optimization

**Scenario 1: Solo Developer**
- Before: $360/month (20 mechanics/week)
- After: $45-90/month (using Ollama + cache)
- Monthly savings: **$270-315**

**Scenario 2: Game Studio (3 Devs)**
- Before: $900/month (daily iterations)
- After: $225-450/month (smart selection + caching)
- Monthly savings: **$450-675**

## Quick Start to Max Savings

1. Install [Ollama](03-OllamaSetup.md)
2. Open Windows → MechanicsAssistant
3. Advanced Mode → Provider Selection → "Cost First"
4. Generate normally - system picks cheapest option automatically
5. Check Cost Dashboard tab for real-time spending
