using System.ComponentModel;
using System.Runtime.InteropServices;

namespace ZoneReborn.Bootstrap;

// Linked into the participating assemblies to avoid a dependency in bootstrap code.
internal static class ApplicationLayout
{
    public static string Root { get; } = FindRoot();

    private static string FindRoot()
    {
        DirectoryInfo runtime = new(AppContext.BaseDirectory);
        DirectoryInfo? parent = runtime.Parent;
        if (runtime.Name.Equals("dll", StringComparison.OrdinalIgnoreCase) && parent != null &&
            File.Exists(Path.Combine(parent.FullName, ".zonereborn-layout")))
            return parent.FullName;
        // Flat publish output and installations made before the layout change.
        return runtime.FullName;
    }

    public static string ConfigurationFile(string name)
    {
        string rootPath = Path.Combine(Root, name);
        return File.Exists(rootPath) ? rootPath : Path.Combine(AppContext.BaseDirectory, name);
    }

    public static void InitializeNativeSearch()
    {
        // Mixed-mode CefSharp and its native dependencies must resolve before
        // entering code whose JIT loads CefSharp.Core.Runtime.dll.
        if (OperatingSystem.IsWindows() && !SetDllDirectory(AppContext.BaseDirectory))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to configure the application native library directory.");
    }

    [DllImport("kernel32.dll", EntryPoint = "SetDllDirectoryW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetDllDirectory(string directory);
}
