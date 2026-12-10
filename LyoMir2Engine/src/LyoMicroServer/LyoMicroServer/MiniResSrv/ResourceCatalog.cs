using System.Diagnostics;
using System.IO.Compression;
using System.Text.Json;
using LyoMicroServer.Shared.Compression;
using LyoMicroServer.Shared.Formats;
using LyoMicroServer.Shared.Resources;

namespace MiniResSrv;

public sealed class ResourceCatalog : IDisposable
{
    private readonly Action<string> _log;

    public ResourceCatalog(ServerConfig config, Action<string> log)
    {
        _log = log;
        Config = config;

        BufferSize = config.BufferSize > 0 ? config.BufferSize : 8192;
        WwwRootFullPath = MakeAbsolutePath(config.WwwRoot, AppContext.BaseDirectory);
        ResourcesRootFullPath = MakeAbsolutePath(config.ResourcesRoot, AppContext.BaseDirectory);
        ClientPathFullPath = string.IsNullOrWhiteSpace(config.ClientPath) ? string.Empty : EnsureTrailingSeparator(Path.GetFullPath(config.ClientPath));

        Images = new ImageResourceManager();
        Files = new FileResourceManager();

        Directory.CreateDirectory(WwwRootFullPath);
        Directory.CreateDirectory(ResourcesRootFullPath);

        Build();

        using var listStream = new MemoryStream();
        Images.WriteHeaders(listStream);
        Files.WriteHeaders(listStream);
        CompressedList = ZlibCodec.Compress(listStream.ToArray(), CompressionLevel.Fastest);
    }

    public ServerConfig Config { get; }
    public int BufferSize { get; }

    public string WwwRootFullPath { get; }
    public string ResourcesRootFullPath { get; }
    public string ClientPathFullPath { get; }

    public ImageResourceManager Images { get; }
    public FileResourceManager Files { get; }

    public byte[] CompressedList { get; }

    private void Build()
    {
        if (Config.Files.Count == 0)
        {
            _log("Config.Files 为空；不会加载任何资源文件。");
            return;
        }

        foreach (var entry in Config.Files)
        {
            if (string.IsNullOrWhiteSpace(entry.Path))
            {
                continue;
            }

            var fullPath = ResolveInputPath(entry.Path);
            if (!File.Exists(fullPath))
            {
                _log($"跳过：文件不存在：{fullPath}");
                continue;
            }

            var relative = MakeRelativeToClientPath(fullPath);
            if (string.IsNullOrEmpty(relative))
            {
                _log($"跳过：无法计算相对路径：{fullPath}");
                continue;
            }

            //加载data资源
            if (MiniResourceTypes.IsResourceFileName(fullPath))
            {
                try
                {
                    Images.Add(entry.Password ?? string.Empty, fullPath, relative);
                    _log($"[Data]已加载资源：{relative}");
                }
                catch (Exception ex)
                {
                    _log($"加载资源失败：{relative} => {ex.Message}");
                }

                continue;
            }

            //加载全球其他资源（包括wav）
            // Non-resource file => pack as .rar (to match Delphi behavior).
            var rarPath = Path.Combine(ResourcesRootFullPath, relative) + ".rar";
            Directory.CreateDirectory(Path.GetDirectoryName(rarPath) ?? ResourcesRootFullPath);

            if (!File.Exists(rarPath))
            {
                if (Config.AutoCompress && File.Exists(Config.WinRarPath))
                {
                    if (!RunWinRarPack(Config.WinRarPath, fullPath, rarPath))
                    {
                        _log($"WinRAR 压缩失败：{fullPath}");
                        continue;
                    }
                }
                else
                {
                    _log($"跳过：缺少 .rar 且未启用/未配置 WinRAR：{relative}");
                    continue;
                }
            }

            Files.Add(relative, fullPath, rarPath);
            _log($"[RAR]已加载压缩文件：{relative}");
        }
    }

    private bool RunWinRarPack(string winRarExe, string sourceFile, string destRar)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = winRarExe,
                UseShellExecute = false,
                CreateNoWindow = true,
                Arguments = $"a -ibck -inul -ep \"{destRar}\" \"{sourceFile}\""
            };

            using var p = Process.Start(psi);
            if (p is null)
            {
                return false;
            }

            p.WaitForExit();
            return p.ExitCode == 0 && File.Exists(destRar);
        }
        catch (Exception ex)
        {
            _log($"WinRAR 调用异常：{ex.Message}");
            return false;
        }
    }

    public static ServerConfig LoadConfig(string configPath)
    {
        var json = File.ReadAllText(configPath);
        var config = JsonSerializer.Deserialize(json, ServerConfigJsonContext.Default.ServerConfig);
        return config ?? new ServerConfig();
    }

    public static void WriteSampleConfig(string configPath)
    {
        var sample = new ServerConfig
        {
            ListenAddress = "0.0.0.0",
            Port = 80,
            Password = "123456",
            EnableBlacklist = false,
            AutoCompress = true,
            BufferSize = 8192,
            ClientPath = "..\\ClientAot\\",
            WwwRoot = "wwwroot",
            ResourcesRoot = "Resources",
            WinRarPath = "WinRAR\\WinRAR.exe",
            Files =
            [
                new ServerFileConfig { Path = "Data\\StateItem.wzl", Password = "" },
                new ServerFileConfig { Path = "Map\\1.map", Password = "" }
            ]
        };

        var json = JsonSerializer.Serialize(sample, ServerConfigJsonContext.Default.ServerConfig);
        var fullPath = Path.GetFullPath(configPath);
        var dir = Path.GetDirectoryName(fullPath);
        Directory.CreateDirectory(string.IsNullOrEmpty(dir) ? "." : dir);
        File.WriteAllText(fullPath, json);
    }

    private string ResolveInputPath(string path)
    {
        if (Path.IsPathRooted(path))
        {
            return Path.GetFullPath(path);
        }

        if (!string.IsNullOrEmpty(ClientPathFullPath))
        {
            return Path.GetFullPath(Path.Combine(ClientPathFullPath, path));
        }

        return Path.GetFullPath(path);
    }

    private string MakeRelativeToClientPath(string fullPath)
    {
        if (!string.IsNullOrEmpty(ClientPathFullPath) && fullPath.StartsWith(ClientPathFullPath, StringComparison.OrdinalIgnoreCase))
        {
            var rel = fullPath[ClientPathFullPath.Length..];
            return rel.TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Replace('/', '\\');
        }

        return Path.GetFileName(fullPath);
    }

    private static string MakeAbsolutePath(string path, string baseDir)
    {
        if (Path.IsPathRooted(path))
        {
            return Path.GetFullPath(path);
        }

        return Path.GetFullPath(Path.Combine(baseDir, path));
    }

    private static string EnsureTrailingSeparator(string path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return path;
        }

        return path.EndsWith(Path.DirectorySeparatorChar) ? path : path + Path.DirectorySeparatorChar;
    }

    public void Dispose()
    {
        Images.Dispose();
    }
}
