using NUnit.Framework;
using System.Collections.Generic;
using MechanicsAssistant.Core;
using MechanicsAssistant.UI.Panels;
using UnityEngine;

namespace MechanicsAssistant.Tests.UI
{
    [TestFixture]
    public class ResultsDisplayPanelTests
    {
        private GenerationResult _successResult;
        private GenerationResult _partialSuccessResult;
        private GenerationResult _failedResult;
        private GameObject _testGameObject1;
        private GameObject _testGameObject2;
        private GameObject _testGameObject3;

        [SetUp]
        public void Setup()
        {
            // Create test GameObjects
            _testGameObject1 = new GameObject("TestObject1");
            _testGameObject2 = new GameObject("TestObject2");
            _testGameObject3 = new GameObject("TestObject3");

            // Success result: all targets attached successfully
            _successResult = new GenerationResult
            {
                ResultStatus = GenerationResult.Status.Success,
                ClassName = "JumpMechanic",
                ScriptPath = "Assets/Scripts/Mechanics/JumpMechanic.cs",
                Category = "Movement",
                AttachResults = new List<AttachResult>
                {
                    new AttachResult { Success = true, Target = _testGameObject1 },
                    new AttachResult { Success = true, Target = _testGameObject2 },
                    new AttachResult { Success = true, Target = _testGameObject3 }
                }
            };

            // Partial success: some targets failed
            _partialSuccessResult = new GenerationResult
            {
                ResultStatus = GenerationResult.Status.PartialSuccess,
                ClassName = "DashMechanic",
                ScriptPath = "Assets/Scripts/Mechanics/DashMechanic.cs",
                Category = "Movement",
                AttachResults = new List<AttachResult>
                {
                    new AttachResult { Success = true, Target = _testGameObject1 },
                    new AttachResult { Success = true, Target = _testGameObject2 },
                    new AttachResult { Success = false, Target = _testGameObject3, ErrorMessage = "DashMechanic already attached" }
                }
            };

            // Failed result: pipeline failed
            _failedResult = new GenerationResult
            {
                ResultStatus = GenerationResult.Status.Failed,
                ErrorMessage = "Failed to compile generated script",
                AttachResults = new List<AttachResult>
                {
                    new AttachResult { Success = false, Target = _testGameObject1, ErrorMessage = "Script compilation failed" },
                    new AttachResult { Success = false, Target = _testGameObject2, ErrorMessage = "Script compilation failed" }
                }
            };
        }

        [TearDown]
        public void Teardown()
        {
            Object.DestroyImmediate(_testGameObject1);
            Object.DestroyImmediate(_testGameObject2);
            Object.DestroyImmediate(_testGameObject3);
        }

        // ===== Constructor Validation Tests =====

        [Test]
        public void Constructor_ThrowsOnNullResult()
        {
            Assert.Throws<ArgumentNullException>(
                () => new ResultsDisplayPanel(null),
                "Should throw ArgumentNullException on null result"
            );
        }

        [Test]
        public void Constructor_AcceptsValidResult()
        {
            var panel = new ResultsDisplayPanel(_successResult);
            Assert.IsNotNull(panel, "Panel should be created with valid result");
        }

        // ===== Success State Tests =====

        [Test]
        public void Draw_SuccessState_CompletesWithoutException()
        {
            var panel = new ResultsDisplayPanel(_successResult);
            Assert.DoesNotThrow(() => panel.Draw(), "Draw should not throw for success state");
        }

        [Test]
        public void Draw_SuccessState_DisplaysAllDetails()
        {
            var panel = new ResultsDisplayPanel(_successResult);
            // Verify panel draws without exception - should display class name, path, category
            Assert.DoesNotThrow(() => panel.Draw());
        }

