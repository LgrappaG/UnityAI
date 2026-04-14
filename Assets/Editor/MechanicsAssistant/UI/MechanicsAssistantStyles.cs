using UnityEngine;
using UnityEditor;

namespace MechanicsAssistant.UI
{
    /// <summary>
    /// Centralized styling constants and utilities for MechanicsAssistant Editor Window.
    /// Defines colors, spacing, fonts, and layout constants for consistent UI appearance.
    /// </summary>
    public static class MechanicsAssistantStyles
    {
        // ==================== Colors ====================
        public static class Colors
        {
            // Status indicators
            public static readonly Color SuccessGreen = new Color(0.2f, 0.8f, 0.2f, 1f);      // #33CC33
            public static readonly Color WarningYellow = new Color(0.9f, 0.8f, 0.2f, 1f);     // #E6CC33
            public static readonly Color ErrorRed = new Color(0.9f, 0.3f, 0.3f, 1f);         // #E64D4D
            public static readonly Color InfoBlue = new Color(0.3f, 0.7f, 0.9f, 1f);         // #4DB3E6

            // UI backgrounds
            public static readonly Color PanelBackground = new Color(0.22f, 0.22f, 0.22f, 1f); // Dark gray
            public static readonly Color HeaderBackground = new Color(0.17f, 0.17f, 0.17f, 1f); // Darker gray
            public static readonly Color InputBackground = new Color(0.15f, 0.15f, 0.15f, 1f);  // Very dark

            // Text
            public static readonly Color TextPrimary = Color.white;
            public static readonly Color TextSecondary = new Color(0.8f, 0.8f, 0.8f, 1f);      // Light gray
            public static readonly Color TextDisabled = new Color(0.5f, 0.5f, 0.5f, 1f);       // Dim gray

            // Borders
            public static readonly Color BorderLight = new Color(0.3f, 0.3f, 0.3f, 1f);
            public static readonly Color BorderDark = new Color(0.1f, 0.1f, 0.1f, 1f);
        }

        // ==================== Spacing ====================
        public static class Spacing
        {
            public const float Padding = 10f;           // Standard padding
            public const float PaddingSmall = 5f;       // Compact spacing
            public const float PaddingLarge = 15f;      // Extra spacing
            public const float Gap = 8f;                // Space between elements
            public const float GapSmall = 4f;           // Small gap
            public const float GapLarge = 12f;          // Large gap
            public const float BorderThickness = 1f;    // Border line width
            public const float LineHeight = 18f;        // Standard line height for text
        }

        // ==================== Sizes ====================
        public static class Sizes
        {
            public const float ButtonHeight = 28f;
            public const float ButtonHeightSmall = 22f;
            public const float TextFieldHeight = 20f;
            public const float TextAreaHeight = 80f;
            public const float IconSize = 16f;
            public const float LabelWidth = 100f;
            public const float PanelMinHeight = 60f;
            public const float ProgressBarHeight = 12f;
        }

        // ==================== Fonts ====================
        public static class FontSizes
        {
            public const int HeaderFontSize = 14;
            public const int LabelFontSize = 11;
            public const int MonoFontSize = 10;
        }

        // ==================== Styles ====================
        private static GUIStyle _headerLabelStyle;
        private static GUIStyle _successLabelStyle;
        private static GUIStyle _warningLabelStyle;
        private static GUIStyle _errorLabelStyle;
        private static GUIStyle _codeStyle;

        /// <summary>
        /// Gets or creates the header label style
        /// </summary>
        public static GUIStyle HeaderLabelStyle
        {
            get
            {
                if (_headerLabelStyle == null)
                {
                    _headerLabelStyle = new GUIStyle(EditorStyles.label)
                    {
                        fontSize = FontSizes.HeaderFontSize,
                        fontStyle = FontStyle.Bold,
                        normal = { textColor = Colors.TextPrimary },
                        alignment = TextAnchor.MiddleLeft,
                        padding = new RectOffset(5, 5, 5, 5)
                    };
                }
                return _headerLabelStyle;
            }
        }

        /// <summary>
        /// Gets or creates the success status style
        /// </summary>
        public static GUIStyle SuccessLabelStyle
        {
            get
            {
                if (_successLabelStyle == null)
                {
                    _successLabelStyle = new GUIStyle(EditorStyles.label)
                    {
                        fontSize = FontSizes.LabelFontSize,
                        normal = { textColor = Colors.SuccessGreen },
                        alignment = TextAnchor.MiddleLeft
                    };
                }
                return _successLabelStyle;
            }
        }

        /// <summary>
        /// Gets or creates the warning status style
        /// </summary>
        public static GUIStyle WarningLabelStyle
        {
            get
            {
                if (_warningLabelStyle == null)
                {
                    _warningLabelStyle = new GUIStyle(EditorStyles.label)
                    {
                        fontSize = FontSizes.LabelFontSize,
                        normal = { textColor = Colors.WarningYellow },
                        alignment = TextAnchor.MiddleLeft
                    };
                }
                return _warningLabelStyle;
            }
        }

        /// <summary>
        /// Gets or creates the error status style
        /// </summary>
        public static GUIStyle ErrorLabelStyle
        {
            get
            {
                if (_errorLabelStyle == null)
                {
                    _errorLabelStyle = new GUIStyle(EditorStyles.label)
                    {
                        fontSize = FontSizes.LabelFontSize,
                        normal = { textColor = Colors.ErrorRed },
                        alignment = TextAnchor.MiddleLeft
                    };
                }
                return _errorLabelStyle;
            }
        }

