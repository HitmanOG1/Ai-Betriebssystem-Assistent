using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace Ultron.Desktop.Services;

public sealed class WindowsCredentialStore
{
    private const uint GenericCredential = 1;
    private const uint LocalMachinePersistence = 2;
    private const string OpenAiTargetName = "ULTRON AI/OpenAI";
    private readonly string _targetName;

    public WindowsCredentialStore()
        : this(OpenAiTargetName)
    {
    }

    internal WindowsCredentialStore(string targetName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(targetName);
        _targetName = targetName;
    }

    public string? ReadOpenAiApiKey()
    {
        EnsureWindows();
        if (!CredRead(_targetName, GenericCredential, 0, out var credentialPointer))
        {
            var error = Marshal.GetLastWin32Error();
            if (error == 1168)
            {
                return null;
            }

            throw new Win32Exception(error, "Der OpenAI-Schlüssel konnte nicht aus der Windows-Anmeldeinformationsverwaltung gelesen werden.");
        }

        try
        {
            var credential = Marshal.PtrToStructure<NativeCredential>(credentialPointer);
            if (credential.CredentialBlob == IntPtr.Zero || credential.CredentialBlobSize == 0)
            {
                return null;
            }

            var bytes = new byte[credential.CredentialBlobSize];
            try
            {
                Marshal.Copy(credential.CredentialBlob, bytes, 0, bytes.Length);
                return Encoding.Unicode.GetString(bytes);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(bytes);
            }
        }
        finally
        {
            CredFree(credentialPointer);
        }
    }

    public void SaveOpenAiApiKey(string apiKey)
    {
        EnsureWindows();
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
        var normalizedKey = apiKey.Trim();
        if (normalizedKey.Length > 2560 || normalizedKey.Any(char.IsControl))
        {
            throw new ArgumentException("Der API-Schlüssel ist zu lang oder enthält ungültige Steuerzeichen.", nameof(apiKey));
        }

        var secretBytes = Encoding.Unicode.GetBytes(normalizedKey);
        var secretPointer = Marshal.AllocHGlobal(secretBytes.Length);
        var credentialPointer = Marshal.AllocHGlobal(Marshal.SizeOf<NativeCredential>());
        var structureWritten = false;
        try
        {
            Marshal.Copy(secretBytes, 0, secretPointer, secretBytes.Length);
            var credential = new NativeCredential
            {
                Type = GenericCredential,
                TargetName = _targetName,
                CredentialBlobSize = (uint)secretBytes.Length,
                CredentialBlob = secretPointer,
                Persist = LocalMachinePersistence,
                UserName = Environment.UserName
            };
            Marshal.StructureToPtr(credential, credentialPointer, fDeleteOld: false);
            structureWritten = true;

            if (!CredWrite(credentialPointer, 0))
            {
                throw new Win32Exception(
                    Marshal.GetLastWin32Error(),
                    "Der OpenAI-Schlüssel konnte nicht sicher in der Windows-Anmeldeinformationsverwaltung gespeichert werden.");
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(secretBytes);
            if (structureWritten)
            {
                Marshal.DestroyStructure<NativeCredential>(credentialPointer);
            }
            Marshal.FreeHGlobal(secretPointer);
            Marshal.FreeHGlobal(credentialPointer);
        }
    }

    public void DeleteOpenAiApiKey()
    {
        EnsureWindows();
        if (!CredDelete(_targetName, GenericCredential, 0))
        {
            var error = Marshal.GetLastWin32Error();
            if (error != 1168)
            {
                throw new Win32Exception(error, "Der OpenAI-Schlüssel konnte nicht aus der Windows-Anmeldeinformationsverwaltung gelöscht werden.");
            }
        }
    }

    private static void EnsureWindows()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("API-Schlüssel werden über die Windows-Anmeldeinformationsverwaltung geschützt.");
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NativeCredential
    {
        public uint Flags;
        public uint Type;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string TargetName;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string? Comment;
        public System.Runtime.InteropServices.ComTypes.FILETIME LastWritten;
        public uint CredentialBlobSize;
        public IntPtr CredentialBlob;
        public uint Persist;
        public uint AttributeCount;
        public IntPtr Attributes;
        public IntPtr TargetAlias;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string? UserName;
    }

    [DllImport("Advapi32.dll", EntryPoint = "CredReadW", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CredRead(string target, uint type, uint flags, out IntPtr credential);

    [DllImport("Advapi32.dll", EntryPoint = "CredWriteW", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CredWrite(IntPtr credential, uint flags);

    [DllImport("Advapi32.dll", EntryPoint = "CredDeleteW", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CredDelete(string target, uint type, uint flags);

    [DllImport("Advapi32.dll", EntryPoint = "CredFree")]
    private static extern void CredFree(IntPtr buffer);
}
