using NUnit.Framework;
using MechanicsAssistant.Core;
using MechanicsAssistant.UI;

namespace MechanicsAssistant.Tests.UI
{
    [TestFixture]
    public class BatchModeTabTests
    {
        private BatchModeTab _tab;
        private BatchGenerationQueue _queue;

        [SetUp]
        public void Setup()
        {
            _queue = new BatchGenerationQueue();
            _tab = new BatchModeTab(_queue);
        }

        [Test]
        public void BatchModeTab_InitializesWithQueue()
        {
            Assert.IsNotNull(_tab);
        }

        [Test]
        public void BatchModeTab_DrawsWithoutErrors()
        {
            Assert.DoesNotThrow(() => _tab.Draw());
        }

        [Test]
        public void BatchModeTab_DisplaysQueueStatus()
        {
            _queue.EnqueueJob(new BatchGenerationQueue.GenerationJob { JobId = "job1", Prompt = "test" });
            Assert.DoesNotThrow(() => _tab.Draw());
        }

        [Test]
        public void BatchModeTab_AllowsPauseResume()
        {
            Assert.DoesNotThrow(() =>
            {
                _tab.PauseQueue();
                Assert.IsTrue(_tab.IsPaused);
                _tab.ResumeQueue();
                Assert.IsFalse(_tab.IsPaused);
            });
        }
    }
}
