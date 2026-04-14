using System;
using UnityEngine;

namespace MechanicsAssistant.Security
{
    /// <summary>
    /// Manages API keys with secure storage (Keychain or Memory-only)
    /// Supports dual-mode operation: Windows Credential Manager for persistence
    /// or memory-only for paranoia mode (session-only, RAM-only storage)
    /// </summary>
    public class ApiKeyManager
    {
        private const string KEYCHAIN_TARGET = "MechanicsAssistant";
        private string _memoryKey;
        private bool _useMemoryOnly;

        public ApiKeyManager()
        {
            _memoryKey = null;
            _useMemoryOnly = false;
        }

        /// <summary>
        /// Save API key to secure storage
        /// </summary>
        /// <param name="apiKey">API key to save</param>
        /// <param name="memoryOnly">If true, store only in RAM (session-only paranoia mode)</param>
        /// <exception cref="ArgumentException">Thrown if apiKey is null or empty</exception>
        /// <exception cref="Exception">Thrown if keychain save fails</exception>
        public void SaveApiKey(string apiKey, bool memoryOnly = false)
        {
            if (string.IsNullOrEmpty(apiKey))
                throw new ArgumentException("API key cannot be empty");

            _useMemoryOnly = memoryOnly;

            if (memoryOnly)
            {
                _memoryKey = apiKey;
                Debug.Log("API key saved to memory (session only)");
            }
            else
            {
                if (CredentialManagerHelper.SaveCredential(KEYCHAIN_TARGET, apiKey))
                {
                    Debug.Log("API key saved to system keychain");
                }
                else
                {
                    throw new Exception("Failed to save API key to keychain");
                }
            }
        }

        /// <summary>
        /// Retrieve stored API key
        /// Checks memory first (if set), then keychain
        /// </summary>
        /// <returns>API key or null if not found</returns>
        public string GetApiKey()
        {
            if (_useMemoryOnly && _memoryKey != null)
            {
                return _memoryKey;
            }

            // Try keychain
            var keychainKey = CredentialManagerHelper.ReadCredential(KEYCHAIN_TARGET);
            if (keychainKey != null)
            {
                return keychainKey;
            }

            return null;
        }

        /// <summary>
        /// Clear stored API key from both memory and keychain
        /// </summary>
        public void ClearApiKey()
        {
            _memoryKey = null;
            CredentialManagerHelper.DeleteCredential(KEYCHAIN_TARGET);
            Debug.Log("API key cleared");
        }

        /// <summary>
        /// Check if API key is available
        /// </summary>
        /// <returns>True if API key is stored and accessible, false otherwise</returns>
        public bool HasApiKey()
        {
            return GetApiKey() != null;
        }
    }
}
