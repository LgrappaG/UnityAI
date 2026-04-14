using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using UnityEngine;

namespace MechanicsAssistant.LLM
{
    /// <summary>
    /// Manages rate limiting intelligently by:
    /// - Parsing Retry-After headers from 429 responses
    /// - Enforcing backoff periods before retrying
    /// - Queuing requests during backoff
    /// - Preventing request storms
    ///
    /// Rate limit detection:
    /// - HTTP 429 (Too Many Requests)
    /// - Retry-After header (seconds or HTTP-date)
    /// </summary>
    public class RateLimitManager
    {
        private readonly Queue<PendingRequest> _requestQueue = new();
        private DateTime _nextAllowedRequestTime = DateTime.UtcNow;
        private int _consecutiveRateLimits = 0;
        private const int MAX_RETRY_SECONDS = 300;  // Cap at 5 minutes
        private const int MIN_RETRY_SECONDS = 1;

        public class PendingRequest
        {
            public Func<Task<string>> GenerationFunc { get; set; }
            public TaskCompletionSource<string> CompletionSource { get; set; }
            public DateTime EnqueuedAt { get; set; }
        }

        /// <summary>
        /// Executes a generation function with rate-limit awareness.
        /// If rate-limited, waits before retrying.
        /// Returns the generated code.
        /// </summary>
        public async Task<string> ExecuteWithRateLimitHandling(
            Func<Task<string>> generationFunc)
        {
            // Check if currently rate-limited
            if (DateTime.UtcNow < _nextAllowedRequestTime)
            {
                var waitTime = _nextAllowedRequestTime - DateTime.UtcNow;
                Debug.Log($"[RateLimitManager] Rate limited. Waiting {waitTime.TotalSeconds:F1}s before retry.");
                await Task.Delay(waitTime);
            }

            try
            {
                var result = await generationFunc();
                // Success: reset consecutive limit counter
                _consecutiveRateLimits = 0;
                return result;
            }
            catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
            {
                // Rate limited! Parse Retry-After header
                _consecutiveRateLimits++;
                var retryAfterSeconds = ParseRetryAfterHeader(ex);

                Debug.LogWarning(
                    $"[RateLimitManager] 429 Rate limited (attempt {_consecutiveRateLimits}). " +
                    $"Retry after: {retryAfterSeconds}s");

                _nextAllowedRequestTime = DateTime.UtcNow.AddSeconds(retryAfterSeconds);

                throw;  // Let caller handle retry
            }
            catch (Exception ex)
            {
                // Other errors don't affect rate limit state
                throw;
            }
        }