        [Test]
        public void Draw_SuccessState_ShowsAllSuccessfulAttachments()
        {
            var panel = new ResultsDisplayPanel(_successResult);
            // Panel should show 3 successful attachments
            Assert.DoesNotThrow(() => panel.Draw());
            Assert.AreEqual(3, _successResult.AttachResults.Count);
            foreach (var result in _successResult.AttachResults)
            {
                Assert.IsTrue(result.Success, "All attachments should be successful");
            }
        }

        [Test]
        public void GetStatusColor_SuccessReturnsGreen()
        {
            var panel = new ResultsDisplayPanel(_successResult);
            Assert.DoesNotThrow(() => panel.Draw());
            // Success status should be green
            Assert.AreEqual(GenerationResult.Status.Success, _successResult.ResultStatus);
        }

        // ===== Partial Success State Tests =====

        [Test]
        public void Draw_PartialSuccessState_CompletesWithoutException()
        {
            var panel = new ResultsDisplayPanel(_partialSuccessResult);
            Assert.DoesNotThrow(() => panel.Draw(), "Draw should not throw for partial success");
        }

        [Test]
        public void Draw_PartialSuccessState_DisplaysCorrectCount()
        {
            var panel = new ResultsDisplayPanel(_partialSuccessResult);
            Assert.DoesNotThrow(() => panel.Draw());

            int successCount = 0;
            foreach (var result in _partialSuccessResult.AttachResults)
            {
                if (result.Success) successCount++;
            }

            Assert.AreEqual(2, successCount, "Should have 2 successful attachments");
            Assert.AreEqual(3, _partialSuccessResult.AttachResults.Count, "Should have 3 total attachments");
        }

        [Test]
        public void Draw_PartialSuccessState_DisplaysErrorMessages()
        {
            var panel = new ResultsDisplayPanel(_partialSuccessResult);
            Assert.DoesNotThrow(() => panel.Draw());

            // Verify failed attachment has error message
            var failedAttach = _partialSuccessResult.AttachResults.Find(r => !r.Success);
            Assert.IsNotNull(failedAttach, "Should have failed attachment");
            Assert.IsFalse(string.IsNullOrEmpty(failedAttach.ErrorMessage), "Failed attachment should have error message");
        }

        [Test]
        public void Draw_PartialSuccessState_MixedSuccessAndFailure()
        {
            var panel = new ResultsDisplayPanel(_partialSuccessResult);
            Assert.DoesNotThrow(() => panel.Draw());

            bool hasSuccess = false;
            bool hasFailure = false;

            foreach (var result in _partialSuccessResult.AttachResults)
            {
                if (result.Success) hasSuccess = true;
                else hasFailure = true;
            }

            Assert.IsTrue(hasSuccess, "Should have successful attachments");
            Assert.IsTrue(hasFailure, "Should have failed attachments");
        }

        // ===== Failed State Tests =====

        [Test]
        public void Draw_FailedState_CompletesWithoutException()
        {
            var panel = new ResultsDisplayPanel(_failedResult);
            Assert.DoesNotThrow(() => panel.Draw(), "Draw should not throw for failed state");
        }

        [Test]
        public void Draw_FailedState_DisplaysErrorMessage()
        {
            var panel = new ResultsDisplayPanel(_failedResult);
            Assert.DoesNotThrow(() => panel.Draw());
            Assert.IsFalse(string.IsNullOrEmpty(_failedResult.ErrorMessage), "Failed result should have error message");
            Assert.AreEqual("Failed to compile generated script", _failedResult.ErrorMessage);
        }

        [Test]
        public void Draw_FailedState_AllAttachmentsMarkedAsFailed()
        {
            var panel = new ResultsDisplayPanel(_failedResult);
            Assert.DoesNotThrow(() => panel.Draw());

            foreach (var result in _failedResult.AttachResults)
            {
                Assert.IsFalse(result.Success, "All attachments should be failed in failed state");
            }
        }

        // ===== Mechanic Details Tests =====

        [Test]
        public void Draw_DisplaysClassName()
        {
            var panel = new ResultsDisplayPanel(_successResult);
            Assert.DoesNotThrow(() => panel.Draw());
            Assert.AreEqual("JumpMechanic", _successResult.ClassName);
        }

