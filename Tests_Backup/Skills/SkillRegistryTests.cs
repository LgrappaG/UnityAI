using NUnit.Framework;
using System.Collections.Generic;
using System.Threading.Tasks;
using MechanicsAssistant.Skills;

namespace MechanicsAssistant.Tests.Skills
{
    [TestFixture]
    public class SkillRegistryTests
    {
        private SkillRegistry _registry;

        [SetUp]
        public void Setup()
        {
            _registry = new SkillRegistry();
        }

        [Test]
        public void SkillRegistry_RegisterSkill_Stores()
        {
            var mockSkill = new MockSkill();
            _registry.Register(mockSkill);

            Assert.IsTrue(_registry.Contains("MockSkill"));
        }

        [Test]
        public void SkillRegistry_GetSkill_Retrieves()
        {
            var mockSkill = new MockSkill();
            _registry.Register(mockSkill);

            var retrieved = _registry.Get("MockSkill");

            Assert.AreEqual(mockSkill, retrieved);
        }

        [Test]
        public void SkillRegistry_GetAll_ReturnsAllSkills()
        {
            var skill1 = new MockSkill { SkillName = "Skill1" };
            var skill2 = new MockSkill { SkillName = "Skill2" };

            _registry.Register(skill1);
            _registry.Register(skill2);

            var all = _registry.GetAll();

            Assert.AreEqual(2, all.Count);
        }

        [Test]
        public void SkillRegistry_Unregister_Removes()
        {
            var mockSkill = new MockSkill();
            _registry.Register(mockSkill);

            _registry.Unregister("MockSkill");

            Assert.IsFalse(_registry.Contains("MockSkill"));
        }

        [Test]
        public void SkillRegistry_Clear_RemovesAll()
        {
            _registry.Register(new MockSkill { SkillName = "Skill1" });
            _registry.Register(new MockSkill { SkillName = "Skill2" });

            _registry.Clear();

            Assert.AreEqual(0, _registry.GetAll().Count);
        }

        private class MockSkill : ISkill
        {
            public string SkillName { get; set; } = "MockSkill";
            public string Description => "Mock skill";
            public bool IsOptional => false;
            public int EstimatedCostCents => 0;

            public bool CanExecute(SkillContext context) => true;
            public async System.Threading.Tasks.Task<SkillResult> ExecuteAsync(SkillContext context)
            {
                return new SkillResult { Success = true };
            }
            public void ApplyEffects(SkillContext context) { }
        }
    }
}
