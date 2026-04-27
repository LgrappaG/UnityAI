using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using MechanicsAssistant.Core;
using MechanicsAssistant.LLM;
using MechanicsAssistant.Security;
using MechanicsAssistant.Workflows;

namespace MechanicsAssistant.UI
{
    /// <summary>
    /// Main EditorWindow for MechanicsAssistant plugin.
    /// Provides UI interface for generating mechanics code.
    /// </summary>
    public class MechanicsAssistantWindow : EditorWindow
    {
        private MechanicGenerationPipeline _pipeline;
        private ApiKeyManager _apiKeyManager;
        private ILLMProvider _currentProvider;

        private Vector2 _scrollPosition;
        private string _mechanicDescription = "";
        private List<GameObject> _selectedTargets = new();
        private bool _isGenerating = false;

        private string _generatedCode = "";
        private List<string> _validationErrors = new();
        private List<string> _optimizationSuggestions = new();

        // API Settings
        private bool _showApiSettings = false;
        private string _selectedProviderName = "Ollama";
        private string _apiKeyInput = "";
        private string _apiKeyStatus = "Not configured";
        private string[] _availableProviders = { "Ollama", "OpenAI", "Anthropic", "Gemini" };

        // Model Settings
        private string _ollamaModelName = "mistral";
        private string _openAIModelName = "gpt-4o";
        private string _anthropicModelName = "claude-3-5-sonnet-20241022";
        private string _geminiModelName = "gemini-2.0-flash";

        [MenuItem("Tools/MechanicsAssistant/Code Generator")]
        public static void ShowWindow()
        {
            GetWindow<MechanicsAssistantWindow>("MechanicsAssistant");
        }

        private void OnEnable()
        {
            InitializePipeline();
            EditorApplication.update += Update;
        }

        private void OnDisable()
        {
            EditorApplication.update -= Update;
        }

        private void InitializePipeline()
        {
            try
            {
                _apiKeyManager = new ApiKeyManager();

                // Select provider based on configuration
                _currentProvider = GetProviderForName(_selectedProviderName);

                var undoManager = new UndoManager();
                _pipeline = new MechanicGenerationPipeline(_currentProvider, _apiKeyManager, undoManager);

                _apiKeyStatus = _apiKeyManager.HasApiKey() ? "✓ Configured" : "⚠ Not configured";
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[MechanicsAssistantWindow] Failed to initialize pipeline: {ex.Message}");
                _apiKeyStatus = "✗ Error";
            }
        }

        private ILLMProvider GetProviderForName(string providerName)
        {
            ILLMProvider provider = providerName switch
            {
                "OpenAI" => new OpenAIProvider(_apiKeyManager?.GetApiKey() ?? ""),
                "Anthropic" => new AnthropicProvider(_apiKeyManager?.GetApiKey() ?? ""),
                "Gemini" => new GeminiProvider(_apiKeyManager?.GetApiKey() ?? ""),
                _ => new OllamaProvider("http://localhost:11434", _ollamaModelName)
            };

            // Set model for providers that support it
            if (provider is OllamaProvider ollama)
            {
                ollama.SetModel(_ollamaModelName);
            }
            else if (provider is OpenAIProvider openAI)
            {
                openAI.SetModel(_openAIModelName);
            }
            else if (provider is AnthropicProvider anthropic)
            {
                anthropic.SetModel(_anthropicModelName);
            }
            else if (provider is GeminiProvider gemini)
            {
                gemini.SetModel(_geminiModelName);
            }

            return provider;
        }

        private void OnGUI()
        {
            GUILayout.Label("MechanicsAssistant - Code Generator", EditorStyles.boldLabel);
            EditorGUILayout.Space(10);

            _scrollPosition = GUILayout.BeginScrollView(_scrollPosition);

            // API Settings Panel
            DrawApiSettingsPanel();
            EditorGUILayout.Space(10);
            GUILayout.Box("", GUILayout.Height(1), GUILayout.ExpandWidth(true));
            EditorGUILayout.Space(10);

            DrawInputSection();
            EditorGUILayout.Space(10);

            DrawGenerationButton();
            EditorGUILayout.Space(10);

            DrawOutputSection();

            GUILayout.EndScrollView();
        }

