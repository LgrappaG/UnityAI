using System;
using System.Text.RegularExpressions;

namespace MechanicsAssistant.Core
{
    /// <summary>
    /// Extracts C# code from markdown-formatted responses.
    /// LLM responses often wrap code in markdown code blocks (```csharp ... ```).
    /// This utility extracts and handles various code block formats.
    /// </summary>
    public static class CodeGenerator
    {
        // Regex to match markdown code blocks with optional language specifier
        // Matches: ```csharp ... ``` or ``` ... ``` (generic) or ```c# ... ```
        private static readonly Regex MarkdownCodeBlockRegex = new(
            @"```(?:csharp|c#|cs)?\s*([\s\S]*?)```",
            RegexOptions.Compiled | RegexOptions.IgnoreCase
        );

        // Pattern to detect if code looks like valid C# (minimal heuristic)
        private static readonly Regex ValidCSharpHeuristic = new(
            @"(public\s+class|private\s+class|namespace|using\s+\w+)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase
        );

        /// <summary>
        /// Extracts C# code from markdown-formatted text.
        /// Attempts to extract from markdown code blocks first, then falls back to raw content.
        /// </summary>
        /// <param name="markdownContent">The markdown-formatted content from LLM response</param>
        /// <returns>Extracted C# code, or null if extraction fails</returns>
        public static string ExtractCodeFromMarkdown(string markdownContent)
        {
            if (string.IsNullOrWhiteSpace(markdownContent))
                return null;

            // Try to extract from markdown code block
            Match match = MarkdownCodeBlockRegex.Match(markdownContent);
            if (match.Success && match.Groups.Count > 1)
            {
                string code = match.Groups[1].Value.Trim();
                if (!string.IsNullOrWhiteSpace(code))
                {
                    return code;
                }
            }

            // Fallback: return the content as-is if it looks like code
            string trimmed = markdownContent.Trim();
            if (LooksLikeCSharp(trimmed))
            {
                return trimmed;
            }

            return null;
        }

        /// <summary>
        /// Checks if the given text looks like valid C# code using simple heuristics.
        /// </summary>
        /// <param name="text">The text to check</param>
        /// <returns>True if text contains C# keywords, false otherwise</returns>
        private static bool LooksLikeCSharp(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return false;

            // Check for C# class declaration, namespace, or using statement
            return ValidCSharpHeuristic.IsMatch(text);
        }

        /// <summary>
        /// Extracts the namespace declaration from C# code, if present.
        /// </summary>
        /// <param name="code">The C# code to parse</param>
        /// <returns>The namespace name, or null if no namespace declaration found</returns>
        public static string ExtractNamespace(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return null;

            // Pattern: namespace SomeName { or namespace SomeName.Nested {
            Match match = Regex.Match(code, @"namespace\s+([\w.]+)\s*\{", RegexOptions.IgnoreCase);
            if (match.Success && match.Groups.Count > 1)
            {
                return match.Groups[1].Value.Trim();
            }

            return null;
        }

        /// <summary>
        /// Extracts all class declarations from C# code.
        /// </summary>
        /// <param name="code">The C# code to parse</param>
        /// <returns>Array of class names, or empty array if none found</returns>
        public static string[] ExtractClassNames(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return Array.Empty<string>();

            // Pattern: class ClassName or class ClassName<T> or class ClassName : BaseClass
            MatchCollection matches = Regex.Matches(
                code,
                @"class\s+(\w+)\s*(?:[:<{]|\s|$)",
                RegexOptions.IgnoreCase
            );

            string[] classNames = new string[matches.Count];
            for (int i = 0; i < matches.Count; i++)
            {
                classNames[i] = matches[i].Groups[1].Value;
            }

            return classNames;
        }

        /// <summary>
        /// Counts the number of code lines (excluding comments and blank lines).
        /// </summary>
        /// <param name="code">The C# code to analyze</param>
        /// <returns>Number of non-empty, non-comment lines</returns>
        public static int CountCodeLines(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return 0;

            string[] lines = code.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
            int count = 0;

            bool inMultilineComment = false;

            foreach (string line in lines)
            {
                string trimmed = line.Trim();

                // Skip empty lines
                if (string.IsNullOrWhiteSpace(trimmed))
                    continue;

                // Handle multiline comments
                if (inMultilineComment)
                {
                    if (trimmed.Contains("*/"))
                    {
                        inMultilineComment = false;
                    }
                    continue;
                }

                // Check for start of multiline comment
                if (trimmed.StartsWith("/*"))
                {
                    if (!trimmed.Contains("*/"))
                    {
                        inMultilineComment = true;
                    }
                    continue;
                }

                // Skip single-line comments
                if (trimmed.StartsWith("//"))
                    continue;

                count++;
            }

            return count;
        }

        /// <summary>
        /// Cleans up code by removing extra whitespace and formatting issues.
        /// </summary>
        /// <param name="code">The code to clean</param>
        /// <returns>Cleaned code</returns>
        public static string CleanCode(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return code;

            // Remove carriage returns
            code = code.Replace("\r\n", "\n").Replace("\r", "\n");

            // Trim leading/trailing whitespace
            code = code.Trim();

            return code;
        }
    }
}
