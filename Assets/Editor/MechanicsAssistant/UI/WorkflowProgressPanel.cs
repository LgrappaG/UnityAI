using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace MechanicsAssistant.UI
{
    /// <summary>
    /// Displays real-time workflow execution progress with step indicators and timing.
    /// </summary>
    public class WorkflowProgressPanel
    {
        private int _currentStep;
        private string _statusMessage = "";
        private bool _isComplete;
        private string _errorMessage = "";
        private Stopwatch _timer;
        private Dictionary<string, long> _skillTimes = new();
        private Dictionary<int, string> _stepStatus = new();

        public int CurrentStep => _currentStep;
        public string StatusMessage => _statusMessage;
        public bool IsComplete => _isComplete;
        public string ErrorMessage => _errorMessage;

        public void SetCurrentStep(int step) => _currentStep = step;
        public void SetStatusMessage(string message) => _statusMessage = message;
        public void StartTimer() => _timer = Stopwatch.StartNew();
        public long GetElapsedTime() => _timer?.ElapsedMilliseconds ?? 0;
        public void RecordSkillTime(string skillName, long ms) => _skillTimes[skillName] = ms;
        public long GetSkillTime(string skillName) => _skillTimes.TryGetValue(skillName, out var time) ? time : 0;
        public void SetStepStatus(int idx, string status) => _stepStatus[idx] = status;
        public string GetStepStatus(int idx) => _stepStatus.TryGetValue(idx, out var status) ? status : "";
        public void SetComplete(bool complete) => _isComplete = complete;
        public void SetFailed(string error) { _isComplete = false; _errorMessage = error; }
    }
}
