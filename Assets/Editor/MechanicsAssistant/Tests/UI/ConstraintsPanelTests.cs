using NUnit.Framework;
using MechanicsAssistant.UI;
using MechanicsAssistant.GOAP;

namespace MechanicsAssistant.Tests.UI
{
    [TestFixture]
    public class ConstraintsPanelTests
    {
        private ConstraintsPanel _panel;

        [SetUp]
        public void Setup()
        {
            _panel = new ConstraintsPanel();
        }

        [Test]
        public void ConstraintsPanel_Creates_WithDefaults()
        {
            Assert.IsNotNull(_panel);
            Assert.AreEqual(1000, _panel.MaxCostCents);  // $10 default
            Assert.IsNull(_panel.PreferredProvider);
            Assert.IsFalse(_panel.SkipOptimize);
        }

        [Test]
        public void ConstraintsPanel_UpdatesCostBudget()
        {
            _panel.SetMaxCostCents(500);
            Assert.AreEqual(500, _panel.MaxCostCents);
        }

        [Test]
        public void ConstraintsPanel_UpdatesProviderSelection()
        {
            _panel.SetPreferredProvider("anthropic");
            Assert.AreEqual("anthropic", _panel.PreferredProvider);
        }

        [Test]
        public void ConstraintsPanel_ToggleSkipOptimize()
        {
            _panel.SetSkipOptimize(true);
            Assert.IsTrue(_panel.SkipOptimize);
        }

        [Test]
        public void ConstraintsPanel_CreatesUserConstraints()
        {
            _panel.SetMaxCostCents(500);
            _panel.SetPreferredProvider("openai");
            _panel.SetSkipOptimize(true);

            var constraints = _panel.GetConstraints();

            Assert.AreEqual(500, constraints.MaxCostCents);
            Assert.AreEqual("openai", constraints.PreferredProvider);
            Assert.IsTrue(constraints.SkipOptimize);
        }

        [Test]
        public void ConstraintsPanel_ValidatesCostBudget_Negative()
        {
            _panel.SetMaxCostCents(-1);
            Assert.IsFalse(_panel.IsValid());
        }

        [Test]
        public void ConstraintsPanel_AllowsZeroCost()
        {
            _panel.SetMaxCostCents(0);
            Assert.IsTrue(_panel.IsValid());
        }

        [Test]
        public void ConstraintsPanel_UpdatesCustomStepOrder()
        {
            var order = new[] { "Validate", "Generate", "Attach" };
            _panel.SetCustomStepOrder(order);

            var constraints = _panel.GetConstraints();
            Assert.AreEqual(order, constraints.CustomStepOrder);
        }

        [Test]
        public void ConstraintsPanel_ResetToDefaults()
        {
            _panel.SetMaxCostCents(100);
            _panel.SetSkipOptimize(true);
            _panel.ResetToDefaults();

            Assert.AreEqual(1000, _panel.MaxCostCents);
            Assert.IsFalse(_panel.SkipOptimize);
            Assert.IsNull(_panel.PreferredProvider);
        }

        [Test]
        public void ConstraintsPanel_AllowsLargeCostBudget()
        {
            _panel.SetMaxCostCents(100000);  // $1000
            Assert.IsTrue(_panel.IsValid());
            Assert.AreEqual(100000, _panel.MaxCostCents);
        }
    }
}
