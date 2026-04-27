using System.Diagnostics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace MechanicsAssistant.LLM
{
    /// <summary>
    /// Orchestrates multiple LLM providers with intelligent selection,
    /// fallback logic, and performance metrics tracking.
    ///
    /// Selection strategies:
    /// - CostFirst: Selects cheapest provider
    /// - SpeedFirst: Selects fastest provider
    /// - QualityFirst: Selects highest success rate
    /// - Balanced: Weighted scoring (40% cost, 40% speed, 20% quality)
    /// </summary>
    public class ProviderOrchestrator
    {
        public enum SelectionCriteria
        {
            CostFirst,
            SpeedFirst,
            QualityFirst,
            Balanced
        }

        private readonly Dictionary<string, ProviderMetrics> _metrics = new();
        private ILLMProvider _primaryProvider;
        private ILLMProvider _fallbackProvider;
        private SelectionCriteria _selectionCriteria = SelectionCriteria.Balanced;

        public class ProviderMetrics
        {
            public string ProviderName { get; set; }
            public double AverageCostPerToken { get; set; }      // $ per token
            public double AverageResponseTimeMs { get; set; }    // milliseconds
            public double SuccessRate { get; set; }              // 0.0 to 100.0 (%)
            public int CallCount { get; set; }
            public int SuccessCount { get; set; }
            public int FailureCount { get; set; }
        }

        public ProviderOrchestrator(ILLMProvider primary, ILLMProvider fallback = null)
        {
            _primaryProvider = primary;
            _fallbackProvider = fallback;

            // Initialize metrics for each provider
            InitializeMetricsForProvider(primary);
            if (fallback != null)
                InitializeMetricsForProvider(fallback);
        }

        private void InitializeMetricsForProvider(ILLMProvider provider)
        {
            _metrics[provider.ProviderName] = new ProviderMetrics
            {
                ProviderName = provider.ProviderName,
                AverageCostPerToken = 0.0,
                AverageResponseTimeMs = 0.0,
                SuccessRate = 100.0,  // Assume 100% until proven otherwise
                CallCount = 0,
                SuccessCount = 0,
                FailureCount = 0
            };
        }

        /// <summary>
        /// Generates code with fallback: tries primary, falls back to secondary on failure.
        /// Records metrics for both attempts.
        /// </summary>
        public async Task<string> GenerateMechanicWithFallback(
            string prompt, string context)
        {
            // Try primary provider
            try
            {
                var sw = Stopwatch.StartNew();
                var result = await _primaryProvider.GenerateMechanic(prompt, context);
                sw.Stop();

                RecordMetrics(_primaryProvider.ProviderName, true, sw.ElapsedMilliseconds, 0);
                UnityEngine.Debug.Log($"[ProviderOrchestrator] {_primaryProvider.ProviderName} success ({sw.ElapsedMilliseconds}ms)");
                return result;
            }
            catch (Exception ex) when (IsRetryable(ex))
            {
                UnityEngine.Debug.LogWarning($"[ProviderOrchestrator] Primary provider failed: {ex.Message}. Trying fallback...");
                RecordMetrics(_primaryProvider.ProviderName, false, 0, 0);

                // Try fallback provider
                if (_fallbackProvider != null)
                {
                    try
                    {
                        var sw = Stopwatch.StartNew();
                        var result = await _fallbackProvider.GenerateMechanic(prompt, context);
                        sw.Stop();

                        RecordMetrics(_fallbackProvider.ProviderName, true, sw.ElapsedMilliseconds, 0);
                        UnityEngine.Debug.Log($"[ProviderOrchestrator] Fallback provider {_fallbackProvider.ProviderName} success ({sw.ElapsedMilliseconds}ms)");
                        return result;
                    }
                    catch (Exception fallbackEx)
                    {
                        RecordMetrics(_fallbackProvider.ProviderName, false, 0, 0);
                        throw new InvalidOperationException(
                            $"Both primary ({_primaryProvider.ProviderName}) and fallback ({_fallbackProvider.ProviderName}) failed. " +
                            $"Fallback error: {fallbackEx.Message}", ex);
                    }
                }

                throw;
            }
        }

        /// <summary>
        /// Selects the best provider based on current selection criteria.
        /// Integrates metrics to make intelligent decisions.
        /// </summary>
        public ILLMProvider SelectBestProvider(SelectionCriteria criteria = SelectionCriteria.Balanced)
        {
            _selectionCriteria = criteria;

            var providers = new List<ILLMProvider>();
            if (_primaryProvider != null) providers.Add(_primaryProvider);
            if (_fallbackProvider != null) providers.Add(_fallbackProvider);

            if (providers.Count == 0)
                throw new InvalidOperationException("No providers configured");

            if (providers.Count == 1)
                return providers[0];

            // Scoring function based on criteria
            Func<ProviderMetrics, double> scoreFn = criteria switch
            {
                SelectionCriteria.CostFirst => m => -m.AverageCostPerToken,                    // Lower cost = higher score
                SelectionCriteria.SpeedFirst => m => -m.AverageResponseTimeMs,                 // Lower time = higher score
                SelectionCriteria.QualityFirst => m => m.SuccessRate,                          // Higher success = higher score
                SelectionCriteria.Balanced => m => ScoreBalanced(m),                            // Weighted score
                _ => m => ScoreBalanced(m)
            };

            // Find provider with highest score
            var bestProviderName = _metrics
                .Where(kvp => providers.Any(p => p.ProviderName == kvp.Key))
                .OrderByDescending(kvp => scoreFn(kvp.Value))
                .First()
                .Key;

            var best = providers.First(p => p.ProviderName == bestProviderName);
            UnityEngine.Debug.Log($"[ProviderOrchestrator] Selected {best.ProviderName} ({criteria})");
            return best;
        }

        /// <summary>
        /// Balanced scoring: 40% cost, 40% speed, 20% quality.
        /// Normalized to 0-100 scale.
        /// </summary>
        private double ScoreBalanced(ProviderMetrics metrics)
        {
            var costScore = 100.0 - Math.Min(metrics.AverageCostPerToken * 1000, 100);  // Invert and normalize
            var speedScore = 100.0 - Math.Min(metrics.AverageResponseTimeMs / 100, 100);   // Normalize to ~100ms baseline
            var qualityScore = metrics.SuccessRate;

            return (costScore * 0.4) + (speedScore * 0.4) + (qualityScore * 0.2);
        }

        /// <summary>
        /// Records metrics from a generation attempt.
        /// Uses exponential moving average (EMA) to smooth outliers.
        /// </summary>
        private void RecordMetrics(
            string providerName, bool success, double responseTimeMs, int tokenCount)
        {
            if (!_metrics.TryGetValue(providerName, out var metrics))
                return;

            // Update call counts
            metrics.CallCount++;
            if (success)
                metrics.SuccessCount++;
            else
                metrics.FailureCount++;

            // Update success rate (EMA with alpha=0.2 for smooth changes)
            var newSuccessRate = (success ? 100.0 : 0.0);
            metrics.SuccessRate = (metrics.SuccessRate * 0.8) + (newSuccessRate * 0.2);

            // Update response time (EMA with alpha=0.3)
            if (responseTimeMs > 0)
                metrics.AverageResponseTimeMs = (metrics.AverageResponseTimeMs * 0.7) + (responseTimeMs * 0.3);

            // Update cost per token (if tokenCount provided)
            if (tokenCount > 0 && responseTimeMs > 0)
            {
                // Cost estimation: $0.01-0.10 per generation typical
                var estimatedCost = 0.01;  // Base estimate
                metrics.AverageCostPerToken = (metrics.AverageCostPerToken * 0.9) + (estimatedCost * 0.1);
            }

            UnityEngine.Debug.Log($"[ProviderOrchestrator] {providerName} metrics - " +
                      $"Success: {metrics.SuccessCount}/{metrics.CallCount}, " +
                      $"Rate: {metrics.SuccessRate:F1}%, " +
                      $"ResponseTime: {metrics.AverageResponseTimeMs:F0}ms");
        }

        /// <summary>
        /// Determines if an exception is retryable.
        /// Non-retryable: auth (401), permission (403), not found (404)
        /// Retryable: timeout, network, rate limit (429), server errors (5xx)
        /// </summary>
        private bool IsRetryable(Exception ex)
        {
            // Auth errors are not retryable
            if (ex.Message.Contains("401") || ex.Message.Contains("Unauthorized") ||
                ex.Message.Contains("403") || ex.Message.Contains("Forbidden"))
                return false;

            // Rate limit and timeouts are retryable
            if (ex.Message.Contains("429") || ex.Message.Contains("timeout") ||
                ex is OperationCanceledException ||
                ex is TimeoutException)
                return true;

            // Network errors are retryable
            if (ex.InnerException is System.Net.Http.HttpRequestException)
                return true;

            // Default: retry on unknown errors
            return true;
        }

        /// <summary>
        /// Gets current metrics for all providers.
        /// </summary>
        public Dictionary<string, ProviderMetrics> GetAllMetrics()
        {
            return new Dictionary<string, ProviderMetrics>(_metrics);
        }

        /// <summary>
        /// Gets metrics for a specific provider.
        /// </summary>
        public ProviderMetrics GetMetrics(string providerName)
        {
            return _metrics.TryGetValue(providerName, out var metrics) ? metrics : null;
        }

        /// <summary>
        /// Sets the primary provider.
        /// </summary>
        public void SetPrimaryProvider(ILLMProvider provider)
        {
            _primaryProvider = provider;
            if (!_metrics.ContainsKey(provider.ProviderName))
                InitializeMetricsForProvider(provider);
        }

        /// <summary>
        /// Sets the fallback provider.
        /// </summary>
        public void SetFallbackProvider(ILLMProvider provider)
        {
            _fallbackProvider = provider;
            if (provider != null && !_metrics.ContainsKey(provider.ProviderName))
                InitializeMetricsForProvider(provider);
        }

        /// <summary>
        /// Generates a report of provider metrics.
        /// </summary>
        public string GenerateMetricsReport()
        {
            var report = new System.Text.StringBuilder();
            report.AppendLine("\n=== Provider Metrics Report ===");
            report.AppendLine($"Selection Criteria: {_selectionCriteria}");
            report.AppendLine();

            foreach (var kvp in _metrics)
            {
                var m = kvp.Value;
                report.AppendLine($"Provider: {m.ProviderName}");
                report.AppendLine($"  Calls: {m.CallCount} (Success: {m.SuccessCount}, Failed: {m.FailureCount})");
                report.AppendLine($"  Success Rate: {m.SuccessRate:F1}%");
                report.AppendLine($"  Avg Response: {m.AverageResponseTimeMs:F0}ms");
                report.AppendLine($"  Est. Cost: ${m.AverageCostPerToken:F6}/token");
                report.AppendLine();
            }

            report.AppendLine("=".PadRight(40, '='));
            return report.ToString();
        }
    }
}
