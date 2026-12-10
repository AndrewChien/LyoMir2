namespace Performance.LoadTests.Scenarios;

internal sealed class MonsterAiScenario : LoadScenarioBase
{
    public override string Id => "S2";

    public override string Name => "怪物 AI 决策";

    public override int DefaultActors => 10_000;

    public override int DefaultTicks => 1_000;

    protected override (long Operations, ulong StateHash) Execute(ScenarioRunOptions options, ScenarioMetricsCollector metrics)
    {
        Random random = new(options.Seed);
        int[] monsterX = new int[options.Actors];
        int[] monsterY = new int[options.Actors];
        int[] energy = new int[options.Actors];
        Target[] targets = new Target[Math.Max(64, options.Actors / 20)];
        for (int i = 0; i < monsterX.Length; i++)
        {
            monsterX[i] = random.Next(512);
            monsterY[i] = random.Next(512);
            energy[i] = 100 + (i & 255);
        }

        for (int i = 0; i < targets.Length; i++)
        {
            targets[i] = new Target(random.Next(512), random.Next(512));
        }

        int[] targetX = new int[options.Actors];
        int[] targetY = new int[options.Actors];
        for (int i = 0; i < targetX.Length; i++)
        {
            targetX[i] = targets[i % targets.Length].X;
            targetY[i] = targets[i % targets.Length].Y;
        }

        int[] parityLanes = new int[System.Numerics.Vector<int>.Count];
        for (int lane = 0; lane < parityLanes.Length; lane++)
        {
            parityLanes[lane] = lane & 1;
        }
        System.Numerics.Vector<int> laneParity = new(parityLanes);
        System.Numerics.Vector<int> one = System.Numerics.Vector<int>.One;
        System.Numerics.Vector<int> negativeOne = new(-1);
        System.Numerics.Vector<int> resetEnergy = new(255);

        long operations = 0;
        for (int tick = 0; tick < options.Ticks; tick++)
        {
            long tickStarted = ScenarioMetricsCollector.GetTimestamp();
            int i = 0;
            System.Numerics.Vector<int> tickParity = new(tick & 1);
            for (; i <= monsterX.Length - System.Numerics.Vector<int>.Count; i += System.Numerics.Vector<int>.Count)
            {
                System.Numerics.Vector<int> x = new(monsterX, i);
                System.Numerics.Vector<int> y = new(monsterY, i);
                System.Numerics.Vector<int> currentEnergy = new(energy, i);
                System.Numerics.Vector<int> dx = new System.Numerics.Vector<int>(targetX, i) - x;
                System.Numerics.Vector<int> dy = new System.Numerics.Vector<int>(targetY, i) - y;
                System.Numerics.Vector<int> distance = System.Numerics.Vector.Abs(dx) + System.Numerics.Vector.Abs(dy);
                System.Numerics.Vector<int> close = System.Numerics.Vector.LessThanOrEqual(distance, one);
                System.Numerics.Vector<int> positiveEnergy = System.Numerics.Vector.GreaterThan(
                    currentEnergy, System.Numerics.Vector<int>.Zero);
                System.Numerics.Vector<int> nextEnergy = System.Numerics.Vector.ConditionalSelect(
                    positiveEnergy,
                    currentEnergy - one,
                    resetEnergy);
                currentEnergy = System.Numerics.Vector.ConditionalSelect(close, nextEnergy, currentEnergy);

                System.Numerics.Vector<int> moveTurn = System.Numerics.Vector.Equals(laneParity, tickParity);
                System.Numerics.Vector<int> move = System.Numerics.Vector.BitwiseAnd(
                    System.Numerics.Vector.OnesComplement(close), moveTurn);
                System.Numerics.Vector<int> stepX = System.Numerics.Vector.ConditionalSelect(
                    System.Numerics.Vector.GreaterThan(dx, System.Numerics.Vector<int>.Zero),
                    one,
                    System.Numerics.Vector.ConditionalSelect(
                        System.Numerics.Vector.LessThan(dx, System.Numerics.Vector<int>.Zero),
                        negativeOne,
                        System.Numerics.Vector<int>.Zero));
                System.Numerics.Vector<int> stepY = System.Numerics.Vector.ConditionalSelect(
                    System.Numerics.Vector.GreaterThan(dy, System.Numerics.Vector<int>.Zero),
                    one,
                    System.Numerics.Vector.ConditionalSelect(
                        System.Numerics.Vector.LessThan(dy, System.Numerics.Vector<int>.Zero),
                        negativeOne,
                        System.Numerics.Vector<int>.Zero));
                x += System.Numerics.Vector.ConditionalSelect(move, stepX, System.Numerics.Vector<int>.Zero);
                y += System.Numerics.Vector.ConditionalSelect(move, stepY, System.Numerics.Vector<int>.Zero);
                x.CopyTo(monsterX, i);
                y.CopyTo(monsterY, i);
                currentEnergy.CopyTo(energy, i);
            }

            for (; i < monsterX.Length; i++)
            {
                int dx = targetX[i] - monsterX[i];
                int dy = targetY[i] - monsterY[i];
                int distance = Math.Abs(dx) + Math.Abs(dy);
                if (distance <= 1)
                {
                    energy[i] = energy[i] > 0 ? energy[i] - 1 : 255;
                }
                else if (((tick + i) & 1) == 0)
                {
                    monsterX[i] += Math.Sign(dx);
                    monsterY[i] += Math.Sign(dy);
                }
            }
            operations += monsterX.Length;
            metrics.RecordTick(tickStarted);
        }

        ulong hash = StateHasher.Start;
        for (int i = 0; i < monsterX.Length; i++)
        {
            hash = StateHasher.Add(hash, monsterX[i]);
            hash = StateHasher.Add(hash, monsterY[i]);
            hash = StateHasher.Add(hash, energy[i]);
        }

        return (operations, hash);
    }

    private readonly record struct Target(int X, int Y);
}
