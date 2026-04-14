# Error Handling & Troubleshooting Guide

## Quick Reference

| Error | Cause | Solution |
|-------|-------|----------|
| "API key not configured" | Missing credentials | Enter API key in config window |
| "Generation timeout (>30s)" | Network/API slow | Retry; check internet; use faster model |
| "Code validation failed" | Syntax error in generated code | Review error; rephrase prompt |
| "Script already attached" | Class name exists | Use different prompt or rename |
| "File save failed" | Disk/permissions issue | Check disk space; verify Assets permissions |
| "Failed to extract code" | LLM response format wrong | Try different prompt; check LLM model |

---

## Common Errors & Solutions

### API & Authentication Errors

#### "Invalid API key"
**Cause**: API key is incorrect, expired, or revoked

**Solution**:
1. Log into your provider's dashboard (OpenAI or Anthropic)
2. Create a new API key (revoke the old one if compromised)
3. Update in MechanicsAssistant config window
4. Test connection in config panel

#### "401 Unauthorized"
Same as above - credentials are invalid

#### "Access forbidden (Anthropic)"
**Cause**: API key has wrong permissions

**Solution**:
1. Verify API key has generation permissions
2. Check billing status in provider dashboard
3. Create new key with correct permissions

---

### Timeout Errors

#### "Generation timeout (>30s)"
**Cause**: LLM API is slow, overloaded, or unresponsive

**Solutions**:
1. **Network issue**: Check internet connection
2. **Provider overload**: Wait 1-2 minutes before retrying
3. **Performance**: Try a faster model:
   - OpenAI: gpt-4-turbo (faster than gpt-4)
   - Anthropic: claude-haiku (faster than sonnet)
4. **Configuration**: Increase timeout if needed:
   ```csharp
   provider.SetTimeout(60);  // 60 seconds instead of 30
   ```

#### "Timeout after retries"
**Cause**: Multiple consecutive timeouts exhausted retry attempts

**Solution**:
1. Check if provider is in maintenance (check status page)
2. Wait 5-10 minutes
3. Try different LLM provider
4. Check network connectivity

---

### Code Generation & Validation Errors

#### "Code validation failed"
**Cause**: Generated C# has syntax errors

**What went wrong?** The LLM generated invalid C# code. This can happen with:
- Complex or vague prompts
- Prompts asking for C# features the model doesn't understand well
- Model limitations

**Solutions**:
1. **Make prompt more specific**
   - ❌ "Movement script"
   - ✅ "WASD movement with Input.GetKey, 5 unit/sec speed"

2. **Break into simpler pieces**
   - ❌ "Complex AI with pathfinding and combat"
   - ✅ First: "Simple enemy that follows player"
   - Then: "Add combat to enemy"

3. **Specify requirements**
   - ✅ "Jump mechanic that uses Rigidbody.velocity, listens to Input.GetKeyDown(KeyCode.Space), applies 10 units of upward force"

4. **Check validation error details**
   - Error message shows exactly what's wrong
   - Use this to refine your prompt

#### "Failed to extract code from response"
**Cause**: LLM didn't return code in expected format

**Solution**:
1. Prompt too creative? Try more directive: "Generate C# code:"
2. LLM returned explanation instead of code? Response parsing failed
3. Try different model or rephrase prompt

---

### File & Asset Errors

#### "File save failed"
**Causes**: 
- Disk is full
- No write permissions on Assets folder
- Path is too long (Windows 260-char limit)
- File is locked by another process

**Solutions**:
1. **Check disk space**: Free up at least 100MB
2. **Verify permissions**: Right-click Assets folder → Properties → Security
3. **Shorter class name**: Reduces file path length
4. **Close other apps**: Some editors lock files (Visual Studio, etc.)
5. **Force reimport**: Window → General → Asset Reimport All

#### "Script already attached to target"
**Cause**: GameObject already has a component with that class name

**Solutions**:
1. **Option A**: Remove existing component
   - Select GameObject in Inspector
   - Find script component → Remove
   - Try generation again

2. **Option B**: Use new class name
   - Rephrase prompt: "Create a DashAbility mechanic"
   - Instead of: "Create a Dash mechanic"

3. **Option C**: Clear undo history
   - Edit → Clear Undo History
   - Try again

---

### Network Errors

#### Connection refused / Network unreachable
**Cause**: No internet connection or firewall blocking

**Solutions**:
1. **Check internet**: Verify connectivity (ping google.com)
2. **Firewall**: Check if Unity or API calls are blocked
3. **Proxy settings**: If behind corporate proxy, configure appropriately
4. **API endpoint**: Verify provider's API is not down (check status page)

