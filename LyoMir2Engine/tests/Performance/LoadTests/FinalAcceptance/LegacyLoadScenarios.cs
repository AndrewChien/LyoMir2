using System.Text.Json;
using Performance.LoadTests.Scenarios;

namespace Performance.LoadTests.FinalAcceptance;

internal sealed class LegacyMovementVisibilityScenario : LoadScenarioBase
{
    private const int MapSize = 512;
    private const int ViewRadius = 12;

    public override string Id => "S1";
    public override string Name => "移动与视野广播";
    public override int DefaultActors => 2_000;
    public override int DefaultTicks => 500;

    protected override (long Operations, ulong StateHash) Execute(
        ScenarioRunOptions options,
        ScenarioMetricsCollector metrics)
    {
        Random random = new(options.Seed);
        Position[] positions = new Position[options.Actors];
        int[] cellCounts = new int[MapSize * MapSize];
        for (int i = 0; i < positions.Length; i++)
        {
            positions[i] = new Position(random.Next(MapSize), random.Next(MapSize));
        }

        long operations = 0;
        for (int tick = 0; tick < options.Ticks; tick++)
        {
            long tickStarted = ScenarioMetricsCollector.GetTimestamp();
            Array.Clear(cellCounts);
            for (int i = 0; i < positions.Length; i++)
            {
                ref Position position = ref positions[i];
                int direction = (tick + i) & 3;
                position.X = Math.Clamp(position.X + (direction == 0 ? 1 : direction == 2 ? -1 : 0), 0, MapSize - 1);
                position.Y = Math.Clamp(position.Y + (direction == 1 ? 1 : direction == 3 ? -1 : 0), 0, MapSize - 1);
                cellCounts[position.Y * MapSize + position.X]++;
                operations++;
            }

            for (int i = 0; i < positions.Length; i++)
            {
                ref readonly Position position = ref positions[i];
                int minX = Math.Max(0, position.X - ViewRadius);
                int maxX = Math.Min(MapSize - 1, position.X + ViewRadius);
                int minY = Math.Max(0, position.Y - ViewRadius);
                int maxY = Math.Min(MapSize - 1, position.Y + ViewRadius);
                for (int y = minY; y <= maxY; y += 4)
                {
                    for (int x = minX; x <= maxX; x += 4)
                    {
                        operations += cellCounts[y * MapSize + x];
                    }
                }
            }
            metrics.RecordTick(tickStarted);
        }

        ulong hash = StateHasher.Start;
        foreach (Position position in positions)
        {
            hash = StateHasher.Add(hash, position.X);
            hash = StateHasher.Add(hash, position.Y);
        }
        return (operations, hash);
    }

    private struct Position(int x, int y)
    {
        public int X = x;
        public int Y = y;
    }
}

internal sealed class LegacyMonsterAiScenario : LoadScenarioBase
{
    public override string Id => "S2";
    public override string Name => "怪物 AI 决策";
    public override int DefaultActors => 10_000;
    public override int DefaultTicks => 1_000;

    protected override (long Operations, ulong StateHash) Execute(
        ScenarioRunOptions options,
        ScenarioMetricsCollector metrics)
    {
        Random random = new(options.Seed);
        Monster[] monsters = new Monster[options.Actors];
        Target[] targets = new Target[Math.Max(64, options.Actors / 20)];
        for (int i = 0; i < monsters.Length; i++)
        {
            monsters[i] = new Monster(random.Next(512), random.Next(512), i % targets.Length, 100 + (i & 255));
        }
        for (int i = 0; i < targets.Length; i++)
        {
            targets[i] = new Target(random.Next(512), random.Next(512));
        }

        long operations = 0;
        for (int tick = 0; tick < options.Ticks; tick++)
        {
            long tickStarted = ScenarioMetricsCollector.GetTimestamp();
            for (int i = 0; i < monsters.Length; i++)
            {
                ref Monster monster = ref monsters[i];
                ref readonly Target target = ref targets[monster.TargetIndex];
                int dx = target.X - monster.X;
                int dy = target.Y - monster.Y;
                int distance = Math.Abs(dx) + Math.Abs(dy);
                if (distance <= 1)
                {
                    monster.Energy = monster.Energy > 0 ? monster.Energy - 1 : 255;
                }
                else if (((tick + i) & 1) == 0)
                {
                    monster.X += Math.Sign(dx);
                    monster.Y += Math.Sign(dy);
                }
                operations++;
            }
            metrics.RecordTick(tickStarted);
        }

        ulong hash = StateHasher.Start;
        foreach (Monster monster in monsters)
        {
            hash = StateHasher.Add(hash, monster.X);
            hash = StateHasher.Add(hash, monster.Y);
            hash = StateHasher.Add(hash, monster.Energy);
        }
        return (operations, hash);
    }

