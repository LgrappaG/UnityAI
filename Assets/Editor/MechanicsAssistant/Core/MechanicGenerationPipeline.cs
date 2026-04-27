using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using MechanicsAssistant.Hooks;
using MechanicsAssistant.LLM;
using MechanicsAssistant.Security;

namespace MechanicsAssistant.Core
{
    /// <summary>
    /// Result of a single GameObject attach operation during generation.
    /// </summary>
    public class AttachResult
    {
        public GameObject Target { get; set; }
        public bool Success { get; set; }
        public Component AttachedComponent { get; set; }
        public string ErrorMessage { get; set; }
        public string ComponentType { get; set; }
    }

    /// <summary>
    /// Complete result of a mechanic generation operation.
    /// Includes overall status, per-target results, and full pipeline context.
    /// </summary>
    public class GenerationResult
    {
        public enum Status
        {
            Success,
            PartialSuccess,
            Failed
        }

        public Status ResultStatus { get; set; }
        public string ClassName { get; set; }
        public string ScriptPath { get; set; }
        public string Category { get; set; }
        public List<AttachResult> AttachResults { get; set; } = new();
        public string ErrorMessage { get; set; }
        public string GeneratedCode { get; set; }
    }

    /// <summary>
    /// Main orchestrator for the 12-step mechanic generation pipeline.
    /// Coordinates all components to transform natural language prompts into compiled, attached scripts.
    /// Supports async/await for non-blocking UI, multi-target attachment, and full error recovery.
    /// </summary>
    public class MechanicGenerationPipeline
    {
        private readonly ILLMProvider _llmProvider;
        private readonly ApiKeyManager _apiKeyManager;
        private readonly UndoManager _undoManager;
        private readonly IHookRegistry _hookRegistry;
        private readonly DateTime _generationStartTime;

        public MechanicGenerationPipeline(ILLMProvider llmProvider, ApiKeyManager apiKeyManager, UndoManager undoManager, IHookRegistry hookRegistry = null)
        {
            if (llmProvider == null)
                throw new ArgumentNullException(nameof(llmProvider), "LLM provider cannot be null");
            if (apiKeyManager == null)
                throw new ArgumentNullException(nameof(apiKeyManager), "API key manager cannot be null");
            if (undoManager == null)
                throw new ArgumentNullException(nameof(undoManager), "Undo manager cannot be null");

            _llmProvider = llmProvider;
            _apiKeyManager = apiKeyManager;
            _undoManager = undoManager;
            _hookRegistry = hookRegistry ?? new HookRegistry();  // Default to empty registry if null
            _generationStartTime = DateTime.UtcNow;
        }

