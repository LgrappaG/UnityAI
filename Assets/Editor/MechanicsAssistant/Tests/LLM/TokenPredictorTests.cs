using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using MechanicsAssistant.LLM;

namespace MechanicsAssistant.Tests.LLM
{
    [TestFixture]
    public class TokenPredictorTests
    {
        private TokenPredictor _predictor;

        [SetUp]
        public void Setup()
        {
            _predictor = new TokenPredictor();
        }

        [Test]
        public void TokenPredictor_EstimatesEnglishText()
        {
            var text = "The quick brown fox jumps over the lazy dog";
            var tokens = _predictor.EstimateTokens(text);

            Assert.Greater(tokens, 5);
            Assert.Less(tokens, 20);
        }

        [Test]
        public void TokenPredictor_CountsCodeAccurately()
        {
            var code = @"
public class Jump : MonoBehaviour {
    public float jumpForce = 5f;

    void Start() {
        GetComponent<Rigidbody>().velocity = Vector3.up * jumpForce;
    }
}";
            var tokens = _predictor.EstimateTokens(code);

            Assert.Greater(tokens, 30);
            Assert.Less(tokens, 100);
        }

        [Test]
        public void TokenPredictor_EmptyString_IsZero()
        {
            var tokens = _predictor.EstimateTokens("");
            Assert.AreEqual(0, tokens);
        }

        [Test]
        public void TokenPredictor_EstimatesPromptWithContext()
        {
            var prompt = "Create a jump mechanic";
            var context = "public class Jump : MonoBehaviour {}";

            var estimatedTotal = _predictor.EstimateTokensForGeneration(prompt, context);

            Assert.Greater(estimatedTotal, 10);
        }

        [Test]
        public void TokenPredictor_PredictsCostForOpenAI()
        {
            int inputTokens = 1000;
            int outputTokens = 500;

            var costCents = _predictor.EstimateCostCents("gpt-4o", inputTokens, outputTokens);

            Assert.Greater(costCents, 3);
            Assert.Less(costCents, 6);
        }

        [Test]
        public void TokenPredictor_PredictsCostForAnthropic()
        {
            int inputTokens = 1000;
            int outputTokens = 500;

            var costCents = _predictor.EstimateCostCents("claude-3.5-sonnet", inputTokens, outputTokens);

            Assert.Greater(costCents, 8);
            Assert.Less(costCents, 12);
        }

        [Test]
        public void TokenPredictor_PredictsCostForOllama()
        {
            var costCents = _predictor.EstimateCostCents("ollama", 1000, 500);
            Assert.AreEqual(0, costCents, "Ollama is free");
        }

        [Test]
        public void TokenPredictor_HandlesUnicodeCharacters()
        {
            var text = "Hello 世界 🎮 مرحبا";
            var tokens = _predictor.EstimateTokens(text);

            Assert.Greater(tokens, 0);
        }

        [Test]
        public void TokenPredictor_EstimatesResponseTokens()
        {
            var estimatedTokens = _predictor.EstimateResponseTokens(300);
            Assert.Greater(estimatedTokens, 500);
        }
    }
}
