using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Moq;
using MechanicsAssistant.Core;
using MechanicsAssistant.Examples;
using MechanicsAssistant.Hooks;
using UnityEngine;

namespace MechanicsAssistant.Tests.Examples
{
    [TestFixture]
    public class ExampleHooksTests
    {
        private List<GameObject> _testObjects;
        private HookRegistry _registry;

        [SetUp]
        public void Setup()
        {
            _testObjects = new List<GameObject> { new GameObject("TestObject") };
            _registry = new HookRegistry();
        }

        [TearDown]
        public void Teardown()
        {
            foreach (var obj in _testObjects)
            {
                if (obj != null)
                    Object.DestroyImmediate(obj);
            }
        }

        // ===== LoggingHook Tests =====

        [Test]
        public async Task LoggingHook_LogsPreGenerationEvent()
        {
            var hook = new LoggingHook();
            var context = new PreGenerationContext(_testObjects, "test prompt");

            var result = await hook.OnPreGeneration(context);

            Assert.IsTrue(result.Success);
            Assert.That(hook.LoggedEvents.Count, Is.GreaterThan(0));
            Assert.That(hook.LoggedEvents[0], Does.Contain("START"));
        }

        [Test]
        public async Task LoggingHook_LogsPreContextEvent()
        {
            var hook = new LoggingHook();
            var context = new PreContextContext(_testObjects, "prompt", new Dictionary<string, object>());

            var result = await hook.OnPreContext(context);

            Assert.IsTrue(result.Success);
            Assert.That(hook.LoggedEvents.Count, Is.GreaterThan(0));
            Assert.That(hook.LoggedEvents[0], Does.Contain("CONTEXT"));
        }

        [Test]
        public async Task LoggingHook_LogsPostCodeExtractionEvent()
        {
            var hook = new LoggingHook();
            var context = new PostCodeContext("public class Test {}", "response", "OpenAI");

            var result = await hook.OnPostCodeExtraction(context);

            Assert.IsTrue(result.Success);
            Assert.That(hook.LoggedEvents.Count, Is.GreaterThan(0));
            Assert.That(hook.LoggedEvents[0], Does.Contain("CODE_EXTRACTED"));
        }

        [Test]
        public async Task LoggingHook_LogsPostValidationEvent()
        {
            var hook = new LoggingHook();
            var context = new PostValidationContext("code", true, "");

            var result = await hook.OnPostValidation(context);

            Assert.IsTrue(result.Success);
            Assert.That(hook.LoggedEvents.Count, Is.GreaterThan(0));
            Assert.That(hook.LoggedEvents[0], Does.Contain("VALIDATION"));
        }

        [Test]
        public async Task LoggingHook_LogsPostCategoryEvent()
        {
            var hook = new LoggingHook();
            var context = new PostCategoryContext("Movement", "code", "JumpMechanic");

            var result = await hook.OnPostCategory(context);

            Assert.IsTrue(result.Success);
            Assert.That(hook.LoggedEvents.Count, Is.GreaterThan(0));
            Assert.That(hook.LoggedEvents[0], Does.Contain("CATEGORY"));
        }

        [Test]
        public async Task LoggingHook_LogsPreAttachmentEvent()
        {
            var hook = new LoggingHook();
            var context = new PreAttachmentContext(_testObjects, typeof(MonoBehaviour), "Assets/Test.cs", "TestClass");

            var result = await hook.OnPreAttachment(context);

            Assert.IsTrue(result.Success);
            Assert.That(hook.LoggedEvents.Count, Is.GreaterThan(0));
            Assert.That(hook.LoggedEvents[0], Does.Contain("ATTACH_PREP"));
        }

        [Test]
        public async Task LoggingHook_LogsPostCompleteEvent()
        {
            var hook = new LoggingHook();
            var context = new PostCompleteContext(
                PostCompleteContext.CompletionStatus.Success,
                "TestClass",
                "Assets/Test.cs",
                1, 1,
                "",
                TimeSpan.FromMilliseconds(100)
            );

            var result = await hook.OnPostComplete(context);

            Assert.IsTrue(result.Success);
            Assert.That(hook.LoggedEvents.Count, Is.GreaterThan(0));
            Assert.That(hook.LoggedEvents[0], Does.Contain("COMPLETE"));
        }

        [Test]
        public void LoggingHook_ClearLog()
        {
            var hook = new LoggingHook();
            hook.LoggedEvents.Add("Event 1");
            hook.LoggedEvents.Add("Event 2");

            hook.ClearLog();

            Assert.AreEqual(0, hook.LoggedEvents.Count);
        }

