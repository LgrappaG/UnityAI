using System;
using System.Collections.Generic;
using UnityEngine;

namespace MechanicsAssistant.Core
{
    /// <summary>
    /// Base class for undoable actions in the mechanic generation pipeline.
    /// Derived classes implement specific rollback logic for different operation types.
    /// </summary>
    public abstract class UndoAction
    {
        /// <summary>
        /// User-friendly description of this action (e.g., "Attached ParkourMechanic to Player")
        /// </summary>
        public abstract string Description { get; }

        /// <summary>
        /// Executes the rollback operation for this action.
        /// Implementations should handle any errors gracefully and log them.
        /// </summary>
        public abstract void Rollback();

        /// <summary>
        /// Timestamp when this action was recorded (UTC)
        /// </summary>
        public DateTime Timestamp { get; protected set; }

        protected UndoAction()
        {
            Timestamp = DateTime.UtcNow;
        }
    }

    /// <summary>
    /// Action representing the removal of a script component from a GameObject during undo/rollback.
    /// Records that a script was attached, so rolling back will remove the attached script to undo the generation.
    /// </summary>
    public class RemoveScriptAction : UndoAction
    {
        private GameObject _targetObject;
        private Type _scriptType;

        public override string Description => $"Removed {_scriptType?.Name ?? "Unknown"} from {_targetObject?.name ?? "Unknown"}";

        /// <summary>
        /// Creates a RemoveScriptAction that will remove a script component from a GameObject when rolled back.
        /// This action represents the rollback of attaching a script during generation.
        /// </summary>
        /// <param name="targetObject">The GameObject to remove the component from</param>
        /// <param name="scriptType">The script component type to remove</param>
        /// <exception cref="ArgumentNullException">Thrown if targetObject or scriptType is null</exception>
        public RemoveScriptAction(GameObject targetObject, Type scriptType)
        {
            if (targetObject == null)
                throw new ArgumentNullException(nameof(targetObject), "Target GameObject cannot be null");
            if (scriptType == null)
                throw new ArgumentNullException(nameof(scriptType), "Script type cannot be null");

            _targetObject = targetObject;
            _scriptType = scriptType;
        }

        public override void Rollback()
        {
            if (_targetObject == null)
            {
                Debug.LogWarning("[UndoManager] Target GameObject was deleted; cannot rollback removal");
                return;
            }

            if (_scriptType == null)
            {
                Debug.LogWarning("[UndoManager] Script type is null; cannot rollback removal");
                return;
            }

            try
            {
                // Find and destroy the component
                var component = _targetObject.GetComponent(_scriptType);
                if (component != null)
                {
                    UnityEngine.Object.DestroyImmediate(component);
                    Debug.Log($"[UndoManager] Rolled back removal of {_scriptType.Name} from {_targetObject.name}");
                }
                else
                {
                    Debug.LogWarning($"[UndoManager] Component {_scriptType.Name} not found on {_targetObject.name}");
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[UndoManager] Failed to rollback removal: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// Manages undo history for generated mechanics with FIFO (First In, First Out) eviction.
    /// Maintains a history of up to 5 actions, removing the oldest action when the limit is exceeded.
    /// Supports rolling back any number of actions in reverse chronological order.
    /// </summary>
    public class UndoManager
    {
        private readonly List<UndoAction> _history;
        private readonly int _maxHistorySize;

        /// <summary>
        /// Creates a new UndoManager with configurable history limit.
        /// </summary>
        /// <param name="maxHistorySize">Maximum number of actions to keep in history (default: 5)</param>
        public UndoManager(int maxHistorySize = 5)
        {
            if (maxHistorySize < 1)
            {
                Debug.LogWarning("[UndoManager] maxHistorySize must be at least 1; using default of 5");
                maxHistorySize = 5;
            }

            _maxHistorySize = maxHistorySize;
            _history = new List<UndoAction>(_maxHistorySize);
        }

        /// <summary>
        /// Records a new action in the undo history.
        /// If history exceeds the size limit, the oldest (first in) action is removed per FIFO eviction.
        /// </summary>
        /// <param name="action">The action to record</param>
        public void RecordAction(UndoAction action)
        {
            if (action == null)
            {
                Debug.LogError("[UndoManager] Cannot record null action");
                return;
            }

            _history.Add(action);

            // Apply FIFO eviction: remove oldest action if we exceed max size
            while (_history.Count > _maxHistorySize)
            {
                _history.RemoveAt(0);  // Remove oldest (first) item
            }

            Debug.Log($"[UndoManager] Recorded action: {action.Description} ({_history.Count}/{_maxHistorySize})");
        }

        /// <summary>
        /// Rolls back the most recent action(s).
        /// If fewer than N actions are available, rolls back all available actions.
        /// </summary>
        /// <param name="count">Number of actions to undo (default: 1)</param>
        public void UndoN(int count = 1)
        {
            if (count < 1)
            {
                Debug.LogWarning("[UndoManager] UndoN count must be at least 1");
                return;
            }

            if (_history.Count == 0)
            {
                Debug.LogWarning("[UndoManager] No actions to undo");
                return;
            }

            int undoCount = Mathf.Min(count, _history.Count);

            // Rollback in reverse order (most recent first)
            for (int i = 0; i < undoCount; i++)
            {
                int lastIndex = _history.Count - 1;
                UndoAction action = _history[lastIndex];

                try
                {
                    action.Rollback();
                    _history.RemoveAt(lastIndex);
                    Debug.Log($"[UndoManager] Undid: {action.Description}");
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[UndoManager] Error rolling back action: {ex.Message}");
                    // Remove the action from history even if rollback failed
                    _history.RemoveAt(lastIndex);
                }
            }

            Debug.Log($"[UndoManager] Undo complete. Remaining history: {_history.Count}");
        }

        /// <summary>
        /// Clears all actions from the undo history.
        /// </summary>
        public void Clear()
        {
            _history.Clear();
            Debug.Log("[UndoManager] Undo history cleared");
        }

        /// <summary>
        /// Returns the number of actions currently in the undo history.
        /// </summary>
        public int GetHistoryCount()
        {
            return _history.Count;
        }

        /// <summary>
        /// Returns the maximum size of the undo history.
        /// </summary>
        public int GetMaxHistorySize()
        {
            return _maxHistorySize;
        }

        /// <summary>
        /// Checks if there are any actions available to undo.
        /// </summary>
        public bool CanUndo()
        {
            return _history.Count > 0;
        }

        /// <summary>
        /// Gets a description of the most recent action (useful for UI "Undo: [Action]" buttons).
        /// </summary>
        public string GetMostRecentActionDescription()
        {
            if (_history.Count == 0)
                return null;

            return _history[_history.Count - 1].Description;
        }
    }
}
