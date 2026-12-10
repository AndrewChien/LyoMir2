namespace GameSvr.Simulation.Replay;

public enum ReplayCommandType
{
    Move,
    Damage,
    Heal,
    Transfer
}

public sealed record ReplayEntityState(int Id, int MapId, int X, int Y, int Health, int Mana, int Flags);
public sealed record ReplaySnapshot(int Tick, IReadOnlyList<ReplayEntityState> Entities);
public sealed record ReplayInput(int Tick, int Sequence, ReplayCommandType Command, int EntityId, int ValueA, int ValueB, int ValueC = 0);
public sealed record DeterministicReplayDocument(
    int FormatVersion,
    ReplaySnapshot Snapshot,
    IReadOnlyList<ReplayInput> Inputs,
    string? ExpectedStateHash);
public sealed record DeterministicReplayResult(ulong StateHash, int FinalTick, int AppliedInputs, IReadOnlyList<ulong> TickHashes);

public static class DeterministicReplayEngine
{
    public static DeterministicReplayResult Run(DeterministicReplayDocument document)
    {
        if (document.FormatVersion != 1) throw new InvalidDataException($"不支持的确定性回放版本: {document.FormatVersion}。");
        Dictionary<int, MutableEntity> entities = new(document.Snapshot.Entities.Count);
        foreach (ReplayEntityState source in document.Snapshot.Entities.OrderBy(x => x.Id))
        {
            if (!entities.TryAdd(source.Id, new MutableEntity(source)))
                throw new InvalidDataException($"快照包含重复实体 ID: {source.Id}。");
        }

        ReplayInput[] inputs = document.Inputs.OrderBy(x => x.Tick).ThenBy(x => x.Sequence).ToArray();
        int currentTick = document.Snapshot.Tick;
        int applied = 0;
        List<ulong> tickHashes = [];
        foreach (IGrouping<int, ReplayInput> tickInputs in inputs.GroupBy(x => x.Tick))
        {
            if (tickInputs.Key < currentTick) throw new InvalidDataException("输入 Tick 早于快照 Tick。");
            currentTick = tickInputs.Key;
            foreach (ReplayInput input in tickInputs)
            {
                if (!entities.TryGetValue(input.EntityId, out MutableEntity? entity))
                    throw new InvalidDataException($"输入引用了不存在的实体: {input.EntityId}。");
                Apply(entity, input);
                applied++;
            }
            tickHashes.Add(HashState(currentTick, entities.Values));
        }

        ulong finalHash = HashState(currentTick, entities.Values);
        if (document.ExpectedStateHash is not null &&
            (!ulong.TryParse(document.ExpectedStateHash, System.Globalization.NumberStyles.HexNumber, null, out ulong expected) || expected != finalHash))
            throw new InvalidDataException($"关键状态哈希不匹配，期望 {document.ExpectedStateHash}，实际 {finalHash:X16}。");
        return new DeterministicReplayResult(finalHash, currentTick, applied, tickHashes);
    }

    private static void Apply(MutableEntity entity, ReplayInput input)
    {
        switch (input.Command)
        {
            case ReplayCommandType.Move:
                entity.X = Math.Clamp(entity.X + input.ValueA, short.MinValue, short.MaxValue);
                entity.Y = Math.Clamp(entity.Y + input.ValueB, short.MinValue, short.MaxValue);
                break;
            case ReplayCommandType.Damage:
                entity.Health = Math.Max(0, entity.Health - Math.Max(0, input.ValueA));
                entity.Flags = entity.Health == 0 ? entity.Flags | 1 : entity.Flags;
                break;
            case ReplayCommandType.Heal:
                entity.Health = Math.Min(input.ValueB, entity.Health + Math.Max(0, input.ValueA));
                break;
            case ReplayCommandType.Transfer:
                entity.MapId = input.ValueA;
                entity.X = input.ValueB;
                entity.Y = input.ValueC;
                break;
            default:
                throw new InvalidDataException($"未知回放命令: {input.Command}。");
        }
    }

    private static ulong HashState(int tick, IEnumerable<MutableEntity> entities)
    {
        ulong hash = 14695981039346656037UL;
        hash = Add(hash, tick);
        foreach (MutableEntity entity in entities.OrderBy(x => x.Id))
        {
            hash = Add(hash, entity.Id); hash = Add(hash, entity.MapId); hash = Add(hash, entity.X); hash = Add(hash, entity.Y);
            hash = Add(hash, entity.Health); hash = Add(hash, entity.Mana); hash = Add(hash, entity.Flags);
        }
        return hash;
    }

    private static ulong Add(ulong hash, int value)
    {
        hash ^= unchecked((uint)value);
        return hash * 1099511628211UL;
    }

    private sealed class MutableEntity
    {
        public MutableEntity(ReplayEntityState source) => (Id, MapId, X, Y, Health, Mana, Flags) =
            (source.Id, source.MapId, source.X, source.Y, source.Health, source.Mana, source.Flags);
        public int Id { get; }
        public int MapId { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public int Health { get; set; }
        public int Mana { get; }
        public int Flags { get; set; }
    }
}
