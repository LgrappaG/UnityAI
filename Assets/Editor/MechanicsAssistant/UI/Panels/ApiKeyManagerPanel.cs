using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using MechanicsAssistant.Security;
using MechanicsAssistant.LLM;

namespace MechanicsAssistant.UI.Panels
{
    /// <summary>
    /// UI Panel for managing API keys and LLM provider configuration.
    /// Handles provider selection, model selection, API key storage, and connection testing.
    /// </summary>
    public class ApiKeyManagerPanel
    {
        private readonly ApiKeyManager _apiKeyManager;
        private ILLMProvider _currentProvider;

        // UI State
        private string _selectedProvider = "OpenAI";
        private string _selectedModel = "gpt-4o";
        private string _apiKeyInput = "";
        private bool _storageMode = false;  // false = persistent, true = memory-only
        private bool _isTesting = false;
        private string _testStatus = "";
        private Color _testStatusColor = Color.white;

        // Cached data
        private string[] _availableProviders;
        private List<string> _availableModels = new();
        private int _providerDropdownIndex = 0;
        private int _modelDropdownIndex = 0;

        // Async operation tracking
        private Task<bool> _connectionTestTask;

        public ApiKeyManagerPanel(ApiKeyManager apiKeyManager)
        {
            if (apiKeyManager == null)
                throw new ArgumentNullException(nameof(apiKeyManager), "ApiKeyManager cannot be null");

            _apiKeyManager = apiKeyManager;
            LoadCurrentSettings();
        }

        /// <summary>
        /// Draw the entire API Key Manager panel
        /// </summary>
        public void Draw()
        {
            // Register update callback if we're in middle of async operation
            if (_isTesting && _connectionTestTask != null && !EditorApplication.update.GetInvocationList().Contains(UpdateAsync))
            {
                EditorApplication.update += UpdateAsync;
            }

            EditorUIHelper.BeginPanelArea("API Key Manager", true);

            DrawProviderSelector();
            EditorUIHelper.DrawSeparator(1f, MechanicsAssistantStyles.Spacing.Gap, MechanicsAssistantStyles.Spacing.Gap);

            DrawModelSelector();
            EditorUIHelper.DrawSeparator(1f, MechanicsAssistantStyles.Spacing.Gap, MechanicsAssistantStyles.Spacing.Gap);

            DrawApiKeyInput();
            EditorUIHelper.DrawSeparator(1f, MechanicsAssistantStyles.Spacing.Gap, MechanicsAssistantStyles.Spacing.Gap);

            DrawStorageModeToggle();
            EditorUIHelper.DrawSeparator(1f, MechanicsAssistantStyles.Spacing.Gap, MechanicsAssistantStyles.Spacing.Gap);

            DrawTestConnectionButton();

            if (!string.IsNullOrEmpty(_testStatus))
            {
                DrawStatusDisplay();
            }

            EditorUIHelper.DrawSeparator(1f, MechanicsAssistantStyles.Spacing.Gap, MechanicsAssistantStyles.Spacing.Gap);
            DrawClearButton();

            EditorUIHelper.EndPanelArea();
        }

        /// <summary>
        /// Draw provider selection dropdown
        /// </summary>
        private void DrawProviderSelector()
        {
            // Populate providers on first draw
            if (_availableProviders == null)
            {
                _availableProviders = ProviderFactory.GetAvailableProviders();
                _providerDropdownIndex = System.Array.IndexOf(_availableProviders, _selectedProvider);
                if (_providerDropdownIndex < 0)
                    _providerDropdownIndex = 0;
            }

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Provider:", GUILayout.Width(MechanicsAssistantStyles.Sizes.LabelWidth));

            int newProviderIndex = EditorGUILayout.Popup(_providerDropdownIndex, _availableProviders);
            if (newProviderIndex != _providerDropdownIndex)
            {
                _providerDropdownIndex = newProviderIndex;
                _selectedProvider = _availableProviders[_providerDropdownIndex];
                OnProviderChanged();
            }

            EditorGUILayout.EndHorizontal();
        }

        /// <summary>
        /// Draw model selection dropdown (updates when provider changes)
        /// </summary>
        private void DrawModelSelector()
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Model:", GUILayout.Width(MechanicsAssistantStyles.Sizes.LabelWidth));

            if (_availableModels.Count == 0)
            {
                EditorGUILayout.LabelField("(No models available)");
            }
            else
            {
                // Find current model index
                int currentModelIndex = _availableModels.IndexOf(_selectedModel);
                if (currentModelIndex < 0)
                    currentModelIndex = 0;

                int newModelIndex = EditorGUILayout.Popup(currentModelIndex, _availableModels.ToArray());
                if (newModelIndex >= 0 && newModelIndex < _availableModels.Count)
                {
                    _selectedModel = _availableModels[newModelIndex];
                }
            }

            EditorGUILayout.EndHorizontal();
        }

        /// <summary>
        /// Draw API key input field
        /// </summary>
        private void DrawApiKeyInput()
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("API Key:", GUILayout.Width(MechanicsAssistantStyles.Sizes.LabelWidth));

            // Mask the input like a password field
            _apiKeyInput = EditorGUILayout.PasswordField(_apiKeyInput);

