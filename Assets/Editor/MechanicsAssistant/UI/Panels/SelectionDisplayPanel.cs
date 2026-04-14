using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace MechanicsAssistant.UI.Panels
{
    /// <summary>
    /// UI Panel for displaying selected GameObjects and their components.
    /// Shows which objects will receive the generated mechanic and their current composition.
    /// </summary>
    public class SelectionDisplayPanel
    {
        private readonly List<GameObject> _selectedObjects;
        private Dictionary<int, bool> _expandedStates = new();

        public SelectionDisplayPanel(List<GameObject> selectedObjects)
        {
            if (selectedObjects == null)
                throw new ArgumentNullException(nameof(selectedObjects), "Selected objects list cannot be null");

            if (selectedObjects.Count == 0)
                throw new ArgumentException("At least one GameObject must be selected", nameof(selectedObjects));

            _selectedObjects = selectedObjects;
            EnsureExpandedStatesInitialized();
        }

        /// <summary>
        /// Draw the entire selection display panel
        /// </summary>
        public void Draw()
        {
            EditorUIHelper.BeginPanelArea("Selection Display", true);

            DrawSelectionSummary();
            EditorUIHelper.DrawSeparator(1f, MechanicsAssistantStyles.Spacing.Gap, MechanicsAssistantStyles.Spacing.Gap);

            DrawObjectHierarchy();
            EditorUIHelper.DrawSeparator(1f, MechanicsAssistantStyles.Spacing.Gap, MechanicsAssistantStyles.Spacing.Gap);

            DrawInfoMessage();

            EditorUIHelper.EndPanelArea();
        }

        /// <summary>
        /// Draw selection summary with count and status
        /// </summary>
        private void DrawSelectionSummary()
        {
            EditorGUILayout.BeginHorizontal();

            string countText = _selectedObjects.Count == 1 ? "1 GameObject selected" : $"{_selectedObjects.Count} GameObjects selected";
            EditorGUILayout.LabelField("✓ " + countText, MechanicsAssistantStyles.HeaderLabelStyle);

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space();
        }

        /// <summary>
        /// Draw the object hierarchy with collapsible sections
        /// </summary>
        private void DrawObjectHierarchy()
        {
            EditorGUILayout.LabelField("Objects to receive mechanic:", MechanicsAssistantStyles.HeaderLabelStyle);
            EditorUIHelper.DrawSeparator(1f, MechanicsAssistantStyles.Spacing.GapSmall, MechanicsAssistantStyles.Spacing.GapSmall);

            for (int i = 0; i < _selectedObjects.Count; i++)
            {
                var obj = _selectedObjects[i];
                if (obj == null)
                {
                    EditorGUILayout.LabelField("(Deleted GameObject)", EditorStyles.miniLabel);
                    continue;
                }

                DrawObjectEntry(obj, i);
            }
        }

        /// <summary>
        /// Draw a single object entry with components
        /// </summary>
        private void DrawObjectEntry(GameObject obj, int index)
        {
            int instanceId = obj.GetInstanceID();

            // Initialize expanded state if not present
            if (!_expandedStates.ContainsKey(instanceId))
            {
                _expandedStates[instanceId] = false;
            }

            // Component count
            var components = obj.GetComponents<Component>();
            int componentCount = components.Length;

            // Draw collapsible header
            EditorGUILayout.BeginHorizontal();

            // Foldout for expanding/collapsing
            bool isExpanded = EditorGUILayout.Foldout(_expandedStates[instanceId], "", true);
            if (isExpanded != _expandedStates[instanceId])
            {
                _expandedStates[instanceId] = isExpanded;
            }

            // Object name with count badge
            string badgeText = componentCount > 0 ? $"{obj.name} [{componentCount} components]" : $"{obj.name} [No components]";
            EditorGUILayout.LabelField(badgeText, EditorStyles.label);

            EditorGUILayout.EndHorizontal();

            // Draw components if expanded
            if (_expandedStates[instanceId])
            {
                DrawComponentList(obj);
            }
        }

        /// <summary>
        /// Draw the component list for a GameObject
        /// </summary>
        private void DrawComponentList(GameObject obj)
        {
            var components = obj.GetComponents<Component>();

            if (components.Length == 0)
            {
                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(MechanicsAssistantStyles.Spacing.Padding);
                EditorGUILayout.LabelField("(no components)", EditorStyles.miniLabel);
                EditorGUILayout.EndHorizontal();
                return;
            }

            EditorGUILayout.BeginVertical();

            foreach (var component in components)
            {
                if (component == null)
                    continue;

                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(MechanicsAssistantStyles.Spacing.Padding + MechanicsAssistantStyles.Spacing.Padding);

                // Component type badge
                string componentTypeName = component.GetType().Name;
                EditorGUILayout.LabelField($"• {componentTypeName}", EditorStyles.miniLabel);

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndVertical();
        }

        /// <summary>
        /// Draw informational message about the selection
        /// </summary>
        private void DrawInfoMessage()
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(MechanicsAssistantStyles.Spacing.Padding);

            string message = _selectedObjects.Count == 1
                ? "This GameObject will receive the generated mechanic."
                : $"These {_selectedObjects.Count} GameObjects will receive the generated mechanic.";

            EditorGUILayout.LabelField("ℹ  " + message, EditorStyles.wordWrappedLabel);

            EditorGUILayout.EndHorizontal();
        }

        /// <summary>
        /// Ensure expanded states are initialized for all GameObjects
        /// </summary>
        private void EnsureExpandedStatesInitialized()
        {
            foreach (var obj in _selectedObjects)
            {
                if (obj != null && !_expandedStates.ContainsKey(obj.GetInstanceID()))
                {
                    _expandedStates[obj.GetInstanceID()] = false;  // Default to collapsed
                }
            }
        }
    }
}