        [Test]
        public async Task LoggingHook_LogsAllStages()
        {
            var hook = new LoggingHook();

            // Fire all stages
            await hook.OnPreGeneration(new PreGenerationContext(_testObjects, "test"));
            await hook.OnPreContext(new PreContextContext(_testObjects, "test", new Dictionary<string, object>()));
            await hook.OnPostCodeExtraction(new PostCodeContext("code", "response", "provider"));
            await hook.OnPostValidation(new PostValidationContext("code", true, ""));
            await hook.OnPostCategory(new PostCategoryContext("Cat", "code", "Class"));
            await hook.OnPreAttachment(new PreAttachmentContext(_testObjects, null, "", "Class"));
            await hook.OnPostComplete(new PostCompleteContext(
                PostCompleteContext.CompletionStatus.Success, "", "", 0, 0, "", TimeSpan.Zero));

            // Should have logged 7 events (one per stage)
            Assert.AreEqual(7, hook.LoggedEvents.Count);
        }

        // ===== ValidationHook Tests =====

        [Test]
        public async Task ValidationHook_AcceptsValidRequest()
        {
            var hook = new ValidationHook { MinimumPromptLength = 5 };
            var context = new PreGenerationContext(_testObjects, "This is a valid prompt");

            var result = await hook.OnPreGeneration(context);

            Assert.IsTrue(result.Success);
        }

        [Test]
        public async Task ValidationHook_RejectsShortPrompt()
        {
            var hook = new ValidationHook { MinimumPromptLength = 20 };
            var context = new PreGenerationContext(_testObjects, "short");

            var result = await hook.OnPreGeneration(context);

            Assert.IsFalse(result.Success);
            Assert.That(result.ErrorMessage, Does.Contain("too short"));
        }

        [Test]
        public async Task ValidationHook_RejectsLongPrompt()
        {
            var hook = new ValidationHook { MaximumPromptLength = 50 };
            var longPrompt = new string('a', 100);
            var context = new PreGenerationContext(_testObjects, longPrompt);

            var result = await hook.OnPreGeneration(context);

            Assert.IsFalse(result.Success);
            Assert.That(result.ErrorMessage, Does.Contain("too long"));
        }

        [Test]
        public async Task ValidationHook_RejectsTooManyTargets()
        {
            var hook = new ValidationHook { MaximumTargetCount = 3 };
            var manyTargets = new List<GameObject>();
            for (int i = 0; i < 5; i++)
                manyTargets.Add(new GameObject($"Target{i}"));

            try
            {
                var context = new PreGenerationContext(manyTargets, "valid prompt");
                var result = await hook.OnPreGeneration(context);

                Assert.IsFalse(result.Success);
                Assert.That(result.ErrorMessage, Does.Contain("Too many targets"));
            }
            finally
            {
                foreach (var obj in manyTargets)
                    Object.DestroyImmediate(obj);
            }
        }

        [Test]
        public async Task ValidationHook_RejectsUnnamedGameObjects()
        {
            var hook = new ValidationHook { RequireNamedGameObjects = true };
            var unnamedObject = new GameObject("");

            try
            {
                var context = new PreGenerationContext(new List<GameObject> { unnamedObject }, "prompt");
                var result = await hook.OnPreGeneration(context);

                Assert.IsFalse(result.Success);
                Assert.That(result.ErrorMessage, Does.Contain("empty names"));
            }
            finally
            {
                Object.DestroyImmediate(unnamedObject);
            }
        }

        [Test]
        public async Task ValidationHook_PreAttachmentValidatesTargetsExist()
        {
            var hook = new ValidationHook();
            var disposedObject = new GameObject("Test");
            Object.DestroyImmediate(disposedObject);

            var context = new PreAttachmentContext(
                new List<GameObject> { disposedObject },
                typeof(MonoBehaviour),
                "Assets/Test.cs",
                "TestClass"
            );

            var result = await hook.OnPreAttachment(context);

            Assert.IsFalse(result.Success);
            Assert.That(result.ErrorMessage, Does.Contain("no longer exist"));
        }

        [Test]
        public async Task ValidationHook_AllowsConfigurableRules()
        {
            var hook = new ValidationHook
            {
                MinimumPromptLength = 10,
                MaximumPromptLength = 100,
                MaximumTargetCount = 5,
                RequireNamedGameObjects = false
            };

            // Should accept with custom rules
            var context = new PreGenerationContext(_testObjects, "valid prompt longer than 10");
            var result = await hook.OnPreGeneration(context);

            Assert.IsTrue(result.Success);
        }

        // ===== ContextEnricherHook Tests =====

        [Test]
        public async Task ContextEnricherHook_InjectsComponentMetadata()
        {
            var hook = new ContextEnricherHook { IncludeComponentInfo = true };
            var context = new PreContextContext(_testObjects, "prompt", new Dictionary<string, object>());

            var result = await hook.OnPreContext(context);

            Assert.IsTrue(result.Success);
            Assert.IsTrue(context.EnrichmentContext.ContainsKey("componentMetadata"));
        }

        [Test]
        public async Task ContextEnricherHook_InjectsSceneHierarchy()
        {
            var hook = new ContextEnricherHook { IncludeSceneHierarchy = true };
            var context = new PreContextContext(_testObjects, "prompt", new Dictionary<string, object>());

            var result = await hook.OnPreContext(context);

            Assert.IsTrue(result.Success);
            Assert.IsTrue(context.EnrichmentContext.ContainsKey("hierarchyInfo"));
        }

