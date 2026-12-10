namespace Performance.LoadTests.Capacity;

internal static class CapacityModelMath
{
    private const double BytesPerGiB = 1024d * 1024d * 1024d;

    public static int FindContiguousValidatedCapacity(IEnumerable<(int Count, bool Passed)> tiers)
    {
        int capacity = 0;
        foreach ((int count, bool passed) in tiers.OrderBy(static item => item.Count))
        {
            if (!passed)
            {
                break;
            }

            capacity = count;
        }

        return capacity;
    }

    public static int ApplyCapacityBudget(int validatedCapacity, double budgetFraction)
    {
        ValidateFraction(budgetFraction, nameof(budgetFraction));
        if (validatedCapacity <= 0)
        {
            return 0;
        }

        return Math.Max(1, checked((int)Math.Floor(validatedCapacity * budgetFraction)));
    }

    public static double FitSlopeThroughOrigin(
        IReadOnlyList<CapacityMemorySample> samples,
        Func<CapacityMemorySample, long> deltaSelector)
    {
        ArgumentNullException.ThrowIfNull(samples);
        ArgumentNullException.ThrowIfNull(deltaSelector);
        double numerator = 0;
        double denominator = 0;
        foreach (CapacityMemorySample sample in samples)
        {
            if (!sample.Passed || sample.SessionCount <= 0)
            {
                continue;
            }

            double delta = Math.Max(0, deltaSelector(sample));
            numerator += sample.SessionCount * delta;
            denominator += (double)sample.SessionCount * sample.SessionCount;
        }

        return denominator <= 0 ? 0 : numerator / denominator;
    }

    public static double MaximumRelativeDeviation(
        IReadOnlyList<CapacityMemorySample> samples,
        Func<CapacityMemorySample, long> deltaSelector,
        double slope)
    {
        ArgumentNullException.ThrowIfNull(samples);
        ArgumentNullException.ThrowIfNull(deltaSelector);
        if (slope <= 0)
        {
            return double.PositiveInfinity;
        }

        double maximum = 0;
        foreach (CapacityMemorySample sample in samples)
        {
            if (!sample.Passed || sample.SessionCount <= 0)
            {
                continue;
            }

            double expected = slope * sample.SessionCount;
            double actual = Math.Max(0, deltaSelector(sample));
            maximum = Math.Max(maximum, Math.Abs(actual - expected) / Math.Max(1, expected));
        }

        return maximum;
    }

    public static long CalculatePlanningBytesPerSession(
        IReadOnlyList<CapacityMemorySample> samples,
        double managedSlope,
        double privateSlope,
        double safetyFactor)
    {
        ArgumentNullException.ThrowIfNull(samples);
        if (safetyFactor < 1 || !double.IsFinite(safetyFactor))
        {
            throw new ArgumentOutOfRangeException(nameof(safetyFactor));
        }

        double largestTierDensity = samples
            .Where(static sample => sample.Passed && sample.SessionCount > 0)
            .Select(sample => Math.Max(
                Math.Max(0, sample.ManagedDeltaBytes),
                Math.Max(0, sample.PrivateDeltaBytes)) / (double)sample.SessionCount)
            .DefaultIfEmpty(0)
            .Max();
        double observed = Math.Max(Math.Max(managedSlope, privateSlope), largestTierDensity);
        return observed <= 0 ? 0 : checked((long)Math.Ceiling(observed * safetyFactor));
    }

    public static int CalculateSessionsPerGiB(long planningBytesPerSession, double memoryBudgetFraction)
    {
        ValidateFraction(memoryBudgetFraction, nameof(memoryBudgetFraction));
        if (planningBytesPerSession <= 0)
        {
            return 0;
        }

        return checked((int)Math.Floor(BytesPerGiB * memoryBudgetFraction / planningBytesPerSession));
    }

    public static int CalculateRobotCapacityPerCore(
        double decisionsPerSecondPerCore,
        int decisionIntervalMilliseconds,
        double cpuBudgetFraction)
    {
        ValidateFraction(cpuBudgetFraction, nameof(cpuBudgetFraction));
        if (!double.IsFinite(decisionsPerSecondPerCore) || decisionsPerSecondPerCore <= 0)
        {
            return 0;
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(decisionIntervalMilliseconds, 1);
        double decisionsPerSecondPerRobot = 1000d / decisionIntervalMilliseconds;
        return checked((int)Math.Floor(
            decisionsPerSecondPerCore * cpuBudgetFraction / decisionsPerSecondPerRobot));
    }

    public static double EstimateGameServerCoreRequirement(
        int activeMonsters,
        int totalPlayers,
        int inProcessRobots,
        int entityCapacityPerCore,
        int playerCapacityPerCore,
        int robotCapacityPerCore)
    {
        ValidateNonNegative(activeMonsters, nameof(activeMonsters));
        ValidateNonNegative(totalPlayers, nameof(totalPlayers));
        ValidateNonNegative(inProcessRobots, nameof(inProcessRobots));
        ValidatePositive(entityCapacityPerCore, nameof(entityCapacityPerCore));
        ValidatePositive(playerCapacityPerCore, nameof(playerCapacityPerCore));
        ValidatePositive(robotCapacityPerCore, nameof(robotCapacityPerCore));
        return activeMonsters / (double)entityCapacityPerCore
            + totalPlayers / (double)playerCapacityPerCore
            + inProcessRobots / (double)robotCapacityPerCore;
    }

    public static long EstimateGameServerSessionMemoryBytes(
        long fixedProcessBytes,
        int humanPlayers,
        int inProcessRobots,
        long humanBytesPerSession,
        long robotBytesPerSession)
    {
        ValidateNonNegative(fixedProcessBytes, nameof(fixedProcessBytes));
        ValidateNonNegative(humanPlayers, nameof(humanPlayers));
        ValidateNonNegative(inProcessRobots, nameof(inProcessRobots));
        ValidatePositive(humanBytesPerSession, nameof(humanBytesPerSession));
        ValidatePositive(robotBytesPerSession, nameof(robotBytesPerSession));
        return checked(fixedProcessBytes
            + humanPlayers * humanBytesPerSession
            + inProcessRobots * robotBytesPerSession);
    }

    private static void ValidateFraction(double value, string parameterName)
    {
        if (!double.IsFinite(value) || value <= 0 || value > 1)
        {
            throw new ArgumentOutOfRangeException(parameterName);
        }
    }

    private static void ValidateNonNegative(long value, string parameterName)
    {
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(parameterName);
        }
    }

    private static void ValidatePositive(long value, string parameterName)
    {
        if (value <= 0)
        {
            throw new ArgumentOutOfRangeException(parameterName);
        }
    }
}
