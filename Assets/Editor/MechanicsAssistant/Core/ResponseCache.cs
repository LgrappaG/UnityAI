using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace MechanicsAssistant.Core
{
    /// <summary>
    /// Caches LLM-generated code by prompt hash to avoid duplicate API calls.
    /// Uses SHA256 for consistent hashing and TTL-based expiration.
    /// Estimated savings: 30-50% of API calls for repetitive prompts.
    /// </summary>
    public class ResponseCache
    {
        private readonly Dictionary<string, CacheEntry> _cache = new();
        private readonly int _ttlSeconds;

        // Statistics for monitoring
        private int _hitCount = 0;
        private int _missCount = 0;

        public class CacheEntry
        {
            public string Code { get; set; }
            public string ClassName { get; set; }
            public DateTime CreatedAt { get; set; }
            public string PromptHash { get; set; }

            public bool IsExpired(int ttlSeconds) =>
                (DateTime.UtcNow - CreatedAt).TotalSeconds > ttlSeconds;
        }

        /// <summary>
        /// Creates a new response cache with configurable TTL.
        /// </summary>
        /// <param name="ttlHours">Time-to-live in hours (default: 8 hours)</param>
        public ResponseCache(int ttlHours = 8)
        {
            _ttlSeconds = ttlHours * 3600;
            Debug.Log($"[ResponseCache] Initialized with TTL: {ttlHours} hours ({_ttlSeconds}s)");
        }

        /// <summary>
        /// Tries to retrieve cached code for the given enriched prompt.
        /// Returns true on cache hit; false on miss (expired, not found, or cleared).
        /// </summary>
        public bool TryGetCached(string enrichedPrompt, out string code, out string className)
        {
            code = null;
            className = null;

            if (string.IsNullOrEmpty(enrichedPrompt))
                return false;

            var hash = HashPrompt(enrichedPrompt);

            if (_cache.TryGetValue(hash, out var entry))
            {
                if (entry.IsExpired(_ttlSeconds))
                {
                    // Entry expired, remove it
                    _cache.Remove(hash);
                    _missCount++;
                    Debug.Log($"[ResponseCache] Cache entry expired after {(DateTime.UtcNow - entry.CreatedAt).TotalSeconds:F1}s");
                    return false;
                }

                // Cache hit
                code = entry.Code;
                className = entry.ClassName;
                _hitCount++;

                var ageSeconds = (DateTime.UtcNow - entry.CreatedAt).TotalSeconds;
                Debug.Log($"[ResponseCache] Hit! Code returned from cache (age: {ageSeconds:F1}s, hit ratio: {GetHitRatio():P})");
                return true;
            }

            _missCount++;
            return false;
        }

        /// <summary>
        /// Caches the generated code response for future reuse.
        /// Extracted class name is stored alongside for quick identification.
        /// </summary>
        public void CacheResponse(string enrichedPrompt, string code, string className)
        {
            if (string.IsNullOrEmpty(enrichedPrompt) || string.IsNullOrEmpty(code))
                return;

            var hash = HashPrompt(enrichedPrompt);

            _cache[hash] = new CacheEntry
            {
                Code = code,
                ClassName = className,
                CreatedAt = DateTime.UtcNow,
                PromptHash = hash
            };

            Debug.Log($"[ResponseCache] Cached response for: {className ?? "UnknownClass"} " +
                      $"(cache size: {_cache.Count} entries, {GetApproximateMemoryMB():F1}MB)");
        }

        /// <summary>
        /// Clears all cached entries.
        /// </summary>
        public void Clear()
        {
            var count = _cache.Count;
            _cache.Clear();
            _hitCount = 0;
            _missCount = 0;
            Debug.Log($"[ResponseCache] Cleared {count} entries");
        }

        /// <summary>
        /// Removes expired entries and returns count removed.
        /// Useful for periodic cleanup.
        /// </summary>
        public int CleanupExpired()
        {
            var expiredKeys = _cache
                .Where(kvp => kvp.Value.IsExpired(_ttlSeconds))
                .Select(kvp => kvp.Key)
                .ToList();

            foreach (var key in expiredKeys)
                _cache.Remove(key);

            if (expiredKeys.Count > 0)
                Debug.Log($"[ResponseCache] Cleanup: Removed {expiredKeys.Count} expired entries");

            return expiredKeys.Count;
        }

        /// <summary>
        /// Gets current cache hit ratio (0.0 to 1.0).
        /// </summary>
        public double GetHitRatio()
        {
            var total = _hitCount + _missCount;
            return total == 0 ? 0.0 : (double)_hitCount / total;
        }

        /// <summary>
        /// Gets approximate memory usage in MB.
        /// Rough estimate: ~1KB per cache entry average.
        /// </summary>
        public double GetApproximateMemoryMB()
        {
            return _cache.Count * 1.0 / 1024.0;  // ~1KB per entry
        }

        /// <summary>
        /// Returns cache statistics for logging/telemetry.
        /// </summary>
        public Dictionary<string, object> GetStatistics()
        {
            return new Dictionary<string, object>
            {
                { "EntryCount", _cache.Count },
                { "Hits", _hitCount },
                { "Misses", _missCount },
                { "HitRatio", GetHitRatio() },
                { "ApproximateMemoryMB", GetApproximateMemoryMB() },
                { "TTLSeconds", _ttlSeconds }
            };
        }

        /// <summary>
        /// Generates consistent SHA256 hash of the enriched prompt.
        /// Used as dictionary key for caching.
        /// </summary>
        private static string HashPrompt(string prompt)
        {
            using (var sha256 = SHA256.Create())
            {
                var hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(prompt));
                return Convert.ToBase64String(hash);
            }
        }
    }
}
