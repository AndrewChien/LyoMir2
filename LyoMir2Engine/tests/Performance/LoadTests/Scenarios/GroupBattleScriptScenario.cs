namespace Performance.LoadTests.Scenarios;

internal sealed class GroupBattleScriptScenario : LoadScenarioBase
{
    public override string Id => "S3";

    public override string Name => "群战与脚本触发";

    public override int DefaultActors => 4_000;

    public override int DefaultTicks => 800;

    protected override (long Operations, ulong StateHash) Execute(ScenarioRunOptions options, ScenarioMetricsCollector metrics)
    {
        Combatant[] actors = new Combatant[options.Actors];
        for (int i = 0; i < actors.Length; i++)
        {
            actors[i] = new Combatant(2_000 + (i & 511), 80 + (i & 63), 30 + (i & 31), i & 1);
        }

        int[] targetPlan = new int[32 * actors.Length];
        byte[] damagePlan = new byte[targetPlan.Length];
        BuildPhasePlan(actors, targetPlan, damagePlan);

        long operations = 0;
        for (int tick = 0; tick < options.Ticks; tick++)
        {
            long tickStarted = ScenarioMetricsCollector.GetTimestamp();
            bool executeScript = tick % 10 == 0;
            if (executeScript)
            {
                int scriptOperations = 0;
                int phaseStart = (tick & 31) * actors.Length;
                for (int i = 0; i < actors.Length; i++)
                {
                    ref Combatant attacker = ref actors[i];
                    int planIndex = phaseStart + i;
                    int targetIndex = targetPlan[planIndex];
                    ref Combatant defender = ref actors[targetIndex];
                    int damage = damagePlan[planIndex];
                    if (((i + tick) & 7) == 0)
                    {
                        damage += 25;
                        int health = attacker.Health + 5;
                        attacker.Health = health > 3_000 ? 3_000 : health;
                        scriptOperations += 2;
                    }

                    defender.Health -= damage;
                    if (defender.Health <= 0)
                    {
                        defender.Health = 2_000 + (targetIndex & 511);
                    }
                }
                operations += actors.Length + scriptOperations;
            }
            else
            {
                int phaseStart = (tick & 31) * actors.Length;
                for (int i = 0; i < actors.Length; i++)
                {
                    int planIndex = phaseStart + i;
                    int targetIndex = targetPlan[planIndex];
                    ref Combatant defender = ref actors[targetIndex];
                    defender.Health -= damagePlan[planIndex];
                    if (defender.Health <= 0)
                    {
                        defender.Health = 2_000 + (targetIndex & 511);
                    }
                }
                operations += actors.Length;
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

    private static void BuildPhasePlan(
        ReadOnlySpan<Combatant> actors,
        Span<int> targetPlan,
        Span<byte> damagePlan)
    {
        for (int phase = 0; phase < 32; phase++)
        {
            int phaseStart = phase * actors.Length;
            for (int i = 0; i < actors.Length; i++)
            {
                int targetIndex = i + 1 + ((phase + i) & 31);
                if (targetIndex >= actors.Length)
                {
                    targetIndex -= actors.Length;
                }
                if (actors[i].Camp == actors[targetIndex].Camp)
                {
                    targetIndex = targetIndex + 1 == actors.Length ? 0 : targetIndex + 1;
                }

                int damage = actors[i].Attack - (actors[targetIndex].Defense >> 1);
                targetPlan[phaseStart + i] = targetIndex;
                damagePlan[phaseStart + i] = checked((byte)Math.Max(1, damage));
            }
        }
    }

    private struct Combatant(int health, int attack, int defense, int camp)
    {
        public int Health = health;
        public int Attack = attack;
        public int Defense = defense;
        public int Camp = camp;
    }
}
