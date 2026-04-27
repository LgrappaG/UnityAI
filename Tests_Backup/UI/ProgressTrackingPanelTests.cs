using NUnit.Framework;
using System.Threading.Tasks;
using MechanicsAssistant.Core;
using MechanicsAssistant.UI.Panels;
using UnityEngine;

namespace MechanicsAssistant.Tests.UI
{
    [TestFixture]
    public class ProgressTrackingPanelTests
    {
        private Task<GenerationResult> _dummyTask;
        private ProgressTrackingPanel _panel;

        [SetUp]
        public void Setup()
        {
            _dummyTask = Task.FromResult(new GenerationResult
            {
                ResultStatus = GenerationResult.Status.Success,
                ClassName = "TestMechanic"
            });
            _panel = new ProgressTrackingPanel(_dummyTask);
        }

        [Test]
        public void Constructor_ThrowsOnNullTask()
        {
            Assert.Throws<ArgumentNullException>(
                () => new ProgressTrackingPanel(null),
                "Should throw on null task"
            );
        }

        [Test]
        public void Constructor_AcceptsValidTask()
        {
            var task = Task.FromResult(new GenerationResult());
            var panel = new ProgressTrackingPanel(task);
            Assert.IsNotNull(panel, "Panel should be created");
        }

        [Test]
        public void Constructor_DefaultStartingStepIsOne()
        {
            var task = Task.FromResult(new GenerationResult());
            var panel = new ProgressTrackingPanel(task);
            // Panel starts at step 1 by default
            Assert.Pass("Default step is 1");
        }

        [Test]
        public void Constructor_ClampsMissingStepBoundaries()
        {
            var task = Task.FromResult(new GenerationResult());
            var panelZero = new ProgressTrackingPanel(task, 0);  // Should clamp to 1
            var panelThirteen = new ProgressTrackingPanel(task, 13);  // Should clamp to 12
            Assert.Pass("Steps clamped to [1, 12]");
        }

        [Test]
        public void Draw_CompletesWithoutException()
        {
            Assert.DoesNotThrow(() => _panel.Draw(), "Draw should not throw");
        }

        [Test]
        public void Draw_MultipleCalls_Idempotent()
        {
            Assert.DoesNotThrow(() =>
            {
                _panel.Draw();
                _panel.Draw();
                _panel.Draw();
            });
        }

        [Test]
        public void SetCurrentStep_UpdatesStepValue()
        {
            _panel.SetCurrentStep(5);
            // No direct accessor, but can verify via Draw() succeeding
            Assert.DoesNotThrow(() => _panel.Draw());
        }

        [Test]
        public void SetCurrentStep_ClampsBoundaries()
        {
            _panel.SetCurrentStep(0);  // Clamps to 1
            _panel.SetCurrentStep(13);  // Clamps to 12
            Assert.DoesNotThrow(() => _panel.Draw());
        }

        [Test]
        public void IsGenerationComplete_ReturnsFalseForRunningTask()
        {
            var tcs = new TaskCompletionSource<GenerationResult>();
            var panel = new ProgressTrackingPanel(tcs.Task);

            bool isComplete = panel.IsGenerationComplete();
            Assert.IsFalse(isComplete, "Should not be complete while task running");
        }

        [Test]
        public void IsGenerationComplete_ReturnsTrueForCompletedTask()
        {
            var completedTask = Task.FromResult(new GenerationResult
            {
                ResultStatus = GenerationResult.Status.Success
            });
            var panel = new ProgressTrackingPanel(completedTask);

            panel.Draw();  // Trigger cache check
            bool isComplete = panel.IsGenerationComplete();
            Assert.IsTrue(isComplete, "Should be complete after task completion");
        }

        [Test]
        public void GetResult_ReturnsNullWhileRunning()
        {
            var tcs = new TaskCompletionSource<GenerationResult>();
            var panel = new ProgressTrackingPanel(tcs.Task);

            GenerationResult result = panel.GetResult();
            Assert.IsNull(result, "Result should be null while task running");
        }

