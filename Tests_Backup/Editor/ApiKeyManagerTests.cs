using NUnit.Framework;
using MechanicsAssistant.Security;
using System;

namespace MechanicsAssistant.Tests.Editor
{
    [TestFixture]
    public class ApiKeyManagerTests
    {
        private ApiKeyManager _manager;

        [SetUp]
        public void Setup()
        {
            _manager = new ApiKeyManager();
            _manager.ClearApiKey();
        }

        [TearDown]
        public void Teardown()
        {
            _manager.ClearApiKey();
        }

        /// <summary>
        /// Test that API key is stored in memory when memoryOnly flag is true
        /// </summary>
        [Test]
        public void SaveApiKey_MemoryOnly_StoresInMemory()
        {
            _manager.SaveApiKey("test-key-123", memoryOnly: true);
            Assert.AreEqual("test-key-123", _manager.GetApiKey());
        }

        /// <summary>
        /// Test that empty API key throws ArgumentException
        /// </summary>
        [Test]
        public void SaveApiKey_EmptyKey_ThrowsException()
        {
            Assert.Throws<ArgumentException>(() => _manager.SaveApiKey(""));
        }

        /// <summary>
        /// Test that null API key throws ArgumentException
        /// </summary>
        [Test]
        public void SaveApiKey_NullKey_ThrowsException()
        {
            Assert.Throws<ArgumentException>(() => _manager.SaveApiKey(null));
        }

        /// <summary>
        /// Test that GetApiKey returns null when no key is stored
        /// </summary>
        [Test]
        public void GetApiKey_NoKey_ReturnsNull()
        {
            Assert.IsNull(_manager.GetApiKey());
        }

        /// <summary>
        /// Test that HasApiKey returns true when key is stored
        /// </summary>
        [Test]
        public void HasApiKey_WithKey_ReturnsTrue()
        {
            _manager.SaveApiKey("test-key", memoryOnly: true);
            Assert.IsTrue(_manager.HasApiKey());
        }

        /// <summary>
        /// Test that HasApiKey returns false when no key is stored
        /// </summary>
        [Test]
        public void HasApiKey_NoKey_ReturnsFalse()
        {
            Assert.IsFalse(_manager.HasApiKey());
        }

        /// <summary>
        /// Test that ClearApiKey removes the stored key
        /// </summary>
        [Test]
        public void ClearApiKey_RemovesKey()
        {
            _manager.SaveApiKey("test-key", memoryOnly: true);
            _manager.ClearApiKey();
            Assert.IsFalse(_manager.HasApiKey());
        }

        /// <summary>
        /// Test that multiple calls to SaveApiKey update the key
        /// </summary>
        [Test]
        public void SaveApiKey_MultipleUpdates_OverwritesKey()
        {
            _manager.SaveApiKey("first-key", memoryOnly: true);
            Assert.AreEqual("first-key", _manager.GetApiKey());

            _manager.SaveApiKey("second-key", memoryOnly: true);
            Assert.AreEqual("second-key", _manager.GetApiKey());
        }
    }
}
