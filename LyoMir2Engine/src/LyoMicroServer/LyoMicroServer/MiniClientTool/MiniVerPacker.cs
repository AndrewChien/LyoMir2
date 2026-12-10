using LyoMicroServer.Shared.Formats;

namespace MiniClientTool;

internal static class MiniVerPacker
{
    public static void Pack(string targetRoot, string outFile, string password)
    {
        targetRoot = Path.GetFullPath(targetRoot);
        outFile = Path.GetFullPath(outFile);

        var files = Directory.EnumerateFiles(targetRoot, "*.*", SearchOption.AllDirectories)
            .Where(f =>
            {
                var ext = Path.GetExtension(f);
                return ext.Equals(".MiniData", StringComparison.OrdinalIgnoreCase) || ext.Equals(".z", StringComparison.OrdinalIgnoreCase);
            })
            .ToList();

        MiniVerPackage.BuildPackage(files, targetRoot, outFile, password);
        Console.WriteLine($"写入：{outFile}");
    }

    public static void List(string packageFile, string password)
    {
        var pkg = new MiniVerPackage();
        pkg.LoadPackageFromFile(packageFile, password);

        if (!pkg.Inited)
        {
            Console.WriteLine("密码错误或包解析失败。");
            return;
        }

        foreach (var (name, md5) in pkg.EnumerateFileMd5().OrderBy(x => x.FileName))
        {
            Console.WriteLine($"{name}\t{md5}");
        }
    }
}

