using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MechanicsAssistant.Hooks;
using UnityEngine;

namespace MechanicsAssistant.Tests.Hooks
{
    [TestFixture]
    public class HookInterfaceTests
    {
        private GameObject _testObject1;
        private GameObject _testObject2;

        [SetUp]
        public void Setup()
        {
            _testObject1 = new GameObject("TestObject1");
            _testObject2 = new GameObject("TestObject2");
        }

        [TearDown]
        public void Teardown()
        {
            Object.DestroyImmediate(_testObject1);
            Object.DestroyImmediate(_testObject2);
        }

        // ===== HookResult<T> Tests =====

        [Test]
        public void HookResult_ConstructorDefaults()
        {
            var result = new HookResult<string>();
            Assert.IsTrue(result.Success, "Default Success should be true");
            Assert.IsNull(result.Value, "Default Value should be null for string");
            Assert.AreEqual("", result.ErrorMessage, "Default ErrorMessage should be empty");
        }

        [Test]
        public void HookResult_ConstructorWithValues()
        {
            var result = new HookResult<int>(true, 42, "");
            Assert.IsTrue(result.Success);
            Assert.AreEqual(42, result.Value);
        }

        [Test]
        public void HookResult_OkResultFactory()
        {
            var result = HookResult<string>.OkResult("test");
            Assert.IsTrue(result.Success);
            Assert.AreEqual("test", result.Value);
            Assert.AreEqual("", result.ErrorMessage);
        }

        [Test]
        public void HookResult_ErrorResultFactory()
        {
            var result = HookResult<string>.ErrorResult("Something went wrong");
            Assert.IsFalse(result.Success);
            Assert.AreEqual("Something went wrong", result.ErrorMessage);
        }

        [Test]
        public void HookResult_VoidResult()
        {
            var result = HookResult<HookUnit>.VoidResult();
            Assert.IsTrue(result.Success);
            Assert.IsNotNull(result.Value);
            Assert.AreEqual(HookUnit.Instance, result.Value);
        }

        [Test]
        public void HookResult_VoidErrorResult()
        {
            var result = HookResult<HookUnit>.VoidErrorResult("Void failed");
            Assert.IsFalse(result.Success);
            Assert.AreEqual("Void failed", result.ErrorMessage);
        }

        [Test]
        public void HookUnit_IsSingleton()
        {
            var unit1 = HookUnit.Instance;
            var unit2 = HookUnit.Instance;
            Assert.AreSame(unit1, unit2, "HookUnit should always return same instance");
        }

        // ===== PreGenerationContext Tests =====

        [Test]
        public void PreGenerationContext_CapturesTargets()
        {
            var targets = new List<GameObject> { _testObject1, _testObject2 };
            var context = new PreGenerationContext(targets, "Test prompt");

            Assert.AreEqual(2, context.TargetObjects.Count);
            Assert.Contains(_testObject1, context.TargetObjects);
            Assert.Contains(_testObject2, context.TargetObjects);
        }

        [Test]
        public void PreGenerationContext_CapturesPrompt()
        {
            var context = new PreGenerationContext(new List<GameObject> { _testObject1 }, "Jump mechanic");
            Assert.AreEqual("Jump mechanic", context.UserPrompt);
        }

        [Test]
        public void PreGenerationContext_RecordsStartTime()
        {
            var before = DateTime.UtcNow;
            var context = new PreGenerationContext(new List<GameObject>(), "");
            var after = DateTime.UtcNow;

            Assert.GreaterOrEqual(context.StartTime, before);
            Assert.LessOrEqual(context.StartTime, after);
        }

        [Test]
        public void PreGenerationContext_HandlesNullTargets()
        {
            var context = new PreGenerationContext(null, "prompt");
            Assert.IsNotNull(context.TargetObjects);
            Assert.AreEqual(0, context.TargetObjects.Count);
        }

        [Test]
        public void PreGenerationContext_HandlesNullPrompt()
        {
            var context = new PreGenerationContext(new List<GameObject>(), null);
            Assert.AreEqual("", context.UserPrompt);
        }