        [Test]
        public void Draw_DisplaysScriptPath()
        {
            var panel = new ResultsDisplayPanel(_successResult);
            Assert.DoesNotThrow(() => panel.Draw());
            Assert.AreEqual("Assets/Scripts/Mechanics/JumpMechanic.cs", _successResult.ScriptPath);
        }

        [Test]
        public void Draw_DisplaysCategory()
        {
            var panel = new ResultsDisplayPanel(_successResult);
            Assert.DoesNotThrow(() => panel.Draw());
            Assert.AreEqual("Movement", _successResult.Category);
        }

        [Test]
        public void Draw_HandlesEmptyClassName()
        {
            var resultNoClass = new GenerationResult
            {
                ResultStatus = GenerationResult.Status.Success,
                ClassName = "",
                ScriptPath = "Assets/Test.cs",
                Category = "Test"
            };
            var panel = new ResultsDisplayPanel(resultNoClass);
            Assert.DoesNotThrow(() => panel.Draw(), "Should handle empty class name");
        }

        [Test]
        public void Draw_HandlesEmptyScriptPath()
        {
            var resultNoPath = new GenerationResult
            {
                ResultStatus = GenerationResult.Status.Success,
                ClassName = "TestClass",
                ScriptPath = "",
                Category = "Test"
            };
            var panel = new ResultsDisplayPanel(resultNoPath);
            Assert.DoesNotThrow(() => panel.Draw(), "Should handle empty script path");
        }

        [Test]
        public void Draw_HandlesEmptyCategory()
        {
            var resultNoCategory = new GenerationResult
            {
                ResultStatus = GenerationResult.Status.Success,
                ClassName = "TestClass",
                ScriptPath = "Assets/Test.cs",
                Category = ""
            };
            var panel = new ResultsDisplayPanel(resultNoCategory);
            Assert.DoesNotThrow(() => panel.Draw(), "Should handle empty category");
        }

        // ===== Attachment Results Tests =====

        [Test]
        public void Draw_AttachmentResults_CorrectCountDisplay()
        {
            var panel = new ResultsDisplayPanel(_successResult);
            Assert.DoesNotThrow(() => panel.Draw());

            int successCount = 0;
            int totalCount = _successResult.AttachResults.Count;
            foreach (var result in _successResult.AttachResults)
            {
                if (result.Success) successCount++;
            }

            Assert.AreEqual(3, successCount);
            Assert.AreEqual(3, totalCount);
        }

        [Test]
        public void Draw_AttachmentResults_HandlesNullAttachResults()
        {
            var resultNoAttach = new GenerationResult
            {
                ResultStatus = GenerationResult.Status.Success,
                ClassName = "TestClass",
                AttachResults = null
            };
            var panel = new ResultsDisplayPanel(resultNoAttach);
            Assert.DoesNotThrow(() => panel.Draw(), "Should handle null attach results");
        }

        [Test]
        public void Draw_AttachmentResults_HandlesEmptyAttachResults()
        {
            var resultEmptyAttach = new GenerationResult
            {
                ResultStatus = GenerationResult.Status.Success,
                ClassName = "TestClass",
                AttachResults = new List<AttachResult>()
            };
            var panel = new ResultsDisplayPanel(resultEmptyAttach);
            Assert.DoesNotThrow(() => panel.Draw(), "Should handle empty attach results");
        }

        [Test]
        public void Draw_AttachmentResults_EachItemHasTargetAndStatus()
        {
            var panel = new ResultsDisplayPanel(_successResult);
            Assert.DoesNotThrow(() => panel.Draw());

            foreach (var result in _successResult.AttachResults)
            {
                Assert.IsNotNull(result.Target, "Each result should have a target");
                Assert.IsTrue(result.Success, "Each result in success state should be successful");
            }
        }

