using System.Collections.Generic;
using NUnit.Framework;
using MechanicsAssistant.LLM;

namespace MechanicsAssistant.Tests.Editor
{
    [TestFixture]
    public class OpenAIProviderTests
    {
        private OpenAIProvider _provider;

        [SetUp]
        public void Setup()
        {
            // Use test API key for unit tests
            _provider = new OpenAIProvider("test-key-12345");
        }

        [Test]
        public void ProviderName_ReturnsOpenAI()
        {
            Assert.AreEqual("OpenAI", _provider.ProviderName);
        }

        [Test]
        public void GetAvailableModels_ReturnsList()
        {
            var models = _provider.GetAvailableModels();
            Assert.IsNotNull(models);
            Assert.Contains("gpt-4o", models);
        }

        [Test]
        public void SetModel_UpdatesCurrentModel()
        {
            _provider.SetModel("gpt-4-turbo");
            Assert.AreEqual("gpt-4-turbo", _provider.GetCurrentModel());
        }

        [Test]
        public void GetCurrentModel_ReturnsDefaultInitially()
        {
            Assert.AreEqual("gpt-4o", _provider.GetCurrentModel());
        }

        [Test]
        public void ValidateConnectionAsync_ReturnsTrueWithValidKey()
        {
            var result = _provider.ValidateConnectionAsync().Result;
            Assert.IsTrue(result);
        }

        [Test]
        public void ValidateConnectionAsync_ReturnsFalseWithEmptyKey()
        {
            var provider = new OpenAIProvider("");
            var result = provider.ValidateConnectionAsync().Result;
            Assert.IsFalse(result);
        }

        [Test]
        public void SetModel_IgnoresInvalidModel()
        {
            _provider.SetModel("gpt-4o");
            _provider.SetModel("invalid-model");
            // Current model should still be gpt-4o
            Assert.AreEqual("gpt-4o", _provider.GetCurrentModel());
        }
    }

    [TestFixture]
    public class AnthropicProviderTests
    {
        private AnthropicProvider _provider;

        [SetUp]
        public void Setup()
        {
            // Use test API key for unit tests
            _provider = new AnthropicProvider("test-key-anthropic");
        }

        [Test]
        public void ProviderName_ReturnsAnthropic()
        {
            Assert.AreEqual("Anthropic", _provider.ProviderName);
        }

        [Test]
        public void GetAvailableModels_ReturnsList()
        {
            var models = _provider.GetAvailableModels();
            Assert.IsNotNull(models);
            Assert.Contains("claude-3-5-sonnet-20241022", models);
        }

        [Test]
        public void SetModel_UpdatesCurrentModel()
        {
            _provider.SetModel("claude-opus-4-1-20250805");
            Assert.AreEqual("claude-opus-4-1-20250805", _provider.GetCurrentModel());
        }

        [Test]
        public void GetCurrentModel_ReturnsDefaultInitially()
        {
            Assert.AreEqual("claude-3-5-sonnet-20241022", _provider.GetCurrentModel());
        }

        [Test]
        public void ValidateConnectionAsync_ReturnsTrueWithValidKey()
        {
            var result = _provider.ValidateConnectionAsync().Result;
            Assert.IsTrue(result);
        }

        [Test]
        public void ValidateConnectionAsync_ReturnsFalseWithEmptyKey()
        {
            var provider = new AnthropicProvider("");
            var result = provider.ValidateConnectionAsync().Result;
            Assert.IsFalse(result);
        }

        [Test]
        public void SetModel_IgnoresInvalidModel()
        {
            _provider.SetModel("claude-3-5-sonnet-20241022");
            _provider.SetModel("invalid-model-xyz");
            // Current model should still be claude-3-5-sonnet-20241022
            Assert.AreEqual("claude-3-5-sonnet-20241022", _provider.GetCurrentModel());
        }
    }

    [TestFixture]
    public class ProviderFactoryTests
    {
        [Test]
        public void CreateProvider_WithOpenAI_ReturnsOpenAIProvider()
        {
            var provider = ProviderFactory.CreateProvider("OpenAI", "test-key");
            Assert.IsInstanceOf<OpenAIProvider>(provider);
        }

        [Test]
        public void CreateProvider_WithAnthropic_ReturnsAnthropicProvider()
        {
            var provider = ProviderFactory.CreateProvider("Anthropic", "test-key");
            Assert.IsInstanceOf<AnthropicProvider>(provider);
        }

        [Test]
        public void CreateProvider_WithInvalidProvider_ThrowsException()
        {
            Assert.Throws<ArgumentException>(() =>
                ProviderFactory.CreateProvider("Unknown", "test-key"));
        }

        [Test]
        public void CreateProvider_WithEmptyKey_ThrowsException()
        {
            Assert.Throws<ArgumentException>(() =>
                ProviderFactory.CreateProvider("OpenAI", ""));
        }

        [Test]
        public void GetAvailableProviders_ReturnsArray()
        {
            var providers = ProviderFactory.GetAvailableProviders();
            Assert.AreEqual(2, providers.Length);
            Assert.Contains("OpenAI", providers);
            Assert.Contains("Anthropic", providers);
        }
    }
}