        [Test]
        public void PreGenerationContext_CopiesTargetList()
        {
            var targets = new List<GameObject> { _testObject1 };
            var context = new PreGenerationContext(targets, "");
            targets.Add(_testObject2);

            Assert.AreEqual(1, context.TargetObjects.Count, "Context should have copy, not reference");
        }

        // ===== PreContextContext Tests =====

        [Test]
        public void PreContextContext_CapturesAllData()
        {
            var targets = new List<GameObject> { _testObject1 };
            var enrichment = new Dictionary<string, object> { { "key", "value" } };
            var context = new PreContextContext(targets, "prompt", enrichment);

            Assert.AreEqual(1, context.TargetObjects.Count);
            Assert.AreEqual("prompt", context.UserPrompt);
            Assert.Contains("key", context.EnrichmentContext.Keys);
        }

        [Test]
        public void PreContextContext_AllowsContextModification()
        {
            var enrichment = new Dictionary<string, object>();
            var context = new PreContextContext(new List<GameObject>(), "", enrichment);

            context.EnrichmentContext["newKey"] = "newValue";
            Assert.Contains("newKey", context.EnrichmentContext.Keys);
        }

        [Test]
        public void PreContextContext_HandlesNullContext()
        {
            var context = new PreContextContext(new List<GameObject>(), "", null);
            Assert.IsNotNull(context.EnrichmentContext);
            Assert.AreEqual(0, context.EnrichmentContext.Count);
        }

        // ===== PostCodeContext Tests =====

        [Test]
        public void PostCodeContext_CapturesCodeData()
        {
            var code = "public class Jump {}";
            var response = "Here is the code: ```csharp\npublic class Jump {}\n```";
            var context = new PostCodeContext(code, response, "OpenAI");

            Assert.AreEqual(code, context.ExtractedCode);
            Assert.AreEqual(response, context.OriginalLlmResponse);
            Assert.AreEqual("OpenAI", context.LlmProvider);
        }

        [Test]
        public void PostCodeContext_RecordsExtractionTime()
        {
            var context = new PostCodeContext("code", "response", "provider");
            var now = DateTime.UtcNow;

            Assert.LessOrEqual(context.ExtractionTime, now);
        }

        [Test]
        public void PostCodeContext_HandlesNullValues()
        {
            var context = new PostCodeContext(null, null, null);
            Assert.AreEqual("", context.ExtractedCode);
            Assert.AreEqual("", context.OriginalLlmResponse);
            Assert.AreEqual("Unknown", context.LlmProvider);
        }

        // ===== PostValidationContext Tests =====

        [Test]
        public void PostValidationContext_Captures ValidationResults()
        {
            var context = new PostValidationContext("code", true, "");
            Assert.AreEqual("code", context.Code);
            Assert.IsTrue(context.IsValid);
            Assert.AreEqual("", context.ValidationErrors);
        }

        [Test]
        public void PostValidationContext_CapturesValidationErrors()
        {
            var errors = "Missing using System;";
            var context = new PostValidationContext("code", false, errors);
            Assert.IsFalse(context.IsValid);
            Assert.AreEqual(errors, context.ValidationErrors);
        }

        // ===== PostCategoryContext Tests =====

        [Test]
        public void PostCategoryContext_CapturesCategory()
        {
            var context = new PostCategoryContext("Movement", "code", "JumpMechanic");
            Assert.AreEqual("Movement", context.DetectedCategory);
            Assert.AreEqual("code", context.Code);
            Assert.AreEqual("JumpMechanic", context.ClassName);
        }

        [Test]
        public void PostCategoryContext_HandlesUnknownCategory()
        {
            var context = new PostCategoryContext(null, "code", "Class");
            Assert.AreEqual("Unknown", context.DetectedCategory);
        }

        // ===== PreAttachmentContext Tests =====

        [Test]
        public void PreAttachmentContext_CapturesAttachmentData()
        {
            var targets = new List<GameObject> { _testObject1 };
            var scriptType = typeof(MonoBehaviour);
            var context = new PreAttachmentContext(targets, scriptType, "Assets/Test.cs", "TestClass");

            Assert.AreEqual(1, context.TargetObjects.Count);
            Assert.AreEqual(scriptType, context.GeneratedScriptType);
            Assert.AreEqual("Assets/Test.cs", context.ScriptPath);
            Assert.AreEqual("TestClass", context.ClassName);
        }

