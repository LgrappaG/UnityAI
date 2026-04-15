using UnityEditor;
using MechanicsAssistant.Core;

namespace MechanicsAssistant.UI
{
    /// <summary>
    /// BatchModeTab displays batch generation queue status and controls.
    /// Allows users to queue multiple mechanics and manage batch processing.
    /// </summary>
    public class BatchModeTab
    {
        private BatchGenerationQueue _queue;
        private bool _isPaused = false;

        public BatchModeTab(BatchGenerationQueue queue)
        {
            _queue = queue ?? new BatchGenerationQueue();
        }

        public void Draw()
        {
            EditorGUILayout.LabelField("Batch Generation Queue", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            var jobCount = _queue.GetPendingJobCount();
            EditorGUILayout.LabelField($"Pending Jobs: {jobCount}", EditorStyles.miniLabel);

            var currentJob = _queue.PeekNextJob();
            if (currentJob != null)
            {
                EditorGUILayout.LabelField($"Current: {currentJob.JobId}", EditorStyles.miniLabel);
            }

            EditorGUILayout.Space();

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(_isPaused ? "Resume Queue" : "Pause Queue", GUILayout.Height(25)))
            {
                if (_isPaused)
                    ResumeQueue();
                else
                    PauseQueue();
            }

            if (GUILayout.Button("Clear Queue", GUILayout.Height(25)))
            {
                _queue.ClearQueue();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("Batch Mode optimizes multiple mechanic generations by running pipeline once and attaching to all targets.", MessageType.Info);
        }

        public void PauseQueue()
        {
            _queue.Pause();
            _isPaused = true;
        }

        public void ResumeQueue()
        {
            _queue.Resume();
            _isPaused = false;
        }

        public bool IsPaused => _isPaused;
    }
}
