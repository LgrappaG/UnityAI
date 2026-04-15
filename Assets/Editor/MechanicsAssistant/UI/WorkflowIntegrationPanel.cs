using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using MechanicsAssistant.Workflows;
using MechanicsAssistant.GOAP;

namespace MechanicsAssistant.UI
{
    /// <summary>
    /// Main UI container coordinating all Phase 7B panels.
    /// Orchestrates workflow execution and UI state transitions.
    /// </summary>
    public class WorkflowIntegrationPanel
    {
        private WorkflowProgressPanel _progressPanel = new();
        private ConstraintsPanel _constraintsPanel = new();
        private MetricsDisplayPanel _metricsPanel = new();
        private StepConfigurationPanel _stepPanel = new();
        private MechanicsWorkflow _workflow = new();
        private bool _isExecuting;

        public WorkflowProgressPanel ProgressPanel => _progressPanel;
        public ConstraintsPanel ConstraintsPanel => _constraintsPanel;
        public MetricsDisplayPanel MetricsPanel => _metricsPanel;
        public StepConfigurationPanel StepPanel => _stepPanel;
        public bool IsExecuting => _isExecuting;

        public async Task<bool> ExecuteWorkflowAsync(List<GameObject> targets, string prompt)
        {
            if (_isExecuting) return false;

            _isExecuting = true;
            _progressPanel.SetComplete(false);
            _progressPanel.StartTimer();

            try
            {
                _progressPanel.SetStatusMessage("Starting workflow...");
                var constraints = _constraintsPanel.GetConstraints();

                var result = await _workflow.GenerateAsync(targets, prompt, constraints);

                UpdateUIFromResult(result);
                _progressPanel.SetComplete(result.Success);

                return result.Success;
            }
            catch (Exception ex)
            {
                _progressPanel.SetFailed($"Workflow error: {ex.Message}");
                return false;
            }
            finally
            {
                _isExecuting = false;
            }
        }

        public void UpdateUIFromResult(MechanicsWorkflow.WorkflowResult result)
        {
            if (result.PerSkillMetrics != null)
            {
                foreach (var kvp in result.PerSkillMetrics)
                {
                    _metricsPanel.SetSkillMetrics(kvp.Key, kvp.Value);
                    if (kvp.Value.TryGetValue("execution_time_ms", out var timeObj))
                    {
                        if (double.TryParse(timeObj.ToString(), out var timeMs))
                            _metricsPanel.AddCost(kvp.Key, (int)timeMs);
                    }
                }
            }

            _metricsPanel.SetTotalExecutionTimeMs((long)result.ExecutionTimeMs);
            _progressPanel.SetStatusMessage(result.Success ? "Workflow complete!" : $"Error: {result.ErrorMessage}");
        }

        public void ResetUI()
        {
            _progressPanel = new();
            _constraintsPanel.ResetToDefaults();
            _stepPanel.ResetToDefaults();
            _isExecuting = false;
        }

        public void ConfigureConstraints(int maxCostCents, string provider, bool skipOptimize)
        {
            _constraintsPanel.SetMaxCostCents(maxCostCents);
            _constraintsPanel.SetPreferredProvider(provider);
            _constraintsPanel.SetSkipOptimize(skipOptimize);
        }
    }
}
