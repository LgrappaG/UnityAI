using NUnit.Framework;
using MechanicsAssistant.Core;

namespace MechanicsAssistant.Tests
{
    [TestFixture]
    public class CodeValidatorTests
    {
        private CodeValidator _validator;

        [SetUp]
        public void Setup()
        {
            _validator = new CodeValidator();
        }

        [Test]
        public void Validate_EmptyCode_ReturnsInvalid()
        {
            var result = _validator.Validate("");
            Assert.IsFalse(result.IsValid);
            Assert.AreEqual(1, result.Errors.Count);
        }

        [Test]
        public void Validate_ValidMonoBehaviour_ReturnsValid()
        {
            var code = @"
using UnityEngine;

public class TestMechanic : MonoBehaviour
{
    void Start() { }
}";
            var result = _validator.Validate(code);
            Assert.IsTrue(result.IsValid);
            Assert.AreEqual(0, result.Errors.Count);
        }

        [Test]
        public void Validate_NoClassDeclaration_ReturnsInvalid()
        {
            var code = "void Update() { }";
            var result = _validator.Validate(code);
            Assert.IsFalse(result.IsValid);
            Assert.Greater(result.Errors.Count, 0);
        }

        [Test]
        public void Validate_MismatchedBraces_ReturnsInvalid()
        {
            var code = @"public class Test : MonoBehaviour { void Start() { }";
            var result = _validator.Validate(code);
            Assert.IsFalse(result.IsValid);
            Assert.Greater(result.Errors.Count, 0);
        }

        [Test]
        public void Validate_UnsafeCode_ReturnsInvalid()
        {
            var code = @"
public class Test : MonoBehaviour
{
    unsafe void BadMethod() { }
}";
            var result = _validator.Validate(code);
            Assert.IsFalse(result.IsValid);
            Assert.Contains("Unsafe code blocks are not allowed", result.Errors);
        }

        [Test]
        public void Validate_DirectVelocityWithoutFixedUpdate_WarnsAboutTiming()
        {
            var code = @"
public class Test : MonoBehaviour
{
    void Update()
    {
        rigidbody.velocity = Vector3.forward;
    }
}";
            var result = _validator.Validate(code);
            Assert.IsTrue(result.IsValid);
            Assert.Greater(result.Warnings.Count, 0);
        }

        [Test]
        public void Validate_StringAnimatorParameter_WarnsAboutPerformance()
        {
            var code = @"
public class Test : MonoBehaviour
{
    void Update()
    {
        animator.SetTrigger(""Jump"");
    }
}";
            var result = _validator.Validate(code);
            Assert.Greater(result.Warnings.Count, 0);
        }

        [Test]
        public void Validate_InvalidNamespace_WarnsButNotError()
        {
            var code = @"
using System.Net.Http;
using UnityEngine;

public class Test : MonoBehaviour
{
    void Start() { }
}";
            var result = _validator.Validate(code);
            Assert.IsTrue(result.IsValid);
            Assert.Greater(result.Warnings.Count, 0);
        }
    }
}
