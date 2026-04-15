# Setting Up Ollama for Free Local Generation

Ollama lets you run LLMs locally on your computer for free. No API keys needed.

## Requirements

- **Disk space:** 5-10 GB (per model)
- **RAM:** 8 GB recommended (16GB for faster generation)
- **GPU:** Optional (NVIDIA/AMD speeds up generation 5-10x)
- **Time:** ~10 minutes to download first model

## Installation Steps

### Step 1: Download Ollama
1. Go to https://ollama.ai
2. Download for your OS (Windows, Mac, Linux)
3. Install using default settings
4. Launch Ollama (it runs in background as local service)

### Step 2: Download a Model
Open Terminal/Command Prompt and run:

```bash
ollama pull mistral
```

Wait for download (~5 minutes on typical internet). Other options:
- `ollama pull llama2` - Good quality, faster
- `ollama pull neural-chat` - Fast, decent quality
- `ollama pull dolphin-mixtral` - Higher quality, slower

### Step 3: Configure MechanicsAssistant

1. Open Windows → MechanicsAssistant in Unity
2. Click Settings (gear icon)
3. Provider → Select "Ollama"
4. Model → Select "mistral" (or your chosen model)
5. Ollama Host → `http://localhost:11434` (default)

### Step 4: Test Connection

1. Select any GameObject
2. Type: "Jump mechanic"
3. Click Generate
4. Watch Console for "Ollama: Connected"
5. Generation starts (5-30 seconds depending on PC/model)

## Performance Expectations

| Model | Speed | Quality | VRAM |
|-------|-------|---------|------|
| neural-chat | ~8s | Good | 4GB |
| mistral | ~12s | Excellent | 7GB |
| llama2 | ~15s | Very Good | 8GB |
| dolphin-mixtral | ~20s | Best | 15GB |

## Troubleshooting

**"Ollama: Connection failed"**
- Is Ollama running? Check system tray/background processes
- Restart Ollama if needed

**"Model not found"**
- Run `ollama pull mistral` in terminal again
- Wait for download to complete

**"Generation is very slow (>30s)"**
- Ollama is CPU-bound, slower on older CPUs
- GPU acceleration: Use NVIDIA with CUDA support
- Or use faster model: `ollama pull neural-chat` (smaller, faster)