        [Test]
        public async Task ContextEnricherHook_InjectsTagsAndLayers()
        {
            var hook = new ContextEnricherHook { IncludeGameObjectTags = true };
            var context = new PreContextContext(_testObjects, "prompt", new Dictionary<string, object>());

            var result = await hook.OnPreContext(context);

            Assert.IsTrue(result.Success);
            Assert.IsTrue(context.EnrichmentContext.ContainsKey("tagsAndLayers"));
        }

        [Test]
        public async Task ContextEnricherHook_EnrichesWithAllData()
        {
            var hook = new ContextEnricherHook
            {
                IncludeComponentInfo = true,
                IncludeSceneHierarchy = true,
                IncludeGameObjectTags = true
            };

            var context = new PreContextContext(_testObjects, "prompt", new Dictionary<string, object>());
            var result = await hook.OnPreContext(context);

            Assert.IsTrue(result.Success);
            Assert.AreEqual(3, context.EnrichmentContext.Count);  // All three keys
        }

        [Test]
        public async Task ContextEnricherHook_PreservesExistingContext()
        {
            var hook = new ContextEnricherHook { IncludeComponentInfo = true };
            var existingContext = new Dictionary<string, object> { { "existingKey", "existingValue" } };
            var context = new PreContextContext(_testObjects, "prompt", existingContext);

            var result = await hook.OnPreContext(context);

            Assert.IsTrue(result.Success);
            Assert.IsTrue(context.EnrichmentContext.ContainsKey("existingKey"));
            Assert.IsTrue(context.EnrichmentContext.ContainsKey("componentMetadata"));
        }

        [Test]
        public async Task ContextEnricherHook_ComponentMetadataHasCorrectStructure()
        {
            var hook = new ContextEnricherHook { IncludeComponentInfo = true };
            var context = new PreContextContext(_testObjects, "prompt", new Dictionary<string, object>());

            var result = await hook.OnPreContext(context);

            Assert.IsTrue(result.Success);
            var componentMetadata = context.EnrichmentContext["componentMetadata"] as List<Dictionary<string, object>>;
            Assert.IsNotNull(componentMetadata);
            Assert.Greater(componentMetadata.Count, 0);
            Assert.IsTrue(componentMetadata[0].ContainsKey("gameObjectName"));
            Assert.IsTrue(componentMetadata[0].ContainsKey("componentCount"));
        }

        [Test]
        public async Task ContextEnricherHook_PostCompleteReactsToSuccess()
        {
            var hook = new ContextEnricherHook();
            var context = new PostCompleteContext(
                PostCompleteContext.CompletionStatus.Success,
                "TestClass",
                "Assets/Test.cs",
                1, 1,
                "",
                TimeSpan.FromMilliseconds(100)
            );

            var result = await hook.OnPostComplete(context);

            Assert.IsTrue(result.Success);
        }

        // ===== Integration Tests =====

        [Test]
        public async Task MultipleExampleHooks_CoexistAndFire()
        {
            var loggingHook = new LoggingHook();
            var validationHook = new ValidationHook { MinimumPromptLength = 5 };
            var enricherHook = new ContextEnricherHook();

            _registry.Register(loggingHook);
            _registry.Register(validationHook);
            _registry.Register(enricherHook);

            // Simulate pipeline firing hooks
            var preGenContext = new PreGenerationContext(_testObjects, "valid prompt for testing");
            var preGenResult = await loggingHook.OnPreGeneration(preGenContext);
            var valResult = await validationHook.OnPreGeneration(preGenContext);

            Assert.IsTrue(preGenResult.Success);
            Assert.IsTrue(valResult.Success);
            Assert.Greater(loggingHook.LoggedEvents.Count, 0);
        }

        [Test]
        public async Task ExampleHooks_HandleEmptyContext()
        {
            var loggingHook = new LoggingHook();
            var enricherHook = new ContextEnricherHook();

            // Empty context
            var context = new PreContextContext(new List<GameObject>(), "", null);

            var loggingResult = await loggingHook.OnPreContext(context);
            var enricherResult = await enricherHook.OnPreContext(context);

            Assert.IsTrue(loggingResult.Success);
            Assert.IsTrue(enricherResult.Success);
        }

        [Test]
        public async Task ExampleHooks_AllReturnValidResults()
        {
            var loggingHook = new LoggingHook();
            var validationHook = new ValidationHook();
            var enricherHook = new ContextEnricherHook();

            var targets = new List<GameObject> { new GameObject("Test") };

            try
            {
                // All hooks should return success with valid inputs
                var log1 = await loggingHook.OnPreGeneration(new PreGenerationContext(targets, "test"));
                var val1 = await validationHook.OnPreGeneration(new PreGenerationContext(targets, "test"));
                var enr1 = await enricherHook.OnPreGeneration(new PreGenerationContext(targets, "test"));

                Assert.IsTrue(log1.Success);
                Assert.IsTrue(val1.Success);
                Assert.IsTrue(enr1.Success);
            }
            finally
            {
                foreach (var obj in targets)
                    Object.DestroyImmediate(obj);
            }
        }
    }
}