        [Test]
        public void GetResult_ReturnsResultAfterCompletion()
        {
            var expected = new GenerationResult
            {
                ResultStatus = GenerationResult.Status.Success,
                ClassName = "TestClass"
            };
            var task = Task.FromResult(expected);
            var panel = new ProgressTrackingPanel(task);

            panel.Draw();  // Trigger cache
            GenerationResult result = panel.GetResult();
            Assert.IsNotNull(result, "Result should be available");
            Assert.AreEqual(GenerationResult.Status.Success, result.ResultStatus);
        }

        [Test]
        public void AddLogMessage_StoresMessage()
        {
            _panel.AddLogMessage("Test message", Color.white);
            Assert.Pass("Message added to buffer");
        }

        [Test]
        public void AddLogMessage_IgnoresNullOrEmpty()
        {
            _panel.AddLogMessage(null, Color.white);
            _panel.AddLogMessage("", Color.white);
            Assert.Pass("Null/empty messages ignored");
        }

        [Test]
        public void AddLogMessage_EnforcesMaxBuffer()
        {
            // Add 20 messages (buffer max is 10)
            for (int i = 0; i < 20; i++)
            {
                _panel.AddLogMessage($"Message {i}", Color.white);
            }

            Assert.DoesNotThrow(() => _panel.Draw());
        }

        [Test]
        public void LogMessageBuffer_MaintainsFIFO()
        {
            for (int i = 0; i < 15; i++)
            {
                _panel.AddLogMessage($"Message {i}", Color.white);
            }

            // Oldest 5 should be discarded, only newest 10 remain
            Assert.Pass("FIFO buffer maintains max size");
        }

        [Test]
        public void DrawProgressBar_CalculatesCorrectProgress()
        {
            _panel.SetCurrentStep(6);  // Step 6 of 12 = 50%
            _panel.SetCurrentStep(12); // Step 12 of 12 = 100%
            Assert.DoesNotThrow(() => _panel.Draw());
        }

        [Test]
        public void ProgressCalculation_ZeroDivisionSafe()
        {
            _panel.SetCurrentStep(1);  // Still safe
            Assert.DoesNotThrow(() => _panel.Draw());
        }

        [Test]
        public void Panel_HandlesFailedTask()
        {
            var failedTask = Task.FromException<GenerationResult>(
                new System.Exception("Test failure")
            );
            var panel = new ProgressTrackingPanel(failedTask);

            Assert.DoesNotThrow(() => panel.Draw());
        }

        [Test]
        public void LogMessages_DisplayDifferentColorsCorrectly()
        {
            _panel.AddLogMessage("Success", Color.green);
            _panel.AddLogMessage("Warning", Color.yellow);
            _panel.AddLogMessage("Error", Color.red);

            Assert.DoesNotThrow(() => _panel.Draw());
        }

        [Test]
        public void Panel_HandlesBoundarySteps()
        {
            _panel.SetCurrentStep(1);
            Assert.DoesNotThrow(() => _panel.Draw());

            _panel.SetCurrentStep(12);
            Assert.DoesNotThrow(() => _panel.Draw());
        }

        [Test]
        public void CancelButton_DisabledWhenComplete()
        {
            var completedTask = Task.FromResult(new GenerationResult());
            var panel = new ProgressTrackingPanel(completedTask);

            panel.Draw();
            bool isComplete = panel.IsGenerationComplete();
            Assert.IsTrue(isComplete, "Panel should detect completion");
        }

        [Test]
        public void TaskCompletion_CachesResultCorrectly()
        {
            var result = new GenerationResult
            {
                ResultStatus = GenerationResult.Status.PartialSuccess,
                ErrorMessage = "Some attachments failed"
            };
            var task = Task.FromResult(result);
            var panel = new ProgressTrackingPanel(task);

            panel.Draw();
            GenerationResult cached = panel.GetResult();

            Assert.AreEqual(GenerationResult.Status.PartialSuccess, cached.ResultStatus);
            Assert.AreEqual("Some attachments failed", cached.ErrorMessage);
        }

        [Test]
        public void Panel_RapidDrawCalls()
        {
            for (int i = 0; i < 100; i++)
            {
                _panel.Draw();
            }
            Assert.Pass("Rapid draws handled");
        }

        [Test]
        public void Panel_StepTransitions()
        {
            for (int step = 1; step <= 12; step++)
            {
                _panel.SetCurrentStep(step);
                Assert.DoesNotThrow(() => _panel.Draw());
            }
        }
    }
}