        /// <summary>
        /// Executes the complete 12-step mechanic generation pipeline asynchronously.
        /// </summary>
        /// <param name="selectedObjects">Target GameObjects to attach the generated mechanic to (1+)</param>
        /// <param name="userPrompt">Natural language description of desired mechanic</param>
        /// <param name="additionalContext">Optional context injected before generation (e.g., from PRE-HOOK)</param>
        /// <returns>GenerationResult with complete pipeline outcome, per-target success/failure status, and error details</returns>
        public async Task<GenerationResult> GenerateMechanicAsync(
            List<GameObject> selectedObjects,
            string userPrompt,
            Dictionary<string, object> additionalContext = null)
        {
            var result = new GenerationResult();

            try
            {
                // Step 1: Validate selection (1+ GameObjects)
                if (!ValidateSelection(selectedObjects, out string selectionError))
                {
                    result.ResultStatus = GenerationResult.Status.Failed;
                    result.ErrorMessage = selectionError;
                    Debug.LogError($"[Pipeline] {selectionError}");
                    return result;
                }

                // HOOK: Pre-Generation (can reject early)
                if (!await FirePreGenerationHooks(selectedObjects, userPrompt))
                {
                    result.ResultStatus = GenerationResult.Status.Failed;
                    result.ErrorMessage = "Generation rejected by hook";
                    Debug.LogError("[Pipeline] Generation rejected by pre-generation hook");
                    return result;
                }

                // Step 2: Retrieve API key
                string apiKey = _apiKeyManager.GetApiKey();
                if (string.IsNullOrWhiteSpace(apiKey))
                {
                    result.ResultStatus = GenerationResult.Status.Failed;
                    result.ErrorMessage = "API key not configured";
                    Debug.LogError("[Pipeline] API key not found");
                    return result;
                }

                // Step 3: Build context (PRE-HOOK integration point)
                Debug.Log("[Pipeline] Step 3: Building context...");
                var context = BuildContextFromObjects(selectedObjects, additionalContext);

                // HOOK: Pre-Context (can modify context)
                context = await FirePreContextHooks(selectedObjects, userPrompt, context);

                // Step 4: Build enriched prompt
                string enrichedPrompt = BuildEnrichedPrompt(userPrompt, context);
                Debug.Log("[Pipeline] Step 4: Prompt enriched with context");

                // Step 5: Call LLM (async)
                Debug.Log("[Pipeline] Step 5: Calling LLM...");
                string llmResponse;
                try
                {
                    llmResponse = await _llmProvider.GenerateMechanic(enrichedPrompt, "");
                }
                catch (Exception ex)
                {
                    result.ResultStatus = GenerationResult.Status.Failed;
                    result.ErrorMessage = $"LLM provider error: {ex.Message}";
                    Debug.LogError($"[Pipeline] LLM provider exception: {ex.Message}\n{ex.StackTrace}");
                    return result;
                }

                if (string.IsNullOrWhiteSpace(llmResponse))
                {
                    result.ResultStatus = GenerationResult.Status.Failed;
                    result.ErrorMessage = "LLM returned empty response";
                    Debug.LogError("[Pipeline] LLM returned empty response");
                    return result;
                }

                // Step 6: Parse code from markdown
                string code = CodeGenerator.ExtractCodeFromMarkdown(llmResponse);
                if (string.IsNullOrWhiteSpace(code))
                {
                    result.ResultStatus = GenerationResult.Status.Failed;
                    result.ErrorMessage = "Failed to extract code from LLM response";
                    Debug.LogError("[Pipeline] Code extraction failed");
                    Debug.LogError($"[Pipeline] LLM raw response:\n{llmResponse}");
                    return result;
                }

                result.GeneratedCode = code;
                Debug.Log("[Pipeline] Step 6: Code extracted from markdown");
                Debug.Log($"[Pipeline] DIAGNOSTIC - Extracted code:\n{code}");

                // HOOK: Post-Code-Extraction
                await FirePostCodeExtractionHooks(code, llmResponse);

                // Step 7: Validate code syntax
                var codeValidator = new CodeValidator();
                var validationResult = codeValidator.Validate(code);
                if (!validationResult.IsValid)
                {
                    result.ResultStatus = GenerationResult.Status.Failed;
                    result.ErrorMessage = $"Code validation failed: {string.Join(", ", validationResult.Errors)}";
                    Debug.LogError($"[Pipeline] Code validation failed: {result.ErrorMessage}");
                    return result;
                }

                Debug.Log("[Pipeline] Step 7: Code syntax validated");

                // HOOK: Post-Validation
                await FirePostValidationHooks(code, true, "");

                // Step 7.5: Ensure code is wrapped in Mechanics namespace
                if (!code.Contains("namespace Mechanics"))
                {
                    Debug.Log("[Pipeline] Step 7.5: Wrapping code in Mechanics namespace...");
                    code = WrapInNamespace(code);
                    Debug.Log($"[Pipeline] Code after namespace wrap:\n{code}");
                }

                // Step 8: Extract and resolve class name
                string className = CodeNamer.ExtractClassName(code);
                if (string.IsNullOrWhiteSpace(className))
                {
                    result.ResultStatus = GenerationResult.Status.Failed;
                    result.ErrorMessage = "Failed to extract class name from generated code";
                    Debug.LogError("[Pipeline] Class name extraction failed");
                    return result;
                }

                Debug.Log("[Pipeline] Step 8: Class name extracted");

                // Step 9: Detect category
                var detectedCategory = CategoryDetector.DetectCategory(code);
                string categoryName = CategoryDetector.GetCategoryFolder(detectedCategory);
                Debug.Log($"[Pipeline] Step 9: Category detected: {categoryName}");

                // HOOK: Post-Category
                await FirePostCategoryHooks(categoryName, code, className);

                // Step 10: Save to disk
                // First, calculate the path where the file will be saved
                string scriptPath = CodeSaver.GetScriptPath(className, categoryName);

                // Now save the code
                scriptPath = CodeSaver.SaveCode(className, code, categoryName);
                if (string.IsNullOrWhiteSpace(scriptPath))
                {
                    result.ResultStatus = GenerationResult.Status.Failed;
                    result.ErrorMessage = "Failed to save generated code to disk";
                    Debug.LogError("[Pipeline] Code save failed");
                    return result;
                }

                // CRITICAL: Delete any orphaned .meta file AFTER saving (so we have correct paths)
                // This prevents asset database confusion where .meta exists but .cs doesn't
                try
                {
                    string projectRoot = Path.GetDirectoryName(Application.dataPath);
                    string absoluteScriptPath = Path.Combine(projectRoot, scriptPath);
                    // CRITICAL: Normalize path separators - scriptPath has forward slashes, need consistent backslashes
                    absoluteScriptPath = absoluteScriptPath.Replace("/", "\\");
                    string metaFilePath = absoluteScriptPath + ".meta";

                    Debug.Log($"[Pipeline] DIAGNOSTIC - Checking for orphaned .meta: {metaFilePath}");
                    if (File.Exists(metaFilePath))
                    {
                        Debug.Log($"[Pipeline] Cleaning up orphaned .meta file: {metaFilePath}");
                        File.Delete(metaFilePath);
                        Debug.Log($"[Pipeline] Orphaned .meta file deleted");
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[Pipeline] Warning - Could not clean up .meta file: {ex.Message}");
                }

                result.ScriptPath = scriptPath;
                result.ClassName = className;
                result.Category = categoryName;
                Debug.Log($"[Pipeline] Step 10: Code saved to {scriptPath}");
                Debug.Log($"[Pipeline] DIAGNOSTIC - Saving code with:\n  ClassName: {className}\n  Category: {categoryName}\n  File exists: {File.Exists(scriptPath)}");

                // Step 11: Compile & refresh
                Debug.Log("[Pipeline] Step 11: Compiling and refreshing assets...");

                // CRITICAL: Use ImportAsset() on the specific file to force import before compilation
                // This ensures the asset database processes the file before the C# compiler starts
                Debug.Log($"[Pipeline] DIAGNOSTIC - Importing asset: {scriptPath}");
                AssetDatabase.ImportAsset(scriptPath, ImportAssetOptions.ForceUpdate);
                Debug.Log($"[Pipeline] Asset imported, waiting for compilation...");

                WaitForCompilation();

                // Get the compiled type for attachment
                Type scriptType = GetCompiledType(className);
                if (scriptType == null)
                {
                    result.ResultStatus = GenerationResult.Status.Failed;
                    result.ErrorMessage = $"Failed to compile generated script '{className}'";
                    Debug.LogError("[Pipeline] Script compilation failed");

                    // Rollback: delete the saved file AND its .meta
                    CodeSaver.DeleteCode(scriptPath);

                    // Also delete the corresponding .meta file to prevent corruption
                    try
                    {
                        string projectRoot = Path.GetDirectoryName(Application.dataPath);
                        string absoluteScriptPath = Path.Combine(projectRoot, scriptPath);
                        absoluteScriptPath = absoluteScriptPath.Replace("/", "\\");
                        string metaFilePath = absoluteScriptPath + ".meta";

                        if (File.Exists(metaFilePath))
                        {
                            File.Delete(metaFilePath);
                            Debug.Log($"[Pipeline] Rollback: Deleted .meta file {metaFilePath}");
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"[Pipeline] Warning - Could not delete .meta during rollback: {ex.Message}");
                    }

                    return result;
                }

                Debug.Log("[Pipeline] Step 11: Compilation successful");

                // HOOK: Pre-Attachment (can reject before mutation)
                if (!await FirePreAttachmentHooks(selectedObjects, scriptType, className, scriptPath))
                {
                    result.ResultStatus = GenerationResult.Status.Failed;
                    result.ErrorMessage = "Attachment rejected by hook";
                    Debug.LogError("[Pipeline] Attachment rejected by pre-attachment hook");
                    CodeSaver.DeleteCode(scriptPath);
                    return result;
                }

                // Step 12: Attach to GameObjects & report results
                Debug.Log("[Pipeline] Step 12: Attaching to GameObjects...");
                result.AttachResults = AttachToGameObjects(selectedObjects, scriptType, className);

                // Determine overall status
                if (result.AttachResults.All(r => r.Success))
                {
                    result.ResultStatus = GenerationResult.Status.Success;
                    Debug.Log($"[Pipeline] SUCCESS: {className} attached to all {result.AttachResults.Count} GameObjects");
                }
                else if (result.AttachResults.Any(r => r.Success))
                {
                    result.ResultStatus = GenerationResult.Status.PartialSuccess;
                    int successCount = result.AttachResults.Count(r => r.Success);
                    Debug.LogWarning($"[Pipeline] PARTIAL SUCCESS: {className} attached to {successCount}/{result.AttachResults.Count} GameObjects");
                }
                else
                {
                    result.ResultStatus = GenerationResult.Status.Failed;
                    result.ErrorMessage = "Failed to attach script to any GameObjects";
                    Debug.LogError("[Pipeline] All attachment attempts failed");

                    // Rollback: delete the saved file
                    CodeSaver.DeleteCode(scriptPath);
                }

                // HOOK: Post-Complete (final cleanup/logging/integration)
                await FirePostCompleteHooks(result);

                return result;
            }
            catch (Exception ex)
            {
                result.ResultStatus = GenerationResult.Status.Failed;
                result.ErrorMessage = $"Unexpected error: {ex.Message}";
                Debug.LogError($"[Pipeline] Exception: {ex.Message}\n{ex.StackTrace}");
                return result;
            }
        }

        /// <summary>
        /// Validates that at least one GameObject is selected and accessible.
        /// </summary>
        private bool ValidateSelection(List<GameObject> objects, out string error)
        {
            error = null;

            if (objects == null || objects.Count == 0)
            {
                error = "No GameObjects selected";
                return false;
            }

            if (objects.Any(o => o == null))
            {
                error = "One or more selected GameObjects are null";
                return false;
            }

            return true;
        }

        // ===== HOOK FIRING INFRASTRUCTURE =====

        /// <summary>
        /// Fire PRE-GENERATION hook - allow early rejection of generation
        /// </summary>
        private async Task<bool> FirePreGenerationHooks(List<GameObject> targets, string prompt)
        {
            var context = new PreGenerationContext(targets, prompt);

            foreach (var hook in _hookRegistry.GetAll())
            {
                try
                {
                    var result = await hook.OnPreGeneration(context);
                    if (!result.Success)
                    {
                        Debug.LogError($"[Hooks] Hook '{hook.HookName}' rejected generation: {result.ErrorMessage}");
                        return false;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[Hooks] Hook '{hook.HookName}' threw exception during OnPreGeneration: {ex.Message}");
                    // Continue to next hook - don't crash pipeline
                }
            }

            return true;
        }

        /// <summary>
        /// Fire PRE-CONTEXT hook - allow context injection/modification
        /// </summary>
        private async Task<Dictionary<string, object>> FirePreContextHooks(List<GameObject> targets, string prompt, Dictionary<string, object> context)
        {
            var hookContext = new PreContextContext(targets, prompt, context);

            foreach (var hook in _hookRegistry.GetAll())
            {
                try
                {
                    var result = await hook.OnPreContext(hookContext);
                    if (result.Success && result.Value != null)
                    {
                        context = result.Value;
                        Debug.Log($"[Hooks] Hook '{hook.HookName}' modified context");
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[Hooks] Hook '{hook.HookName}' threw exception during OnPreContext: {ex.Message}");
                }
            }

            return context;
        }

        /// <summary>
        /// Fire POST-CODE-EXTRACTION hook - react to extracted code
        /// </summary>
        private async Task FirePostCodeExtractionHooks(string code, string llmResponse)
        {
            var context = new PostCodeContext(code, llmResponse, _llmProvider.GetType().Name);

            foreach (var hook in _hookRegistry.GetAll())
            {
                try
                {
                    var result = await hook.OnPostCodeExtraction(context);
                    if (!result.Success)
                    {
                        Debug.LogWarning($"[Hooks] Hook '{hook.HookName}' reported issue with extracted code: {result.ErrorMessage}");
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[Hooks] Hook '{hook.HookName}' threw exception during OnPostCodeExtraction: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Fire POST-VALIDATION hook - react to code validation results
        /// </summary>
        private async Task FirePostValidationHooks(string code, bool isValid, string errors)
        {
            var context = new PostValidationContext(code, isValid, errors);

            foreach (var hook in _hookRegistry.GetAll())
            {
                try
                {
                    var result = await hook.OnPostValidation(context);
                    if (!result.Success)
                    {
                        Debug.LogWarning($"[Hooks] Hook '{hook.HookName}' validation check failed: {result.ErrorMessage}");
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[Hooks] Hook '{hook.HookName}' threw exception during OnPostValidation: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Fire POST-CATEGORY hook - react to category detection
        /// </summary>
        private async Task FirePostCategoryHooks(string category, string code, string className)
        {
            var context = new PostCategoryContext(category, code, className);

            foreach (var hook in _hookRegistry.GetAll())
            {
                try
                {
                    var result = await hook.OnPostCategory(context);
                    if (!result.Success)
                    {
                        Debug.LogWarning($"[Hooks] Hook '{hook.HookName}' category check failed: {result.ErrorMessage}");
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[Hooks] Hook '{hook.HookName}' threw exception during OnPostCategory: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Fire PRE-ATTACHMENT hook - final validation before attaching script
        /// </summary>
        private async Task<bool> FirePreAttachmentHooks(List<GameObject> targets, Type scriptType, string className, string scriptPath)
        {
            var context = new PreAttachmentContext(targets, scriptType, scriptPath, className);

            foreach (var hook in _hookRegistry.GetAll())
            {
                try
                {
                    var result = await hook.OnPreAttachment(context);
                    if (!result.Success)
                    {
                        Debug.LogError($"[Hooks] Hook '{hook.HookName}' rejected attachment: {result.ErrorMessage}");
                        return false;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[Hooks] Hook '{hook.HookName}' threw exception during OnPreAttachment: {ex.Message}");
                }
            }

            return true;
        }

        /// <summary>
        /// Fire POST-COMPLETE hook - final completion hook for logging/cleanup/integration
        /// </summary>
        private async Task FirePostCompleteHooks(GenerationResult result)
        {
            var duration = DateTime.UtcNow - _generationStartTime;
            int successCount = result.AttachResults?.Count(ar => ar.Success) ?? 0;
            int totalCount = result.AttachResults?.Count ?? 0;

            var status = result.ResultStatus switch
            {
                GenerationResult.Status.Success => PostCompleteContext.CompletionStatus.Success,
                GenerationResult.Status.PartialSuccess => PostCompleteContext.CompletionStatus.PartialSuccess,
                _ => PostCompleteContext.CompletionStatus.Failed
            };

            var context = new PostCompleteContext(
                status,
                result.ClassName,
                result.ScriptPath,
                successCount,
                totalCount,
                result.ErrorMessage,
                duration
            );

            foreach (var hook in _hookRegistry.GetAll())
            {
                try
                {
                    var hookResult = await hook.OnPostComplete(context);
                    if (!hookResult.Success)
                    {
                        Debug.LogWarning($"[Hooks] Hook '{hook.HookName}' post-complete check failed: {hookResult.ErrorMessage}");
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[Hooks] Hook '{hook.HookName}' threw exception during OnPostComplete: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Builds context information from selected GameObjects and additional context.
        /// This context is injected into the LLM prompt for better code generation.
        /// </summary>
        private Dictionary<string, object> BuildContextFromObjects(List<GameObject> objects, Dictionary<string, object> additional)
        {
            var context = new Dictionary<string, object>();

            // Add selected objects metadata
            var objectsArray = new List<Dictionary<string, object>>();
            foreach (var obj in objects)
            {
                if (obj == null)
                    continue;

                var metadata = new Dictionary<string, object>
                {
                    { "name", obj.name },
                    { "components", obj.GetComponents<Component>()
                        .Where(c => c != null)
                        .Select(c => c.GetType()?.Name ?? "Unknown")
                        .ToList() }
                };
                objectsArray.Add(metadata);
            }

            context["selectedObjects"] = objectsArray;

            // Merge additional context (from PRE-HOOK, etc.)
            if (additional != null)
            {
                foreach (var kvp in additional)
                {
                    context[kvp.Key] = kvp.Value;
                }
            }

            return context;
        }

        /// <summary>
        /// Builds the enriched prompt by combining user request with system prompt and context.
        /// </summary>
        private string BuildEnrichedPrompt(string userPrompt, Dictionary<string, object> context)
        {
            string systemPrompt = @"You are an expert C# game mechanic developer for Unity.
OUTPUT ONLY: Production-ready C# code.
INCLUDE: [RequireComponent] attributes for all dependencies.
STRUCTURE: Follow initialization → event → validation → execution → feedback → cleanup pattern.";

            string contextStr = FormatContextAsString(context);

            return $@"{systemPrompt}

[Context]
{contextStr}

[User Request]
{userPrompt}

Generate the mechanic now. Code only, no explanation.";
        }

        /// <summary>
        /// Formats context dictionary as readable string for prompt injection.
        /// </summary>
        private string FormatContextAsString(Dictionary<string, object> context)
        {
            var lines = new List<string>();

            foreach (var kvp in context)
            {
                lines.Add($"- {kvp.Key}: {FormatContextValue(kvp.Value)}");
            }

            return string.Join("\n", lines);
        }

        /// <summary>
        /// Recursively formats context values for readability.
        /// </summary>
        private string FormatContextValue(object value)
        {
            if (value == null)
                return "null";

            if (value is string str)
                return str;

            if (value is System.Collections.IEnumerable enumerable && !(value is string))
            {
                var items = new List<string>();
                foreach (var item in enumerable)
                {
                    items.Add(FormatContextValue(item));
                }
                return $"[{string.Join(", ", items)}]";
            }

            if (value is Dictionary<string, object> dict)
            {
                var items = new List<string>();
                foreach (var kvp in dict)
                {
                    items.Add($"{kvp.Key}: {FormatContextValue(kvp.Value)}");
                }
                return $"{{{string.Join(", ", items)}}}";
            }

            return value.ToString();
        }

        /// <summary>
        /// Waits for Unity's script compilation to complete.
        /// </summary>
        private void WaitForCompilation()
        {
            int maxWaitFrames = 2400; // ~120 seconds (doubled from 30 to account for slow compilation)
            int frame = 0;
            bool wasCompilingLastFrame = EditorApplication.isCompiling;

            Debug.Log($"[Pipeline] DIAGNOSTIC - Starting compilation wait (timeout: {maxWaitFrames * 0.05}s, currently compiling: {wasCompilingLastFrame})...");

            while (frame < maxWaitFrames)
            {
                bool isCompiling = EditorApplication.isCompiling;

                // Log every 20 frames (1 second) for diagnostics
                if (frame % 20 == 0)
                {
                    Debug.Log($"[Pipeline] DIAGNOSTIC - Compilation status: {(isCompiling ? "Compiling" : "Idle")} (frame {frame})");
                }

                if (!isCompiling && wasCompilingLastFrame)
                {
                    // Compilation just finished
                    Debug.Log($"[Pipeline] Compilation completed successfully in {frame * 0.05}s");
                    return;
                }

                if (isCompiling)
                {
                    wasCompilingLastFrame = true;
                }

                System.Threading.Thread.Sleep(50);
                frame++;
            }

            if (EditorApplication.isCompiling)
            {
                Debug.LogWarning($"[Pipeline] Compilation timeout exceeded after {frame * 0.05}s (still compiling)");
            }
            else
            {
                Debug.Log($"[Pipeline] Compilation completed successfully in {frame * 0.05}s");
            }
        }

        /// <summary>
        /// Retrieves the compiled Type for the generated class.
        /// Uses reflection to find the type by name in all loaded assemblies.
        /// </summary>
        private Type GetCompiledType(string className)
        {
            Debug.Log($"[Pipeline] DIAGNOSTIC - Searching for type '{className}' in {AppDomain.CurrentDomain.GetAssemblies().Length} assemblies");
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();

            foreach (var assembly in assemblies)
            {
                try
                {
                    // Try with namespace prefix
                    var type = assembly.GetType($"Mechanics.{className}");
                    if (type != null)
                    {
                        Debug.Log($"[Pipeline] DIAGNOSTIC - Found type in assembly {assembly.GetName().Name}: Mechanics.{className}");
                        return type;
                    }

                    // Try without namespace
                    type = assembly.GetType(className);
                    if (type != null)
                    {
                        Debug.Log($"[Pipeline] DIAGNOSTIC - Found type in assembly {assembly.GetName().Name}: {className}");
                        return type;
                    }
                }
                catch
                {
                    // Skip assemblies that fail
                }
            }

            Debug.LogError($"[Pipeline] DIAGNOSTIC - Type '{className}' not found in any assembly after compilation!");
            Debug.LogError($"[Pipeline] DIAGNOSTIC - Expected to find either 'Mechanics.{className}' or '{className}'");
            return null;
        }

        /// <summary>
        /// Wraps code in the Mechanics namespace if not already wrapped.
        /// Handles attributes, usings, and proper indentation.
        /// CRITICAL: using statements MUST stay outside namespace (C# syntax requirement).
        /// </summary>
        private string WrapInNamespace(string code)
        {
            // If already wrapped, return as-is
            if (code.Contains("namespace Mechanics"))
            {
                return code;
            }

            // Find class definition
            int classIndex = code.IndexOf("public class");
            if (classIndex < 0)
            {
                classIndex = code.IndexOf("class");
            }

            if (classIndex < 0)
            {
                Debug.LogWarning("[Pipeline] Could not find class definition");
                return code;
            }

            // Split into before and after class
            string beforeClass = code.Substring(0, classIndex).TrimEnd();
            string fromClass = code.Substring(classIndex);

            // Extract using statements and attributes separately
            var lines = beforeClass.Split(new[] { "\r\n", "\r", "\n" }, System.StringSplitOptions.None).ToList();
            var usingLines = new List<string>();
            var attributeLines = new List<string>();

            foreach (var line in lines)
            {
                var trimmed = line.Trim();

                // CRITICAL: Keep using statements separate - they must be OUTSIDE namespace
                if (trimmed.StartsWith("using "))
                {
                    usingLines.Add(trimmed);
                }
                else if (trimmed.Length > 0)
                {
                    // Everything else (comments, attributes) goes inside namespace
                    attributeLines.Add(line);
                }
            }

            // Build usings block - these go at the TOP, BEFORE namespace
            string usingsBlock = "";
            if (usingLines.Count > 0)
            {
                usingsBlock = string.Join("\n", usingLines) + "\n";
            }

            // Build attributes/comments block - these go INSIDE namespace with indentation
            string attributesBlock = "";
            if (attributeLines.Count > 0)
            {
                var indentedAttributes = attributeLines.Select(l => "    " + l.TrimStart());
                attributesBlock = string.Join("\n", indentedAttributes) + "\n\n";
            }

            // Indent class code (trim leading empty lines first)
            string trimmedClass = fromClass.TrimStart();
            var classLines = trimmedClass.Split(new[] { "\r\n", "\r", "\n" }, System.StringSplitOptions.None);
            var indentedClassLines = classLines.Select(l => string.IsNullOrEmpty(l.TrimStart()) ? l : "    " + l);
            string indentedClass = string.Join("\n", indentedClassLines);

            // Assemble final code: USINGS at top, then namespace with attributes and class inside
            string wrapped = $"{usingsBlock}\nnamespace Mechanics\n{{\n{attributesBlock}{indentedClass}\n}}";

            return wrapped;
        }

        /// <summary>
        /// Attaches the generated script to all selected GameObjects with per-target error handling.
        /// Records undo actions for each successful attachment.
        /// </summary>
        private List<AttachResult> AttachToGameObjects(List<GameObject> targets, Type scriptType, string className)
        {
            var results = new List<AttachResult>();

            // Re-validate GameObjects haven't been deleted
            var validTargets = targets.Where(t => t != null).ToList();
            if (validTargets.Count == 0)
            {
                Debug.LogError("[Pipeline] All target GameObjects were deleted");
                results.Add(new AttachResult
                {
                    Success = false,
                    ErrorMessage = "All target GameObjects were deleted or null"
                });
                return results;
            }

            foreach (var target in validTargets)
            {
                var attachResult = new AttachResult { Target = target };

                try
                {
                    // Check if component already exists
                    if (target.GetComponent(scriptType) != null)
                    {
                        attachResult.Success = false;
                        attachResult.ErrorMessage = $"{className} already attached to {target.name}";
                        Debug.LogWarning($"[Pipeline] {attachResult.ErrorMessage}");
                        results.Add(attachResult);
                        continue;
                    }

                    // Add the generated component
                    var component = target.AddComponent(scriptType);
                    attachResult.AttachedComponent = component;
                    attachResult.Success = true;

                    // Record undo action
                    var undoAction = new RemoveScriptAction(target, scriptType);
                    _undoManager.RecordAction(undoAction);

                    Debug.Log($"[Pipeline] {className} attached to {target.name}");
                }
                catch (Exception ex)
                {
                    attachResult.Success = false;
                    attachResult.ErrorMessage = $"Failed to attach: {ex.Message}";
                    Debug.LogError($"[Pipeline] Attachment error on {target.name}: {attachResult.ErrorMessage}");
                }

                results.Add(attachResult);
            }

            return results;
        }
    }
}
