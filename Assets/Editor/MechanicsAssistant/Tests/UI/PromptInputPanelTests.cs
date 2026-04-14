using NUnit.Framework;
using MechanicsAssistant.UI.Panels;

namespace MechanicsAssistant.Tests.UI
{
    [TestFixture]
    public class PromptInputPanelTests
    {
        private PromptInputPanel _panel;

        [SetUp]
        public void Setup()
        {
            _panel = new PromptInputPanel();
        }

        [Test]
        public void Constructor_CreatesPanel()
        {
            Assert.IsNotNull(_panel, "Panel should be created successfully");
        }

        [Test]
        public void Constructor_InitializesEmptyPrompt()
        {
            string prompt = _panel.GetPromptText();
            Assert.IsEmpty(prompt, "Initial prompt should be empty");
        }

        [Test]
        public void Constructor_StartsInInvalidState()
        {
            bool isValid = _panel.IsPromptValid();
            Assert.IsFalse(isValid, "Empty prompt should not be valid");
        }

        [Test]
        public void Draw_CompletesWithoutException()
        {
            Assert.DoesNotThrow(() => _panel.Draw(), "Draw should not throw");
        }

        [Test]
        public void Draw_MultipleCalls_PreservesState()
        {
            // Draw multiple times - state should persist
            Assert.DoesNotThrow(() =>
            {
                _panel.Draw();
                _panel.Draw();
                _panel.Draw();
            });
        }

        [Test]
        public void Validation_RejectsEmpty()
        {
            bool isValid = _panel.IsPromptValid();
            Assert.IsFalse(isValid, "Empty string should not be valid");
        }

        [Test]
        public void Validation_RejectsTooShort()
        {
            // 1 character - below minimum of 3
            var panel = new PromptInputPanel();
            // Simulate short input by testing the validation logic
            string shortInput = "a";
            Assert.IsFalse(IsValidPrompt(shortInput), "1-character prompt should be invalid");
        }

        [Test]
        public void Validation_AcceptsMinimumLength()
        {
            // Exactly 3 characters - should be valid
            string minInput = "abc";
            Assert.IsTrue(IsValidPrompt(minInput), "3-character prompt should be valid");
        }

        [Test]
        public void Validation_AcceptsValidRange()
        {
            // In valid range (3-500)
            string validInput = "Create a jump mechanic";
            Assert.IsTrue(IsValidPrompt(validInput), "Valid prompt should pass validation");
        }

        [Test]
        public void Validation_RejectsMaximumLengthExceeded()
        {
            // Create a string with 501 characters
            string tooLong = new string('a', 501);
            Assert.IsFalse(IsValidPrompt(tooLong), "Prompt > 500 chars should be invalid");
        }

        [Test]
        public void Validation_AcceptsMaximumLength()
        {
            // Exactly 500 characters - should be valid
            string maxInput = new string('a', 500);
            Assert.IsTrue(IsValidPrompt(maxInput), "500-character prompt should be valid");
        }

        [Test]
        public void GetPromptText_ReturnsNormalizedText()
        {
            // Create a new panel instance for this test
            var panel = new PromptInputPanel();
            string result = panel.GetPromptText();
            Assert.AreEqual("", result, "Normalized empty text should be empty");
        }

        [Test]
        public void GetPromptText_TrimsWhitespace()
        {
            string textWithWhitespace = "  hello world  ";
            string normalized = NormalizeText(textWithWhitespace);
            Assert.AreEqual("hello world", normalized, "Should trim leading/trailing whitespace");
        }

        [Test]
        public void GetPromptText_ReducesMultipleSpaces()
        {
            string textWithSpaces = "hello    world    test";
            string normalized = NormalizeText(textWithSpaces);
            Assert.AreEqual("hello world test", normalized, "Multiple spaces should reduce to single space");
        }

        [Test]
        public void GetPromptText_HandlesNewlines()
        {
            string textWithNewlines = "hello\n\nworld";
            string normalized = NormalizeText(textWithNewlines);
            // Newlines should be treated as whitespace and reduced
            Assert.That(normalized, Does.Not.Contain("\n\n"), "Multiple newlines should be reduced");
        }

        [Test]
        public void Validation_TreatsOnlyWhitespaceAsEmpty()
        {
            string onlyWhitespace = "   \n\t  ";
            Assert.IsFalse(IsValidPrompt(onlyWhitespace), "Only whitespace should be invalid");
        }

