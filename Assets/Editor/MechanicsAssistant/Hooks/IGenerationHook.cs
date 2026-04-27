using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace MechanicsAssistant.Hooks
{
    /// <summary>
    /// Generic wrapper for hook method results
    /// Allows hooks to report success/failure with optional error messages and return values
    /// </summary>
    public class HookResult<T>
    {
        /// <summary>Whether the hook operation succeeded</summary>
        public bool Success { get; set; }

        /// <summary>The hook's return value (if Success is true)</summary>
        public T Value { get; set; }

        /// <summary>Error message if hook failed or threw exception</summary>
        public string ErrorMessage { get; set; }

        // ===== Constructors =====

        public HookResult()
        {
            Success = true;
            Value = default;
            ErrorMessage = "";
        }

        public HookResult(bool success, T value = default, string errorMessage = "")
        {
            Success = success;
            Value = value;
            ErrorMessage = errorMessage ?? "";
        }

        // ===== Factory Methods =====

        public static HookResult<T> OkResult(T value)
        {
            return new HookResult<T>(true, value, "");
        }

        public static HookResult<T> ErrorResult(string message)
        {
            return new HookResult<T>(false, default, message);
        }

        /// <summary>
        /// Special variant for Unit (void) returns
        /// </summary>
        public static HookResult<HookUnit> VoidResult()
        {
            return new HookResult<HookUnit>(true, HookUnit.Instance, "");
        }

        public static HookResult<HookUnit> VoidErrorResult(string message)
        {
            return new HookResult<HookUnit>(false, HookUnit.Instance, message);
        }
    }

    /// <summary>
    /// Placeholder for void hook returns (C# doesn't have a built-in Unit type)
    /// </summary>
    public sealed class HookUnit
    {
        public static readonly HookUnit Instance = new();
        private HookUnit() { }
    }

    // ===== CONTEXT TYPES =====

    /// <summary>
    /// Context passed to OnPreGeneration hook
    /// Allows hooks to inspect generation inputs and reject early if needed
    /// </summary>
    public class PreGenerationContext
    {
        public List<GameObject> TargetObjects { get; }
        public string UserPrompt { get; }
        public DateTime StartTime { get; }

        public PreGenerationContext(List<GameObject> targets, string prompt)
        {
            TargetObjects = new List<GameObject>(targets ?? new List<GameObject>());
            UserPrompt = prompt ?? "";
            StartTime = DateTime.UtcNow;
        }
    }

    /// <summary>
    /// Context passed to OnPreContext hook
    /// Allows hooks to inject or modify context before prompt building
    /// </summary>
    public class PreContextContext
    {
        public List<GameObject> TargetObjects { get; }
        public string UserPrompt { get; }
        public Dictionary<string, object> EnrichmentContext { get; }

        public PreContextContext(List<GameObject> targets, string prompt, Dictionary<string, object> context)
        {
            TargetObjects = new List<GameObject>(targets ?? new List<GameObject>());
            UserPrompt = prompt ?? "";
            EnrichmentContext = context ?? new Dictionary<string, object>();
        }
    }

    /// <summary>
    /// Context passed to OnPostCodeExtraction hook
    /// Provides the raw code extracted from LLM response
    /// </summary>
    public class PostCodeContext
    {
        public string ExtractedCode { get; }
        public string OriginalLlmResponse { get; }
        public string LlmProvider { get; }
        public DateTime ExtractionTime { get; }

        public PostCodeContext(string code, string llmResponse, string provider)
        {
            ExtractedCode = code ?? "";
            OriginalLlmResponse = llmResponse ?? "";
            LlmProvider = provider ?? "Unknown";
            ExtractionTime = DateTime.UtcNow;
        }
    }

    /// <summary>
    /// Context passed to OnPostValidation hook
    /// Provides code validation result details
    /// </summary>
    public class PostValidationContext
    {
        public string Code { get; }
        public bool IsValid { get; }
        public string ValidationErrors { get; }
        public DateTime ValidationTime { get; }

        public PostValidationContext(string code, bool isValid, string errors)
        {
            Code = code ?? "";
            IsValid = isValid;
            ValidationErrors = errors ?? "";
            ValidationTime = DateTime.UtcNow;
        }
    }

    /// <summary>
    /// Context passed to OnPostCategory hook
    /// Provides detected mechanic category
    /// </summary>
    public class PostCategoryContext
    {
        public string DetectedCategory { get; }
        public string Code { get; }
        public string ClassName { get; }
        public DateTime DetectionTime { get; }

        public PostCategoryContext(string category, string code, string className)
        {
            DetectedCategory = category ?? "Unknown";
            Code = code ?? "";
            ClassName = className ?? "";
            DetectionTime = DateTime.UtcNow;
        }
    }

    /// <summary>
    /// Context passed to OnPreAttachment hook
    /// Final opportunity to validate before code is attached to GameObjects
    /// </summary>
    public class PreAttachmentContext
    {
        public List<GameObject> TargetObjects { get; }
        public Type GeneratedScriptType { get; }
        public string ScriptPath { get; }
        public string ClassName { get; }
        public DateTime AttachmentTime { get; }

        public PreAttachmentContext(List<GameObject> targets, Type scriptType, string path, string className)
        {
            TargetObjects = new List<GameObject>(targets ?? new List<GameObject>());
            GeneratedScriptType = scriptType;
            ScriptPath = path ?? "";
            ClassName = className ?? "";
            AttachmentTime = DateTime.UtcNow;
        }
    }

    /// <summary>
    /// Context passed to OnPostComplete hook
    /// Final hook fired after entire generation pipeline completes (success or failure)
    /// </summary>
    public class PostCompleteContext
    {
        public enum CompletionStatus { Success, PartialSuccess, Failed }

        public CompletionStatus Status { get; }
        public string GeneratedClassName { get; }
        public string GeneratedScriptPath { get; }
        public int SuccessfulAttachments { get; }
        public int TotalAttachments { get; }
        public string ErrorMessage { get; }
        public TimeSpan TotalDuration { get; }

        public PostCompleteContext(
            CompletionStatus status,
            string className,
            string path,
            int successful,
            int total,
            string error,
            TimeSpan duration)
        {
            Status = status;
            GeneratedClassName = className ?? "";
            GeneratedScriptPath = path ?? "";
            SuccessfulAttachments = successful;
            TotalAttachments = total;
            ErrorMessage = error ?? "";
            TotalDuration = duration;
        }
    }

    // ===== HOOK INTERFACE =====

    /// <summary>
    /// Core hook interface that external systems implement to react to generation events
    ///
    /// Hook execution model:
    /// - PRE hooks (OnPreGeneration, OnPreContext, OnPreAttachment):
    ///   Return false to abort pipeline with error message
    ///   Exceptions logged but don't crash pipeline
    ///
    /// - POST hooks (OnPostCodeExtraction, OnPostValidation, OnPostCategory, OnPostComplete):
    ///   Failures logged, pipeline continues
    ///   Exceptions logged but don't crash pipeline
    ///
    /// - Context modification (OnPreContext):
    ///   Modify EnrichmentContext dict - changes propagate to pipeline
    ///   Return modified dict or null to skip modifications
    /// </summary>
    public interface IGenerationHook
    {
        /// <summary>
        /// Unique identifier for this hook implementation (used in logging and debugging)
        /// Example: "MyCompany.MyModule.ContextEnricher"
        /// </summary>
        string HookId { get; }

        /// <summary>
        /// Human-readable name for this hook (shown in logs and UI)
        /// Example: "Context Enricher for AI Behavior"
        /// </summary>
        string HookName { get; }

        /// <summary>
        /// PRE-HOOK: Called before selection validation
        /// Return false to reject generation with error message
        /// Use case: Validate selection against custom rules, prevent generation if not ready
        /// </summary>
        Task<HookResult<bool>> OnPreGeneration(PreGenerationContext context);

        /// <summary>
        /// PRE-HOOK: Called before context enrichment and prompt building
        /// Modify context to inject custom data into prompt
        /// Return modified context or null to skip modifications
        /// Use case: Add domain-specific context (game systems, design docs, etc.)
        /// </summary>
        Task<HookResult<Dictionary<string, object>>> OnPreContext(PreContextContext context);

        /// <summary>
        /// POST-HOOK: Called after code extraction from LLM response
        /// Validate or transform extracted code
        /// Modifications don't affect pipeline but are logged
        /// Use case: Log code, validate against strict standards, propose transformations
        /// </summary>
        Task<HookResult<string>> OnPostCodeExtraction(PostCodeContext context);

        /// <summary>
        /// POST-HOOK: Called after code syntax validation
        /// React to validation results without modifying code
        /// Failures logged but don't abort pipeline
        /// Use case: Custom validation checks, style analysis, metrics collection
        /// </summary>
        Task<HookResult<HookUnit>> OnPostValidation(PostValidationContext context);

        /// <summary>
        /// POST-HOOK: Called after category detection
        /// React to detected mechanic category
        /// Use case: Metadata collection, analytics, custom categorization logic
        /// </summary>
        Task<HookResult<HookUnit>> OnPostCategory(PostCategoryContext context);

        /// <summary>
        /// PRE-HOOK: Called before code attachment to GameObjects
        /// Final validation before mutation - return false to prevent attachment
        /// Use case: Verify script type matches GameObject requirements
        /// </summary>
        Task<HookResult<bool>> OnPreAttachment(PreAttachmentContext context);

        /// <summary>
        /// POST-HOOK: Called after entire pipeline completes (success or failure)
        /// Final cleanup, logging, analytics, integration
        /// Use case: Post-processing, notifications, archival, external tool integration
        /// </summary>
        Task<HookResult<HookUnit>> OnPostComplete(PostCompleteContext context);
    }

    /// <summary>
    /// Base class for implementing generation hooks
    /// Provides default implementations that do nothing (safe to override selectively)
    /// </summary>
    public abstract class GenerationHookBase : IGenerationHook
    {
        public abstract string HookId { get; }
        public abstract string HookName { get; }

        public virtual Task<HookResult<bool>> OnPreGeneration(PreGenerationContext context)
        {
            return Task.FromResult(HookResult<bool>.OkResult(true));
        }

        public virtual Task<HookResult<Dictionary<string, object>>> OnPreContext(PreContextContext context)
        {
            return Task.FromResult(HookResult<Dictionary<string, object>>.OkResult(context.EnrichmentContext));
        }

        public virtual Task<HookResult<string>> OnPostCodeExtraction(PostCodeContext context)
        {
            return Task.FromResult(HookResult<string>.OkResult(context.ExtractedCode));
        }

        public virtual Task<HookResult<HookUnit>> OnPostValidation(PostValidationContext context)
        {
            return Task.FromResult(HookResult<HookUnit>.VoidResult());
        }

        public virtual Task<HookResult<HookUnit>> OnPostCategory(PostCategoryContext context)
        {
            return Task.FromResult(HookResult<HookUnit>.VoidResult());
        }

        public virtual Task<HookResult<bool>> OnPreAttachment(PreAttachmentContext context)
        {
            return Task.FromResult(HookResult<bool>.OkResult(true));
        }

        public virtual Task<HookResult<HookUnit>> OnPostComplete(PostCompleteContext context)
        {
            return Task.FromResult(HookResult<HookUnit>.VoidResult());
        }
    }
}
