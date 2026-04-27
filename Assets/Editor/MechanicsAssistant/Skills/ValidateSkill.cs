using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using UnityEngine;
using MechanicsAssistant.Core;

namespace MechanicsAssistant.Skills
{
    /// <summary>
    /// Validates generated C# code for syntax, safety, and best practices.
    /// Uses CodeValidator from Phase 5.
    /// Critical skill (IsOptional = false).
    /// Precondition: GeneratedCode not null/empty.
    /// </summary>
    public class ValidateSkill : ISkill
    {
        private readonly CodeValidator _validator = new();

        public string SkillName => "Validate";
        public string Description => "Validates generated C# code for syntax and safety violations";
        public bool IsOptional => false;
        public int EstimatedCostCents => 0;  // Local validation, no API cost

        public bool CanExecute(SkillContext context)
        {
            return !string.IsNullOrEmpty(context.GeneratedCode);
        }

        public async Task<SkillResult> ExecuteAsync(SkillContext context)
        {
            var result = new SkillResult { Success = false };
            var sw = Stopwatch.StartNew();

            try
            {
                // Run validation
                var validationResult = _validator.Validate(context.GeneratedCode);

                result.Success = validationResult.IsValid;
                result.Output = validationResult.IsValid ? "Validation passed" : $"Validation failed with {validationResult.Errors.Count} errors";

                // Store validation details in metrics
                result.Metrics["error_count"] = validationResult.Errors.Count;
                result.Metrics["warning_count"] = validationResult.Warnings.Count;
                result.Metrics["validation_time_ms"] = sw.ElapsedMilliseconds;

                if (!validationResult.IsValid)
                {
                    result.ErrorMessage = string.Join("; ", validationResult.Errors);
                    result.Metrics["errors"] = validationResult.Errors;
                    UnityEngine.Debug.LogWarning($"[ValidateSkill] Validation failed: {result.ErrorMessage}");
                }

                if (validationResult.Warnings.Count > 0)
                {
                    result.Metrics["warnings"] = validationResult.Warnings;
                    UnityEngine.Debug.LogWarning($"[ValidateSkill] Found {validationResult.Warnings.Count} warnings");
                }

                if (result.Success)
                {
                    UnityEngine.Debug.Log($"[ValidateSkill] Code validation successful in {sw.ElapsedMilliseconds}ms");
                }
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = $"Validation error: {ex.Message}";
                result.Metrics["validation_time_ms"] = sw.ElapsedMilliseconds;
                UnityEngine.Debug.LogError($"[ValidateSkill] {result.ErrorMessage}");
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

            // Clear previous validation errors
            context.ValidationErrors.Clear();

            // Re-validate to populate errors
            var validationResult = _validator.Validate(context.GeneratedCode);

            if (!validationResult.IsValid)
            {
                context.ValidationErrors.AddRange(validationResult.Errors);
            }

            // Store metrics
            skillMetrics["error_count"] = validationResult.Errors.Count;
            skillMetrics["warning_count"] = validationResult.Warnings.Count;
            skillMetrics["valid"] = validationResult.IsValid;

            UnityEngine.Debug.Log($"[ValidateSkill] Applied effects - {validationResult.Errors.Count} errors, {validationResult.Warnings.Count} warnings");
        }
    }
}
