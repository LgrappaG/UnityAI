using UnityEditor;
using MechanicsAssistant.LLM;

namespace MechanicsAssistant.UI
{
    /// <summary>
    /// ProviderSelectionTab allows users to choose provider selection strategy.
    /// Supports cost-first, speed-first, quality-first, and balanced modes.
    /// </summary>
    public class ProviderSelectionTab
    {
        private ProviderCostComparator _comparator;
        private string _selectionMode = "balanced";
        private int _modeIndex = 3;
        private string[] _modes = new[] { "Cost First", "Speed First", "Quality First", "Balanced" };

        public ProviderSelectionTab(ProviderCostComparator comparator)
        {
            _comparator = comparator ?? new ProviderCostComparator();
        }

        public void Draw()
        {
            EditorGUILayout.LabelField("Provider Selection Strategy", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            _modeIndex = GUILayout.Toolbar(_modeIndex, _modes);
            _selectionMode = _modes[_modeIndex].Replace(" ", "").ToLower();

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox($"Current Strategy: {_modes[_modeIndex]}\nAutomatically select best provider for each generation.", MessageType.Info);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Available Providers:", EditorStyles.boldLabel);

            var providers = _comparator.GetProviders();
            foreach (var provider in providers)
            {
                EditorGUILayout.LabelField($"  • {provider.ProviderName}", EditorStyles.miniLabel);
            }

            if (providers.Count == 0)
            {
                EditorGUILayout.HelpBox("No providers configured. Add providers in API settings.", MessageType.Warning);
            }
        }

        public string GetSelectionMode() => _selectionMode;
        public void SetSelectionMode(string mode) => _selectionMode = mode;
    }
}
