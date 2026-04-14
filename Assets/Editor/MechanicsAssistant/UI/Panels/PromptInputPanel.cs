using System;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEditor;

namespace MechanicsAssistant.UI.Panels
{
    /// <summary>
    /// UI Panel for user input of mechanic description.
    /// Provides a multiline textarea for natural language mechanic specifications with validation.
    /// </summary>
    public class PromptInputPanel
    {
        private string _promptText = "";
        private const int MIN_PROMPT_LENGTH = 3;
        private const int MAX_PROMPT_LENGTH = 500;
        private readonly float _textareaHeight = MechanicsAssistantStyles.Sizes.TextAreaHeight * 1.5f;

        public PromptInputPanel()
        {
            _promptText = "";
        }

        /// <summary>
        /// Draw the entire prompt input panel
        /// </summary>
        public void Draw()
        {
            EditorUIHelper.BeginPanelArea("Prompt Input", true);

            DrawTextAreaSection();
            EditorUIHelper.DrawSeparator(1f, MechanicsAssistantStyles.Spacing.Gap, MechanicsAssistantStyles.Spacing.Gap);

            DrawCharacterCountDisplay();
            EditorUIHelper.DrawSeparator(1f, MechanicsAssistantStyles.Spacing.Gap, MechanicsAssistantStyles.Spacing.Gap);

            DrawExamplesSection();
            EditorUIHelper.DrawSeparator(1f, MechanicsAssistantStyles.Spacing.Gap, MechanicsAssistantStyles.Spacing.Gap);

            DrawActionButtons();

            EditorUIHelper.EndPanelArea();
        }

        /// <summary>
        /// Draw the textarea input section
        /// </summary>
        private void DrawTextAreaSection()
        {
            EditorGUILayout.LabelField("Describe the mechanic:", MechanicsAssistantStyles.HeaderLabelStyle);
            EditorGUILayout.Space(MechanicsAssistantStyles.Spacing.GapSmall);

            _promptText = EditorGUILayout.TextArea(
                _promptText,
                GUILayout.Height(_textareaHeight),
                GUILayout.ExpandWidth(true)
            );
        }

        /// <summary>
        /// Draw character count display with color coding
        /// </summary>
        private void DrawCharacterCountDisplay()
        {
            EditorGUILayout.BeginHorizontal();

            // Determine color based on character count
            Color countColor = GetCharacterCountColor(_promptText.Length);
            int characterCount = _promptText.Length;

            // Save current color and apply count color
            Color originalColor = GUI.color;
            GUI.color = countColor;

            string countDisplay = $"({characterCount}/{MAX_PROMPT_LENGTH} characters)";
            EditorGUILayout.LabelField(countDisplay, EditorStyles.miniLabel);

            GUI.color = originalColor;

            EditorGUILayout.EndHorizontal();
        }

        /// <summary>
        /// Draw example prompts to guide the user
        /// </summary>
        private void DrawExamplesSection()
        {
            EditorGUILayout.BeginVertical();

            EditorGUILayout.LabelField("Examples:", EditorStyles.miniLabel);
            EditorGUILayout.Space(MechanicsAssistantStyles.Spacing.GapSmall);

            string[] examples = new string[]
            {
                "• A jump mechanic with double-jump capability",
                "• Dash movement with invulnerability frames",
                "• Knockback effect on collision with damage",
                "• Cooldown-based ability with visual feedback"
            };

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            foreach (var example in examples)
            {
                EditorGUILayout.LabelField(example, EditorStyles.miniLabel);
            }
            EditorGUILayout.EndVertical();

            EditorGUILayout.EndVertical();
        }

        /// <summary>
        /// Draw action buttons (Generate and Clear)
        /// </summary>
        private void DrawActionButtons()
        {
            EditorGUILayout.BeginHorizontal();

            // Generate button - only enabled if prompt is valid
            GUI.enabled = IsPromptValid();
            if (GUILayout.Button("Generate Mechanic", GUILayout.Height(MechanicsAssistantStyles.Sizes.ButtonHeight)))
            {
                // This would be called by the main window coordinator
                // Button is here for UI consistency, actual generation happens in main window
            }
            GUI.enabled = true;

            // Clear button - always available
            if (GUILayout.Button("Clear Input", GUILayout.Height(MechanicsAssistantStyles.Sizes.ButtonHeight)))
            {
                _promptText = "";
            }

            EditorGUILayout.EndHorizontal();
        }

        /// <summary>
        /// Get the user's prompt text
        /// </summary>
        public string GetPromptText()
        {
            return NormalizePrompt(_promptText);
        }

        /// <summary>
        /// Check if the prompt is valid for generation
        /// </summary>
        public bool IsPromptValid()
        {
            string normalized = NormalizePrompt(_promptText);
            return normalized.Length >= MIN_PROMPT_LENGTH && normalized.Length <= MAX_PROMPT_LENGTH;
        }

        /// <summary>
        /// Normalize the prompt text (trim, reduce spaces)
        /// </summary>
        private string NormalizePrompt(string raw)
        {
            if (string.IsNullOrEmpty(raw))
                return "";

            // Trim leading/trailing whitespace
            string trimmed = raw.Trim();

            // Reduce multiple spaces to single space
            string normalized = Regex.Replace(trimmed, @"\s+", " ");

            return normalized;
        }

        /// <summary>
        /// Determine character count color based on usage percentage
        /// </summary>
        private Color GetCharacterCountColor(int charCount)
        {
            if (charCount > MAX_PROMPT_LENGTH)
                return MechanicsAssistantStyles.Colors.ErrorRed;

            float percentage = (float)charCount / MAX_PROMPT_LENGTH;

            if (percentage >= 0.9f)  // 90%+ (450+ chars)
                return MechanicsAssistantStyles.Colors.WarningYellow;

            if (percentage >= 0.5f)  // 50-90% (250-450 chars)
                return Color.yellow;

            return MechanicsAssistantStyles.Colors.SuccessGreen;
        }
    }
}
