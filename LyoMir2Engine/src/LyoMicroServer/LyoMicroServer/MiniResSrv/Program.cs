using LyoMicroServer.Shared.Crypto;

namespace MiniResSrv;

internal static class Program
{
    private static int Main(string[] args)
    {
        LockBoxCrypto.SelfTest();

        var configPath = "Config.json";
        var initConfig = false;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--config" when i + 1 < args.Length:
                    configPath = args[++i];
                    break;
                case "--init-config":
                    initConfig = true;
                    break;
            }
        }

        if (initConfig)
        {
            ResourceCatalog.WriteSampleConfig(configPath);
            Console.WriteLine($"写入示例配置：{Path.GetFullPath(configPath)}");
            return 0;
        }

        if (!File.Exists(configPath))
        {
            Console.Error.WriteLine($"配置文件不存在：{Path.GetFullPath(configPath)}");
            Console.Error.WriteLine("可先运行：MiniResSrv --init-config [--config Config.json]");
            return 1;
        }

        var config = ResourceCatalog.LoadConfig(configPath);
        if (string.IsNullOrWhiteSpace(config.Password))
        {
            Console.Error.WriteLine("配置缺少 Password（明文口令）。");
            return 1;
        }

        using var catalog = new ResourceCatalog(config, Log);
        using var server = new MiniResourceHttpServer(catalog, Log);

        using var cts = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            cts.Cancel();
        };

        server.Run(cts.Token);
        return 0;
    }

    private static void Log(string message)
    {
        Console.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss}: {message}");
    }
}

