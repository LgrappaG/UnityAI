using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using MechanicsAssistant.Core;
using MechanicsAssistant.Security;

namespace MechanicsAssistant.UI
{
    /// <summary>
    /// Main EditorWindow orchestrator for the MechanicsAssistant plugin.
    /// Coordinates 5 UI panels through a state machine:
    /// Setup (API validation) → Input (selection + prompt) → Running (generation) → Results (success/failure)
    /// Enables complete end-to-end mechanic generation workflow.
    /// </summary>
    public class MechanicsAssistantWindow : EditorWindow
    {
        // ===== Window Lifecycle =====

        [MenuItem("Tools/MechanicsAssistant")]
        public static void ShowWindow()
        {
            var window = GetWindow<MechanicsAssistantWindow>("MechanicsAssistant");
            window.minSize = new Vector2(650, 500);
        }

        private void OnEnable()
        {
            InitializePanels();
        }

        private void OnDisable()
        {
            // Cleanup async callbacks
            if (_isGenerationRunning)
            {
                EditorApplication.update -= UpdateAsync;
                _isGenerationRunning = false;
            }
        }

        // ===== State Management =====

        private enum WindowState { Setup, Input, Running, Results }
        private WindowState _state = WindowState.Setup;

        // ===== Panel Instances =====

        private ApiKeyManagerPanel _setupPanel;
        private SelectionDisplayPanel _selectionPanel;
        private PromptInputPanel _promptPanel;
        private ProgressTrackingPanel _progressPanel;
        private ResultsDisplayPanel _resultsPanel;

        // ===== Input Caching =====

        private List<GameObject> _selectedObjects = new();
        private string _userPrompt = "";

        // ===== Async Management =====

        private Task<GenerationResult> _currentGenerationTask;
        private bool _isGenerationRunning = false;

        // ===== Pipeline =====

        private MechanicGenerationPipeline _pipeline;

        // ===== Main UI Rendering =====

        private void OnGUI()
        {
            EditorGUILayout.BeginVertical(GUILayout.ExpandHeight(true));

            // Draw state-specific content
            switch (_state)
            {
                case WindowState.Setup:
                    DrawSetupState();
                    break;
                case WindowState.Input:
                    DrawInputState();
                    break;
                case WindowState.Running:
                    DrawRunningState();
                    break;
                case WindowState.Results:
                    DrawResultsState();
                    break;
            }

            EditorGUILayout.EndVertical();
        }

        // ===== State-Specific Drawing =====

        /// <summary>
        /// Draw API setup state - configure credentials and test connection
        /// </summary>
        private void DrawSetupState()
        {
            EditorGUILayout.LabelField("Step 1: Configure API", MechanicsAssistantStyles.HeaderLabelStyle);
            EditorGUILayout.Space(MechanicsAssistantStyles.Spacing.Gap);

            EditorGUILayout.HelpBox(
                "Configure your LLM provider credentials. Test the connection before proceeding.",
                MessageType.Info
            );

            EditorGUILayout.Space(MechanicsAssistantStyles.Spacing.Gap);
            _setupPanel.Draw();

            EditorGUILayout.Space(MechanicsAssistantStyles.Spacing.Gap);
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Save & Continue", GUILayout.Height(MechanicsAssistantStyles.Sizes.ButtonHeight)))
            {
                TransitionToInput();
            }

            EditorGUILayout.EndHorizontal();
        }

        /// <summary>
        /// Draw input state - collect selection and prompt
        /// </summary>
        private void DrawInputState()
        {
            EditorGUILayout.LabelField("Step 2: Select & Describe", MechanicsAssistantStyles.HeaderLabelStyle);
            EditorGUILayout.Space(MechanicsAssistantStyles.Spacing.Gap);

            EditorGUILayout.LabelField("Selected GameObjects:", EditorStyles.boldLabel);
            _selectionPanel.Draw();

            EditorGUILayout.Space(MechanicsAssistantStyles.Spacing.Gap);

            EditorGUILayout.LabelField("Mechanic Description:", EditorStyles.boldLabel);
            _promptPanel.Draw();

            EditorGUILayout.Space(MechanicsAssistantStyles.Spacing.Gap);
            EditorGUILayout.BeginHorizontal();

            // Generate button (enabled only when both panels valid)
            bool selectionValid = CheckSelectionValid();
            bool promptValid = _promptPanel.IsPromptValid();

            GUI.enabled = selectionValid && promptValid;
            if (GUILayout.Button("Generate Mechanic", GUILayout.Height(MechanicsAssistantStyles.Sizes.ButtonHeight)))
            {
                CacheUserInput();
                TransitionToRunning();
            }
            GUI.enabled = true;

            if (GUILayout.Button("Change API Key", GUILayout.Height(MechanicsAssistantStyles.Sizes.ButtonHeight)))
            {
                TransitionToSetup();
            }

            EditorGUILayout.EndHorizontal();
        }

        /// <summary>
        /// Draw running state - show progress and poll completion
        /// </summary>
        private void DrawRunningState()
        {
            EditorGUILayout.LabelField("Step 3: Generating Mechanic...", MechanicsAssistantStyles.HeaderLabelStyle);
            EditorGUILayout.Space(MechanicsAssistantStyles.Spacing.Gap);

            _progressPanel.Draw();

            EditorGUILayout.Space(MechanicsAssistantStyles.Spacing.Gap);

            // Check if generation is complete
            if (_progressPanel.IsGenerationComplete())
            {
                var result = _progressPanel.GetResult();
                if (result != null)
                {
                    TransitionToResults();
                }
            }
        }

