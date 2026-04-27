using NUnit.Framework;
using System.Collections.Generic;
using MechanicsAssistant.LLM;

namespace MechanicsAssistant.Tests.LLM
{
    [TestFixture]
    public class ProviderCostComparatorTests
    {
        private ProviderCostComparator _comparator;
        private MockProvider _openaiProvider;
        private MockProvider _anthropicProvider;
        private MockProvider _ollamaProvider;

        [SetUp]
        public void Setup()
        {
            _openaiProvider = new MockProvider("openai");
            _anthropicProvider = new MockProvider("anthropic");
            _ollamaProvider = new MockProvider("ollama");

            _comparator = new ProviderCostComparator(_openaiProvider, _anthropicProvider, _ollamaProvider);
        }

        [Test]
        public void Comparator_SelectsCheapestProvider()
        {
            var cheapest = _comparator.SelectCheapestProvider(1000, 500);
            Assert.AreEqual("ollama", cheapest.ProviderName, "Ollama should be cheapest");
        }

        [Test]
        public void Comparator_ComparesCostAcrossProviders()
        {
            var comparison = _comparator.GetCostComparison(1000, 500);

            Assert.AreEqual(3, comparison.Count, "Should compare all 3 providers");
            Assert.Greater(comparison["openai"].CostDollars, 0);
            Assert.Greater(comparison["anthropic"].CostDollars, 0);
            Assert.AreEqual(0, comparison["ollama"].CostDollars);
        }

        [Test]
        public void Comparator_ReturnsLowestCost()
        {
            var (provider, cost) = _comparator.GetCheapestOption(1000, 500);
            Assert.AreEqual("ollama", provider);
            Assert.AreEqual(0, cost);
        }

        [Test]
        public void Comparator_AddsProviders()
        {
            var newProvider = new MockProvider("custom");
            _comparator.AddProvider(newProvider);

            var providers = _comparator.GetProviders();
            Assert.AreEqual(4, providers.Count);
        }

        [Test]
        public void Comparator_NoDuplicateProviders()
        {
            var duplicate = new MockProvider("openai");
            _comparator.AddProvider(duplicate);

            var providers = _comparator.GetProviders();
            Assert.AreEqual(3, providers.Count, "Should not add duplicate");
        }

        [Test]
        public void Comparator_ShowsCostSavingsOllamaVsOpenAI()
        {
            var (cheapest, cheapestCost) = _comparator.GetCheapestOption(1000, 500);
            var comparison = _comparator.GetCostComparison(1000, 500);

            var openaiCost = comparison["openai"].CostDollars;
            var savings = openaiCost - cheapestCost;

            Assert.Greater(savings, 0, "Should show savings using local Ollama");
        }

        [Test]
        public void Comparator_MultipleSelectCalls()
        {
            var provider1 = _comparator.SelectCheapestProvider(1000, 500);
            var provider2 = _comparator.SelectCheapestProvider(2000, 1000);
            var provider3 = _comparator.SelectCheapestProvider(100, 50);

            // All should use same cheapest provider
            Assert.AreEqual(provider1.ProviderName, provider2.ProviderName);
            Assert.AreEqual(provider2.ProviderName, provider3.ProviderName);
        }

        [Test]
        public void Comparator_EmptyProviderListThrows()
        {
            var comparator = new ProviderCostComparator();
            Assert.Throws<System.Exception>(() =>
                comparator.SelectCheapestProvider(1000, 500)
            );
        }

        [Test]
        public void Comparator_LargeTokenCountsHandled()
        {
            var (provider, cost) = _comparator.GetCheapestOption(100000, 50000);
            Assert.Greater(cost, 0);
        }

        [Test]
        public void Comparator_ZeroTokensHandled()
        {
            var (provider, cost) = _comparator.GetCheapestOption(0, 0);
            Assert.AreEqual(0, cost);
        }
    }

    // Mock provider for testing
    public class MockProvider : ILLMProvider
    {
        private string _name;

        public MockProvider(string name)
        {
            _name = name;
        }

        public string ProviderName => _name;

        public int GetEstimatedCostCents(int tokenCount)
        {
            return _name switch
            {
                "openai" => 5,
                "anthropic" => 3,
                "ollama" => 0,
                _ => 1
            };
        }

        public async System.Threading.Tasks.Task<string> GenerateMechanic(string enrichedPrompt, string category)
        {
            return "mock code";
        }
    }
}
