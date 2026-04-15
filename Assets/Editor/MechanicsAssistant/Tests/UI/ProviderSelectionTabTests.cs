using NUnit.Framework;
using MechanicsAssistant.LLM;
using MechanicsAssistant.UI;

namespace MechanicsAssistant.Tests.UI
{
    [TestFixture]
    public class ProviderSelectionTabTests
    {
        private ProviderSelectionTab _tab;
        private ProviderCostComparator _comparator;

        [SetUp]
        public void Setup()
        {
            _comparator = new ProviderCostComparator();
            _tab = new ProviderSelectionTab(_comparator);
        }

        [Test]
        public void ProviderSelectionTab_InitializesWithComparator()
        {
            Assert.IsNotNull(_tab);
        }

        [Test]
        public void ProviderSelectionTab_DrawsWithoutErrors()
        {
            Assert.DoesNotThrow(() => _tab.Draw());
        }

        [Test]
        public void ProviderSelectionTab_AllowsSelectionModeChange()
        {
            Assert.DoesNotThrow(() =>
            {
                _tab.SetSelectionMode("cost");
                Assert.AreEqual("cost", _tab.GetSelectionMode());
                _tab.SetSelectionMode("speed");
                Assert.AreEqual("speed", _tab.GetSelectionMode());
            });
        }

        [Test]
        public void ProviderSelectionTab_StartsInBalancedMode()
        {
            Assert.AreEqual("balanced", _tab.GetSelectionMode());
        }
    }
}