#### "Rate limited (429)"
**Cause**: Too many requests in too short time

**Solution**: 
- Wait 1-2 minutes before next generation
- Premium plans have higher rate limits
- Consider pacing requests

---

### Hook & Extension Errors

#### "Hook threw exception"
**Cause**: Your custom hook code threw an error

**Solution**:
1. Add try-catch in your hook:
   ```csharp
   public override async Task<HookResult<bool>> OnPreGeneration(PreGenerationContext context)
   {
       try
       {
           // Your logic
       }
       catch (Exception ex)
       {
           Debug.LogError($"Hook error: {ex}");
           return HookResult<bool>.VoidErrorResult("Hook failed");
       }
   }
   ```

2. Check Debug console for error details
3. Add logging to debug:
   ```csharp
   Debug.Log($"[MyHook] Context: {context.TargetObjects.Count} objects");
   ```

---

## Diagnostic Steps

### Enable Debug Logging

Add to your scene or editor script:
```csharp
Debug.Log("[MechanicsAssistant] Starting generation...");
```

Check the Console window (Window → General → Console) for:
- `[Hooks]` messages - hook execution
- `[Pipeline]` messages - pipeline progress
- `[OpenAI]` or `[Anthropic]` messages - LLM calls
- Error messages with full context

### Check Logs File

Unity writes logs to:
- **Windows**: `%AppData%\LocalLow\DefaultCompany\[YourGameName]\output_log.txt`
- **macOS**: `~/Library/Logs/Unity/Editor.log`

### Test API Connection

```csharp
// In editor console
using MechanicsAssistant.LLM;

var provider = new OpenAIProvider(yourApiKey);
var isValid = await provider.ValidateConnectionAsync();
Debug.Log($"API valid: {isValid}");
```

---

## Performance Issues

### Generation is very slow (>1 minute)

**Causes**:
1. Poor internet connection
2. LLM provider is overloaded
3. Very large/complex context
4. Model is processing long prompt

**Solutions**:
1. Check internet speed
2. Try different time of day (off-peak)
3. Use simpler prompts
4. Use faster model (gpt-4-turbo, claude-haiku)

### Memory usage is high

**Solutions**:
1. Clear undo history: Edit → Clear Undo History
2. Close other running applications
3. Reduce context size if implementing custom hooks

---

## Best Practices

### Crafting Good Prompts

✅ **Good**: "Jump mechanic using spacebar, 5 unit height, Rigidbody physics"
❌ **Bad**: "Jump please"

✅ **Good**: "Enemy AI that patrols using waypoints and uses GetPosition()"
❌ **Bad**: "Smart enemy"

✅ **Good**: "Dash mechanic: 50 units forward when E pressed, 0.5s cooldown"
❌ **Bad**: "Dash ability"

### Verification Checklist

After generation, verify:
- [ ] Code compiles (no Unity errors)
- [ ] Component appears in Inspector
- [ ] Script behavior matches your description
- [ ] No console errors or warnings
- [ ] Physics interactions work as expected

---

## Getting Help

### Additional Resources

1. **See Examples**: Check `Assets/Editor/MechanicsAssistant/Examples/`
2. **Read Tests**: Tests show expected behavior
3. **API Documentation**: See [HOOKS_GUIDE.md](HOOKS_GUIDE.md) and [IMPLEMENTATION_GUIDE.md](IMPLEMENTATION_GUIDE.md)

### Provider Status Pages

- OpenAI: https://status.openai.com/
- Anthropic: https://status.anthropic.com/ (or check dashboard)

### Reaching Out

If issues persist:
1. Enable debug logging (console output)
2. Check error in Debug console
3. Try minimal reproduction (simple scene, simple prompt)
4. Consult [TESTING_GUIDE.md](TESTING_GUIDE.md) for testing procedures

---

## Error Messages Reference

| Message | Meaning | Action |
|---------|---------|--------|
| "API key not set" | No credentials | Configure API key |
| "Empty response from LLM" | Model returned nothing | Retry or rephrase |
| "Validation failed: missing MonoBehaviour" | Code doesn't inherit MonoBehaviour | Check generated code |
| "Failed to extract class name" | Couldn't find class definition | Check code generation |
| "Asset refresh failed" | Unity compile error | Check error in console |
| "Attachment failed" | Couldn't attach component | Check target GameObject |

Many errors include specific details - always check the full error message in the Console.
