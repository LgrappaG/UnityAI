using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MechanicsAssistant.Core
{
    /// <summary>
    /// Queue system for batch generation of multiple mechanics.
    /// Optimizes API calls and enables efficient multi-target workflows.
    /// Supports priority jobs, pause/resume, batch size configuration.
    /// </summary>
    public class BatchGenerationQueue
    {
        public struct QueuedJob
        {
            public int JobID { get; set; }
            public List<GameObject> Targets { get; set; }
            public string Prompt { get; set; }
            public DateTime QueuedAt { get; set; }
            public bool IsPriority { get; set; }
        }

        private Queue<QueuedJob> _queue = new();
        private Stack<QueuedJob> _priorityQueue = new();
        private List<QueuedJob> _processed = new();
        private int _nextJobID = 0;
        private int _batchSize = 1;
        private bool _isPaused = false;
        private int _totalEnqueued = 0;

        public int EnqueueJob(List<GameObject> targets, string prompt)
        {
            var job = new QueuedJob
            {
                JobID = _nextJobID++,
                Targets = targets,
                Prompt = prompt,
                QueuedAt = DateTime.UtcNow,
                IsPriority = false
            };
            _queue.Enqueue(job);
            _totalEnqueued++;
            return job.JobID;
        }

        public int EnqueueJobPriority(List<GameObject> targets, string prompt)
        {
            var job = new QueuedJob
            {
                JobID = _nextJobID++,
                Targets = targets,
                Prompt = prompt,
                QueuedAt = DateTime.UtcNow,
                IsPriority = true
            };
            _priorityQueue.Push(job);
            _totalEnqueued++;
            return job.JobID;
        }

        public void ProcessNextBatch()
        {
            if (_isPaused || _queue.Count == 0)
                return;

            // Process priority jobs first
            while (_priorityQueue.Count > 0)
            {
                var job = _priorityQueue.Pop();
                _processed.Add(job);
            }

            // Process normal batch
            for (int i = 0; i < _batchSize && _queue.Count > 0; i++)
            {
                var job = _queue.Dequeue();
                _processed.Add(job);
            }
        }

        public QueuedJob? PeekNextJob()
        {
            if (_priorityQueue.Count > 0)
                return _priorityQueue.Peek();
            if (_queue.Count > 0)
                return _queue.Peek();
            return null;
        }

        public int GetQueueSize() => _queue.Count + _priorityQueue.Count;

        public int GetProcessedCount() => _processed.Count;

        public int GetTotalJobsEnqueued() => _totalEnqueued;

        public void SetBatchSize(int size)
        {
            _batchSize = Mathf.Max(1, size);
        }

        public int GetBatchSize() => _batchSize;

        public void Pause() => _isPaused = true;

        public void Resume() => _isPaused = false;

        public bool IsPaused() => _isPaused;

        public void Clear()
        {
            _queue.Clear();
            _priorityQueue.Clear();
            _processed.Clear();
        }

        public List<QueuedJob> GetProcessedJobs() => _processed.ToList();

        public void ClearProcessed() => _processed.Clear();
    }
}
