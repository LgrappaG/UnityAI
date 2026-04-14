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
            if (!Regex.IsMatch(code, @"public\s+class\s+\w+\s*:\s*MonoBehaviour"))
            {
                result.Errors.Add("Must declare a public class inheriting from MonoBehaviour");
                result.IsValid = false;
            }

            // Check 2: Brace matching
            int openBraces = code.Count(c => c == '{');
            int closeBraces = code.Count(c => c == '}');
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
            if (Regex.IsMatch(code, @"\bunsafe\b"))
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
            var matches = Regex.Matches(code, @"using\s+([a-zA-Z0-9\.]+);");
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
            // Pattern 1: Direct Rigidbody.velocity assignment outside FixedUpdate
            if (Regex.IsMatch(code, @"rigidbody\.velocity\s*=") &&
                !Regex.IsMatch(code, @"void\s+FixedUpdate\s*\(\)"))
            {
                result.Warnings.Add("Setting Rigidbody.velocity should be in FixedUpdate(), not Update()");
            }

            // Pattern 2: Missing null check before component access
            var getComponentCalls = Regex.Matches(code, @"GetComponent<([^>]+)>\(\)\.\w+");
            if (getComponentCalls.Count > 0)
            {
                result.Warnings.Add("GetComponent().Method calls should null-check the result first");
            }

            // Pattern 3: Using animator with string instead of hash
            if (Regex.IsMatch(code, @"animator\.Set(Trigger|Bool|Integer|Float)\(\s*"""))
            {
                result.Warnings.Add("Use Animator.StringToHash() instead of string literals for better performance");
            }

            // Pattern 4: Destroy/DestroyImmediate in Update
            if (Regex.IsMatch(code, @"void\s+Update\s*\(\).*?Destroy") ||
                Regex.IsMatch(code, @"void\s+Update\s*\(\).*?DestroyImmediate"))
            {
                result.Warnings.Add("Avoid Destroy/DestroyImmediate in Update() - can cause performance issues");
            }
        }

        private void ValidateBestPractices(string code, CodeValidationResult result)
        {
            // Practice 1: Check for magic numbers in physics
            var magicNumbers = Regex.Matches(code, @"(?<![0-9])[5-9][0-9]{2,}|1[0-9]{3,}");
            if (magicNumbers.Count > 3)
            {
                result.Warnings.Add("Multiple large magic numbers found - consider using constants");
            }

            // Practice 2: Check for empty methods
            if (Regex.IsMatch(code, @"(void|bool|int|float)\s+\w+\s*\([^)]*\)\s*{\s*}"))
            {
                result.Warnings.Add("Empty method found - remove unused methods");
            }

            // Practice 3: Check for excessive fields
            var variableDeclarations = Regex.Matches(code, @"(private|public)\s+(\w+)\s+(\w+)\s*=");
            if (variableDeclarations.Count > 5)
            {
                result.Warnings.Add($"Many fields declared ({variableDeclarations.Count}) - ensure all are used");
            }
        }
    }
}
