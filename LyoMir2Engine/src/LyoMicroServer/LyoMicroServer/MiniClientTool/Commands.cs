namespace MiniClientTool;

internal static class Commands
{
    public static int Split(string[] args)
    {
        var input = GetArg(args, "--input") ?? throw new ArgumentException("缺少 --input");
        var output = GetArg(args, "--out") ?? throw new ArgumentException("缺少 --out");
        var partSize = int.TryParse(GetArg(args, "--part-size"), out var v) ? v : 1024 * 64;
        var dataPassword = GetArg(args, "--data-password") ?? string.Empty;

        var inputFull = Path.GetFullPath(input);
        var outBase = Path.GetFullPath(output);

        var rc = MiniDataSplitter.Split(inputFull, outBase, partSize, dataPassword);
        return rc;
    }

    public static int Merge(string[] args)
    {
        var dir = GetArg(args, "--dir") ?? throw new ArgumentException("缺少 --dir");
        var output = GetArg(args, "--out") ?? throw new ArgumentException("缺少 --out");

        MiniDataMerger.Merge(Path.GetFullPath(dir), Path.GetFullPath(output));
        return 0;
    }

    public static int Compress(string[] args)
    {
        var input = GetArg(args, "--input") ?? throw new ArgumentException("缺少 --input");
        var output = GetArg(args, "--out") ?? throw new ArgumentException("缺少 --out");

        ZFileCompressor.CompressSingle(Path.GetFullPath(input), Path.GetFullPath(output));
        return 0;
    }

    public static int Build(string[] args)
    {
        var source = GetArg(args, "--source") ?? throw new ArgumentException("缺少 --source");
        var target = GetArg(args, "--target") ?? throw new ArgumentException("缺少 --target");
        var password = GetArg(args, "--password") ?? throw new ArgumentException("缺少 --password");
        var fileListPath = GetArg(args, "--file-list");
        var partSize = int.TryParse(GetArg(args, "--part-size"), out var v) ? v : 1024 * 64;
        var dataPassword = GetArg(args, "--data-password") ?? string.Empty;

        var sourceRoot = EnsureTrailingSeparator(Path.GetFullPath(source));
        var targetRoot = EnsureTrailingSeparator(Path.GetFullPath(target));

        var fileList = FileListLoader.Load(sourceRoot, fileListPath);

        // 1) split data/wzl
        foreach (var rel in fileList.Where(FileListLoader.IsWzlOrData))
        {
            var input = Path.Combine(sourceRoot, rel);
            var outDir = Path.Combine(targetRoot, Path.GetDirectoryName(rel) ?? string.Empty);
            MiniDataSplitter.Split(input, outDir, partSize, dataPassword);
        }

        // 2) map
        foreach (var rel in fileList.Where(FileListLoader.IsMap))
        {
            var input = Path.Combine(sourceRoot, rel);
            var outDir = Path.Combine(targetRoot, "Map");
            ZFileCompressor.CompressForCategory(input, outDir);
        }

        // 3) wav/mp3/ogg
        foreach (var rel in fileList.Where(FileListLoader.IsSound))
        {
            var input = Path.Combine(sourceRoot, rel);
            var outDir = Path.Combine(targetRoot, "wav");
            ZFileCompressor.CompressForCategory(input, outDir);
        }

        // 4) other files
        foreach (var rel in fileList.Where(FileListLoader.IsOther))
        {
            var input = Path.Combine(sourceRoot, rel);
            var outFile = Path.Combine(targetRoot, rel) + ".z";
            ZFileCompressor.CompressToZ(input, outFile);
        }

        // 5) pack
        Commands.Pack(["--target", targetRoot, "--password", password]);
        return 0;
    }

    public static int Pack(string[] args)
    {
        var target = GetArg(args, "--target") ?? throw new ArgumentException("缺少 --target");
        var password = GetArg(args, "--password") ?? throw new ArgumentException("缺少 --password");
        var outFile = GetArg(args, "--out") ?? Path.Combine(Path.GetFullPath(target), "MiniVer.dat");

        MiniVerPacker.Pack(Path.GetFullPath(target), Path.GetFullPath(outFile), password);
        return 0;
    }

    public static int List(string[] args)
    {
        var file = GetArg(args, "--file") ?? throw new ArgumentException("缺少 --file");
        var password = GetArg(args, "--password") ?? throw new ArgumentException("缺少 --password");

        MiniVerPacker.List(Path.GetFullPath(file), password);
        return 0;
    }

    private static string? GetArg(string[] args, string name)
    {
        for (var i = 0; i < args.Length; i++)
        {
            if (!string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (i + 1 >= args.Length)
            {
                return null;
            }

            return args[i + 1];
        }

        return null;
    }

    private static string EnsureTrailingSeparator(string path) =>
        path.EndsWith(Path.DirectorySeparatorChar) ? path : path + Path.DirectorySeparatorChar;
}