            EditorGUILayout.EndHorizontal();
        }

        /// <summary>
        /// Draw storage mode toggle
        /// </summary>
        private void DrawStorageModeToggle()
        {
            EditorGUILayout.BeginVertical();

            EditorGUILayout.LabelField("Storage Mode:", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(MechanicsAssistantStyles.Spacing.Padding);

            bool persistentMode = !_storageMode;
            persistentMode = EditorGUILayout.Toggle(persistentMode, GUILayout.Width(20));
            EditorGUILayout.LabelField("Persistent (Windows Credential Manager)");
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(MechanicsAssistantStyles.Spacing.Padding);

            bool memoryOnly = _storageMode;
            memoryOnly = EditorGUILayout.Toggle(memoryOnly, GUILayout.Width(20));
            EditorGUILayout.LabelField("Memory-Only (This Session Only)");
            EditorGUILayout.EndHorizontal();

            _storageMode = !persistentMode;

            EditorGUILayout.EndVertical();
        }

        /// <summary>
        /// Draw test connection button with status
        /// </summary>
        private void DrawTestConnectionButton()
        {
            EditorGUILayout.BeginHorizontal();

            GUI.enabled = !_isTesting && !string.IsNullOrEmpty(_apiKeyInput);
            string buttonText = _isTesting ? "Testing..." : "Test Connection";

            if (GUILayout.Button(buttonText, GUILayout.Height(MechanicsAssistantStyles.Sizes.ButtonHeight)))
            {
                if (!_isTesting)
                {
                    SaveCurrentSettings();
                    _isTesting = true;
                    _testStatus = "Testing connection...";
                    _testStatusColor = Color.yellow;

                    // Start async connection test
                    _connectionTestTask = TestConnectionAsync();
                }
            }

            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>
        /// Draw status display for connection test result
        /// </summary>
        private void DrawStatusDisplay()
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(MechanicsAssistantStyles.Spacing.Padding);

            string statusPrefix = _testStatusColor == MechanicsAssistantStyles.Colors.SuccessGreen ? "✓" : "✗";
            EditorGUILayout.LabelField($"{statusPrefix} {_testStatus}", EditorStyles.wordWrappedLabel);

            EditorGUILayout.EndHorizontal();
        }

        /// <summary>
        /// Draw clear API key button
        /// </summary>
        private void DrawClearButton()
        {
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Clear API Key", GUILayout.Height(MechanicsAssistantStyles.Sizes.ButtonHeightSmall)))
            {
                _apiKeyManager.ClearApiKey();
                _apiKeyInput = "";
                _testStatus = "";
                Debug.Log("[ApiKeyManagerPanel] API key cleared");
            }

            EditorGUILayout.EndHorizontal();
        }

        /// <summary>
        /// Called when provider selection changes
        /// </summary>
        private void OnProviderChanged()
        {
            _availableModels.Clear();

            try
            {
                _currentProvider = ProviderFactory.CreateProvider(_selectedProvider, "");
                if (_currentProvider != null)
                {
                    _availableModels = _currentProvider.GetAvailableModels();
                    _selectedModel = _currentProvider.GetCurrentModel();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ApiKeyManagerPanel] Failed to load models for {_selectedProvider}: {ex.Message}");
                _selectedModel = "";
            }
        }

        /// <summary>
        /// Save current UI state to ApiKeyManager
        /// </summary>
        private void SaveCurrentSettings()
        {
            if (string.IsNullOrEmpty(_apiKeyInput))
            {
                Debug.LogWarning("[ApiKeyManagerPanel] Cannot save: API key is empty");
                return;
            }

            try
            {
                _apiKeyManager.SaveApiKey(_apiKeyInput, _storageMode);
                Debug.Log($"[ApiKeyManagerPanel] API key saved ({(_storageMode ? "memory-only" : "persistent")})");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ApiKeyManagerPanel] Failed to save API key: {ex.Message}");
            }
        }

        /// <summary>
        /// Load current settings from ApiKeyManager on initialization
        /// </summary>
        private void LoadCurrentSettings()
        {
            try
            {
                string storedKey = _apiKeyManager.GetApiKey();
                if (!string.IsNullOrEmpty(storedKey))
                {
                    _apiKeyInput = storedKey;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ApiKeyManagerPanel] Failed to load stored API key: {ex.Message}");
            }
        }

        /// <summary>
        /// Called from EditorApplication.update to handle async operations
        /// </summary>
        private void UpdateAsync()
        {
            if (_connectionTestTask == null)
                return;

            if (_connectionTestTask.IsCompleted)
            {
                try
                {
                    bool connectionValid = _connectionTestTask.Result;
                    if (connectionValid)
                    {
                        _testStatus = "Connection successful!";
                        _testStatusColor = MechanicsAssistantStyles.Colors.SuccessGreen;
                        Debug.Log("[ApiKeyManagerPanel] Connection test passed");
                    }
                    else
                    {
                        _testStatus = "Connection failed - Invalid API key or network error";
                        _testStatusColor = MechanicsAssistantStyles.Colors.ErrorRed;
                        Debug.LogWarning("[ApiKeyManagerPanel] Connection test failed");
                    }
                }
                catch (Exception ex)
                {
                    _testStatus = $"Connection error: {ex.Message}";
                    _testStatusColor = MechanicsAssistantStyles.Colors.ErrorRed;
                    Debug.LogError($"[ApiKeyManagerPanel] Connection test exception: {ex.Message}");
                }
                finally
                {
                    _isTesting = false;
                    _connectionTestTask = null;
                    EditorApplication.update -= UpdateAsync;
                }
            }
        }

        /// <summary>
        /// Test connection to the LLM provider asynchronously
        /// </summary>
        private async Task<bool> TestConnectionAsync()
        {
            try
            {
                if (_currentProvider == null)
                {
                    _currentProvider = ProviderFactory.CreateProvider(_selectedProvider, _apiKeyInput);
                }

                if (_currentProvider == null)
                    return false;

                // Set the model before testing
                _currentProvider.SetModel(_selectedModel);

                // Call async validation
                bool isValid = await _currentProvider.ValidateConnectionAsync();
                return isValid;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ApiKeyManagerPanel] Connection test error: {ex.Message}");
                return false;
            }
        }
    }
}
