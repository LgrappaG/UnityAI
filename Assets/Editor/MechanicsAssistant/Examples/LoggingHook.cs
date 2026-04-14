using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using MechanicsAssistant.Hooks;

namespace MechanicsAssistant.Examples
{
    /// <summary>
    /// Example hook that logs all pipeline events for debugging and monitoring.
    /// Demonstrates proper implementation of all 7 hook stages.
    /// Safe to use in production - all operations are informational.
    /// </summary>
    public class LoggingHook : GenerationHookBase
    {
        public override string HookId => "LoggingHook";
        public override string HookName => "Debug Logging Hook";

        // Event tracking for testing/monitoring
        public List<string> LoggedEvents { get; private set; } = new();

        /// <summary>
        /// Stage 1: Validate early and log generation start
        /// </summary>
        public override async Task<HookResult<bool>> OnPreGeneration(PreGenerationContext context)
        {
            var message = $"[START] Generation for {context.TargetObjects.Count} object(s): '{context.UserPrompt}'";
            LoggedEvents.Add(message);
            Debug.Log($"[LoggingHook] {message}");

            return await base.OnPreGeneration(context);
        }

        /// <summary>
        /// Stage 2: Log context before enrichment
        /// </summary>
        public override async Task<HookResult<Dictionary<string, object>>> OnPreContext(PreContextContext context)
        {
            var message = $"[CONTEXT] Building context from {context.TargetObjects.Count} objects";
            LoggedEvents.Add(message);
            Debug.Log($"[LoggingHook] {message}");

            if (context.EnrichmentContext.Count > 0)
            {
                var keys = string.Join(", ", context.EnrichmentContext.Keys);
                Debug.Log($"[LoggingHook] [CONTEXT] Existing context keys: {keys}");
            }

            return await base.OnPreContext(context);
        }

        /// <summary>
        /// Stage 3: Log extracted code metrics
        /// </summary>
        public override async Task<HookResult<string>> OnPostCodeExtraction(PostCodeContext context)
        {
            var codeLines = context.ExtractedCode.Split('\n').Length;
            var message = $"[CODE_EXTRACTED] {codeLines} lines from LLM ({context.LlmProvider})";
            LoggedEvents.Add(message);
            Debug.Log($"[LoggingHook] {message}");

            return await base.OnPostCodeExtraction(context);
        }

        /// <summary>
        /// Stage 4: Log validation result
        /// </summary>
        public override async Task<HookResult<HookUnit>> OnPostValidation(PostValidationContext context)
        {
            var status = context.IsValid ? "VALID" : "INVALID";
            var message = $"[VALIDATION] Code status: {status}";
            LoggedEvents.Add(message);
            Debug.Log($"[LoggingHook] {message}");

            if (!context.IsValid)
            {
                Debug.LogWarning($"[LoggingHook] [VALIDATION] Errors: {context.ValidationErrors}");
            }

            return await base.OnPostValidation(context);
        }

        /// <summary>
        /// Stage 5: Log detected category
        /// </summary>
        public override async Task<HookResult<HookUnit>> OnPostCategory(PostCategoryContext context)
        {
            var message = $"[CATEGORY] Detected: {context.DetectedCategory} (class: {context.ClassName})";
            LoggedEvents.Add(message);
            Debug.Log($"[LoggingHook] {message}");

            return await base.OnPostCategory(context);
        }

        /// <summary>
        /// Stage 6: Log pre-attachment info
        /// </summary>
        public override async Task<HookResult<bool>> OnPreAttachment(PreAttachmentContext context)
        {
            var message = $"[ATTACH_PREP] {context.ClassName} ready for {context.TargetObjects.Count} object(s) at {context.ScriptPath}";
            LoggedEvents.Add(message);
            Debug.Log($"[LoggingHook] {message}");

            return await base.OnPreAttachment(context);
        }

        /// <summary>
        /// Stage 7: Log final completion status
        /// </summary>
        public override async Task<HookResult<HookUnit>> OnPostComplete(PostCompleteContext context)
        {
            var statusStr = context.Status switch
            {
                PostCompleteContext.CompletionStatus.Success => "SUCCESS",
                PostCompleteContext.CompletionStatus.PartialSuccess => "PARTIAL_SUCCESS",
                PostCompleteContext.CompletionStatus.Failed => "FAILED",
                _ => "UNKNOWN"
            };

            var message = $"[COMPLETE] {statusStr} - {context.ClassName} ({context.SuccessfulAttachments}/{context.TotalAttachments} attached) in {context.TotalDuration.TotalMilliseconds:F0}ms";
            LoggedEvents.Add(message);
            Debug.Log($"[LoggingHook] {message}");

            if (!string.IsNullOrEmpty(context.ErrorMessage))
            {
                Debug.LogWarning($"[LoggingHook] [COMPLETE] Error: {context.ErrorMessage}");
            }

            return await base.OnPostComplete(context);
        }

        /// <summary>
        /// Clear logged events (useful for testing)
        /// </summary>
        public void ClearLog()
        {
            LoggedEvents.Clear();
        }
    }
}
