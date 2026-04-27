using System.Diagnostics;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using MechanicsAssistant.Core;
using MechanicsAssistant.LLM;
using MechanicsAssistant.GOAP;

namespace MechanicsAssistant.Skills
{
    /// <summary>
    /// Generates C# code using LLM providers with caching and rate limiting.
    /// Uses ResponseCache from Phase 6. (Phase 7A: Mock LLM calls with placeholder code)
    /// Critical skill (IsOptional = false).
    /// </summary>
    public class GenerateSkill : ISkill
    {
        private static ResponseCache _cache = new(8);  // 8 hour TTL

        public string SkillName => "Generate";
        public string Description => "Generates C# mechanic code from user prompt using LLM providers";
        public bool IsOptional => false;
        public int EstimatedCostCents => 50;

        public bool CanExecute(SkillContext context)
        {
            return !string.IsNullOrEmpty(context.UserPrompt);
        }

        public async Task<SkillResult> ExecuteAsync(SkillContext context)
        {
            var result = new SkillResult { Success = false };
            var sw = Stopwatch.StartNew();

            try
            {
                // Enrich prompt with constraints
                var enrichedPrompt = EnrichPrompt(context.UserPrompt, context.Constraints);

                // Try to get from cache
                if (_cache.TryGetCached(enrichedPrompt, out var cachedCode, out var cachedClassName))
                {
                    result.Success = true;
                    result.Output = cachedCode;
                    result.Metrics["provider"] = "cache";
                    result.Metrics["cached"] = true;
                    result.Metrics["cost_cents"] = 0;
                    result.Metrics["time_ms"] = sw.ElapsedMilliseconds;
                    result.Metrics["enriched_prompt"] = enrichedPrompt;
                    UnityEngine.Debug.Log($"[GenerateSkill] Cache hit for {cachedClassName}");
                    return result;
                }

                // Phase 7A: Generate mock placeholder code
                // In Phase 7B, this will call actual LLM providers via ProviderOrchestrator
                var generatedCode = GenerateMockCode(context.UserPrompt);

                // Cache the response
                _cache.CacheResponse(enrichedPrompt, generatedCode, ExtractClassName(generatedCode));

                result.Success = true;
                result.Output = generatedCode;
                result.Metrics["provider"] = "mock";
                result.Metrics["cached"] = false;
                result.Metrics["cost_cents"] = EstimatedCostCents;
                result.Metrics["time_ms"] = sw.ElapsedMilliseconds;
                result.Metrics["enriched_prompt"] = enrichedPrompt;

                UnityEngine.Debug.Log($"[GenerateSkill] Generated code in {sw.ElapsedMilliseconds}ms (cost: ${EstimatedCostCents / 100.0})");
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = $"Generation failed: {ex.Message}";
                result.Metrics["time_ms"] = sw.ElapsedMilliseconds;
                UnityEngine.Debug.LogError($"[GenerateSkill] {result.ErrorMessage}");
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

            // Get the enriched prompt and retrieve from cache to apply effects
            var enrichedPrompt = EnrichPrompt(context.UserPrompt, context.Constraints);
            if (_cache.TryGetCached(enrichedPrompt, out var code, out _))
            {
                context.GeneratedCode = code;
                skillMetrics["code_applied"] = true;
            }

            // Track accumulated cost
            var costCents = EstimatedCostCents;
            skillMetrics["provider"] = "mock";
            skillMetrics["cost_cents"] = costCents;
            skillMetrics["cached"] = false;

            context.AccumulatedCostCents += costCents;
        }

        private string EnrichPrompt(string userPrompt, UserConstraints constraints)
        {
            var enriched = userPrompt;

            if (constraints?.PreferredProvider != null)
                enriched += $"\n[Preferred Provider: {constraints.PreferredProvider}]";

            enriched += "\n[Output must be valid C# MonoBehaviour code]";

            return enriched;
        }

        /// <summary>
        /// Generates mock C# code for Phase 7A testing.
        /// Returns a valid MonoBehaviour with placeholder implementation.
        /// </summary>
        private string GenerateMockCode(string userPrompt)
        {
            var className = GenerateClassName(userPrompt);
            return $@"using UnityEngine;

public class {className} : MonoBehaviour
{{
    void Start()
    {{
        // Generated from prompt: {userPrompt?.Substring(0, Math.Min(50, userPrompt.Length)) ?? "N/A"}
        UnityEngine.Debug.Log(""{className} initialized"");
    }}

    void Update()
    {{
        // Placeholder update logic
    }}
}}";
        }

        private string GenerateClassName(string prompt)
        {
            // Generate a valid class name from prompt
            var sanitized = System.Text.RegularExpressions.Regex.Replace(prompt, @"[^a-zA-Z0-9]", "");
            var className = "Generated" + (sanitized.Length > 0 ? sanitized.Substring(0, Math.Min(20, sanitized.Length)) : "Script");

            // Ensure starts with letter or underscore
            if (char.IsDigit(className[className.Length - 1]))
                className = className.Substring(0, className.Length - 1) + "Behaviour";

            return className;
        }

        private string ExtractClassName(string code)
        {
            var match = System.Text.RegularExpressions.Regex.Match(code, @"public\s+class\s+(\w+)");
            return match.Success ? match.Groups[1].Value : "UnknownClass";
        }
    }
}
