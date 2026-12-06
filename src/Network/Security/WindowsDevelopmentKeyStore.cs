using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Security.Principal;

namespace Network.Security;

/// <summary>One persistent development credential per Windows user on this computer.</summary>
[SupportedOSPlatform("windows")]
internal static class WindowsDevelopmentKeyStore
{
    private const string TargetName = "ZoneReborn/IsolatedDevelopment/v3";
    private const uint GenericCredential = 1;
    private const uint PersistOnThisComputer = 2;
    private const int NotFound = 1168;
    private const int KeySize = 32;

    public static byte[] ReadOrCreate()
    {
        try
        {
            using WindowsIdentity identity = WindowsIdentity.GetCurrent();
            string sid = identity.User?.Value
                ?? throw new InvalidOperationException("Не удалось определить пользователя Windows для локального ключа разработки.");
            // Serialize first use across independently started applications and logon sessions.
            using Mutex gate = new(false, @"Global\ZoneReborn.IsolatedDevelopmentKey." + sid);
            bool acquired = false;
            try
            {
                try { acquired = gate.WaitOne(TimeSpan.FromSeconds(5)); }
                catch (AbandonedMutexException) { acquired = true; }
                if (!acquired)
                    throw new InvalidOperationException("Хранилище локального ключа занято. Повторите подключение.");

                byte[]? existing = ReadExisting();
                if (existing != null) return existing;

                byte[] key = RandomNumberGenerator.GetBytes(KeySize);
                try
                {
                    Write(key);
                    return key;
                }
                catch
                {
                    CryptographicOperations.ZeroMemory(key);
                    throw;
                }
            }
            finally
            {
                if (acquired) gate.ReleaseMutex();
            }
        }
        catch (Exception exception) when (exception is Win32Exception or UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            throw new InvalidOperationException($"Не удалось открыть защищённое хранилище ключа разработки Windows. Запускайте сервер и редактор под одним пользователем либо задайте одинаковый {DevelopmentKey.EnvironmentVariable} в обоих процессах.", exception);
        }
    }

    private static byte[]? ReadExisting()
    {
        if (!CredRead(TargetName, GenericCredential, 0, out IntPtr pointer))
        {
            int error = Marshal.GetLastWin32Error();
            if (error == NotFound) return null;
            throw new Win32Exception(error);
        }
        try
        {
            NativeCredential credential = Marshal.PtrToStructure<NativeCredential>(pointer);
            if (credential.CredentialBlobSize != KeySize || credential.CredentialBlob == IntPtr.Zero)
                throw new InvalidOperationException($"Локальный ключ разработки повреждён. Проверьте запись '{TargetName}' в диспетчере учётных данных Windows. Ключ автоматически не заменён.");
            byte[] key = new byte[KeySize];
            Marshal.Copy(credential.CredentialBlob, key, 0, key.Length);
            // Clear the returned native copy; the persisted credential remains intact.
            Marshal.Copy(new byte[KeySize], 0, credential.CredentialBlob, KeySize);
            return key;
        }
        finally { CredFree(pointer); }
    }

    private static void Write(byte[] key)
    {
        GCHandle pinned = GCHandle.Alloc(key, GCHandleType.Pinned);
        try
        {
            NativeCredential credential = new()
            {
                Type = GenericCredential,
                TargetName = TargetName,
                UserName = "ZoneReborn isolated development",
                CredentialBlobSize = KeySize,
                CredentialBlob = pinned.AddrOfPinnedObject(),
                Persist = PersistOnThisComputer
            };
            if (!CredWrite(ref credential, 0)) throw new Win32Exception(Marshal.GetLastWin32Error());
        }
        finally { pinned.Free(); }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NativeCredential
    {
        public uint Flags;
        public uint Type;
        [MarshalAs(UnmanagedType.LPWStr)] public string? TargetName;
        [MarshalAs(UnmanagedType.LPWStr)] public string? Comment;
        public FILETIME LastWritten;
        public uint CredentialBlobSize;
        public IntPtr CredentialBlob;
        public uint Persist;
        public uint AttributeCount;
        public IntPtr Attributes;
        [MarshalAs(UnmanagedType.LPWStr)] public string? TargetAlias;
        [MarshalAs(UnmanagedType.LPWStr)] public string? UserName;
    }

    [DllImport("advapi32.dll", EntryPoint = "CredReadW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CredRead(string target, uint type, uint flags, out IntPtr credential);

    [DllImport("advapi32.dll", EntryPoint = "CredWriteW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CredWrite(ref NativeCredential credential, uint flags);

    [DllImport("advapi32.dll", ExactSpelling = true)]
    private static extern void CredFree(IntPtr credential);
}
