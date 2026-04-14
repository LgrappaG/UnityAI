using System;
using System.Collections.Generic;
using System.Linq;

namespace MechanicsAssistant.Hooks
{
    /// <summary>
    /// Interface for hook registry - manages hook registration and retrieval
    /// </summary>
    public interface IHookRegistry
    {
        /// <summary>Register a hook for firing during generation</summary>
        void Register(IGenerationHook hook);

        /// <summary>Unregister a previously registered hook</summary>
        void Unregister(IGenerationHook hook);

        /// <summary>Get all currently registered hooks (read-only collection)</summary>
        IReadOnlyList<IGenerationHook> GetAll();

        /// <summary>Clear all registered hooks</summary>
        void Clear();

        /// <summary>Check if a hook is currently registered</summary>
        bool IsRegistered(IGenerationHook hook);

        /// <summary>Get count of registered hooks</summary>
        int Count { get; }
    }

    /// <summary>
    /// Implementation of hook registry
    /// Manages registration, unregistration, and retrieval of generation hooks
    /// Thread-safe for registration operations (read operations not thread-safe)
    /// </summary>
    public class HookRegistry : IHookRegistry
    {
        private readonly List<IGenerationHook> _hooks = new();
        private readonly object _lockObject = new();

        /// <summary>
        /// Register a hook for firing during generation
        /// Hooks are fired in registration order (FIFO)
        /// </summary>
        /// <param name="hook">Hook implementation to register</param>
        /// <exception cref="ArgumentNullException">Thrown if hook is null</exception>
        /// <exception cref="InvalidOperationException">Thrown if identical hook already registered</exception>
        public void Register(IGenerationHook hook)
        {
            if (hook == null)
            {
                throw new ArgumentNullException(nameof(hook), "Hook cannot be null");
            }

            lock (_lockObject)
            {
                // Check for duplicate registration by reference
                if (_hooks.Contains(hook))
                {
                    throw new InvalidOperationException(
                        $"Hook '{hook.HookName}' (ID: {hook.HookId}) is already registered"
                    );
                }

                // Check for duplicate by ID to provide helpful error message
                var existingByID = _hooks.FirstOrDefault(h => h.HookId == hook.HookId);
                if (existingByID != null)
                {
                    throw new InvalidOperationException(
                        $"A hook with ID '{hook.HookId}' is already registered"
                    );
                }

                _hooks.Add(hook);
            }
        }

        /// <summary>
        /// Unregister a previously registered hook
        /// Safe to call even if hook not registered
        /// </summary>
        /// <param name="hook">Hook to unregister</param>
        /// <returns>True if hook was registered and removed, false if wasn't registered</returns>
        public bool Unregister(IGenerationHook hook)
        {
            if (hook == null)
            {
                return false;
            }

            lock (_lockObject)
            {
                return _hooks.Remove(hook);
            }
        }

        /// <summary>
        /// Get all currently registered hooks
        /// Returns a copy of the list for thread-safety
        /// </summary>
        public IReadOnlyList<IGenerationHook> GetAll()
        {
            lock (_lockObject)
            {
                return _hooks.ToList().AsReadOnly();
            }
        }

        /// <summary>
        /// Clear all registered hooks
        /// </summary>
        public void Clear()
        {
            lock (_lockObject)
            {
                _hooks.Clear();
            }
        }

        /// <summary>
        /// Check if a specific hook is currently registered
        /// </summary>
        public bool IsRegistered(IGenerationHook hook)
        {
            if (hook == null)
            {
                return false;
            }

            lock (_lockObject)
            {
                return _hooks.Contains(hook);
            }
        }

        /// <summary>
        /// Get count of currently registered hooks
        /// </summary>
        public int Count
        {
            get
            {
                lock (_lockObject)
                {
                    return _hooks.Count;
                }
            }
        }

        /// <summary>
        /// Get a hook by its ID
        /// </summary>
        /// <returns>Hook with matching ID, or null if not found</returns>
        public IGenerationHook GetById(string hookId)
        {
            if (string.IsNullOrEmpty(hookId))
            {
                return null;
            }

            lock (_lockObject)
            {
                return _hooks.FirstOrDefault(h => h.HookId == hookId);
            }
        }

        /// <summary>
        /// Get a hook by its name
        /// </summary>
        /// <returns>First hook with matching name, or null if not found</returns>
        public IGenerationHook GetByName(string hookName)
        {
            if (string.IsNullOrEmpty(hookName))
            {
                return null;
            }

            lock (_lockObject)
            {
                return _hooks.FirstOrDefault(h => h.HookName == hookName);
            }
        }
    }
}
