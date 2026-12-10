using System.Text;

namespace MirClient.Rendering.Vulkan;

internal static class VulkanLog
{
    private static readonly object Gate = new();
    private static string? _logPath;

    private static string LogPath => _logPath ??= Path.Combine(AppContext.BaseDirectory, "vulkan.log");

    public static void Error(string message, Exception? exception = null)
    {
        try
        {
            lock (Gate)
            {
                using var stream = new FileStream(LogPath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
                using var writer = new StreamWriter(stream, Encoding.UTF8);
                writer.WriteLine($"[{DateTimeOffset.Now:O}] {message}");
                if (exception != null)
                    writer.WriteLine(exception);
            }
        }
        catch
        {
            // Best-effort only.
        }
    }
}