        private void DrawApiSettingsPanel()
        {
            _showApiSettings = EditorGUILayout.Foldout(_showApiSettings, "⚙️ API Settings", true);

            if (_showApiSettings)
            {
                EditorGUI.indentLevel++;

                // Provider Selection
                int selectedIndex = System.Array.IndexOf(_availableProviders, _selectedProviderName);
                int newIndex = EditorGUILayout.Popup("LLM Provider:", selectedIndex, _availableProviders);
                if (newIndex != selectedIndex && newIndex >= 0)
                {
                    _selectedProviderName = _availableProviders[newIndex];
                    InitializePipeline();
                }

                EditorGUILayout.Space(5);

                // Model Selection (for all providers)
                GUILayout.Label("Model Configuration:");
                if (_selectedProviderName == "Ollama")
                {
                    var newOllamaModel = EditorGUILayout.TextField("Ollama Model:", _ollamaModelName);
                    if (newOllamaModel != _ollamaModelName)
                    {
                        _ollamaModelName = newOllamaModel;
                        InitializePipeline();
                    }
                    EditorGUILayout.HelpBox("Examples: mistral, gemma2, neural-chat, llama2", MessageType.Info);
                }
                else if (_selectedProviderName == "OpenAI")
                {
                    var newModel = EditorGUILayout.TextField("Model:", _openAIModelName);
                    if (newModel != _openAIModelName)
                    {
                        _openAIModelName = newModel;
                        InitializePipeline();
                    }
                    EditorGUILayout.HelpBox("Examples: gpt-4o, gpt-4-turbo, gpt-3.5-turbo", MessageType.Info);
                }
                else if (_selectedProviderName == "Anthropic")
                {
                    var newModel = EditorGUILayout.TextField("Model:", _anthropicModelName);
                    if (newModel != _anthropicModelName)
                    {
                        _anthropicModelName = newModel;
                        InitializePipeline();
                    }
                    EditorGUILayout.HelpBox("Examples: claude-3-5-sonnet-20241022, claude-opus-4-1", MessageType.Info);
                }
                else if (_selectedProviderName == "Gemini")
                {
                    var newModel = EditorGUILayout.TextField("Model:", _geminiModelName);
                    if (newModel != _geminiModelName)
                    {
                        _geminiModelName = newModel;
                        InitializePipeline();
                    }
                    EditorGUILayout.HelpBox("Examples: gemini-2.0-flash, gemini-1.5-pro", MessageType.Info);
                }

                EditorGUILayout.Space(10);

                // API Key Input (only show for non-Ollama providers)
                if (_selectedProviderName != "Ollama")
                {
                    GUILayout.Label("API Key Configuration:");
                    string newApiKey = EditorGUILayout.PasswordField("API Key:", _apiKeyInput, GUILayout.Height(20));
                    if (newApiKey != _apiKeyInput)
                    {
                        _apiKeyInput = newApiKey;
                    }

                    EditorGUILayout.Space(5);

                    // Save/Clear buttons
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Save API Key", GUILayout.Width(120)))
                    {
                        if (!string.IsNullOrEmpty(_apiKeyInput))
                        {
                            try
                            {
                                _apiKeyManager.SaveApiKey(_apiKeyInput, memoryOnly: false);
                                _apiKeyStatus = "✓ Configured";
                                _apiKeyInput = "";
                                Debug.Log("[MechanicsAssistant] API key saved successfully");
                            }
                            catch (System.Exception ex)
                            {
                                _apiKeyStatus = "✗ Error: " + ex.Message;
                                Debug.LogError($"[MechanicsAssistant] Failed to save API key: {ex.Message}");
                            }
                        }
                    }

                    if (GUILayout.Button("Clear API Key", GUILayout.Width(120)))
                    {
                        _apiKeyManager.ClearApiKey();
                        _apiKeyStatus = "⚠ Not configured";
                        _apiKeyInput = "";
                        Debug.Log("[MechanicsAssistant] API key cleared");
                    }
                    GUILayout.EndHorizontal();
                }
                else
                {
                    EditorGUILayout.HelpBox("Ollama: Local LLM, no API key needed. Make sure Ollama is running locally.", MessageType.Info);
                }

                EditorGUILayout.Space(5);
                EditorGUILayout.LabelField("Status:", _apiKeyStatus);

                EditorGUI.indentLevel--;
            }
        }

