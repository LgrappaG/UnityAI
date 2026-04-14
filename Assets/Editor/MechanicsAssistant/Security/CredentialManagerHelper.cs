using System;
using System.Runtime.InteropServices;

namespace MechanicsAssistant.Security
{
    /// <summary>
    /// Windows Credential Manager wrapper for secure API key storage
    /// </summary>
    public static class CredentialManagerHelper
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct CREDENTIAL
        {
            public int Flags;
            public int Type;
            public string TargetName;
            public string Comment;
            public FILETIME LastWritten;
            public int CredentialBlobSize;
            public IntPtr CredentialBlob;
            public int Persist;
            public int AttributeCount;
            public IntPtr Attributes;
            public string TargetAlias;
            public string UserName;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct FILETIME
        {
            public int dwLowDateTime;
            public int dwHighDateTime;
        }

        [DllImport("Advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CredWrite(ref CREDENTIAL credential, UInt32 flags);

        [DllImport("Advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CredRead(string target, UInt32 type, UInt32 flags, out IntPtr credential);

        [DllImport("Advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CredDelete(string target, UInt32 type, UInt32 flags);

        [DllImport("Advapi32.dll", SetLastError = true)]
        private static extern void CredFree(IntPtr buffer);

        private const UInt32 CRED_TYPE_GENERIC = 1;
        private const UInt32 CRED_PERSIST_LOCAL_MACHINE = 2;

        /// <summary>
        /// Save credential to Windows Credential Manager
        /// </summary>
        /// <param name="targetName">Unique identifier for the credential</param>
        /// <param name="password">Password/credential data to store</param>
        /// <returns>True if successful, false otherwise</returns>
        public static bool SaveCredential(string targetName, string password)
        {
            try
            {
                CREDENTIAL cred = new CREDENTIAL
                {
                    TargetName = targetName,
                    UserName = Environment.UserName,
                    CredentialBlob = Marshal.StringToCoTaskMemUni(password),
                    CredentialBlobSize = password.Length * sizeof(char),
                    Type = (int)CRED_TYPE_GENERIC,
                    Persist = (int)CRED_PERSIST_LOCAL_MACHINE
                };

                return CredWrite(ref cred, 0);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Read credential from Windows Credential Manager
        /// </summary>
        /// <param name="targetName">Unique identifier for the credential</param>
        /// <returns>Retrieved credential or null if not found</returns>
        public static string ReadCredential(string targetName)
        {
            try
            {
                if (!CredRead(targetName, CRED_TYPE_GENERIC, 0, out IntPtr credPtr))
                    return null;

                CREDENTIAL cred = Marshal.PtrToStructure<CREDENTIAL>(credPtr);
                string password = Marshal.PtrToStringUni(cred.CredentialBlob, cred.CredentialBlobSize / sizeof(char));
                CredFree(credPtr);

                return password;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Delete credential from Windows Credential Manager
        /// </summary>
        /// <param name="targetName">Unique identifier for the credential</param>
        /// <returns>True if successful, false otherwise</returns>
        public static bool DeleteCredential(string targetName)
        {
            try
            {
                return CredDelete(targetName, CRED_TYPE_GENERIC, 0);
            }
            catch
            {
                return false;
            }
        }
    }
}