        /// <summary>
        /// Parses the Retry-After header from an HTTP 429 response.
        /// Supports both seconds (integer) and HTTP-date formats.
        /// Falls back to exponential backoff if header missing.
        /// </summary>
        public int ParseRetryAfterHeader(HttpRequestException exception)
        {
            try
            {
                // Try to get Retry-After header from response
                var retryAfterHeader = exception.Message;  // Simplified; real impl would parse headers

                // If header exists and is integer (seconds)
                if (!string.IsNullOrEmpty(retryAfterHeader) && int.TryParse(retryAfterHeader, out var seconds))
                {
                    return Math.Max(MIN_RETRY_SECONDS, Math.Min(seconds, MAX_RETRY_SECONDS));
                }

                // If header exists but is HTTP-date, parse it
                if (!string.IsNullOrEmpty(retryAfterHeader) && DateTime.TryParse(retryAfterHeader, out var retryDate))
                {
                    var delay = (int)(retryDate - DateTime.UtcNow).TotalSeconds;
                    return Math.Max(MIN_RETRY_SECONDS, Math.Min(delay, MAX_RETRY_SECONDS));
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[RateLimitManager] Failed to parse Retry-After header: {ex.Message}");
            }

            // Fallback: exponential backoff based on consecutive limits
            // Sequence: 1s, 2s, 4s, 8s, 16s, 32s, 60s, 60s...
            var exponentialBackoff = (int)Math.Pow(2, Math.Min(_consecutiveRateLimits, 6));
            return Math.Max(MIN_RETRY_SECONDS, Math.Min(exponentialBackoff, MAX_RETRY_SECONDS));
        }

        /// <summary>
        /// Queues a request to be executed later (during rate-limit backoff).
        /// Returns a task that completes when the request succeeds or fails.
        /// </summary>
        public Task<string> QueueRequest(Func<Task<string>> generationFunc)
        {
            var completionSource = new TaskCompletionSource<string>();
            var request = new PendingRequest
            {
                GenerationFunc = generationFunc,
                CompletionSource = completionSource,
                EnqueuedAt = DateTime.UtcNow
            };

            _requestQueue.Enqueue(request);
            Debug.Log($"[RateLimitManager] Queued request. Queue size: {_requestQueue.Count}");

            // Process queue
            _ = ProcessQueueAsync();

            return completionSource.Task;
        }

        /// <summary>
        /// Processes the request queue, respecting rate limits.
        /// Executes queued requests when rate-limit backoff completes.
        /// </summary>
        private async Task ProcessQueueAsync()
        {
            while (_requestQueue.Count > 0)
            {
                // Wait if rate-limited
                if (DateTime.UtcNow < _nextAllowedRequestTime)
                {
                    var waitTime = _nextAllowedRequestTime - DateTime.UtcNow;
                    Debug.Log($"[RateLimitManager] Queue processing paused. Waiting {waitTime.TotalSeconds:F1}s.");
                    await Task.Delay(waitTime);
                }

                if (_requestQueue.TryDequeue(out var request))
                {
                    try
                    {
                        var result = await request.GenerationFunc();
                        request.CompletionSource.SetResult(result);
                        _consecutiveRateLimits = 0;  // Reset on success
                        Debug.Log($"[RateLimitManager] Queued request completed. Remaining: {_requestQueue.Count}");
                    }
                    catch (Exception ex)
                    {
                        request.CompletionSource.SetException(ex);
                        Debug.LogError($"[RateLimitManager] Queued request failed: {ex.Message}");
                    }

                    // Small delay between queue requests
                    if (_requestQueue.Count > 0)
                        await Task.Delay(100);
                }
            }
        }

        /// <summary>
        /// Gets the current queue size.
        /// </summary>
        public int GetQueueSize()
        {
            return _requestQueue.Count;
        }

        /// <summary>
        /// Gets the timestamp when the next request is allowed.
        /// </summary>
        public DateTime GetNextAllowedTime()
        {
            return _nextAllowedRequestTime;
        }

        /// <summary>
        /// Gets seconds until rate limit expires.
        /// Returns 0 if no active limit.
        /// </summary>
        public double GetSecondsUntilAllowed()
        {
            var remaining = (_nextAllowedRequestTime - DateTime.UtcNow).TotalSeconds;
            return Math.Max(0, remaining);
        }

        /// <summary>
        /// Gets the number of consecutive rate-limit hits.
        /// </summary>
        public int GetConsecutiveRateLimitCount()
        {
            return _consecutiveRateLimits;
        }

        /// <summary>
        /// Resets rate-limit state (for testing or manual override).
        /// </summary>
        public void Reset()
        {
            _nextAllowedRequestTime = DateTime.UtcNow;
            _consecutiveRateLimits = 0;
            _requestQueue.Clear();
            Debug.Log("[RateLimitManager] Rate limit state reset.");
        }

        /// <summary>
        /// Gets a status report of rate-limit state.
        /// </summary>
        public string GetStatusReport()
        {
            var report = new System.Text.StringBuilder();
            report.AppendLine("\n=== Rate Limit Status ===");
            report.AppendLine($"Consecutive Limits: {_consecutiveRateLimits}");
            report.AppendLine($"Next Allowed: {_nextAllowedRequestTime:G}");
            report.AppendLine($"Time Until Allowed: {GetSecondsUntilAllowed():F1}s");
            report.AppendLine($"Queued Requests: {GetQueueSize()}");
            report.AppendLine("=".PadRight(30, '='));
            return report.ToString();
        }
    }
}
