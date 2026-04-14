using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using MechanicsAssistant.Core;

namespace MechanicsAssistant.UI.Panels
{
    /// <summary>
    /// UI Panel for displaying generation results.
    /// Shows success/partial/failed states with detailed per-target attachment information.
    /// </summary>
    public class ResultsDisplayPanel
    {
        private readonly GenerationResult _result;

        public ResultsDisplayPanel(GenerationResult result)
        {
            if (result == null)
                throw new ArgumentNullException(nameof(result), "Generation result cannot be null");

            _result = result;
        }

        /// <summary>
        /// Draw the entire results display panel
        /// </summary>
        public void Draw()
        {
            EditorUIHelper.BeginPanelArea("Results", true);

            DrawStatusHeader();
            EditorUIHelper.DrawSeparator(1f, MechanicsAssistantStyles.Spacing.Gap, MechanicsAssistantStyles.Spacing.Gap);

            DrawMechanicDetails();
            EditorUIHelper.DrawSeparator(1f, MechanicsAssistantStyles.Spacing.Gap, MechanicsAssistantStyles.Spacing.Gap);

            DrawAttachmentResults();
            EditorUIHelper.DrawSeparator(1f, MechanicsAssistantStyles.Spacing.Gap, MechanicsAssistantStyles.Spacing.Gap);

            DrawActionButtons();

            EditorUIHelper.EndPanelArea();
        }

        /// <summary>
        /// Draw the status header with color coding
        /// </summary>
        private void DrawStatusHeader()
        {
            EditorGUILayout.BeginHorizontal();

            Color statusColor = GetStatusColor();
            string statusIcon = GetStatusIcon();
            string statusSummary = GetStatusSummary();

            GUI.color = statusColor;
            EditorGUILayout.LabelField($"{statusIcon} {statusSummary}", MechanicsAssistantStyles.HeaderLabelStyle);
            GUI.color = Color.white;

            EditorGUILayout.EndHorizontal();
        }

        /// <summary>
        /// Draw mechanic details (class name, path, category)
        /// </summary>
        private void DrawMechanicDetails()
        {
            if (string.IsNullOrEmpty(_result.ClassName) && string.IsNullOrEmpty(_result.ScriptPath))
            {
                EditorGUILayout.LabelField("(No mechanic details available)", EditorStyles.miniLabel);
                return;
            }

            EditorGUILayout.LabelField("Mechanic Details:", MechanicsAssistantStyles.HeaderLabelStyle);
            EditorUIHelper.DrawSeparator(1f, MechanicsAssistantStyles.Spacing.GapSmall, MechanicsAssistantStyles.Spacing.GapSmall);

            EditorGUILayout.BeginVertical();

            if (!string.IsNullOrEmpty(_result.ClassName))
            {
                EditorGUILayout.LabelField($"• Class Name: {_result.ClassName}", EditorStyles.miniLabel);
            }

            if (!string.IsNullOrEmpty(_result.ScriptPath))
            {
                EditorGUILayout.LabelField($"• Script Path: {_result.ScriptPath}", EditorStyles.miniLabel);
            }

            if (!string.IsNullOrEmpty(_result.Category))
            {
                EditorGUILayout.LabelField($"• Category: {_result.Category}", EditorStyles.miniLabel);
            }

            EditorGUILayout.EndVertical();
        }

        /// <summary>
        /// Draw attachment results with per-target status
        /// </summary>
        private void DrawAttachmentResults()
        {
            if (_result.AttachResults == null || _result.AttachResults.Count == 0)
            {
                EditorGUILayout.LabelField("(No attachment results)", EditorStyles.miniLabel);
                return;
            }

            int successCount = _result.AttachResults.Count(r => r.Success);
            int totalCount = _result.AttachResults.Count;

            EditorGUILayout.LabelField(
                $"Attachment Results: ({successCount}/{totalCount} successful)",
                MechanicsAssistantStyles.HeaderLabelStyle
            );
            EditorUIHelper.DrawSeparator(1f, MechanicsAssistantStyles.Spacing.GapSmall, MechanicsAssistantStyles.Spacing.GapSmall);

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            foreach (var result in _result.AttachResults)
            {
                DrawAttachmentResultItem(result);
            }

            EditorGUILayout.EndVertical();
        }

        /// <summary>
        /// Draw a single attachment result item
        /// </summary>
        private void DrawAttachmentResultItem(AttachResult result)
        {
            EditorGUILayout.BeginHorizontal();

            // Status icon
            Color itemColor = result.Success
                ? MechanicsAssistantStyles.Colors.SuccessGreen
                : MechanicsAssistantStyles.Colors.ErrorRed;

            GUI.color = itemColor;
            string icon = result.Success ? "✓" : "✗";
            EditorGUILayout.LabelField(icon, GUILayout.Width(MechanicsAssistantStyles.Sizes.IconSize));
            GUI.color = Color.white;

            // Target name and error (if any)
            string targetName = result.Target != null ? result.Target.name : "(null)";
            string display = result.Success
                ? targetName
                : $"{targetName}: {result.ErrorMessage}";

            EditorGUILayout.LabelField(display, EditorStyles.miniLabel);

            EditorGUILayout.EndHorizontal();
        }

