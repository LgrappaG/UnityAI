using NUnit.Framework;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using MechanicsAssistant.Core;

namespace MechanicsAssistant.Tests.Core
{
    [TestFixture]
    public class BatchGenerationQueueTests
    {
        private BatchGenerationQueue _queue;

        [SetUp]
        public void Setup()
        {
            _queue = new BatchGenerationQueue();
        }

        [Test]
        public void BatchQueue_InitializesEmpty()
        {
            Assert.AreEqual(0, _queue.GetQueueSize());
            Assert.IsNotNull(_queue.GetResults());
        }

        [Test]
        public void BatchQueue_EnqueuesJob()
        {
            var targets = new List<GameObject> { new GameObject("test") };
            var jobId = _queue.EnqueueJob(targets, "Test prompt");

            Assert.AreEqual(1, _queue.GetQueueSize());
            Assert.GreaterOrEqual(jobId, 0);
        }

        [Test]
        public void BatchQueue_EnqueueMultipleJobs()
        {
            var targets = new List<GameObject> { new GameObject("test") };

            var jobId1 = _queue.EnqueueJob(targets, "Prompt 1");
            var jobId2 = _queue.EnqueueJob(targets, "Prompt 2");
            var jobId3 = _queue.EnqueueJob(targets, "Prompt 3");

            Assert.AreEqual(3, _queue.GetQueueSize());
            Assert.AreNotEqual(jobId1, jobId2);
            Assert.AreNotEqual(jobId2, jobId3);
        }

        [Test]
        public void BatchQueue_StoresJobMetadata()
        {
            var targets = new List<GameObject> { new GameObject("obj1"), new GameObject("obj2") };
            var prompt = "Custom jump mechanic";

            _queue.EnqueueJob(targets, prompt);

            Assert.AreEqual(1, _queue.GetProcessedCount());
        }

        [Test]
        public void BatchQueue_ProcessesBatch()
        {
            var targets = new List<GameObject> { new GameObject("test") };
            var jobId1 = _queue.EnqueueJob(targets, "Prompt 1");
            var jobId2 = _queue.EnqueueJob(targets, "Prompt 2");

            Assert.AreEqual(2, _queue.GetQueueSize());

            _queue.ProcessNextBatch();

            Assert.AreEqual(1, _queue.GetQueueSize());
        }

        [Test]
        public void BatchQueue_ClearsCompleted()
        {
            var targets = new List<GameObject> { new GameObject("test") };
            _queue.EnqueueJob(targets, "Prompt 1");

            Assert.AreEqual(1, _queue.GetQueueSize());

            _queue.Clear();

            Assert.AreEqual(0, _queue.GetQueueSize());
        }

        [Test]
        public void BatchQueue_TracksJobCount()
        {
            var targets = new List<GameObject> { new GameObject("test") };

            _queue.EnqueueJob(targets, "Prompt 1");
            _queue.EnqueueJob(targets, "Prompt 2");
            _queue.EnqueueJob(targets, "Prompt 3");

            Assert.AreEqual(3, _queue.GetTotalJobsEnqueued());
        }

        [Test]
        public void BatchQueue_AllowsPriorityJob()
        {
            var targets = new List<GameObject> { new GameObject("test") };

            _queue.EnqueueJob(targets, "Normal 1");
            _queue.EnqueueJob(targets, "Normal 2");
            var priorityId = _queue.EnqueueJobPriority(targets, "Urgent");

            Assert.AreEqual(3, _queue.GetQueueSize());
        }

        [Test]
        public void BatchQueue_BatchSizeConfigurable()
        {
            _queue.SetBatchSize(5);
            Assert.AreEqual(5, _queue.GetBatchSize());
        }

        [Test]
        public void BatchQueue_ReturnsProcessedCount()
        {
            var targets = new List<GameObject> { new GameObject("test") };
            _queue.EnqueueJob(targets, "Job 1");
            _queue.EnqueueJob(targets, "Job 2");

            _queue.ProcessNextBatch();

            Assert.Greater(_queue.GetProcessedCount(), 0);
        }

        [Test]
        public void BatchQueue_PeekNextJob()
        {
            var targets = new List<GameObject> { new GameObject("test") };
            var jobId = _queue.EnqueueJob(targets, "Peek test");

            var queuedJob = _queue.PeekNextJob();
            Assert.IsNotNull(queuedJob);
            Assert.AreEqual("Peek test", queuedJob?.Prompt);

            // Queue should still have 1 item
            Assert.AreEqual(1, _queue.GetQueueSize());
        }

        [Test]
        public void BatchQueue_CanPauseResume()
        {
            var targets = new List<GameObject> { new GameObject("test") };
            _queue.EnqueueJob(targets, "Job 1");

            _queue.Pause();
            Assert.IsTrue(_queue.IsPaused());

            _queue.Resume();
            Assert.IsFalse(_queue.IsPaused());
        }

        [Test]
        public void BatchQueue_MultipleTargetsPerJob()
        {
            var targets = new List<GameObject>
            {
                new GameObject("target1"),
                new GameObject("target2"),
                new GameObject("target3")
            };

            _queue.EnqueueJob(targets, "Multi-target mechanic");

            Assert.AreEqual(1, _queue.GetQueueSize());
        }
    }
}
