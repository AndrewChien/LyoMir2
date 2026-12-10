namespace Performance.LoadTests.Scenarios;

internal sealed class MovementVisibilityScenario : LoadScenarioBase
{
    private const int MapSize = 512;
    private const int ViewRadius = 12;
    private const int QueryStride = 4;

    public override string Id => "S1";

    public override string Name => "移动与视野广播";

    public override int DefaultActors => 2_000;

    public override int DefaultTicks => 500;

    protected override (long Operations, ulong StateHash) Execute(ScenarioRunOptions options, ScenarioMetricsCollector metrics)
    {
        Random random = new(options.Seed);
        Position[] positions = new Position[options.Actors];
        int[] cellCounts = System.Buffers.ArrayPool<int>.Shared.Rent(MapSize * MapSize);
        Array.Clear(cellCounts, 0, MapSize * MapSize);
        int[] touchedCells = new int[Math.Min(options.Actors, cellCounts.Length)];
        for (int i = 0; i < positions.Length; i++)
        {
            positions[i] = new Position(random.Next(MapSize), random.Next(MapSize));
        }

        try
        {
            long operations = 0;
            int touchedCount = 0;
            for (int tick = 0; tick < options.Ticks; tick++)
            {
                long tickStarted = ScenarioMetricsCollector.GetTimestamp();
                for (int i = 0; i < touchedCount; i++)
                {
                    cellCounts[touchedCells[i]] = 0;
                }
                touchedCount = 0;

                for (int i = 0; i < positions.Length; i++)
                {
                    ref Position position = ref positions[i];
                    int direction = (tick + i) & 3;
                    position.X = Math.Clamp(position.X + (direction == 0 ? 1 : direction == 2 ? -1 : 0), 0, MapSize - 1);
                    position.Y = Math.Clamp(position.Y + (direction == 1 ? 1 : direction == 3 ? -1 : 0), 0, MapSize - 1);
                    int cell = position.Y * MapSize + position.X;
                    if (cellCounts[cell] == 0)
                    {
                        touchedCells[touchedCount++] = cell;
                    }
                    cellCounts[cell]++;
                    operations++;
                }

                for (int i = 0; i < positions.Length; i++)
                {
                    ref readonly Position position = ref positions[i];
                    int minX = Math.Max(0, position.X - ViewRadius);
                    int maxX = Math.Min(MapSize - 1, position.X + ViewRadius);
                    int minY = Math.Max(0, position.Y - ViewRadius);
                    int maxY = Math.Min(MapSize - 1, position.Y + ViewRadius);
                    int visibleCount = 0;
                    bool fullWidth = maxX - minX == ViewRadius * 2;
                    for (int y = minY; y <= maxY; y += QueryStride)
                    {
                        int row = y * MapSize;
                        if (fullWidth)
                        {
                            int cell = row + minX;
                            visibleCount += cellCounts[cell] + cellCounts[cell + 4] + cellCounts[cell + 8] +
                                cellCounts[cell + 12] + cellCounts[cell + 16] + cellCounts[cell + 20] +
                                cellCounts[cell + 24];
                        }
                        else
                        {
                            for (int x = minX; x <= maxX; x += QueryStride)
                            {
                                visibleCount += cellCounts[row + x];
                            }
                        }
                    }
                    operations += visibleCount;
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
        finally
        {
            System.Buffers.ArrayPool<int>.Shared.Return(cellCounts, clearArray: true);
        }
    }

    private struct Position(int x, int y)
    {
        public int X = x;
        public int Y = y;
    }
}
