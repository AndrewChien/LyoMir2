using System.Reflection;
using System.Runtime;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Performance.LoadTests;

internal sealed record EnvironmentMetadata(
    DateTimeOffset CapturedAtUtc,
    string MachineName,
    string ProcessorName,
    int LogicalProcessorCount,
    int NumaNodeCount,
    long TotalAvailableMemoryBytes,
    string SystemDrive,
    string OperatingSystem,
    string OsArchitecture,
    string Framework,
    string RuntimeArchitecture,
    bool ServerGc,
    bool DynamicCodeSupported,
    string BuildConfiguration,
    string? ReadyToRun,
    string? TieredCompilation,
    string? DynamicPgo,
    string EntryAssemblyVersion)
{
    public static EnvironmentMetadata Capture()
    {
        return new EnvironmentMetadata(
            DateTimeOffset.UtcNow,
            Environment.MachineName,
            ReadProcessorName(),
            Environment.ProcessorCount,
            ReadNumaNodeCount(),
            GC.GetGCMemoryInfo().TotalAvailableMemoryBytes,
            Path.GetPathRoot(Environment.SystemDirectory) ?? string.Empty,
            RuntimeInformation.OSDescription,
            RuntimeInformation.OSArchitecture.ToString(),
            RuntimeInformation.FrameworkDescription,
            RuntimeInformation.ProcessArchitecture.ToString(),
            GCSettings.IsServerGC,
            RuntimeFeature.IsDynamicCodeSupported,
#if DEBUG
            "Debug",
#else
            "Release",
#endif
            Environment.GetEnvironmentVariable("DOTNET_ReadyToRun") ??
                Environment.GetEnvironmentVariable("COMPlus_ReadyToRun"),
            Environment.GetEnvironmentVariable("DOTNET_TieredCompilation") ??
                Environment.GetEnvironmentVariable("COMPlus_TieredCompilation"),
            Environment.GetEnvironmentVariable("DOTNET_TieredPGO") ?? Environment.GetEnvironmentVariable("COMPlus_TieredPGO"),
            Assembly.GetEntryAssembly()?.GetName().Version?.ToString() ?? "unknown");
    }

    public string ToSummary()
    {
        return $"CPU={ProcessorName}; logicalCores={LogicalProcessorCount}; numaNodes={NumaNodeCount}; " +
               $"memoryGiB={TotalAvailableMemoryBytes / 1024d / 1024d / 1024d:F2}; OS={OperatingSystem}; " +
               $"runtime={Framework}; architecture={RuntimeArchitecture}; serverGC={ServerGc}; configuration={BuildConfiguration}";
    }

    private static string ReadProcessorName()
    {
        if (!global::System.OperatingSystem.IsWindows())
        {
            return RuntimeInformation.ProcessArchitecture.ToString();
        }

        using RegistryKey? key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
        return key?.GetValue("ProcessorNameString")?.ToString()?.Trim() ?? "unknown";
    }

    private static int ReadNumaNodeCount()
    {
        if (!global::System.OperatingSystem.IsWindows())
        {
            return 1;
        }

        return GetNumaHighestNodeNumber(out uint highestNodeNumber)
            ? checked((int)highestNodeNumber + 1)
            : 1;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetNumaHighestNodeNumber(out uint highestNodeNumber);
}
