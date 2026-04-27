using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MechanicsAssistant.Hooks;

namespace MechanicsAssistant.Tests.Hooks
{
    [TestFixture]
    public class HookRegistryTests
    {
        private HookRegistry _registry;
        private TestHook _hook1;
        private TestHook _hook2;
        private TestHook _hook3;

        [SetUp]
        public void Setup()
        {
            _registry = new HookRegistry();
            _hook1 = new TestHook("Hook1", "Test Hook 1");
            _hook2 = new TestHook("Hook2", "Test Hook 2");
            _hook3 = new TestHook("Hook3", "Test Hook 3");
        }

        // ===== Registration Tests =====

        [Test]
        public void Register_SingleHook()
        {
            _registry.Register(_hook1);
            Assert.AreEqual(1, _registry.Count);
            Assert.IsTrue(_registry.IsRegistered(_hook1));
        }

        [Test]
        public void Register_MultipleHooks()
        {
            _registry.Register(_hook1);
            _registry.Register(_hook2);
            _registry.Register(_hook3);

            Assert.AreEqual(3, _registry.Count);
            Assert.IsTrue(_registry.IsRegistered(_hook1));
            Assert.IsTrue(_registry.IsRegistered(_hook2));
            Assert.IsTrue(_registry.IsRegistered(_hook3));
        }