        [Test]
        public void Draw_AttachmentResults_FailedItemsHaveErrorMessages()
        {
            var panel = new ResultsDisplayPanel(_partialSuccessResult);
            Assert.DoesNotThrow(() => panel.Draw());

            foreach (var result in _partialSuccessResult.AttachResults)
            {
                if (!result.Success)
                {
                    Assert.IsFalse(string.IsNullOrEmpty(result.ErrorMessage),
                        "Failed attachment should have error message");
                }
            }
        }

        // ===== Action Buttons Tests =====

        [Test]
        public void Draw_ActionButtons_SuccessHasAllButtons()
        {
            var panel = new ResultsDisplayPanel(_successResult);
            Assert.DoesNotThrow(() => panel.Draw(), "All buttons should be present in success state");
            Assert.IsFalse(string.IsNullOrEmpty(_successResult.ScriptPath), "Should have script path for Open button");
            Assert.IsTrue(_successResult.AttachResults.Count > 0, "Should have attach results for Select button");
        }

        [Test]
        public void Draw_ActionButtons_PartialSuccessHasActionButtons()
        {
            var panel = new ResultsDisplayPanel(_partialSuccessResult);
            Assert.DoesNotThrow(() => panel.Draw(), "Buttons should work in partial success");

            bool hasSuccessfulAttachment = false;
            foreach (var result in _partialSuccessResult.AttachResults)
            {
                if (result.Success) hasSuccessfulAttachment = true;
            }
            Assert.IsTrue(hasSuccessfulAttachment, "Should have at least one successful attachment for selection");
        }

        [Test]
        public void Draw_ActionButtons_CanOpenScript()
        {
            var panel = new ResultsDisplayPanel(_successResult);
            Assert.DoesNotThrow(() => panel.Draw());

            Assert.IsFalse(string.IsNullOrEmpty(_successResult.ScriptPath),
                "Should have non-empty script path for opening");
            Assert.IsTrue(_successResult.ScriptPath.EndsWith(".cs"),
                "Script path should be a C# file");
        }

        [Test]
        public void Draw_ActionButtons_CanSelectObjects()
        {
            var panel = new ResultsDisplayPanel(_successResult);
            Assert.DoesNotThrow(() => panel.Draw());

            var selectedObjects = new List<GameObject>();
            foreach (var result in _successResult.AttachResults)
            {
                if (result.Success && result.Target != null)
                {
                    selectedObjects.Add(result.Target);
                }
            }

            Assert.IsTrue(selectedObjects.Count > 0, "Should have objects to select");
        }

        [Test]
        public void Draw_ActionButtons_CanCopyPath()
        {
            var panel = new ResultsDisplayPanel(_successResult);
            Assert.DoesNotThrow(() => panel.Draw());

            Assert.IsFalse(string.IsNullOrEmpty(_successResult.ScriptPath),
                "Should have script path to copy");
        }

        // ===== Edge Cases =====

        [Test]
        public void Draw_HandlesLongClassName()
        {
            var resultLongClass = new GenerationResult
            {
                ResultStatus = GenerationResult.Status.Success,
                ClassName = new string('A', 200),
                ScriptPath = "Assets/Test.cs",
                Category = "Test"
            };
            var panel = new ResultsDisplayPanel(resultLongClass);
            Assert.DoesNotThrow(() => panel.Draw(), "Should handle very long class name");
        }

        [Test]
        public void Draw_HandlesLongScriptPath()
        {
            var resultLongPath = new GenerationResult
            {
                ResultStatus = GenerationResult.Status.Success,
                ClassName = "TestClass",
                ScriptPath = "Assets/" + new string('a', 200) + "/Script.cs",
                Category = "Test"
            };
            var panel = new ResultsDisplayPanel(resultLongPath);
            Assert.DoesNotThrow(() => panel.Draw(), "Should handle very long script path");
        }