        /// <summary>
        /// Gets or creates the code display style (monospace)
        /// </summary>
        public static GUIStyle CodeStyle
        {
            get
            {
                if (_codeStyle == null)
                {
                    _codeStyle = new GUIStyle(EditorStyles.textArea)
                    {
                        font = EditorGUIUtility.Load("Fonts/Courier New.ttf") as Font,
                        fontSize = FontSizes.MonoFontSize,
                        normal = { textColor = Colors.TextPrimary },
                        normal = { background = Texture2D.whiteTexture }
                    };
                }
                return _codeStyle;
            }
        }
    }

    /// <summary>
    /// Helper utilities for UI layout and drawing in MechanicsAssistant Editor Window
    /// </summary>
    public static class EditorUIHelper
    {
        /// <summary>
        /// Draws a horizontal line separator with spacing
        /// </summary>
        public static void DrawSeparator(float height = 1f, float topPadding = 5f, float bottomPadding = 5f)
        {
            GUILayout.Space(topPadding);
            Rect rect = EditorGUILayout.GetControlRect(GUILayout.Height(height));
            EditorGUI.DrawRect(rect, MechanicsAssistantStyles.Colors.BorderLight);
            GUILayout.Space(bottomPadding);
        }

        /// <summary>
        /// Draws a colored status indicator box with icon and text
        /// </summary>
        public static void DrawStatusBox(string status, string message, Color statusColor)
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(MechanicsAssistantStyles.Spacing.Padding);

            // Status indicator box
            Rect indicatorRect = EditorGUILayout.GetControlRect(
                GUILayout.Width(15),
                GUILayout.Height(MechanicsAssistantStyles.Sizes.TextFieldHeight)
            );
            EditorGUI.DrawRect(indicatorRect, statusColor);

            GUILayout.Space(MechanicsAssistantStyles.Spacing.Gap);

            // Status text
            EditorGUILayout.BeginVertical();
            EditorGUILayout.LabelField(status, MechanicsAssistantStyles.HeaderLabelStyle);
            EditorGUILayout.LabelField(message, EditorStyles.wordWrappedLabel);
            EditorGUILayout.EndVertical();

            GUILayout.Space(MechanicsAssistantStyles.Spacing.Padding);
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>
        /// Draws a titled panel with background and border
        /// </summary>
        public static void BeginPanelArea(string title, bool drawBorder = true)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            if (!string.IsNullOrEmpty(title))
            {
                EditorGUILayout.LabelField(title, MechanicsAssistantStyles.HeaderLabelStyle);
                EditorUIHelper.DrawSeparator(1f, 5f, 5f);
            }
        }

        /// <summary>
        /// Ends a panel area opened with BeginPanelArea
        /// </summary>
        public static void EndPanelArea()
        {
            EditorGUILayout.EndVertical();
        }

        /// <summary>
        /// Draws a labeled field pair with standard spacing
        /// </summary>
        public static string DrawLabeledTextField(string label, string value, int width = 150)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(label, GUILayout.Width(width));
            string result = EditorGUILayout.TextField(value);
            EditorGUILayout.EndHorizontal();
            return result;
        }

        /// <summary>
        /// Draws a colored button with standard styling
        /// </summary>
        public static bool DrawColoredButton(string text, Color backgroundColor, float height = 0)
        {
            Color originalColor = GUI.backgroundColor;
            GUI.backgroundColor = backgroundColor;
            bool result = height > 0
                ? GUILayout.Button(text, GUILayout.Height(height))
                : GUILayout.Button(text);
            GUI.backgroundColor = originalColor;
            return result;
        }

        /// <summary>
        /// Draws a progress bar with percentage label
        /// </summary>
        public static void DrawProgressBar(float progress, string label = "")
        {
            progress = Mathf.Clamp01(progress);
            Rect rect = EditorGUILayout.GetControlRect(GUILayout.Height(MechanicsAssistantStyles.Sizes.ProgressBarHeight));

            // Background
            EditorGUI.DrawRect(rect, MechanicsAssistantStyles.Colors.InputBackground);

            // Progress fill
            Rect fillRect = new Rect(rect.x, rect.y, rect.width * progress, rect.height);
            EditorGUI.DrawRect(fillRect, MechanicsAssistantStyles.Colors.InfoBlue);

            // Border
            EditorGUI.DrawOutline(rect, 1f, MechanicsAssistantStyles.Colors.BorderLight);

            // Percentage text
            string displayText = string.IsNullOrEmpty(label)
                ? $"{progress * 100:F0}%"
                : label;
            EditorGUI.LabelField(rect, displayText, EditorStyles.miniLabel);
        }

        /// <summary>
        /// Draws a collapsible section with title and content builder
        /// </summary>
        public static bool DrawCollapsibleSection(string title, bool isExpanded, System.Action onExpanded)
        {
            bool newExpanded = EditorGUILayout.Foldout(isExpanded, title, true, MechanicsAssistantStyles.HeaderLabelStyle);
            if (newExpanded && newExpanded != isExpanded)
            {
                onExpanded?.Invoke();
            }
            return newExpanded;
        }

        /// <summary>
        /// Draws a list of items with selection
        /// </summary>
        public static void DrawItemList(string[] items, int selectedIndex, System.Action<int> onSelectionChanged)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            for (int i = 0; i < items.Length; i++)
            {
                EditorGUILayout.BeginHorizontal();
                bool selected = EditorGUILayout.Toggle(i == selectedIndex, GUILayout.Width(20));
                EditorGUILayout.LabelField(items[i]);
                EditorGUILayout.EndHorizontal();

                if (selected && i != selectedIndex)
                {
                    onSelectionChanged?.Invoke(i);
                }
            }
            EditorGUILayout.EndVertical();
        }
    }
}
