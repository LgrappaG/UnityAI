using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using MechanicsAssistant.Core;

namespace MechanicsAssistant.UI.Panels
{
    /// <summary>
    /// UI Panel for displaying real-time generation progress.
    /// Shows current step, progress bar, and log message history during the 12-step pipeline.
    /// </summary>
    public class ProgressTrackingPanel
    {
        private readonly Task<GenerationResult> _generationTask;
        private int _currentStep = 1;
        private GenerationResult _cachedResult;
        private bool _isComplete = false;
        private Queue<(string message, Color color)> _logMessages = new();

        private const int MAX_LOG_LINES = 10;
        private const int STEPS_TOTAL = 12;

        public ProgressTrackingPanel(Task<GenerationResult> generationTask, int startingStep = 1)
        {
            if (generationTask == null)
                throw new ArgumentNullException(nameof(generationTask), "Generation task cannot be null");

            _generationTask = generationTask;
            _currentStep = Mathf.Clamp(startingStep, 1, STEPS_TOTAL);
            _logMessages = new Queue<(string, Color)>(MAX_LOG_LINES);
        }

        /// <summary>
        /// Draw the entire progress tracking panel
        /// </summary>
        public void Draw()
        {
            CacheResultIfComplete();

            EditorUIHelper.BeginPanelArea("Progress Tracking", true);

            DrawCurrentStepDisplay();
            EditorUIHelper.DrawSeparator(1f, MechanicsAssistantStyles.Spacing.Gap, MechanicsAssistantStyles.Spacing.Gap);

            DrawProgressBar();
            EditorUIHelper.DrawSeparator(1f, MechanicsAssistantStyles.Spacing.Gap, MechanicsAssistantStyles.Spacing.Gap);

            DrawLogMessageHistory();
            EditorUIHelper.DrawSeparator(1f, MechanicsAssistantStyles.Spacing.Gap, MechanicsAssistantStyles.Spacing.Gap);

            DrawInfoMessage();

            if (!_isComplete)
            {
                EditorUIHelper.DrawSeparator(1f, MechanicsAssistantStyles.Spacing.Gap, MechanicsAssistantStyles.Spacing.Gap);
                DrawCancelButton();
            }

            EditorUIHelper.EndPanelArea();
        }

        /// <summary>
        /// Draw current step display
        /// </summary>
        private void DrawCurrentStepDisplay()
        {
            string stepText = _isComplete
                ? "Generation complete!"
                : $"Step {_currentStep} of {STEPS_TOTAL}...";

            EditorGUILayout.LabelField(stepText, MechanicsAssistantStyles.HeaderLabelStyle);
        }

        /// <summary>
        /// Draw progress bar using helper method
        /// </summary>
        private void DrawProgressBar()
        {
            float progress = (float)_currentStep / STEPS_TOTAL;
            if (_isComplete)
                progress = 1.0f;

            EditorUIHelper.DrawProgressBar(progress);
        }

        /// <summary>
        /// Draw log message history with FIFO scrolling
        /// </summary>
        private void DrawLogMessageHistory()
        {
            EditorGUILayout.LabelField("Recent messages:", EditorStyles.miniLabel);
            EditorUIHelper.DrawSeparator(1f, MechanicsAssistantStyles.Spacing.GapSmall, MechanicsAssistantStyles.Spacing.GapSmall);

            if (_logMessages.Count == 0)
            {
                EditorGUILayout.LabelField("(Waiting for pipeline updates...)", EditorStyles.miniLabel);
                return;
            }

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            foreach (var (message, color) in _logMessages)
            {
                DrawLogLine(message, color);
            }

            EditorGUILayout.EndVertical();
        }

        /// <summary>
        /// Draw a single log message line
        /// </summary>
        private void DrawLogLine(string message, Color color)
        {
            EditorGUILayout.BeginHorizontal();

            // Apply message color
            Color originalColor = GUI.color;
            GUI.color = color;

            EditorGUILayout.LabelField(message, EditorStyles.miniLabel);

            GUI.color = originalColor;

            EditorGUILayout.EndHorizontal();
        }

        /// <summary>
        /// Draw information message about not closing editor
        /// </summary>
        private void DrawInfoMessage()
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(MechanicsAssistantStyles.Spacing.Padding);

            string infoText = _isComplete
                ? "✓ Generation finished. Check the Results panel above."
                : "⚠ Do not close the editor during generation.";

            EditorGUILayout.LabelField(infoText, EditorStyles.wordWrappedLabel);

            EditorGUILayout.EndHorizontal();
        }

        /// <summary>
        /// Draw cancel button
        /// </summary>
        private void DrawCancelButton()
        {
            EditorGUILayout.BeginHorizontal();

            GUI.enabled = !_isComplete;
            if (GUILayout.Button("Cancel Generation", GUILayout.Height(MechanicsAssistantStyles.Sizes.ButtonHeightSmall)))
            {
                // Cancel functionality would be implemented with CancellationToken in Phase 4
                Debug.LogWarning("[ProgressTrackingPanel] Cancel requested (not yet implemented)");
            }
            GUI.enabled = true;

            EditorGUILayout.EndHorizontal();
        }

        /// <summary>
        /// Set the current step (1-12)
        /// </summary>
        public void SetCurrentStep(int step)
        {
            _currentStep = Mathf.Clamp(step, 1, STEPS_TOTAL);
        }

        /// <summary>
        /// Add a log message to the display buffer
        /// </summary>
        public void AddLogMessage(string message, Color color)
        {
            if (string.IsNullOrEmpty(message))
                return;

            _logMessages.Enqueue((message, color));

            // FIFO: remove oldest if buffer full
            while (_logMessages.Count > MAX_LOG_LINES)
            {
                _logMessages.Dequeue();
            }
        }

        /// <summary>
        /// Check if generation is complete
        /// </summary>
        public bool IsGenerationComplete()
        {
            return _isComplete;
        }

        /// <summary>
        /// Get the generation result (only valid after IsGenerationComplete returns true)
        /// </summary>
        public GenerationResult GetResult()
        {
            return _cachedResult;
        }

        /// <summary>
        /// Cache the result if the task has completed
        /// </summary>
        private void CacheResultIfComplete()
        {
            if (_isComplete)
                return;

            if (_generationTask.IsCompleted)
            {
                _isComplete = true;

                try
                {
                    _cachedResult = _generationTask.Result;
                    AddLogMessage($"✓ Generation complete: {_cachedResult.ResultStatus}",
                        GetStatusColor(_cachedResult.ResultStatus));
                }
                catch (Exception ex)
                {
                    AddLogMessage($"✗ Generation error: {ex.Message}",
                        MechanicsAssistantStyles.Colors.ErrorRed);
                }
            }
        }

        /// <summary>
        /// Get color for a given generation status
        /// </summary>
        private Color GetStatusColor(GenerationResult.Status status)
        {
            return status switch
            {
                GenerationResult.Status.Success => MechanicsAssistantStyles.Colors.SuccessGreen,
                GenerationResult.Status.PartialSuccess => MechanicsAssistantStyles.Colors.WarningYellow,
                GenerationResult.Status.Failed => MechanicsAssistantStyles.Colors.ErrorRed,
                _ => Color.white
            };
        }
    }
}
