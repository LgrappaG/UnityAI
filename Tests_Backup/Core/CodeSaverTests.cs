using NUnit.Framework;
using System.IO;
using MechanicsAssistant.Core;

namespace MechanicsAssistant.Tests.Core
{
    [TestFixture]
    public class CodeSaverTests
    {
        private string _testDirectory;
        private const string TestCodeContent = @"
using UnityEngine;

public class TestMechanic : MonoBehaviour
{
    void Start()
    {
        Debug.Log(""Test"");
    }
}";

        [SetUp]
        public void Setup()
        {
            // Create temporary test directory
            _testDirectory = Path.Combine(Path.GetTempPath(), "CodeSaverTests_" + System.Guid.NewGuid().ToString());
            Directory.CreateDirectory(_testDirectory);
        }

        [TearDown]
        public void Cleanup()
        {
            // Clean up test directory
            if (Directory.Exists(_testDirectory))
            {
                Directory.Delete(_testDirectory, true);
            }
        }

        [Test]
        public void SaveCode_ValidInput_CreatesFileWithContent()
        {
            // Arrange
            string className = "TestMechanic";
            string category = "Interaction";
            string expectedPath = $"{_testDirectory}/{category}/{className}.cs";

            // Act
            string result = CodeSaver.SaveCode(className, TestCodeContent, category, _testDirectory);

            // Assert
            Assert.IsNotNull(result, "SaveCode should return a file path on success");
            Assert.AreEqual(expectedPath, result, "Returned path should match expected path format");
            Assert.IsTrue(
                File.Exists(result),
                "File should be created at the returned path"
            );
            string savedContent = File.ReadAllText(result);
            Assert.AreEqual(
                TestCodeContent,
                savedContent,
                "Saved file content should match input code exactly"
            );
        }

        [Test]
        public void SaveCode_NullOrEmptyInput_ReturnsNull()
        {
            // Test with null className
            Assert.IsNull(
                CodeSaver.SaveCode(null, TestCodeContent, "Movement", _testDirectory),
                "SaveCode should return null when className is null"
            );

            // Test with empty className
            Assert.IsNull(
                CodeSaver.SaveCode("", TestCodeContent, "Physics", _testDirectory),
                "SaveCode should return null when className is empty"
            );

            // Test with null code
            Assert.IsNull(
                CodeSaver.SaveCode("TestMechanic", null, "Interaction", _testDirectory),
                "SaveCode should return null when code is null"
            );

            // Test with empty code
            Assert.IsNull(
                CodeSaver.SaveCode("TestMechanic", "", "Movement", _testDirectory),
                "SaveCode should return null when code is empty"
            );

            // Test with null category
            Assert.IsNull(
                CodeSaver.SaveCode("TestMechanic", TestCodeContent, null, _testDirectory),
                "SaveCode should return null when category is null"
            );

            // Test with empty category
            Assert.IsNull(
                CodeSaver.SaveCode("TestMechanic", TestCodeContent, "", _testDirectory),
                "SaveCode should return null when category is empty"
            );
        }

        [Test]
        public void ReadCode_ExistingFile_ReturnsContent()
        {
            // Arrange
            string className = "TestMechanic";
            string category = "Physics";

            // Create test file using test directory
            CodeSaver.SaveCode(className, TestCodeContent, category, _testDirectory);
            string filePath = CodeSaver.GetScriptPath(className, category, _testDirectory);

            // Act
            string readContent = CodeSaver.ReadCode(filePath);

            // Assert
            Assert.IsNotNull(readContent, "ReadCode should return content for existing file");
            Assert.AreEqual(
                TestCodeContent,
                readContent,
                "Read content should match saved content exactly"
            );
        }

        [Test]
        public void ReadCode_NonexistentFile_ReturnsNull()
        {
            // Arrange
            string nonexistentPath = "Assets/Scripts/NonExistent/Ghost.cs";

            // Act
            string result = CodeSaver.ReadCode(nonexistentPath);

            // Assert
            Assert.IsNull(
                result,
                "ReadCode should return null for nonexistent files"
            );
        }

        [Test]
        public void DeleteCode_ExistingFile_RemovesFile()
        {
            // Arrange
            string className = "TestMechanic";
            string category = "Movement";
            CodeSaver.SaveCode(className, TestCodeContent, category, _testDirectory);
            string filePath = CodeSaver.GetScriptPath(className, category, _testDirectory);

            Assert.IsTrue(
                File.Exists(filePath),
                "Setup: File should exist before deletion test"
            );

            // Act
            bool deleteResult = CodeSaver.DeleteCode(filePath);

            // Assert
            Assert.IsTrue(
                deleteResult,
                "DeleteCode should return true on successful deletion"
            );
            Assert.IsFalse(
                File.Exists(filePath),
                "File should no longer exist after deletion"
            );
        }

        [Test]
        public void DeleteCode_NonexistentFile_ReturnsFalse()
        {
            // Arrange
            string nonexistentPath = "Assets/Scripts/NonExistent/Ghost.cs";

            // Act
            bool result = CodeSaver.DeleteCode(nonexistentPath);

            // Assert
            Assert.IsFalse(
                result,
                "DeleteCode should return false for nonexistent files"
            );
        }

        [Test]
        public void GetScriptPath_ReturnsCorrectFormat()
        {
            // Test with default root directory
            string className = "ParkourMechanic";
            string category = "Movement";
            string path = CodeSaver.GetScriptPath(className, category);
            Assert.AreEqual(
                "Assets/Scripts/AutoGenerated/Movement/ParkourMechanic.cs",
                path,
                "GetScriptPath should return correctly formatted path with default root"
            );

            // Test with custom base directory
            string customPath = CodeSaver.GetScriptPath(className, category, _testDirectory);
            Assert.AreEqual(
                $"{_testDirectory}/Movement/ParkourMechanic.cs",
                customPath,
                "GetScriptPath should use provided baseDirectory parameter"
            );
        }

        [Test]
        public void ScriptExists_ChecksFilePresence()
        {
            // Arrange
            string className = "ExistingMechanic";
            string category = "Physics";
            CodeSaver.SaveCode(className, TestCodeContent, category, _testDirectory);
            string filePath = CodeSaver.GetScriptPath(className, category, _testDirectory);
            string nonexistentPath = Path.Combine(_testDirectory, "Interaction", "Ghost.cs");

            // Act & Assert
            Assert.IsTrue(
                CodeSaver.ScriptExists(filePath),
                "ScriptExists should return true for existing files"
            );
            Assert.IsFalse(
                CodeSaver.ScriptExists(nonexistentPath),
                "ScriptExists should return false for nonexistent files"
            );
            Assert.IsFalse(
                CodeSaver.ScriptExists(null),
                "ScriptExists should return false for null paths"
            );
            Assert.IsFalse(
                CodeSaver.ScriptExists(""),
                "ScriptExists should return false for empty paths"
            );
        }

        [Test]
        public void GetGeneratedScriptsRoot_ReturnsConstantPath()
        {
            // Act
            string root = CodeSaver.GetGeneratedScriptsRoot();

            // Assert
            Assert.AreEqual(
                "Assets/Scripts/AutoGenerated",
                root,
                "Root path should return the standard auto-generated scripts directory"
            );
        }
    }
}
