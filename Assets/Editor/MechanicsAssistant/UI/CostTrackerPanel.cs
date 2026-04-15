using UnityEditor;
using MechanicsAssistant.LLM;

namespace MechanicsAssistant.UI
{
    /// <summary>
    /// Displays real-time cost tracking dashboard.
    /// Shows total spending, per-provider breakdown, monthly projection.
    /// </summary>
    public class CostTrackerPanel
    {
        private CostTracker _tracker;

        public CostTrackerPanel(CostTracker tracker = null)
        {
            _tracker = tracker;
        }

        public void Draw()
        {
            if (_tracker == null)
            {
                EditorGUILayout.HelpBox("Cost tracker not initialized", MessageType.Warning);
                return;
            }

            EditorGUILayout.LabelField("Cost Tracker", EditorStyles.boldLabel);

            var totalCostCents = _tracker.GetTotalCostCents();
            EditorGUILayout.LabelField($"Session Total: ${totalCostCents / 100f:F2}", EditorStyles.boldLabel);

            var estimatedMonthly = _tracker.GetEstimatedMonthlyCost();
            EditorGUILayout.LabelField($"Estimated Monthly: ${estimatedMonthly / 100f:F2}", EditorStyles.miniLabel);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Per-Provider Breakdown:", EditorStyles.boldLabel);

            var providers = _tracker.GetProviders();
            foreach (var provider in providers)
            {
                var cost = _tracker.GetCostByProvider(provider);
                var calls = _tracker.GetCallCount(provider);
                EditorGUILayout.LabelField($"  {provider}: ${cost / 100f:F2} ({calls} calls)", EditorStyles.miniLabel);
            }

            EditorGUILayout.Space();

            EditorGUILayout.LabelField($"Cache Hit Ratio: {(_tracker.GetCacheHitRatio() * 100):F1}%", EditorStyles.miniLabel);

            EditorGUILayout.Space();

            if (GUILayout.Button("Reset Tracker", GUILayout.Height(25)))
            {
                _tracker.Reset();
                EditorUtility.DisplayDialog("Tracker Reset", "Cost tracker has been reset for new billing period.", "OK");
            }
        }
    }
}
