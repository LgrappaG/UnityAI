using UnityEditor;
using MechanicsAssistant.Core;

namespace MechanicsAssistant.UI
{
    /// <summary>
    /// Displays cache analytics: hit ratio, saved costs, cached generations.
    /// Shows visual feedback and savings calculation.
    /// </summary>
    public class CacheAnalyticsPanel
    {
        private ResponseCache _cache;

        public CacheAnalyticsPanel(ResponseCache cache = null)
        {
            _cache = cache;
        }

        public void Draw()
        {
            if (_cache == null)
            {
                EditorGUILayout.HelpBox("Cache not initialized", MessageType.Warning);
                return;
            }

            EditorGUILayout.LabelField("Cache Analytics", EditorStyles.boldLabel);

            var hitRatio = _cache.GetHitRatio();
            EditorGUILayout.ProgressBar(hitRatio, $"{(hitRatio * 100):F1}% Hit Ratio");

            var savedCost = _cache.GetEstimatedSavings();
            EditorGUILayout.LabelField($"Estimated Savings: ${savedCost:F2}", EditorStyles.miniLabel);

            var cacheSize = _cache.GetCacheSize();
            EditorGUILayout.LabelField($"Cached Generations: {cacheSize}", EditorStyles.miniLabel);

            EditorGUILayout.Space();

            if (GUILayout.Button("Clear Cache", GUILayout.Height(25)))
            {
                _cache.Clear();
                EditorUtility.DisplayDialog("Cache Cleared", "All cached generations have been cleared.", "OK");
            }
        }
    }
}
