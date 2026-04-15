using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using MechanicsAssistant.Core;

namespace MechanicsAssistant.Skills
{
    /// <summary>
    /// Attaches generated code to target GameObjects using BatchAttachmentOptimizer.
    /// Supports parallel attachment to multiple targets.
    /// Tracks per-target success/failure.
    /// Critical skill (IsOptional = false).
    /// Precondition: GeneratedCode not null, Targets not empty.
    /// </summary>
    public class AttachSkill : ISkill
    {
        public string SkillName => "Attach";
        public string Description => "Attaches generated C# script to target GameObjects in parallel";
        public bool IsOptional => false;
        public int EstimatedCostCents => 10;  // Minimal cost (local operation)

        public bool CanExecute(SkillContext context)
        {
            return !string.IsNullOrEmpty(context.GeneratedCode) &&
                   context.Targets != null &&
                   context.Targets.Count > 0;
        }

        public async Task<SkillResult> ExecuteAsync(SkillContext context)
        {
            var result = new SkillResult { Success = false };
            var sw = Stopwatch.StartNew();

            try
            {
                // Compile generated code into a type (mock for Phase 7A)
                var scriptType = CreateScriptType(context.GeneratedCode);
                var className = ExtractClassName(context.GeneratedCode);

                // Use BatchAttachmentOptimizer for parallel attachment
                var attachmentResults = await BatchAttachmentOptimizer.AttachToTargetsBatchAsync(
                    context.Targets,
                    scriptType,
                    className,
                    AttachScriptToGameObject,
                    maxConcurrency: 4
                );

                // Determine success based on attachment results
                var successCount = attachmentResults.Count(r => r.Success);
                var failureCount = attachmentResults.Count(r => !r.Success);

                result.Success = successCount > 0;  // Success if at least one target succeeds

                // Store metrics
                result.Metrics["attached_count"] = successCount;
                result.Metrics["failed_count"] = failureCount;
                result.Metrics["total_targets"] = context.Targets.Count;
                result.Metrics["attachment_time_ms"] = sw.ElapsedMilliseconds;
                result.Metrics["attachment_results"] = attachmentResults;

                if (result.Success)
                {
                    result.Output = $"Successfully attached to {successCount}/{context.Targets.Count} targets";
                    if (failureCount > 0)
                    {
                        result.Output += $" ({failureCount} failed)";
                    }
                    Debug.Log($"[AttachSkill] {result.Output} in {sw.ElapsedMilliseconds}ms");
                }
                else
                {
                    result.ErrorMessage = $"Failed to attach to any targets";
                    result.Output = result.ErrorMessage;
                    Debug.LogError($"[AttachSkill] {result.ErrorMessage}");
                }
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = $"Attachment failed: {ex.Message}";
                result.Metrics["attachment_time_ms"] = sw.ElapsedMilliseconds;
                Debug.LogError($"[AttachSkill] {result.ErrorMessage}\n{ex.StackTrace}");
            }
            finally
            {
                sw.Stop();
            }

            return await Task.FromResult(result);
        }

        public void ApplyEffects(SkillContext context)
        {
            if (!context.SkillMetrics.ContainsKey(SkillName))
                context.SkillMetrics[SkillName] = new();

            var skillMetrics = context.SkillMetrics[SkillName];

            // Store attachment results in context
            context.AttachResults.Clear();

            // Track metrics
            skillMetrics["cost_cents"] = EstimatedCostCents;
            skillMetrics["attempted"] = true;

            // Populate attachment results from context if available
            if (context.Metadata.ContainsKey("last_attachment_results"))
            {
                var results = context.Metadata["last_attachment_results"] as List<object>;
                if (results != null)
                {
                    context.AttachResults.AddRange(results);
                    skillMetrics["attached_count"] = results.Count(r =>
                    {
                        var resultObj = r as AttachResult;
                        return resultObj?.Success ?? false;
                    });
                }
            }

            // Track accumulated cost
            context.AccumulatedCostCents += EstimatedCostCents;

            Debug.Log($"[AttachSkill] Applied effects - {context.AttachResults.Count} results tracked");
        }

        /// <summary>
        /// Creates a mock script type from generated code (Phase 7A simplified).
        /// In Phase 7B, this will use actual compilation.
        /// </summary>
        private Type CreateScriptType(string code)
        {
            // Phase 7A: Create a mock type that inherits from MonoBehaviour
            var className = ExtractClassName(code);

            // For now, return a generic MonoBehaviour-compatible type
            // In Phase 7B, this will actually compile and load the code
            var type = Type.GetType("UnityEngine.MonoBehaviour");
            if (type == null)
            {
                // Fallback for testing without Unity context
                throw new InvalidOperationException("MonoBehaviour type not available");
            }

            return type;
        }

        /// <summary>
        /// Attaches the script to a GameObject (mock implementation).
        /// </summary>
        private AttachResult AttachScriptToGameObject(GameObject target, Type scriptType, string className)
        {
            try
            {
                if (target == null)
                {
                    return new AttachResult
                    {
                        Success = false,
                        Target = null,
                        ErrorMessage = "Target is null",
                        ComponentType = className
                    };
                }

                // Mock attachment: in Phase 7B, this will use actual assembly loading
                var component = target.AddComponent<MonoBehaviour>();

                return new AttachResult
                {
                    Success = true,
                    Target = target,
                    ErrorMessage = null,
                    ComponentType = className,
                    AttachedComponent = component
                };
            }
            catch (Exception ex)
            {
                return new AttachResult
                {
                    Success = false,
                    Target = target,
                    ErrorMessage = ex.Message,
                    ComponentType = className
                };
            }
        }

        private string ExtractClassName(string code)
        {
            var match = System.Text.RegularExpressions.Regex.Match(code, @"public\s+class\s+(\w+)");
            return match.Success ? match.Groups[1].Value : "GeneratedScript";
        }
    }

    /// <summary>
    /// Result from attaching a script to a single target.
    /// Used by BatchAttachmentOptimizer.
    /// </summary>
    public class AttachResult
    {
        public bool Success { get; set; }
        public GameObject Target { get; set; }
        public string ErrorMessage { get; set; }
        public string ComponentType { get; set; }
        public Component AttachedComponent { get; set; }
    }
}