        [Test]
        public void Register_NullHook_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _registry.Register(null));
        }

        [Test]
        public void Register_DuplicateHook_ThrowsInvalidOperationException()
        {
            _registry.Register(_hook1);
            Assert.Throws<InvalidOperationException>(() => _registry.Register(_hook1));
        }

        [Test]
        public void Register_DuplicateHookId_ThrowsInvalidOperationException()
        {
            var hook1 = new TestHook("SameId", "Hook One");
            var hook2 = new TestHook("SameId", "Hook Two");

            _registry.Register(hook1);
            Assert.Throws<InvalidOperationException>(() => _registry.Register(hook2),
                "Should throw on duplicate ID even if different instance");
        }

        [Test]
        public void Register_PreservesRegistrationOrder()
        {
            _registry.Register(_hook1);
            _registry.Register(_hook2);
            _registry.Register(_hook3);

            var all = _registry.GetAll();
            Assert.AreEqual(_hook1.HookId, all[0].HookId);
            Assert.AreEqual(_hook2.HookId, all[1].HookId);
            Assert.AreEqual(_hook3.HookId, all[2].HookId);
        }

        // ===== Unregistration Tests =====

        [Test]
        public void Unregister_RegisteredHook()
        {
            _registry.Register(_hook1);
            bool removed = _registry.Unregister(_hook1);

            Assert.IsTrue(removed);
            Assert.AreEqual(0, _registry.Count);
            Assert.IsFalse(_registry.IsRegistered(_hook1));
        }

        [Test]
        public void Unregister_UnregisteredHook_ReturnsFalse()
        {
            bool removed = _registry.Unregister(_hook1);
            Assert.IsFalse(removed);
        }

        [Test]
        public void Unregister_NullHook_ReturnsFalse()
        {
            bool removed = _registry.Unregister(null);
            Assert.IsFalse(removed);
        }

        [Test]
        public void Unregister_OneOfMany()
        {
            _registry.Register(_hook1);
            _registry.Register(_hook2);
            _registry.Register(_hook3);

            _registry.Unregister(_hook2);

            Assert.AreEqual(2, _registry.Count);
            Assert.IsTrue(_registry.IsRegistered(_hook1));
            Assert.IsFalse(_registry.IsRegistered(_hook2));
            Assert.IsTrue(_registry.IsRegistered(_hook3));
        }

        [Test]
        public void Unregister_Multiple()
        {
            _registry.Register(_hook1);
            _registry.Register(_hook2);
            _registry.Register(_hook3);

            _registry.Unregister(_hook1);
            _registry.Unregister(_hook3);

            Assert.AreEqual(1, _registry.Count);
            Assert.IsTrue(_registry.IsRegistered(_hook2));
        }

        // ===== GetAll Tests =====

        [Test]
        public void GetAll_EmptyRegistry()
        {
            var all = _registry.GetAll();
            Assert.AreEqual(0, all.Count);
        }

        [Test]
        public void GetAll_ReturnsCopy()
        {
            _registry.Register(_hook1);
            var first = _registry.GetAll();
            var second = _registry.GetAll();

            Assert.AreNotSame(first, second, "Should return different list instances");
            Assert.AreEqual(first.Count, second.Count);
        }

        [Test]
        public void GetAll_ReturnsReadOnly()
        {
            _registry.Register(_hook1);
            var all = _registry.GetAll();

            Assert.Throws<NotSupportedException>(() => all.Add(new TestHook("New", "New")),
                "Should return read-only collection");
        }

        [Test]
        public void GetAll_ReflectsChanges()
        {
            _registry.Register(_hook1);
            Assert.AreEqual(1, _registry.GetAll().Count);

            _registry.Register(_hook2);
            Assert.AreEqual(2, _registry.GetAll().Count);

            _registry.Unregister(_hook1);
            Assert.AreEqual(1, _registry.GetAll().Count);
        }

        // ===== Clear Tests =====

        [Test]
        public void Clear_EmptyRegistry()
        {
            _registry.Clear();
            Assert.AreEqual(0, _registry.Count);
        }

        [Test]
        public void Clear_RegisteredHooks()
        {
            _registry.Register(_hook1);
            _registry.Register(_hook2);
            _registry.Register(_hook3);

            _registry.Clear();

            Assert.AreEqual(0, _registry.Count);
            Assert.IsFalse(_registry.IsRegistered(_hook1));
            Assert.IsFalse(_registry.IsRegistered(_hook2));
            Assert.IsFalse(_registry.IsRegistered(_hook3));
        }

        [Test]
        public void Clear_AllowsReregistration()
        {
            _registry.Register(_hook1);
            _registry.Clear();
            _registry.Register(_hook1);  // Should not throw

            Assert.AreEqual(1, _registry.Count);
        }

        // ===== IsRegistered Tests =====

        [Test]
        public void IsRegistered_RegisteredHook()
        {
            _registry.Register(_hook1);
            Assert.IsTrue(_registry.IsRegistered(_hook1));
        }

        [Test]
        public void IsRegistered_UnregisteredHook()
        {
            Assert.IsFalse(_registry.IsRegistered(_hook1));
        }

        [Test]
        public void IsRegistered_NullHook()
        {
            Assert.IsFalse(_registry.IsRegistered(null));
        }

        [Test]
        public void IsRegistered_AfterUnregister()
        {
            _registry.Register(_hook1);
            _registry.Unregister(_hook1);
            Assert.IsFalse(_registry.IsRegistered(_hook1));
        }

        // ===== Count Tests =====

        [Test]
        public void Count_EmptyRegistry()
        {
            Assert.AreEqual(0, _registry.Count);
        }

        [Test]
        public void Count_AfterRegister()
        {
            _registry.Register(_hook1);
            Assert.AreEqual(1, _registry.Count);

            _registry.Register(_hook2);
            Assert.AreEqual(2, _registry.Count);
        }

        [Test]
        public void Count_AfterUnregister()
        {
            _registry.Register(_hook1);
            _registry.Register(_hook2);
            _registry.Unregister(_hook1);
            Assert.AreEqual(1, _registry.Count);
        }

        [Test]
        public void Count_AfterClear()
        {
            _registry.Register(_hook1);
            _registry.Register(_hook2);
            _registry.Clear();
            Assert.AreEqual(0, _registry.Count);
        }

        // ===== GetById Tests =====

        [Test]
        public void GetById_RegisteredHook()
        {
            _registry.Register(_hook1);
            var retrieved = _registry.GetById("Hook1");
            Assert.IsNotNull(retrieved);
            Assert.AreEqual("Hook1", retrieved.HookId);
        }

        [Test]
        public void GetById_UnregisteredId()
        {
            _registry.Register(_hook1);
            var retrieved = _registry.GetById("NonExistent");
            Assert.IsNull(retrieved);
        }

        [Test]
        public void GetById_NullOrEmptyId()
        {
            _registry.Register(_hook1);

            Assert.IsNull(_registry.GetById(null));
            Assert.IsNull(_registry.GetById(""));
        }

        [Test]
        public void GetById_FirstMatchingId()
        {
            var hookA = new TestHook("SameId", "Hook A");
            var hookB = new TestHook("SameId", "Hook B");

            _registry.Register(hookA);
            // Can't register hookB due to duplicate ID, so test with just one
            var retrieved = _registry.GetById("SameId");
            Assert.AreSame(hookA, retrieved);
        }

        // ===== GetByName Tests =====

        [Test]
        public void GetByName_RegisteredHook()
        {
            _registry.Register(_hook1);
            var retrieved = _registry.GetByName("Test Hook 1");
            Assert.IsNotNull(retrieved);
            Assert.AreEqual("Test Hook 1", retrieved.HookName);
        }

        [Test]
        public void GetByName_UnregisteredName()
        {
            _registry.Register(_hook1);
            var retrieved = _registry.GetByName("NonExistent");
            Assert.IsNull(retrieved);
        }

        [Test]
        public void GetByName_NullOrEmptyName()
        {
            _registry.Register(_hook1);

            Assert.IsNull(_registry.GetByName(null));
            Assert.IsNull(_registry.GetByName(""));
        }

        [Test]
        public void GetByName_FirstMatch()
        {
            var hookA = new TestHook("Id1", "Same Name");
            var hookB = new TestHook("Id2", "Same Name");

            _registry.Register(hookA);
            _registry.Register(hookB);

            var retrieved = _registry.GetByName("Same Name");
            Assert.AreSame(hookA, retrieved, "Should return first matching hook");
        }

        // ===== Edge Cases =====

        [Test]
        public void LargeRegistry()
        {
            for (int i = 0; i < 100; i++)
            {
                var hook = new TestHook($"Hook{i}", $"Hook {i}");
                _registry.Register(hook);
            }

            Assert.AreEqual(100, _registry.Count);

            for (int i = 0; i < 100; i++)
            {
                var hook = _registry.GetById($"Hook{i}");
                Assert.IsNotNull(hook);
            }
        }

        [Test]
        public void RepeatedRegisterUnregisterCycle()
        {
            for (int i = 0; i < 5; i++)
            {
                _registry.Register(_hook1);
                Assert.AreEqual(1, _registry.Count);

                _registry.Unregister(_hook1);
                Assert.AreEqual(0, _registry.Count);
            }
        }

        [Test]
        public void MixedOperations()
        {
            _registry.Register(_hook1);
            _registry.Register(_hook2);
            _registry.Register(_hook3);

            _registry.Unregister(_hook2);
            _registry.Register(_hook2);

            Assert.AreEqual(3, _registry.Count);
            Assert.IsTrue(_registry.IsRegistered(_hook1));
            Assert.IsTrue(_registry.IsRegistered(_hook2));
            Assert.IsTrue(_registry.IsRegistered(_hook3));

            _registry.Clear();
            _registry.Register(_hook1);

            Assert.AreEqual(1, _registry.Count);
        }

        // ===== Test Fixture =====

        private class TestHook : GenerationHookBase
        {
            private readonly string _hookId;
            private readonly string _hookName;

            public override string HookId => _hookId;
            public override string HookName => _hookName;

            public TestHook(string hookId, string hookName)
            {
                _hookId = hookId;
                _hookName = hookName;
            }
        }
    }
}
