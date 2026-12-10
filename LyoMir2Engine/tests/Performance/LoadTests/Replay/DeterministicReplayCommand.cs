using System.Text.Json;
using System.Text.Json.Serialization;
using GameSvr.Simulation.Replay;

namespace Performance.LoadTests.Replay;

internal static class DeterministicReplayCommand
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public static int Run(string[] args)
    {
        string? action = ReadOption(args, "--deterministic-replay");
        if (action is null) return -1;
        switch (action.ToLowerInvariant())
        {
            case "create":
                string output = RequireOption(args, "--output");
                DeterministicReplayDocument fixture = CreateFixture();
                Write(output, fixture);
                Console.WriteLine($"确定性回放样例已写入: {Path.GetFullPath(output)}，hash={fixture.ExpectedStateHash}");
                return 0;
            case "run":
                string input = RequireOption(args, "--input");
                int repeat = ReadIntOption(args, "--repeat") ?? 2;
                DeterministicReplayDocument document = Read(input);
                ulong? firstHash = null;
                for (int i = 0; i < repeat; i++)
                {
                    DeterministicReplayResult result = DeterministicReplayEngine.Run(document);
                    firstHash ??= result.StateHash;
                    if (firstHash != result.StateHash) throw new InvalidOperationException("同快照与同输入流产生了不同状态哈希。");
                }
                Console.WriteLine($"确定性回放通过: repeats={repeat}, hash={firstHash:X16}");
                return 0;
            case "self-test":
                RunSelfTest();
                return 0;
            default:
                Console.Error.WriteLine($"未知确定性回放命令: {action}");
                return 2;
        }
    }

    private static void RunSelfTest()
    {
        DeterministicReplayDocument fixture = CreateFixture();
        ulong expected = DeterministicReplayEngine.Run(fixture).StateHash;
        for (int i = 0; i < 20; i++)
        {
            if (DeterministicReplayEngine.Run(fixture).StateHash != expected)
                throw new InvalidOperationException("重复回放状态哈希不稳定。");
        }

        string path = Path.Combine(Path.GetTempPath(), $"lyomir2-deterministic-{Guid.NewGuid():N}.json");
        try
        {
            Write(path, fixture);
            if (DeterministicReplayEngine.Run(Read(path)).StateHash != expected)
                throw new InvalidOperationException("JSON 往返后状态哈希发生变化。");
        }
        finally { File.Delete(path); }

        ReplayInput[] changedInputs = fixture.Inputs.ToArray();
        changedInputs[0] = changedInputs[0] with { ValueA = changedInputs[0].ValueA + 1 };
        DeterministicReplayDocument changed = fixture with { Inputs = changedInputs, ExpectedStateHash = null };
        if (DeterministicReplayEngine.Run(changed).StateHash == expected)
            throw new InvalidOperationException("不同输入未改变关键状态哈希。");
        Console.WriteLine($"确定性回放自测通过: repeats=20, hash={expected:X16}");
    }

    private static DeterministicReplayDocument CreateFixture()
    {
        ReplaySnapshot snapshot = new(100, new ReplayEntityState[]
        {
            new(1, 3, 100, 100, 1000, 200, 0),
            new(2, 3, 104, 100, 850, 120, 0),
            new(3, 7, 20, 30, 500, 80, 0)
        });
        ReplayInput[] inputs =
        {
            new(101, 0, ReplayCommandType.Move, 1, 1, 0),
            new(101, 1, ReplayCommandType.Damage, 2, 125, 0),
            new(102, 0, ReplayCommandType.Heal, 2, 40, 1000),
            new(103, 0, ReplayCommandType.Transfer, 3, 8, 50, 60),
            new(104, 0, ReplayCommandType.Damage, 1, 1001, 0)
        };
        DeterministicReplayDocument withoutHash = new(1, snapshot, inputs, null);
        ulong hash = DeterministicReplayEngine.Run(withoutHash).StateHash;
        return withoutHash with { ExpectedStateHash = hash.ToString("X16") };
    }

    private static DeterministicReplayDocument Read(string path) =>
        JsonSerializer.Deserialize<DeterministicReplayDocument>(File.ReadAllText(path), JsonOptions)
        ?? throw new InvalidDataException("确定性回放 JSON 为空。");

    private static void Write(string path, DeterministicReplayDocument document)
    {
        string fullPath = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath) ?? Environment.CurrentDirectory);
        File.WriteAllText(fullPath, JsonSerializer.Serialize(document, JsonOptions));
    }

    private static string RequireOption(string[] args, string name) => ReadOption(args, name) ?? throw new ArgumentException($"缺少参数 {name}。");
    private static string? ReadOption(string[] args, string name)
    {
        int index = Array.FindIndex(args, x => x.Equals(name, StringComparison.OrdinalIgnoreCase));
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }
    private static int? ReadIntOption(string[] args, string name)
    {
        string? value = ReadOption(args, name);
        if (value is null) return null;
        if (!int.TryParse(value, out int parsed) || parsed <= 0) throw new ArgumentException($"{name} 必须为正整数。");
        return parsed;
    }
}
