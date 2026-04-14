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

        [Test]
        public void Validate_MagicNumbersAboveThreshold_WarnsAboutConstants()
        {
            var code = @"
public class Test : MonoBehaviour
{
    void Start()
    {
        int x = 500;
        int y = 600;
        int z = 700;
        int w = 800;
    }
}";
            var result = _validator.Validate(code);
            Assert.IsTrue(result.IsValid);
            Assert.Contains("Multiple large magic numbers found", result.Warnings);
        }

        [Test]
        public void Validate_ExcessiveFieldsAboveThreshold_WarnsAboutTooManyFields()
        {
            var code = @"
public class Test : MonoBehaviour
{
    private int field1 = 0;
    private int field2 = 0;
    private int field3 = 0;
    private int field4 = 0;
    private int field5 = 0;
    private int field6 = 0;
}";
            var result = _validator.Validate(code);
            Assert.IsTrue(result.IsValid);
            Assert.Contains("Many fields declared", result.Warnings);
        }

        [Test]
        public void Validate_EmptyMethod_WarnsAboutUnusedCode()
        {
            var code = @"
public class Test : MonoBehaviour
{
    void EmptyMethod() { }

    void Start() { Debug.Log(""test""); }
}";
            var result = _validator.Validate(code);
            Assert.IsTrue(result.IsValid);
            Assert.Contains("Empty method found", result.Warnings);
        }

        [Test]
        public void Validate_VelocityInFixedUpdate_NoWarning()
        {
            var code = @"
public class Test : MonoBehaviour
{
    void FixedUpdate()
    {
        rigidbody.velocity = Vector3.forward;
    }
}";
            var result = _validator.Validate(code);
            Assert.IsTrue(result.IsValid);
            var hasVelocityWarning = result.Warnings.Any(w => w.Contains("FixedUpdate"));
            Assert.IsFalse(hasVelocityWarning);
        }

        [Test]
        public void Validate_GetComponentWithoutNullCheck_WarnsAboutUnsafeAccess()
        {
            var code = @"
public class Test : MonoBehaviour
{
    void Start()
    {
        var rigidbody = GetComponent<Rigidbody>().mass;
    }
}";
            var result = _validator.Validate(code);
            Assert.IsTrue(result.IsValid);
            Assert.Contains("GetComponent().Method calls should null-check", result.Warnings);
        }

        [Test]
        public void Validate_StringInBracesDoesNotTriggerBraceError()
        {
            var code = @"
public class Test : MonoBehaviour
{
    void Start()
    {
        string json = ""{ \"\"key\"\" : \"\"value\"\" }"";
    }
}";
            var result = _validator.Validate(code);
            Assert.IsTrue(result.IsValid);
            Assert.AreEqual(0, result.Errors.Count);
        }

        [Test]
        public void Validate_GenericClass_Supported()
        {
            var code = @"
public class Test<T> : MonoBehaviour
{
    void Start() { }
}";
            var result = _validator.Validate(code);
            Assert.IsTrue(result.IsValid);
            Assert.AreEqual(0, result.Errors.Count);
        }
    }
}
