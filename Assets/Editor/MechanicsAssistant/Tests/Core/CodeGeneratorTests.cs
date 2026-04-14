using NUnit.Framework;
using MechanicsAssistant.Core;

namespace MechanicsAssistant.Tests.Core
{
    [TestFixture]
    public class CodeGeneratorTests
    {
        private const string SampleCSharpCode = @"
using UnityEngine;

public class TestMechanic : MonoBehaviour
{
    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    void OnTriggerEnter(Collider other)
    {
        Debug.Log(""Triggered"");
    }
}";

        [Test]
        public void ExtractCodeFromMarkdown_WithCSharpCodeBlock_ExtractsCode()
        {
            // Arrange
            string markdown = $@"
Here's the generated mechanic:

```csharp
{SampleCSharpCode}
```

This code implements the mechanic.";

            // Act
            string extracted = CodeGenerator.ExtractCodeFromMarkdown(markdown);

            // Assert
            Assert.IsNotNull(
                extracted,
                "ExtractCodeFromMarkdown should extract code from markdown block"
            );
            Assert.That(
                extracted,
                Contains.Substring("TestMechanic"),
                "Extracted code should contain class name"
            );
            Assert.That(
                extracted,
                Contains.Substring("OnTriggerEnter"),
                "Extracted code should contain method definition"
            );
        }

        [Test]
        public void ExtractCodeFromMarkdown_WithGenericCodeBlock_ExtractsCode()
        {
            // Arrange - Code block without csharp specifier
            string markdown = $@"
Generated code:

```
{SampleCSharpCode}
```";

            // Act
            string extracted = CodeGenerator.ExtractCodeFromMarkdown(markdown);

            // Assert
            Assert.IsNotNull(
                extracted,
                "ExtractCodeFromMarkdown should extract code from generic code block"
            );
            Assert.That(
                extracted,
                Contains.Substring("public class TestMechanic"),
                "Extracted code should contain full class declaration"
            );
        }

        [Test]
        public void ExtractCodeFromMarkdown_WithoutMarkdownBlock_FallsBackToRaw()
        {
            // Arrange - Raw C# code without markdown wrapping
            string rawCode = $@"using UnityEngine;

public class FallbackMechanic : MonoBehaviour
{{
    void Update() {{ }}
}}";

            // Act
            string extracted = CodeGenerator.ExtractCodeFromMarkdown(rawCode);

            // Assert
            Assert.IsNotNull(
                extracted,
                "ExtractCodeFromMarkdown should return raw code if it looks like C#"
            );
            Assert.AreEqual(
                rawCode.Trim(),
                extracted,
                "Fallback should return the raw code trimmed"
            );
        }

        [Test]
        public void ExtractCodeFromMarkdown_EmptyOrNotCode_ReturnsNull()
        {
            // Test with empty string
            Assert.IsNull(
                CodeGenerator.ExtractCodeFromMarkdown(""),
                "Empty string should return null"
            );

            // Test with null
            Assert.IsNull(
                CodeGenerator.ExtractCodeFromMarkdown(null),
                "Null input should return null"
            );

            // Test with non-code text
            Assert.IsNull(
                CodeGenerator.ExtractCodeFromMarkdown("Just some regular text without code"),
                "Non-code text should return null"
            );
        }

        [Test]
        public void ExtractNamespace_WithNamespaceDeclaration_ReturnsNamespace()
        {
            // Arrange
            string code = @"
using System;
namespace MechanicsAssistant.Generated
{
    public class MyClass { }
}";

            // Act
            string namespaceName = CodeGenerator.ExtractNamespace(code);

            // Assert
            Assert.AreEqual(
                "MechanicsAssistant.Generated",
                namespaceName,
                "Should extract the namespace name correctly"
            );
        }

        [Test]
        public void ExtractNamespace_WithoutNamespace_ReturnsNull()
        {
            // Arrange
            string code = @"
public class MyClass
{
    void Start() { }
}";

            // Act
            string namespaceName = CodeGenerator.ExtractNamespace(code);

            // Assert
            Assert.IsNull(
                namespaceName,
                "Should return null when no namespace declaration found"
            );
        }

