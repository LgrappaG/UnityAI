using UnityEditor;
using MechanicsAssistant.LLM;
using MechanicsAssistant.Core;

namespace MechanicsAssistant.UI
{
    /// <summary>
    /// CostDashboardTab combines cost tracking and cache analytics displays.
    /// Integrated into Advanced Mode for real-time spending visibility.
    /// </summary>
    public class CostDashboardTab
    {
        private CostTrackerPanel _costPanel;
        private CacheAnalyticsPanel _cachePanel;
        private CostTracker _tracker;
        private ResponseCache _cache;

        public CostDashboardTab(CostTracker tracker, ResponseCache cache)
        {
            _tracker = tracker ?? new CostTracker();
            _cache = cache ?? new ResponseCache();
            _costPanel = new CostTrackerPanel(_tracker);
            _cachePanel = new CacheAnalyticsPanel(_cache);
        }

        public void Draw()
        {
            EditorGUILayout.BeginVertical();

            // Cost Tracker Panel
            EditorGUILayout.LabelField("Cost Tracking", EditorStyles.boldLabel);
            _costPanel.Draw();

            EditorGUILayout.Space();
            EditorGUILayout.Separator();
            EditorGUILayout.Space();

            // Cache Analytics Panel
            EditorGUILayout.LabelField("Cache Analytics", EditorStyles.boldLabel);
            _cachePanel.Draw();

            EditorGUILayout.EndVertical();
        }

        public CostTracker GetTracker() => _tracker;
        public ResponseCache GetCache() => _cache;
    }
}