        private void DrawInputSection()
        {
            GUILayout.Label("Input", EditorStyles.boldLabel);

            GUILayout.Label("Mechanic Description:");
            _mechanicDescription = EditorGUILayout.TextArea(_mechanicDescription, GUILayout.Height(100));

            EditorGUILayout.Space(5);
            GUILayout.Label("Target GameObjects:");

            // Display selected targets
            if (_selectedTargets.Count == 0)
            {
                EditorGUILayout.HelpBox("No targets selected. Select GameObjects in the hierarchy.", MessageType.Info);
            }
            else
            {
                foreach (var target in _selectedTargets)
                {
                    EditorGUILayout.ObjectField(target, typeof(GameObject), true);
                }
            }

            if (GUILayout.Button("Sync Selected Targets from Hierarchy"))
            {
                SyncTargetsFromSelection();
            }
        }

        private void DrawGenerationButton()
        {
            GUI.enabled = !_isGenerating && !string.IsNullOrEmpty(_mechanicDescription) && _selectedTargets.Count > 0;

            if (GUILayout.Button("Generate Mechanic Code", GUILayout.Height(40)))
            {
                GenerateCode();
            }

            GUI.enabled = true;

            if (_isGenerating)
            {
                EditorGUILayout.HelpBox("Generating code...", MessageType.Info);
            }
        }

        private void DrawOutputSection()
        {
            GUILayout.Label("Output", EditorStyles.boldLabel);

            if (!string.IsNullOrEmpty(_generatedCode))
            {
                GUILayout.Label("Generated Code:");
                EditorGUILayout.TextArea(_generatedCode, GUILayout.Height(150));

                if (GUILayout.Button("Copy to Clipboard"))
                {
                    EditorGUIUtility.systemCopyBuffer = _generatedCode;
                    Debug.Log("[MechanicsAssistant] Code copied to clipboard");
                }
            }

            if (_validationErrors.Count > 0)
            {
                EditorGUILayout.Space(5);
                GUILayout.Label("Validation Errors:", EditorStyles.boldLabel);
                foreach (var error in _validationErrors)
                {
                    EditorGUILayout.HelpBox(error, MessageType.Error);
                }
            }

            if (_optimizationSuggestions.Count > 0)
            {
                EditorGUILayout.Space(5);
                GUILayout.Label("Optimization Suggestions:", EditorStyles.boldLabel);
                foreach (var suggestion in _optimizationSuggestions)
                {
                    EditorGUILayout.HelpBox(suggestion, MessageType.Warning);
                }
            }
        }

        private void SyncTargetsFromSelection()
        {
            _selectedTargets.Clear();
            foreach (var obj in Selection.gameObjects)
            {
                _selectedTargets.Add(obj);
            }
            Debug.Log($"[MechanicsAssistant] Synced {_selectedTargets.Count} targets from selection");
        }

        private async void GenerateCode()
        {
            if (_pipeline == null)
            {
                InitializePipeline();
            }

            if (_pipeline == null)
            {
                Debug.LogError("[MechanicsAssistant] Pipeline failed to initialize");
                return;
            }

            _isGenerating = true;
            _generatedCode = "";
            _validationErrors.Clear();
            _optimizationSuggestions.Clear();

            try
            {
                var result = await _pipeline.GenerateMechanicAsync(_selectedTargets, _mechanicDescription);

                if (result.ResultStatus == GenerationResult.Status.Success ||
                    result.ResultStatus == GenerationResult.Status.PartialSuccess)
                {
                    _generatedCode = result.GeneratedCode ?? "No code generated";

                    // Display attach results
                    foreach (var attachResult in result.AttachResults)
                    {
                        if (!attachResult.Success)
                        {
                            _validationErrors.Add($"Failed to attach to {attachResult.Target.name}: {attachResult.ErrorMessage}");
                        }
                    }

                    Debug.Log("[MechanicsAssistant] Code generation successful");
                }
                else
                {
                    Debug.LogError($"[MechanicsAssistant] Generation failed: {result.ErrorMessage}");
                    _validationErrors.Add(result.ErrorMessage ?? "Unknown error");
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[MechanicsAssistant] Generation error: {ex.Message}");
                _validationErrors.Add($"Exception: {ex.Message}");
            }
            finally
            {
                _isGenerating = false;
            }
        }

        private void Update()
        {
            // Keep window responsive during async operations
            if (_isGenerating)
            {
                Repaint();
            }
        }
    }
}