        [Test]
        public void ExtractClassNames_WithSingleClass_ReturnsClassName()
        {
            // Arrange
            string code = @"
public class ParkourMechanic : MonoBehaviour
{
    void Update() { }
}";

            // Act
            string[] classNames = CodeGenerator.ExtractClassNames(code);

            // Assert
            Assert.AreEqual(1, classNames.Length, "Should find 1 class");
            Assert.AreEqual("ParkourMechanic", classNames[0], "Should extract correct class name");
        }

        [Test]
        public void ExtractClassNames_WithMultipleClasses_ReturnsAllClassNames()
        {
            // Arrange
            string code = @"
public class PhysicsMechanic : MonoBehaviour { }
public class AnimationHelper { }
internal class UtilityClass { }";

            // Act
            string[] classNames = CodeGenerator.ExtractClassNames(code);

            // Assert
            Assert.AreEqual(3, classNames.Length, "Should find 3 classes");
            Assert.Contains("PhysicsMechanic", classNames, "Should include first class");
            Assert.Contains("AnimationHelper", classNames, "Should include second class");
            Assert.Contains("UtilityClass", classNames, "Should include third class");
        }

        [Test]
        public void ExtractClassNames_WithGenericClass_ReturnsClassName()
        {
            // Arrange
            string code = @"
public class GenericMechanic<T> : MonoBehaviour where T : MonoBehaviour { }";

            // Act
            string[] classNames = CodeGenerator.ExtractClassNames(code);

            // Assert
            Assert.AreEqual(1, classNames.Length, "Should find 1 generic class");
            Assert.AreEqual("GenericMechanic", classNames[0], "Should extract generic class name");
        }

        [Test]
        public void CountCodeLines_CountsNonCommentLines()
        {
            // Arrange
            string code = @"
using UnityEngine;

public class Test
{
    // This is a comment
    void Start()
    {
        Debug.Log(""Hello"");
    }
}";

            // Act
            int lineCount = CodeGenerator.CountCodeLines(code);

            // Assert
            Assert.Greater(
                lineCount,
                0,
                "Should count non-empty lines"
            );
            // Single-line comments and empty lines should be excluded
            Assert.Less(
                lineCount,
                code.Split('\n').Length,
                "Line count should exclude comments and blank lines"
            );
        }

        [Test]
        public void CountCodeLines_SkipsSingleLineComments()
        {
            // Arrange
            string code = @"
int x = 5; // Comment
// Full line comment
int y = 10;";

            // Act
            int lineCount = CodeGenerator.CountCodeLines(code);

            // Assert
            Assert.AreEqual(2, lineCount, "Should count 2 code lines, excluding comments");
        }

        [Test]
        public void CountCodeLines_SkipsMultilineComments()
        {
            // Arrange
            string code = @"
int x = 5;
/* Multi-line
   comment here */
int y = 10;";

            // Act
            int lineCount = CodeGenerator.CountCodeLines(code);

            // Assert
            Assert.AreEqual(2, lineCount, "Should count 2 code lines, excluding multiline comment");
        }

        [Test]
        public void CleanCode_RemovesExtraWhitespace()
        {
            // Arrange
            string codeWithWhitespace = @"

using UnityEngine;

public class Test { }

";

            // Act
            string cleaned = CodeGenerator.CleanCode(codeWithWhitespace);

            // Assert
            Assert.IsFalse(
                cleaned.StartsWith("\n"),
                "Cleaned code should not start with newlines"
            );
            Assert.IsFalse(
                cleaned.EndsWith("\n"),
                "Cleaned code should not end with newlines"
            );
            Assert.That(
                cleaned,
                Contains.Substring("using UnityEngine"),
                "Cleaned code should preserve content"
            );
        }

        [Test]
        public void CleanCode_NormalizesLineEndings()
        {
            // Arrange - Mix of different line endings
            string codeWithMixedEndings = "line1\r\nline2\rline3\nline4";

            // Act
            string cleaned = CodeGenerator.CleanCode(codeWithMixedEndings);

            // Assert
            Assert.IsFalse(
                cleaned.Contains("\r\n"),
                "Cleaned code should normalize Windows line endings"
            );
            Assert.IsFalse(
                cleaned.Contains("\r"),
                "Cleaned code should normalize Mac line endings"
            );
        }
    }
}
