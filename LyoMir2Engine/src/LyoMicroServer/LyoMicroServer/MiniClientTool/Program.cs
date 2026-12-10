using LyoMicroServer.Shared.Crypto;

namespace MiniClientTool;

internal static class Program
{
    private static int Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        if (args.Length == 0 || args[0] is "-h" or "--help")
        {
            PrintHelp();
            return 0;
        }

        LockBoxCrypto.SelfTest();

        var cmd = args[0].ToLowerInvariant();
        var rest = args.Skip(1).ToArray();

        try
        {
            return cmd switch
            {
                "split" => Commands.Split(rest),
                "merge" => Commands.Merge(rest),
                "compress" => Commands.Compress(rest),
                "build" => Commands.Build(rest),
                "pack" => Commands.Pack(rest),
                "list" => Commands.List(rest),
                _ => UnknownCommand(cmd)
            };
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 2;
        }
    }

    private static int UnknownCommand(string cmd)
    {
        Console.Error.WriteLine($"未知命令：{cmd}");
        PrintHelp();
        return 2;
    }

    private static void PrintHelp()
    {
        Console.WriteLine(
            """
MiniClientTool - Delphi MiniClientResMaker 的 C# 控制台替代

命令：
  split     拆分 .wzl/.data -> 分片 + .MiniData
  merge     合并分片目录 -> .wzl/.Data
  compress  单文件压缩 -> .z
  build     一键构建（split + compress + pack）
  pack      从 target 目录生成 MiniVer.dat
  list      列出 MiniVer.dat 内容

示例：
  MiniClientTool split --input C:\Client\Data\StateItem.wzl --out C:\MiniClient\Data\
  MiniClientTool merge --dir C:\MiniClient\Data\StateItem\ --out C:\Out\
  MiniClientTool build --source C:\Client\ --target C:\MiniClient\ --password 123456 --file-list files.txt --part-size 65536 --data-password ""
  MiniClientTool pack --target C:\MiniClient\ --password 123456
  MiniClientTool list --file C:\MiniClient\MiniVer.dat --password 123456
""");
    }
}
