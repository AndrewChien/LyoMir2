using System.Security.Cryptography;
using System.Text;

namespace Performance.EcsComparison;

public sealed record MonsterWorkload(
    string SourcePath,
    string SourceSha256,
    int ParsedSpawnRows,
    int IgnoredRows,
    IReadOnlyList<MonsterSeed> Monsters,
    int[] RandomEntityIds,
    int[] StructuralEntityIds);

public static class MonsterWorkloadLoader
{
    public static MonsterWorkload Load(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        byte[] bytes = File.ReadAllBytes(path);
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        string text = Encoding.GetEncoding(936, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback)
            .GetString(bytes);

        List<MonsterSeed> monsters = new(32_768);
        int parsedRows = 0;
        int ignoredRows = 0;
        int entityId = 0;

        foreach (string rawLine in text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            string line = rawLine.Trim();
            if (line.Length == 0 || line[0] == ';')
            {
                continue;
            }

            string[] fields = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length < 7 ||
                !int.TryParse(fields[1], out int x) ||
                !int.TryParse(fields[2], out int y) ||
                !int.TryParse(fields[4], out int range) ||
                !int.TryParse(fields[5], out int count) ||
                !int.TryParse(fields[6], out int respawnMinutes))
            {
                ignoredRows++;
                continue;
            }

            int mapId = StableHash(fields[0]);
            int priority = fields.Length >= 8 && int.TryParse(fields[7], out int parsedPriority)
                ? parsedPriority
                : 100;
            int templateId = StableHash(fields[3]);
            parsedRows++;

            for (int sequence = 0; sequence < Math.Max(0, count); sequence++)
            {
                int id = entityId++;
                monsters.Add(new MonsterSeed(
                    id,
                    mapId,
                    templateId,
                    x + DeterministicOffset(id, range, 0),
                    y + DeterministicOffset(id, range, 1),
                    range,
                    respawnMinutes,
                    priority,
                    (id % 10) != 0));
            }
        }

        if (monsters.Count == 0)
        {
            throw new InvalidDataException($"未从 {path} 解析到怪物生成数据。");
        }

        int[] randomIds = new int[Math.Max(monsters.Count * 4, 65_536)];
        uint state = 0x20260712;
        for (int i = 0; i < randomIds.Length; i++)
        {
            state = unchecked(state * 1_664_525u + 1_013_904_223u);
            randomIds[i] = (int)(state % (uint)monsters.Count);
        }

        int structuralCount = Math.Max(1, monsters.Count / 20);
        int[] structuralIds = new int[structuralCount];
        for (int i = 0; i < structuralIds.Length; i++)
        {
            structuralIds[i] = (i * 19 + 7) % monsters.Count;
        }

        return new MonsterWorkload(
            Path.GetFullPath(path),
            Convert.ToHexString(SHA256.HashData(bytes)),
            parsedRows,
            ignoredRows,
            monsters,
            randomIds,
            structuralIds);
    }

    private static int StableHash(string value)
    {
        uint hash = 2_166_136_261;
        foreach (char c in value)
        {
            hash = unchecked((hash ^ c) * 16_777_619);
        }

        return unchecked((int)hash);
    }

    private static int DeterministicOffset(int id, int range, int axis)
    {
        if (range <= 0)
        {
            return 0;
        }

        uint mixed = unchecked((uint)(id * 1_103_515_245 + axis * 12_345));
        return (int)(mixed % (uint)(range * 2 + 1)) - range;
    }
}