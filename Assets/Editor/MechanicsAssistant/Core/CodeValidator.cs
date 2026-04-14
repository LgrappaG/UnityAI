using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace MechanicsAssistant.Core
{
    /// <summary>
    /// Validates generated C# code for syntax, safety, and best practices
    /// </summary>
    public class CodeValidator
    {
        // Cached compiled regex patterns for performance
        private static readonly Regex MonoBehaviourRegex = new(@"public\s+class\s+\w+(?:<[^>]+>)?\s*:\s*MonoBehaviour", RegexOptions.Compiled);
        private static readonly Regex UnsafeRegex = new(@"\bunsafe\b", RegexOptions.Compiled);
        private static readonly Regex UsingRegex = new(@"using\s+([a-zA-Z0-9\.]+);", RegexOptions.Compiled);
        private static readonly Regex GetComponentRegex = new(@"GetComponent<([^>]+)>\(\)\.\w+", RegexOptions.Compiled);
        private static readonly Regex AnimatorStringRegex = new(@"animator\.Set(Trigger|Bool|Integer|Float)\(\s*""", RegexOptions.Compiled);
        private static readonly Regex DestroyInUpdateRegex = new(@"void\s+Update\s*\(\)[^}]*Destroy", RegexOptions.Multiline | RegexOptions.Singleline | RegexOptions.Compiled);
        private static readonly Regex DestroyImmediateInUpdateRegex = new(@"void\s+Update\s*\(\)[^}]*DestroyImmediate", RegexOptions.Multiline | RegexOptions.Singleline | RegexOptions.Compiled);
        private static readonly Regex MagicNumbersRegex = new(@"(?<=[^\w])[5-9][0-9]{2,}(?=[^\w])|(?<=[^\w])1[0-9]{3,}(?=[^\w])", RegexOptions.Compiled);
        private static readonly Regex EmptyMethodRegex = new(@"(void|bool|int|float)\s+\w+\s*\([^)]*\)\s*{\s*}", RegexOptions.Compiled);
        private static readonly Regex FieldDeclarationRegex = new(@"(private|public)\s+(\w+)\s+(\w+)\s*=", RegexOptions.Compiled);
        private static readonly Regex VelocityInUpdateRegex = new(@"void\s+Update\s*\(\)[^}]*rigidbody\.velocity\s*=", RegexOptions.Multiline | RegexOptions.Singleline | RegexOptions.Compiled);

        /// <summary>
        /// Validate generated code
        /// </summary>
        public CodeValidationResult Validate(string code)
        {
            var result = new CodeValidationResult { IsValid = true };

            if (string.IsNullOrEmpty(code))
            {
                result.Errors.Add("Code cannot be empty");
                result.IsValid = false;
                return result;
            }

            // Check 1: Must declare a public class inheriting MonoBehaviour
            if (!MonoBehaviourRegex.IsMatch(code))
            {
                result.Errors.Add("Must declare a public class inheriting from MonoBehaviour");
                result.IsValid = false;
            }

            // Check 2: Brace matching (filter out strings first to avoid false positives)
            var codeWithoutStrings = Regex.Replace(code, @"""[^""]*""", "");
            var codeWithoutComments = Regex.Replace(codeWithoutStrings, @"//.*?$", "", RegexOptions.Multiline);
            int openBraces = codeWithoutComments.Count(c => c == '{');
            int closeBraces = codeWithoutComments.Count(c => c == '}');
            if (openBraces != closeBraces)
            {
                result.Errors.Add($"Mismatched braces: {openBraces} open, {closeBraces} close");
                result.IsValid = false;
            }

            // Check 3: Valid namespaces only
            var invalidNamespaces = ExtractNamespaces(code)
                .Where(ns => !IsAllowedNamespace(ns))
                .ToList();

            if (invalidNamespaces.Any())
            {
                result.Warnings.Add($"Unexpected namespaces: {string.Join(", ", invalidNamespaces)}");
            }

            // Check 4: No unsafe code blocks
            if (UnsafeRegex.IsMatch(code))
            {
                result.Errors.Add("Unsafe code blocks are not allowed");
                result.IsValid = false;
            }

            // Check 5: Check for dangerous patterns
            ValidateDangerousPatterns(code, result);

            // Check 6: Check best practices
            ValidateBestPractices(code, result);

            return result;
        }

        private List<string> ExtractNamespaces(string code)
        {
            var namespaces = new List<string>();
            var matches = UsingRegex.Matches(code);
            foreach (Match match in matches)
            {
                namespaces.Add(match.Groups[1].Value);
            }
            return namespaces;
        }

        private bool IsAllowedNamespace(string ns)
        {
            var allowed = new[]
            {
                "UnityEngine",
                "System",
                "System.Collections",
                "System.Collections.Generic",
                "Mechanics",
                "MechanicsAssistant"
            };

            return allowed.Any(a => ns.StartsWith(a));
        }

        private void ValidateDangerousPatterns(string code, CodeValidationResult result)
        {
            // Pattern 1: Direct Rigidbody.velocity assignment inside Update (should be in FixedUpdate)
            if (VelocityInUpdateRegex.IsMatch(code))
            {
                result.Warnings.Add("Setting Rigidbody.velocity should be in FixedUpdate(), not Update()");
            }

            // Pattern 2: Missing null check before component access
            var getComponentCalls = GetComponentRegex.Matches(code);
            if (getComponentCalls.Count > 0)
            {
                result.Warnings.Add("GetComponent().Method calls should null-check the result first");
            }

            // Pattern 3: Using animator with string instead of hash
            if (AnimatorStringRegex.IsMatch(code))
            {
                result.Warnings.Add("Use Animator.StringToHash() instead of string literals for better performance");
            }

            // Pattern 4: Destroy/DestroyImmediate in Update (with proper multiline support)
            if (DestroyInUpdateRegex.IsMatch(code) || DestroyImmediateInUpdateRegex.IsMatch(code))
            {
                result.Warnings.Add("Avoid Destroy/DestroyImmediate in Update() - can cause performance issues");
            }
        }

        private void ValidateBestPractices(string code, CodeValidationResult result)
        {
            // Practice 1: Check for magic numbers in physics (improved regex with word boundaries)
            var magicNumbers = MagicNumbersRegex.Matches(code);
            if (magicNumbers.Count > 3)
            {
                result.Warnings.Add("Multiple large magic numbers found - consider using constants");
            }

            // Practice 2: Check for empty methods
            if (EmptyMethodRegex.IsMatch(code))
            {
                result.Warnings.Add("Empty method found - remove unused methods");
            }

            // Practice 3: Check for excessive fields
            var variableDeclarations = FieldDeclarationRegex.Matches(code);
            if (variableDeclarations.Count > 5)
            {
                result.Warnings.Add($"Many fields declared ({variableDeclarations.Count}) - ensure all are used");
            }
        }
    }
}