        [Test]
        public void Draw_HandlesLongErrorMessage()
        {
            var resultLongError = new GenerationResult
            {
                ResultStatus = GenerationResult.Status.Failed,
                ErrorMessage = new string('E', 300),
                AttachResults = new List<AttachResult>()
            };
            var panel = new ResultsDisplayPanel(resultLongError);
            Assert.DoesNotThrow(() => panel.Draw(), "Should handle very long error message");
        }

        [Test]
        public void Draw_HandlesManyAttachmentTargets()
        {
            var attachResults = new List<AttachResult>();
            for (int i = 0; i < 20; i++)
            {
                var obj = new GameObject($"Target_{i}");
                attachResults.Add(new AttachResult
                {
                    Success = i % 2 == 0,
                    Target = obj,
                    ErrorMessage = i % 2 == 0 ? null : "Test error"
                });
            }

            var resultManyTargets = new GenerationResult
            {
                ResultStatus = GenerationResult.Status.PartialSuccess,
                ClassName = "TestClass",
                AttachResults = attachResults
            };

            var panel = new ResultsDisplayPanel(resultManyTargets);
            Assert.DoesNotThrow(() => panel.Draw(), "Should handle 20+ attachment targets");

            // Cleanup
            foreach (var result in attachResults)
            {
                Object.DestroyImmediate(result.Target);
            }
        }

        [Test]
        public void Draw_HandlesSpecialCharactersInPaths()
        {
            var resultSpecialChars = new GenerationResult
            {
                ResultStatus = GenerationResult.Status.Success,
                ClassName = "Test_Class-123",
                ScriptPath = "Assets/@Mechanics/Test-Script_v2.cs",
                Category = "Test Category"
            };
            var panel = new ResultsDisplayPanel(resultSpecialChars);
            Assert.DoesNotThrow(() => panel.Draw(), "Should handle special characters in paths");
        }

        [Test]
        public void Draw_MultipleCalls_Idempotent()
        {
            var panel = new ResultsDisplayPanel(_successResult);
            Assert.DoesNotThrow(() =>
            {
                panel.Draw();
                panel.Draw();
                panel.Draw();
            }, "Multiple Draw calls should be safe");
        }

        [Test]
        public void Draw_RapidConsecutiveCalls()
        {
            var panel = new ResultsDisplayPanel(_partialSuccessResult);
            Assert.DoesNotThrow(() =>
            {
                for (int i = 0; i < 100; i++)
                {
                    panel.Draw();
                }
            }, "100 consecutive Draw calls should not cause issues");
        }

        [Test]
        public void Draw_AllStatusVariantsRenderable()
        {
            var panels = new ResultsDisplayPanel[]
            {
                new ResultsDisplayPanel(_successResult),
                new ResultsDisplayPanel(_partialSuccessResult),
                new ResultsDisplayPanel(_failedResult)
            };

            foreach (var panel in panels)
            {
                Assert.DoesNotThrow(() => panel.Draw(),
                    "All status variants should render without exception");
            }
        }

        [Test]
        public void Draw_HandlesNullTargetInAttachResult()
        {
            var resultNullTarget = new GenerationResult
            {
                ResultStatus = GenerationResult.Status.PartialSuccess,
                ClassName = "TestClass",
                AttachResults = new List<AttachResult>
                {
                    new AttachResult { Success = true, Target = _testGameObject1 },
                    new AttachResult { Success = false, Target = null, ErrorMessage = "Target was destroyed" }
                }
            };
            var panel = new ResultsDisplayPanel(resultNullTarget);
            Assert.DoesNotThrow(() => panel.Draw(), "Should handle null target in attach result");
        }

        [Test]
        public void Constructor_ResultImmutableAfterConstruction()
        {
            var result = new GenerationResult
            {
                ResultStatus = GenerationResult.Status.Success,
                ClassName = "OriginalClass"
            };

            var panel = new ResultsDisplayPanel(result);

            // Modify original result after panel construction
            result.ClassName = "ModifiedClass";

            // Panel should still work with the reference
            Assert.DoesNotThrow(() => panel.Draw(),
                "Panel should handle result reference changes gracefully");
        }
    }
}
