using NUnit.Framework;
using System.Threading.Tasks;
using System.Collections.Generic;
using MechanicsAssistant.LLM;

namespace MechanicsAssistant.Tests.LLM
{
    [TestFixture]
    public class OllamaProviderTests
    {
        private OllamaProvider _provider;

        [SetUp]
        public void Setup()
        {
            _provider = new OllamaProvider("http://localhost:11434", "mistral");
        }

        [Test]
        public void OllamaProvider_IsInitialized()
        {
            Assert.IsNotNull(_provider);
            Assert.AreEqual("ollama", _provider.ProviderName);
        }

        [Test]
        public void OllamaProvider_HasDefaultEndpoint()
        {
            Assert.AreEqual("http://localhost:11434", _provider.EndpointUrl);
        }

        [Test]
        public void OllamaProvider_DefaultModel_IsMistral()
        {
            Assert.AreEqual("mistral", _provider.ModelName);
        }

        [Test]
        public async Task OllamaProvider_CanCheckConnection()
        {
            var isConnected = await _provider.CheckConnectionAsync();
            Assert.IsNotNull(isConnected);
        }

        [Test]
        public async Task OllamaProvider_GenerateMechanic_ReturnsValidCode()
        {
            var prompt = "Create a simple jump mechanic";
            var context = "public class Jump : MonoBehaviour {}";

            var result = await _provider.GenerateMechanic(prompt, context);

            Assert.IsNotNull(result);
            Assert.IsNotEmpty(result);
        }

        [Test]
        public async Task OllamaProvider_HandlesMissingOllamaGracefully()
        {
            var provider = new OllamaProvider("http://localhost:9999", "mistral");
            var isConnected = await provider.CheckConnectionAsync();

            Assert.IsFalse(isConnected, "Should gracefully handle connection failure");
        }

        [Test]
        public void OllamaProvider_AllowsModelConfiguration()
        {
            _provider.SetModel("neural-chat");
            Assert.AreEqual("neural-chat", _provider.ModelName);
        }

        [Test]
        public void OllamaProvider_SupportsTemperatureConfig()
        {
            _provider.SetTemperature(0.3f);
            var temperature = _provider.GetTemperature();
            Assert.AreEqual(0.3f, temperature);
        }

        [Test]
        public void OllamaProvider_CostIsZero()
        {
            var cost = _provider.GetEstimatedCostCents(1000);
            Assert.AreEqual(0, cost, "Local Ollama should have zero cost");
        }

        [Test]
        public void OllamaProvider_ReturnsProviderName()
        {
            Assert.AreEqual("ollama", _provider.ProviderName);
        }

        [Test]
        public async Task OllamaProvider_TracksLatency()
        {
            await _provider.GenerateMechanic("test", "context");
            var latency = _provider.GetLastLatencyMs();

            Assert.Greater(latency, 0, "Should track latency");
        }

        [Test]
        public void OllamaProvider_TemperatureClampedTo0_1()
        {
            _provider.SetTemperature(2.0f);
            Assert.AreEqual(1.0f, _provider.GetTemperature(), "Temperature should be clamped to max 1.0");

            _provider.SetTemperature(-0.5f);
            Assert.AreEqual(0.0f, _provider.GetTemperature(), "Temperature should be clamped to min 0.0");
        }
    }
}