        /// <summary>
        /// Draw action buttons (Open, Select, Copy)
        /// </summary>
        private void DrawActionButtons()
        {
            EditorGUILayout.BeginHorizontal();

            // Open Script button
            if (!string.IsNullOrEmpty(_result.ScriptPath))
            {
                if (GUILayout.Button("Open Script", GUILayout.Height(MechanicsAssistantStyles.Sizes.ButtonHeightSmall)))
                {
                    OpenScript();
                }
            }

            // Select Objects button
            if (_result.AttachResults != null && _result.AttachResults.Any(r => r.Success))
            {
                if (GUILayout.Button("Select Objects", GUILayout.Height(MechanicsAssistantStyles.Sizes.ButtonHeightSmall)))
                {
                    SelectAttachedObjects();
                }
            }

            // Copy Path button
            if (!string.IsNullOrEmpty(_result.ScriptPath))
            {
                if (GUILayout.Button("Copy Path", GUILayout.Height(MechanicsAssistantStyles.Sizes.ButtonHeightSmall)))
                {
                    CopyScriptPath();
                }
            }

            EditorGUILayout.EndHorizontal();
        }

        /// <summary>
        /// Get the status color based on result
        /// </summary>
        private Color GetStatusColor()
        {
            return _result.ResultStatus switch
            {
                GenerationResult.Status.Success => MechanicsAssistantStyles.Colors.SuccessGreen,
                GenerationResult.Status.PartialSuccess => MechanicsAssistantStyles.Colors.WarningYellow,
                GenerationResult.Status.Failed => MechanicsAssistantStyles.Colors.ErrorRed,
                _ => Color.white
            };
        }

        /// <summary>
        /// Get the status icon for the result
        /// </summary>
        private string GetStatusIcon()
        {
            return _result.ResultStatus switch
            {
                GenerationResult.Status.Success => "✓",
                GenerationResult.Status.PartialSuccess => "⚠",
                GenerationResult.Status.Failed => "✗",
                _ => "?"
            };
        }

        /// <summary>
        /// Get the status summary text
        /// </summary>
        private string GetStatusSummary()
        {
            return _result.ResultStatus switch
            {
                GenerationResult.Status.Success => "Generation Successful",
                GenerationResult.Status.PartialSuccess =>
                    _result.AttachResults != null
                        ? $"Partial Success ({_result.AttachResults.Count(r => r.Success)}/{_result.AttachResults.Count} attached)"
                        : "Partial Success",
                GenerationResult.Status.Failed =>
                    !string.IsNullOrEmpty(_result.ErrorMessage)
                        ? $"Generation Failed: {_result.ErrorMessage}"
                        : "Generation Failed",
                _ => "Unknown Status"
            };
        }

        /// <summary>
        /// Open the generated script file
        /// </summary>
        private void OpenScript()
        {
            if (string.IsNullOrEmpty(_result.ScriptPath))
            {
                Debug.LogWarning("[ResultsDisplayPanel] No script path available");
                return;
            }

            var scriptAsset = AssetDatabase.LoadAssetAtPath(_result.ScriptPath, typeof(MonoScript));
            if (scriptAsset != null)
            {
                AssetDatabase.OpenAsset(scriptAsset);
                Debug.Log($"[ResultsDisplayPanel] Opened script: {_result.ScriptPath}");
            }
            else
            {
                Debug.LogError($"[ResultsDisplayPanel] Could not find script: {_result.ScriptPath}");
            }
        }

        /// <summary>
        /// Select all GameObjects that received the mechanic
        /// </summary>
        private void SelectAttachedObjects()
        {
            if (_result.AttachResults == null)
                return;

            var successfulTargets = _result.AttachResults
                .Where(r => r.Success && r.Target != null)
                .Select(r => r.Target)
                .ToArray();

            if (successfulTargets.Length > 0)
            {
                Selection.objects = successfulTargets;
                Debug.Log($"[ResultsDisplayPanel] Selected {successfulTargets.Length} GameObjects");
            }
        }

        /// <summary>
        /// Copy script path to clipboard
        /// </summary>
        private void CopyScriptPath()
        {
            if (string.IsNullOrEmpty(_result.ScriptPath))
                return;

            EditorGUIUtility.systemCopyBuffer = _result.ScriptPath;
            Debug.Log($"[ResultsDisplayPanel] Copied to clipboard: {_result.ScriptPath}");
        }
    }
}