    private struct Monster(int x, int y, int targetIndex, int energy)
    {
        public int X = x;
        public int Y = y;
        public int TargetIndex = targetIndex;
        public int Energy = energy;
    }

    private readonly record struct Target(int X, int Y);
}

internal sealed class LegacyGroupBattleScriptScenario : LoadScenarioBase
{
    public override string Id => "S3";
    public override string Name => "群战与脚本触发";
    public override int DefaultActors => 4_000;
    public override int DefaultTicks => 800;

    protected override (long Operations, ulong StateHash) Execute(
        ScenarioRunOptions options,
        ScenarioMetricsCollector metrics)
    {
        Combatant[] actors = new Combatant[options.Actors];
        for (int i = 0; i < actors.Length; i++)
        {
            actors[i] = new Combatant(2_000 + (i & 511), 80 + (i & 63), 30 + (i & 31), i & 1);
        }

        long operations = 0;
        for (int tick = 0; tick < options.Ticks; tick++)
        {
            long tickStarted = ScenarioMetricsCollector.GetTimestamp();
            bool executeScript = tick % 10 == 0;
            for (int i = 0; i < actors.Length; i++)
            {
                ref Combatant attacker = ref actors[i];
                int targetIndex = (i + 1 + ((tick + i) & 31)) % actors.Length;
                ref Combatant defender = ref actors[targetIndex];
                if (attacker.Camp == defender.Camp)
                {
                    targetIndex = (targetIndex + 1) % actors.Length;
                    defender = ref actors[targetIndex];
                }

                int damage = Math.Max(1, attacker.Attack - (defender.Defense >> 1));
                if (executeScript && ((i + tick) & 7) == 0)
                {
                    damage += 25;
                    attacker.Health = Math.Min(3_000, attacker.Health + 5);
                    operations += 2;
                }

                defender.Health -= damage;
                if (defender.Health <= 0)
                {
                    defender.Health = 2_000 + (targetIndex & 511);
                }
                operations++;
            }
            metrics.RecordTick(tickStarted);
        }

        ulong hash = StateHasher.Start;
        foreach (Combatant actor in actors)
        {
            hash = StateHasher.Add(hash, actor.Health);
            hash = StateHasher.Add(hash, actor.Attack);
        }
        return (operations, hash);
    }

    private struct Combatant(int health, int attack, int defense, int camp)
    {
        public int Health = health;
        public int Attack = attack;
        public int Defense = defense;
        public int Camp = camp;
    }
}

internal sealed class LegacyLoginPersistenceScenario : LoadScenarioBase
{
    public override string Id => "S4";
    public override string Name => "登录与存档往返";
    public override int DefaultActors => 1_000;
    public override int DefaultTicks => 50;

    protected override (long Operations, ulong StateHash) Execute(
        ScenarioRunOptions options,
        ScenarioMetricsCollector metrics)
    {
        AccountState[] accounts = new AccountState[options.Actors];
        for (int i = 0; i < accounts.Length; i++)
        {
            accounts[i] = new AccountState(
                100_000 + i,
                $"LoadPlayer{i:D6}",
                20 + (i % 45),
                50_000L + i * 127L,
                [1000 + (i % 100), 2000 + (i % 50), 3000 + (i % 25)]);
        }

        long operations = 0;
        ulong hash = StateHasher.Start;
        for (int tick = 0; tick < options.Ticks; tick++)
        {
            long tickStarted = ScenarioMetricsCollector.GetTimestamp();
            long databaseStarted = ScenarioMetricsCollector.GetTimestamp();
            metrics.ObserveQueueDepth(accounts.Length);
            for (int i = 0; i < accounts.Length; i++)
            {
                AccountState state = accounts[i] with { Experience = accounts[i].Experience + tick + 1 };
                byte[] payload = JsonSerializer.SerializeToUtf8Bytes(state);
                AccountState restored = JsonSerializer.Deserialize<AccountState>(payload)
                    ?? throw new InvalidOperationException("存档反序列化失败。");
                accounts[i] = restored;
                hash = StateHasher.Add(hash, payload.Length);
                hash = StateHasher.Add(hash, restored.Experience);
                operations += 2;
            }
            metrics.RecordDatabaseLatency(databaseStarted);
            metrics.RecordTick(tickStarted);
        }
        return (operations, hash);
    }

    private sealed record AccountState(int Id, string Name, int Level, long Experience, int[] Inventory);
}
