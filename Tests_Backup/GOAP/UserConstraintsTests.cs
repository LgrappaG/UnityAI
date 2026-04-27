using NUnit.Framework;
using UnityEngine;
using MechanicsAssistant.GOAP;

namespace MechanicsAssistant.Tests.GOAP
{
    [TestFixture]
    public class UserConstraintsTests
    {
        [Test]
        public void UserConstraints_NoArgs_CreatesValidDefaults()
        {
            var constraints = new UserConstraints();

            Assert.IsTrue(constraints.IsValid());
            Assert.AreEqual(int.MaxValue, constraints.MaxCostCents);
            Assert.IsNull(constraints.PreferredProvider);
            Assert.IsFalse(constraints.SkipOptimize);
        }

        [Test]
        public void UserConstraints_WithCostBudget_TracksMaxCost()
        {
            var constraints = new UserConstraints { MaxCostCents = 500 };

            Assert.IsTrue(constraints.HasCostBudget);
            Assert.AreEqual(500, constraints.MaxCostCents);
        }

        [Test]
        public void UserConstraints_WithProvider_StoresPreference()
        {
            var constraints = new UserConstraints { PreferredProvider = "anthropic" };

            Assert.AreEqual("anthropic", constraints.PreferredProvider);
        }

        [Test]
        public void UserConstraints_WithSkipOptimize_MarksOptimizeSkipped()
        {
            var constraints = new UserConstraints { SkipOptimize = true };

            Assert.IsTrue(constraints.SkipOptimize);
        }

        [Test]
        public void UserConstraints_WithCustomStepOrder_RespectOrder()
        {
            var customOrder = new[] { "Validate", "Generate", "Attach" };
            var constraints = new UserConstraints { CustomStepOrder = customOrder };

            Assert.AreEqual(customOrder, constraints.GetEffectiveStepOrder());
        }

        [Test]
        public void UserConstraints_WithNegativeCost_IsInvalid()
        {
            var constraints = new UserConstraints { MaxCostCents = -1 };

            Assert.IsFalse(constraints.IsValid());
        }

        [Test]
        public void UserConstraints_AllPropertiesSet_IsValid()
        {
            var constraints = new UserConstraints
            {
                MaxCostCents = 500,
                PreferredProvider = "openai",
                SkipOptimize = true,
                CustomStepOrder = new[] { "Generate", "Validate", "Attach" }
            };

            Assert.IsTrue(constraints.IsValid());
            Assert.IsTrue(constraints.HasCostBudget);
        }
    }
}
