using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using MechanicsAssistant.Hooks;

namespace MechanicsAssistant.Examples
{
    /// <summary>
    /// Example hook that demonstrates PRE-hook validation.
    /// Rejects generation based on custom validation rules (target count, prompt length, etc.).
    /// Shows how to implement "gating" hooks that control pipeline execution.
    /// </summary>
    public class ValidationHook : GenerationHookBase
    {
        public override string HookId => "ValidationHook";
        public override string HookName => "Custom Validation Hook";

        // Configurable validation rules
        public int MinimumPromptLength { get; set; } = 10;
        public int MaximumPromptLength { get; set; } = 1000;
        public int MaximumTargetCount { get; set; } = 10;
        public bool RequireNamedGameObjects { get; set; } = true;

        /// <summary>
        /// Pre-generation: Validate that the request meets custom requirements
        /// This is a critical gating hook - if it rejects, generation never starts
        /// </summary>
        public override async Task<HookResult<bool>> OnPreGeneration(PreGenerationContext context)
        {
            // Validate prompt length
            if (context.UserPrompt.Length < MinimumPromptLength)
            {
                var errorMsg = $"Prompt too short ({context.UserPrompt.Length} chars, minimum {MinimumPromptLength})";
                Debug.LogWarning($"[ValidationHook] Rejecting: {errorMsg}");
                return HookResult<bool>.ErrorResult(errorMsg);
            }

            if (context.UserPrompt.Length > MaximumPromptLength)
            {
                var errorMsg = $"Prompt too long ({context.UserPrompt.Length} chars, maximum {MaximumPromptLength})";
                Debug.LogWarning($"[ValidationHook] Rejecting: {errorMsg}");
                return HookResult<bool>.ErrorResult(errorMsg);
            }

            // Validate target count
            if (context.TargetObjects.Count > MaximumTargetCount)
            {
                var errorMsg = $"Too many targets ({context.TargetObjects.Count}, maximum {MaximumTargetCount})";
                Debug.LogWarning($"[ValidationHook] Rejecting: {errorMsg}");
                return HookResult<bool>.ErrorResult(errorMsg);
            }

            // Validate GameObject naming if required
            if (RequireNamedGameObjects)
            {
                var unnamedObjects = context.TargetObjects.Where(o => string.IsNullOrEmpty(o.name.Trim())).ToList();
                if (unnamedObjects.Count > 0)
                {
                    var errorMsg = $"{unnamedObjects.Count} GameObjects have empty names";
                    Debug.LogWarning($"[ValidationHook] Rejecting: {errorMsg}");
                    return HookResult<bool>.ErrorResult(errorMsg);
                }
            }

            // Validation passed
            Debug.Log($"[ValidationHook] Validation passed for {context.TargetObjects.Count} object(s)");
            return HookResult<bool>.OkResult(true);
        }

        /// <summary>
        /// Optionally validate context before LLM call
        /// </summary>
        public override async Task<HookResult<Dictionary<string, object>>> OnPreContext(PreContextContext context)
        {
            if (context.EnrichmentContext == null || context.EnrichmentContext.Count == 0)
            {
                Debug.LogWarning("[ValidationHook] Warning: No enrichment context provided");
            }

            return await base.OnPreContext(context);
        }

        /// <summary>
        /// Optional: Validate extracted code before compilation
        /// </summary>
        public override async Task<HookResult<string>> OnPostCodeExtraction(PostCodeContext context)
        {
            if (string.IsNullOrWhiteSpace(context.ExtractedCode))
            {
                Debug.LogWarning("[ValidationHook] Warning: Extracted code is empty");
            }

            return await base.OnPostCodeExtraction(context);
        }

        /// <summary>
        /// Optional: Validate attachment targets before mutation
        /// </summary>
        public override async Task<HookResult<bool>> OnPreAttachment(PreAttachmentContext context)
        {
            // Could validate that targets still exist, are still valid, etc.
            if (context.TargetObjects.Any(o => o == null))
            {
                var errorMsg = "One or more target GameObjects no longer exist";
                Debug.LogWarning($"[ValidationHook] Rejecting attachment: {errorMsg}");
                return HookResult<bool>.ErrorResult(errorMsg);
            }

            return await base.OnPreAttachment(context);
        }
    }
}
