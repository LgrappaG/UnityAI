using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using UnityEngine;

namespace MechanicsAssistant.Skills
{
    /// <summary>
    /// Optional skill that suggests code optimizations based on patterns.
    /// Returns original code if no optimizations are found.
    /// Uses GenerationMetrics for profiling (Phase 6).
    /// Optional skill (IsOptional = true).
    /// Precondition: GeneratedCode not null/empty.
    /// </summary>
    public class OptimizeSkill : ISkill
    {
        public string SkillName => "Optimize";
        public string Description => "Suggests code optimizations for performance and best practices";
        public bool IsOptional => true;
        public int EstimatedCostCents => 0;  // Local analysis, no API cost

        public bool CanExecute(SkillContext context)
        {
            return !string.IsNullOrEmpty(context.GeneratedCode);
        }

        public async Task<SkillResult> ExecuteAsync(SkillContext context)
        {
            var result = new SkillResult { Success = true };
            var sw = Stopwatch.StartNew();

            try
            {
                // Analyze code for optimization opportunities
                var optimizationSuggestions = AnalyzeCodeForOptimizations(context.GeneratedCode);

                result.Success = true;
                result.Output = context.GeneratedCode;  // Return original code (no actual modifications for Phase 7A)

                // Store metrics
                result.Metrics["optimization_count"] = optimizationSuggestions.Count;
                result.Metrics["optimization_time_ms"] = sw.ElapsedMilliseconds;
                result.Metrics["optimizations"] = optimizationSuggestions;

                if (optimizationSuggestions.Count > 0)
                {
                    UnityEngine.Debug.Log($"[OptimizeSkill] Found {optimizationSuggestions.Count} optimization opportunities");
                    foreach (var suggestion in optimizationSuggestions)
                    {
                        UnityEngine.Debug.Log($"  - {suggestion}");
                    }
                }
                else
                {
                    UnityEngine.Debug.Log($"[OptimizeSkill] No optimization opportunities found");
                }
            }
            catch (Exception ex)
            {
                result.Success = true;  // Still return success for optional skill on error
                result.Output = context.GeneratedCode;  // Return original code
                result.Metrics["optimization_time_ms"] = sw.ElapsedMilliseconds;
                result.Metrics["optimization_error"] = ex.Message;
                UnityEngine.Debug.LogWarning($"[OptimizeSkill] Analysis failed (returning original): {ex.Message}");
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

            // For now, just track that optimization was attempted
            // In future phases, may store optimization suggestions
            skillMetrics["attempted"] = true;

            // Re-analyze to populate optimization notes
            var suggestions = AnalyzeCodeForOptimizations(context.GeneratedCode);
            context.OptimizationNotes.Clear();
            context.OptimizationNotes.AddRange(suggestions);

            skillMetrics["suggestion_count"] = suggestions.Count;

            UnityEngine.Debug.Log($"[OptimizeSkill] Applied effects - {suggestions.Count} suggestions for context");
        }

        /// <summary>
        /// Analyzes code for common optimization patterns.
        /// Returns list of suggestions (Phase 7A: analysis only, no modifications).
        /// </summary>
        private List<string> AnalyzeCodeForOptimizations(string code)
        {
            var suggestions = new List<string>();

            if (string.IsNullOrEmpty(code))
                return suggestions;

            // Check for common Unity performance anti-patterns
            if (code.Contains("GetComponent<") && code.Contains("Update()"))
            {
                suggestions.Add("Cache GetComponent calls outside Update() method");
            }

            if (code.Contains("new Vector") && code.Contains("Update()"))
            {
                suggestions.Add("Consider reusing Vector allocations in Update()");
            }

            if (code.Contains(".tag") || code.Contains(".CompareTag"))
            {
                suggestions.Add("Use CompareTag() instead of tag comparison for performance");
            }

            if (code.Contains("LINQ") || code.Contains(".Where(") || code.Contains(".Select("))
            {
                suggestions.Add("Consider replacing LINQ with explicit loops for hot paths");
            }

            if (code.Contains("string.Format") || code.Contains(".ToString()"))
            {
                suggestions.Add("Minimize string allocations in frequently called methods");
            }

            // Check for code size/complexity
            var lineCount = code.Split('\n').Length;
            if (lineCount > 500)
            {
                suggestions.Add("Large method detected - consider breaking into smaller functions");
            }

            // Check for missing null checks
            if (code.Contains("rigidbody.") && !code.Contains("rigidbody != null"))
            {
                suggestions.Add("Add null checks before using component references");
            }

            return suggestions;
        }
    }
}
