using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;

namespace MechanicsAssistant.Core
{
    /// <summary>
    /// Captures detailed performance metrics for each pipeline stage.
    /// Enables regression detection and performance optimization analysis.
    /// Stages: Context Building, Prompt Enrichment, LLM Call, Response Parsing,
    ///         Code Validation, File I/O, Compilation Wait, Attachment.
    /// </summary>
    public class GenerationMetrics
    {
        public string GenerationId { get; private set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }

        private readonly Dictionary<string, Stopwatch> _activeStopwatches = new();
        private readonly Dictionary<string, TimeSpan> _stageDurations = new();

        // Summary statistics
        private int _llmRetryCount = 0;
        private string _selectedProvider = "";
        private bool _cacheHit = false;

        public GenerationMetrics()
        {
            GenerationId = Guid.NewGuid().ToString("N").Substring(0, 8);
            StartTime = DateTime.UtcNow;
        }

        /// <summary>
        /// Starts a stopwatch for the given stage.
        /// Stages: ContextBuilding, PromptEnrichment, LLMCall, ResponseParsing,
        ///         CodeValidation, FileIO, CompilationWait, Attachment
        /// </summary>
        public void StartStage(string stageName)
        {
            if (_activeStopwatches.ContainsKey(stageName))
            {
                Debug.LogWarning($"[GenerationMetrics] Stage '{stageName}' already in progress. Restarting.");
                _activeStopwatches[stageName].Restart();
            }
            else
            {
                _activeStopwatches[stageName] = Stopwatch.StartNew();
            }
        }

        /// <summary>
        /// Stops the stopwatch for the given stage and records the duration.
        /// </summary>
        public TimeSpan StopStage(string stageName)
        {
            if (!_activeStopwatches.TryGetValue(stageName, out var sw))
            {
                Debug.LogWarning($"[GenerationMetrics] Stage '{stageName}' not in progress.");
                return TimeSpan.Zero;
            }

            sw.Stop();
            var duration = sw.Elapsed;
            _stageDurations[stageName] = duration;
            _activeStopwatches.Remove(stageName);

            Debug.Log($"[GenerationMetrics] {stageName}: {duration.TotalMilliseconds:F2}ms");
            return duration;
        }

        /// <summary>
        /// Records metadata about the generation run.
        /// </summary>
        public void RecordMetadata(string provider, bool isCacheHit, int retryCount = 0)
        {
            _selectedProvider = provider;
            _cacheHit = isCacheHit;
            _llmRetryCount = retryCount;
        }

        /// <summary>
        /// Gets the duration of a specific stage, or null if not found/in progress.
        /// </summary>
        public TimeSpan? GetStageDuration(string stageName)
        {
            return _stageDurations.TryGetValue(stageName, out var duration) ? duration : null;
        }

        /// <summary>
        /// Gets all recorded stage durations.
        /// </summary>
        public Dictionary<string, TimeSpan> GetAllStageDurations()
        {
            return new Dictionary<string, TimeSpan>(_stageDurations);
        }

        /// <summary>
        /// Calculates total generation duration from start to end.
        /// </summary>
        public TimeSpan GetTotalDuration()
        {
            if (EndTime == DateTime.MinValue)
                EndTime = DateTime.UtcNow;

            return EndTime - StartTime;
        }

        /// <summary>
        /// Calculates sum of all recorded stage durations.
        /// Note: May be less than total if there's untracked time between stages.
        /// </summary>
        public TimeSpan GetSumOfStageDurations()
        {
            return _stageDurations.Values.Aggregate(TimeSpan.Zero, (a, b) => a + b);
        }

        /// <summary>
        /// Gets the slowest stage and its duration.
        /// </summary>
        public (string StageNa, TimeSpan Duration)? GetSlowestStage()
        {
            if (_stageDurations.Count == 0)
                return null;

            var slowest = _stageDurations.OrderByDescending(x => x.Value.TotalMilliseconds).First();
            return (slowest.Key, slowest.Value);
        }

        /// <summary>
        /// Gets percentage of total time spent in a stage.
        /// </summary>
        public double GetStagePercentage(string stageName)
        {
            if (!_stageDurations.TryGetValue(stageName, out var duration))
                return 0.0;

            var total = GetTotalDuration();
            return total.TotalMilliseconds > 0
                ? (duration.TotalMilliseconds / total.TotalMilliseconds) * 100.0
                : 0.0;
        }

        /// <summary>
        /// Provides a human-readable summary of all metrics.
        /// </summary>
        public string GenerateReport()
        {
            var report = new System.Text.StringBuilder();
            report.AppendLine($"\n=== Generation Report (ID: {GenerationId}) ===");
            report.AppendLine($"Total Duration: {GetTotalDuration().TotalMilliseconds:F2}ms");
            report.AppendLine($"Provider: {_selectedProvider}");
            report.AppendLine($"Cache Hit: {_cacheHit}");
            report.AppendLine($"LLM Retries: {_llmRetryCount}");
            report.AppendLine();
            report.AppendLine("Stage Breakdown:");

            foreach (var stage in _stageDurations.OrderByDescending(x => x.Value.TotalMilliseconds))
            {
                var percentage = GetStagePercentage(stage.Key);
                report.AppendLine($"  {stage.Key,-20}: {stage.Value.TotalMilliseconds,8:F2}ms ({percentage,5:F1}%)");
            }

            var slowest = GetSlowestStage();
            if (slowest.HasValue)
            {
                report.AppendLine();
                report.AppendLine($"Slowest Stage: {slowest.Value.StageNa} ({slowest.Value.Duration.TotalMilliseconds:F2}ms)");
            }

            report.AppendLine("=".PadRight(50, '='));
            return report.ToString();
        }

        /// <summary>
        /// Returns metrics as dictionary for logging/telemetry.
        /// </summary>
        public Dictionary<string, object> ToDictionary()
        {
            var dict = new Dictionary<string, object>
            {
                { "GenerationId", GenerationId },
                { "TotalMilliseconds", GetTotalDuration().TotalMilliseconds },
                { "Provider", _selectedProvider },
                { "CacheHit", _cacheHit },
                { "RetryCount", _llmRetryCount },
                { "StageCounts", _stageDurations.Count },
            };

            // Add individual stage durations
            foreach (var stage in _stageDurations)
            {
                dict[$"Stage_{stage.Key}_ms"] = stage.Value.TotalMilliseconds;
            }

            return dict;
        }
    }
}