        /// <summary>
        /// Draw results state - show outcome and allow retry/new generation
        /// </summary>
        private void DrawResultsState()
        {
            EditorGUILayout.LabelField("Step 4: Generation Complete", MechanicsAssistantStyles.HeaderLabelStyle);
            EditorGUILayout.Space(MechanicsAssistantStyles.Spacing.Gap);

            _resultsPanel.Draw();

            EditorGUILayout.Space(MechanicsAssistantStyles.Spacing.Gap);
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Generate New Mechanic", GUILayout.Height(MechanicsAssistantStyles.Sizes.ButtonHeight)))
            {
                ClearInputState();
                TransitionToInput();
            }

            if (GUILayout.Button("Try Again with Same Settings", GUILayout.Height(MechanicsAssistantStyles.Sizes.ButtonHeight)))
            {
                TransitionToRunning();
            }

            EditorGUILayout.EndHorizontal();
        }

        // ===== State Transitions =====

        private void TransitionToSetup()
        {
            _state = WindowState.Setup;
            ClearInputState();
        }

        private void TransitionToInput()
        {
            _state = WindowState.Input;
        }

        private void TransitionToRunning()
        {
            _state = WindowState.Running;
            _isGenerationRunning = true;
            GenerateMechanicAsync();
        }

        private void TransitionToResults()
        {
            _state = WindowState.Results;
            _isGenerationRunning = false;
            EditorApplication.update -= UpdateAsync;
        }

        // ===== Async Coordination =====

        /// <summary>
        /// Start async generation pipeline
        /// </summary>
        private async void GenerateMechanicAsync()
        {
            if (_selectedObjects.Count == 0)
            {
                EditorUtility.DisplayDialog("Error", "No GameObjects selected for attachment.", "OK");
                return;
            }

            if (string.IsNullOrEmpty(_userPrompt))
            {
                EditorUtility.DisplayDialog("Error", "Prompt cannot be empty.", "OK");
                return;
            }

            try
            {
                _currentGenerationTask = _pipeline.GenerateMechanicAsync(_selectedObjects, _userPrompt);

                // Initialize progress panel with task
                _progressPanel = new ProgressTrackingPanel(_currentGenerationTask);

                // Register async update callback
                EditorApplication.update += UpdateAsync;

                // Await task completion and finalize
                var result = await _currentGenerationTask;
                _progressPanel.SetCurrentStep(12);  // Mark pipeline complete
                Debug.Log($"[MechanicsAssistantWindow] Generation complete: {result.ResultStatus}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[MechanicsAssistantWindow] Generation failed: {ex.Message}");
                _progressPanel?.AddLogMessage($"✗ Error: {ex.Message}", MechanicsAssistantStyles.Colors.ErrorRed);
            }
        }

        /// <summary>
        /// Async update callback - polls task completion and triggers repaints
        /// </summary>
        private void UpdateAsync()
        {
            if (_currentGenerationTask == null || !_isGenerationRunning)
            {
                EditorApplication.update -= UpdateAsync;
                return;
            }

            // Task completion will be detected in DrawRunningState via IsGenerationComplete()
            // Just trigger repaints to show progress updates
            Repaint();

            // Unregister if task is complete (final cleanup)
            if (_currentGenerationTask.IsCompleted)
            {
                EditorApplication.update -= UpdateAsync;
            }
        }

        // ===== Panel Management =====

        private void InitializePanels()
        {
            if (_pipeline == null)
            {
                _pipeline = new MechanicGenerationPipeline();
            }

            if (_setupPanel == null)
            {
                var apiKeyManager = new ApiKeyManager();
                _setupPanel = new ApiKeyManagerPanel(apiKeyManager);
            }

            if (_selectionPanel == null)
            {
                _selectionPanel = new SelectionDisplayPanel(GetCurrentSelection());
            }

            if (_promptPanel == null)
            {
                _promptPanel = new PromptInputPanel();
            }
        }

        private void CacheUserInput()
        {
            // Get selection directly from scene
            _selectedObjects = GetCurrentSelection();
            _userPrompt = _promptPanel.GetPromptText();

            Debug.Log($"[MechanicsAssistantWindow] Cached input: {_selectedObjects.Count} objects, prompt: '{_userPrompt}'");
        }

        private void ClearInputState()
        {
            _selectedObjects.Clear();
            _userPrompt = "";
            _selectionPanel = new SelectionDisplayPanel(GetCurrentSelection());
            _promptPanel = new PromptInputPanel();

            Debug.Log("[MechanicsAssistantWindow] Cleared input state");
        }

        /// <summary>
        /// Get currently selected GameObjects from scene
        /// </summary>
        private List<GameObject> GetCurrentSelection()
        {
            var selected = new List<GameObject>();
            foreach (var obj in Selection.gameObjects)
            {
                selected.Add(obj);
            }
            return selected;
        }

        /// <summary>
        /// Check if current scene selection is valid for generation (1+ objects)
        /// </summary>
        private bool CheckSelectionValid()
        {
            return GetCurrentSelection().Count > 0;
        }
    }
}
