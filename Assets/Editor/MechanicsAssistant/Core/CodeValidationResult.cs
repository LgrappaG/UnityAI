using System;
using System.Collections.Generic;

namespace MechanicsAssistant.Core
{
    /// <summary>
    /// Result of code validation with errors and warnings
    /// </summary>
    public class CodeValidationResult
    {
        /// <summary>
        /// Whether code passed validation (no critical errors)
        /// </summary>
        public bool IsValid { get; set; }

        /// <summary>
        /// Critical errors that prevent compilation
        /// </summary>
        public List<string> Errors { get; set; } = new();

        /// <summary>
        /// Warnings about code quality/best practices
        /// </summary>
        public List<string> Warnings { get; set; } = new();
    }
}