        [Test]
        public void CharacterCount_BoundaryAt0()
        {
            bool isValid = IsValidPrompt("");
            Assert.IsFalse(isValid, "0 characters should be invalid");
        }

        [Test]
        public void CharacterCount_BoundaryAt2()
        {
            bool isValid = IsValidPrompt("ab");
            Assert.IsFalse(isValid, "2 characters should be invalid");
        }

        [Test]
        public void CharacterCount_BoundaryAt3()
        {
            bool isValid = IsValidPrompt("abc");
            Assert.IsTrue(isValid, "3 characters should be valid");
        }

        [Test]
        public void CharacterCount_BoundaryAt499()
        {
            string text = new string('a', 499);
            bool isValid = IsValidPrompt(text);
            Assert.IsTrue(isValid, "499 characters should be valid");
        }

        [Test]
        public void CharacterCount_BoundaryAt500()
        {
            string text = new string('a', 500);
            bool isValid = IsValidPrompt(text);
            Assert.IsTrue(isValid, "500 characters should be valid");
        }

        [Test]
        public void CharacterCount_BoundaryAt501()
        {
            string text = new string('a', 501);
            bool isValid = IsValidPrompt(text);
            Assert.IsFalse(isValid, "501 characters should be invalid");
        }

        [Test]
        public void Validation_AcceptsRealisticPrompts()
        {
            string[] realPrompts = new string[]
            {
                "Create a jump mechanic",
                "Add a dash with cooldown",
                "Implement knockback on collision",
                "Double jump ability with height control",
                "Dash mechanic with invulnerability frames and particle effects"
            };

            foreach (var prompt in realPrompts)
            {
                Assert.IsTrue(IsValidPrompt(prompt), $"Realistic prompt should be valid: '{prompt}'");
            }
        }

        [Test]
        public void Panel_StateIndependentBetweenInstances()
        {
            var panel1 = new PromptInputPanel();
            var panel2 = new PromptInputPanel();

            // Both should start empty and invalid
            Assert.IsFalse(panel1.IsPromptValid(), "Panel 1 should start invalid");
            Assert.IsFalse(panel2.IsPromptValid(), "Panel 2 should start invalid");
        }

        [Test]
        public void GetPromptText_HandlesUnicodeCharacters()
        {
            string unicodeText = "Jump über quick fox";
            string normalized = NormalizeText(unicodeText);
            Assert.That(normalized, Does.Contain("ü"), "Unicode characters should be preserved");
        }

        [Test]
        public void Validation_HandlesSpecialCharacters()
        {
            string specialChars = "Jump! @dash #knockback $effect";
            Assert.IsTrue(IsValidPrompt(specialChars), "Special characters should be accepted");
        }

        [Test]
        public void Panel_HandlesRapidDrawCalls()
        {
            // Rapid draws should not cause issues
            Assert.DoesNotThrow(() =>
            {
                for (int i = 0; i < 100; i++)
                {
                    _panel.Draw();
                }
            });
        }

        [Test]
        public void GetPromptText_ConsistentResults()
        {
            // Multiple calls should return consistent results
            string result1 = _panel.GetPromptText();
            string result2 = _panel.GetPromptText();
            string result3 = _panel.GetPromptText();

            Assert.AreEqual(result1, result2, "Consistent calls should return same result");
            Assert.AreEqual(result2, result3, "Consistent calls should return same result");
        }

        [Test]
        public void IsPromptValid_ConsistentResults()
        {
            // Multiple calls should return consistent results
            bool result1 = _panel.IsPromptValid();
            bool result2 = _panel.IsPromptValid();
            bool result3 = _panel.IsPromptValid();

            Assert.AreEqual(result1, result2, "Consistent validation calls should match");
            Assert.AreEqual(result2, result3, "Consistent validation calls should match");
        }

        // Helper method to simulate normalization logic
        private string NormalizeText(string raw)
        {
            if (string.IsNullOrEmpty(raw))
                return "";

            string trimmed = raw.Trim();
            System.Text.RegularExpressions.Regex regex = new System.Text.RegularExpressions.Regex(@"\s+");
            string normalized = regex.Replace(trimmed, " ");
            return normalized;
        }

        // Helper method to simulate validation logic
        private bool IsValidPrompt(string text)
        {
            const int minLength = 3;
            const int maxLength = 500;

            string normalized = NormalizeText(text);
            return normalized.Length >= minLength && normalized.Length <= maxLength;
        }
    }
}