        [Test]
        public void PreAttachmentContext_HandlesNullScriptType()
        {
            var context = new PreAttachmentContext(new List<GameObject>(), null, "", "");
            Assert.IsNull(context.GeneratedScriptType);
        }

        // ===== PostCompleteContext Tests =====

        [Test]
        public void PostCompleteContext_CapturesSuccessfulCompletion()
        {
            var duration = TimeSpan.FromSeconds(5);
            var context = new PostCompleteContext(
                PostCompleteContext.CompletionStatus.Success,
                "JumpMechanic",
                "Assets/Jump.cs",
                3, 3,
                "",
                duration
            );

            Assert.AreEqual(PostCompleteContext.CompletionStatus.Success, context.Status);
            Assert.AreEqual(3, context.SuccessfulAttachments);
            Assert.AreEqual(3, context.TotalAttachments);
            Assert.AreEqual(duration, context.TotalDuration);
        }

        [Test]
        public void PostCompleteContext_CapturesFailure()
        {
            var context = new PostCompleteContext(
                PostCompleteContext.CompletionStatus.Failed,
                "",
                "",
                0, 0,
                "Failed to compile",
                TimeSpan.Zero
            );

            Assert.AreEqual(PostCompleteContext.CompletionStatus.Failed, context.Status);
            Assert.AreEqual("Failed to compile", context.ErrorMessage);
        }

        [Test]
        public void PostCompleteContext_CapturesPartialSuccess()
        {
            var context = new PostCompleteContext(
                PostCompleteContext.CompletionStatus.PartialSuccess,
                "Dash",
                "Assets/Dash.cs",
                2, 3,
                "One target already had script",
                TimeSpan.FromSeconds(3)
            );

            Assert.AreEqual(PostCompleteContext.CompletionStatus.PartialSuccess, context.Status);
            Assert.AreEqual(2, context.SuccessfulAttachments);
            Assert.AreEqual(3, context.TotalAttachments);
        }

        // ===== GenerationHookBase Tests =====

        [Test]
        public async Task GenerationHookBase_DefaultImplementations()
        {
            var hook = new TestHook();

            // All default implementations should return success
            var preGenResult = await hook.OnPreGeneration(new PreGenerationContext(new List<GameObject>(), ""));
            Assert.IsTrue(preGenResult.Success);

            var preContextResult = await hook.OnPreContext(new PreContextContext(new List<GameObject>(), "", new Dictionary<string, object>()));
            Assert.IsTrue(preContextResult.Success);

            var postCodeResult = await hook.OnPostCodeExtraction(new PostCodeContext("", "", ""));
            Assert.IsTrue(postCodeResult.Success);

            var postValidResult = await hook.OnPostValidation(new PostValidationContext("", true, ""));
            Assert.IsTrue(postValidResult.Success);

            var postCategoryResult = await hook.OnPostCategory(new PostCategoryContext("", "", ""));
            Assert.IsTrue(postCategoryResult.Success);

            var preAttachResult = await hook.OnPreAttachment(new PreAttachmentContext(new List<GameObject>(), null, "", ""));
            Assert.IsTrue(preAttachResult.Success);

            var postCompleteResult = await hook.OnPostComplete(new PostCompleteContext(PostCompleteContext.CompletionStatus.Success, "", "", 0, 0, "", TimeSpan.Zero));
            Assert.IsTrue(postCompleteResult.Success);
        }

        [Test]
        public void GenerationHookBase_PropertiesRequired()
        {
            var hook = new TestHook();
            Assert.IsFalse(string.IsNullOrEmpty(hook.HookId));
            Assert.IsFalse(string.IsNullOrEmpty(hook.HookName));
        }

        // ===== Test Fixture =====

        private class TestHook : GenerationHookBase
        {
            public override string HookId => "TestHook";
            public override string HookName => "Test Hook Implementation";
        }
    }
}
