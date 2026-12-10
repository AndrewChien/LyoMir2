using System.Diagnostics;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Performance.Benchmarks;

public static class VectorizationEvaluation
{
    private const int Trials = 11;
    private const int WarmupInvocations = 256;
    private const int TargetElementsPerTrial = 2_000_000;
    private static readonly int[] Counts = [29, 128, 512, 2_048, 16_384];
    private static long _measurementSink;

    public static VectorizationEvaluationReport Run()
    {
        List<VectorizationScenarioResult> scenarios =
        [
            EvaluateDistance(),
            EvaluateVisibility(),
            EvaluateAbility()
        ];
        return new VectorizationEvaluationReport(
            SchemaVersion: 1,
            CapturedAtUtc: DateTimeOffset.UtcNow,
            SourceRevision: Assembly.GetExecutingAssembly()
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
                .InformationalVersion ?? "unknown",
            Passed: true,
            Environment: new VectorizationEnvironment(
                RuntimeInformation.FrameworkDescription,
                RuntimeInformation.OSDescription,
                RuntimeInformation.ProcessArchitecture.ToString(),
                Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER") ?? "unknown",
                Environment.ProcessorCount,
                Vector.IsHardwareAccelerated,
                Vector<int>.Count,
                Vector256.IsHardwareAccelerated,
                Avx2.IsSupported),
            Policy: new VectorizationPolicy(
                Trials,
                WarmupInvocations,
                TargetElementsPerTrial,
                Counts,
                "Each implementation is validated against the scalar output before timing.",
                "Method order is shuffled with a fixed seed for every trial and size."),
            Scenarios: scenarios,
            Limitations:
            [
                "Production target and visibility candidates are AoS records with object, HashSet, dictionary, and semantic filtering work; the SoA kernels are an upper-bound proxy that excludes conversion cost.",
                "The ability kernel models homogeneous flat delta plus clamp. Production RecalcAbilitys processes 29 heterogeneous slots, packed min/max values, percentages, items, scripts, random ranges, and callbacks.",
                "Results are machine-local and must be rerun when CPU, runtime, source layout, candidate caps, or input distributions change.",
                "Explicit AVX2 is measured only when supported. No production code or unsafe block is introduced by this evaluation."
            ]);
    }

    public static void WriteReport(string path, VectorizationEvaluationReport report)
    {
        string fullPath = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        string json = JsonSerializer
            .Serialize(report, VectorizationEvaluationJsonContext.Default.VectorizationEvaluationReport)
            .ReplaceLineEndings("\n");
        File.WriteAllText(fullPath, json + "\n", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    private static VectorizationScenarioResult EvaluateDistance()
    {
        List<VectorizationSizeResult> results = [];
        foreach (int count in Counts)
        {
            DistanceData data = DistanceData.Create(count);
            MethodCase[] methods =
            [
                new("scalar-aos", true, () => DistanceScalarAos(data.Candidates, data.CenterX, data.CenterY, data.Range)),
                new("scalar-soa", true, () => DistanceScalar(data.X, data.Y, data.CenterX, data.CenterY, data.Range)),
                new("vector-soa", true, () => DistanceVector(data.X, data.Y, data.CenterX, data.CenterY, data.Range)),
                new("avx2-soa", Avx2.IsSupported, () => DistanceAvx2(data.X, data.Y, data.CenterX, data.CenterY, data.Range)),
                new("vector-pack", true, () => DistancePackVector(data)),
                new("avx2-pack", Avx2.IsSupported, () => DistancePackAvx2(data))
            ];
            int expected = methods[0].Action();
            foreach (MethodCase method in methods)
            {
                if (method.Supported)
                {
                    EnsureEqual($"batch-distance-{method.Name}", count, expected, method.Action());
                }
            }
            results.Add(Measure(count, expected, "scalar-aos", methods));
        }

        return new VectorizationScenarioResult(
            "batch-distance",
            "Chebyshev range count over separate X/Y arrays",
            "Robot.Core visible actors are AoS and usually short; monster target candidates are capped at 512 and AOE candidates at 2,048.",
            results);
    }

    private static VectorizationScenarioResult EvaluateVisibility()
    {
        List<VectorizationSizeResult> results = [];
        foreach (int count in Counts)
        {
            VisibilityData data = VisibilityData.Create(count);
            MethodCase[] methods =
            [
                new("scalar-aos", true, () => VisibilityScalarAos(data)),
                new("scalar-soa", true, () => VisibilityScalar(data)),
                new("vector-soa", true, () => VisibilityVector(data)),
                new("avx2-soa", Avx2.IsSupported, () => VisibilityAvx2(data)),
                new("vector-pack", true, () => VisibilityPackVector(data)),
                new("avx2-pack", Avx2.IsSupported, () => VisibilityPackAvx2(data))
            ];
            int expected = methods[0].Action();
            foreach (MethodCase method in methods)
            {
                if (method.Supported)
                {
                    EnsureEqual($"visibility-mask-{method.Name}", count, expected, method.Action());
                }
            }
            results.Add(Measure(count, expected, "scalar-aos", methods));
        }

        return new VectorizationScenarioResult(
            "visibility-mask",
            "Map/layer/faction/excluded-entity/square-range mask count over SoA columns",
            "ObserverGrid consumes SpatialEntry AoS candidates and then performs HashSet/dictionary delta tracking and object-level visibility semantics.",
            results);
    }

    private static VectorizationScenarioResult EvaluateAbility()
    {
        List<VectorizationSizeResult> results = [];
        foreach (int count in Counts)
        {
            AbilityData data = AbilityData.Create(count);
            int[] expectedOutput = new int[count];
            int[] vectorOutput = new int[count];
            int[] avxOutput = new int[count];
            _ = AbilityScalar(data.BaseValues, data.Deltas, expectedOutput);
            _ = AbilityVector(data.BaseValues, data.Deltas, vectorOutput);
            EnsureSequenceEqual("ability-flat-clamp", count, expectedOutput, vectorOutput);
            if (Avx2.IsSupported)
            {
                _ = AbilityAvx2(data.BaseValues, data.Deltas, avxOutput);
                EnsureSequenceEqual("ability-flat-clamp-avx2", count, expectedOutput, avxOutput);
            }

            MethodCase[] methods =
            [
                new("scalar", true, () => AbilityScalar(data.BaseValues, data.Deltas, data.Output)),
                new("vector", true, () => AbilityVector(data.BaseValues, data.Deltas, data.Output)),
                new("avx2", Avx2.IsSupported, () => AbilityAvx2(data.BaseValues, data.Deltas, data.Output))
            ];
            results.Add(Measure(count, methods[0].Action(), "scalar", methods));
        }

        return new VectorizationScenarioResult(
            "ability-flat-clamp",
            "Homogeneous signed flat-delta add and ushort clamp",
            "A player has 29 script ability slots, but production recalculation is heterogeneous and processes one object at a time. This kernel is a SIMD upper bound.",
            results);
    }

    private static VectorizationSizeResult Measure(
        int count,
        int expected,
        string baselineName,
        IReadOnlyList<MethodCase> methods)
    {
        foreach (MethodCase method in methods)
        {
            if (!method.Supported)
            {
                continue;
            }
            for (int warmup = 0; warmup < WarmupInvocations; warmup++)
            {
                _measurementSink = method.Action();
            }
        }
        Thread.Sleep(25);

        int invocations = Math.Max(1, TargetElementsPerTrial / count);
        Dictionary<string, List<double>> samples = methods.ToDictionary(
            method => method.Name,
            _ => new List<double>(Trials),
            StringComparer.Ordinal);
        for (int trial = 0; trial < Trials; trial++)
        {
            List<MethodCase> order = [.. methods];
            Shuffle(order, new Random(20260714 + count * 31 + trial));
            foreach (MethodCase method in order)
            {
                if (!method.Supported)
                {
                    continue;
                }

                long guard = 0;
                long started = Stopwatch.GetTimestamp();
                for (int invocation = 0; invocation < invocations; invocation++)
                {
                    guard += method.Action();
                }
                double elapsedNanoseconds = Stopwatch.GetElapsedTime(started).TotalNanoseconds;
                Volatile.Write(ref _measurementSink, guard);
                samples[method.Name].Add(elapsedNanoseconds / invocations);
            }
        }

        double scalarMedian = Median(samples[baselineName]);
        List<VectorizationMethodResult> methodResults = [];
        foreach (MethodCase method in methods)
        {
            if (!method.Supported)
            {
                methodResults.Add(new VectorizationMethodResult(method.Name, false, null, null, null));
                continue;
            }

            double medianNanoseconds = Median(samples[method.Name]);
            methodResults.Add(new VectorizationMethodResult(
                method.Name,
                true,
                medianNanoseconds,
                medianNanoseconds / count,
                scalarMedian / medianNanoseconds));
        }

        return new VectorizationSizeResult(count, invocations, expected, methodResults);
    }

    private static int DistanceScalar(int[] x, int[] y, int centerX, int centerY, int range)
    {
        int count = 0;
        for (int i = 0; i < x.Length; i++)
        {
            int distance = Math.Max(Math.Abs(x[i] - centerX), Math.Abs(y[i] - centerY));
            if (distance <= range)
            {
                count++;
            }
        }
        return count;
    }

    private static int DistanceScalarAos(
        DistanceCandidate[] candidates,
        int centerX,
        int centerY,
        int range)
    {
        int count = 0;
        foreach (DistanceCandidate candidate in candidates)
        {
            int distance = Math.Max(Math.Abs(candidate.X - centerX), Math.Abs(candidate.Y - centerY));
            count += distance <= range ? 1 : 0;
        }
        return count;
    }

    private static int DistancePackVector(DistanceData data)
    {
        PackDistance(data);
        return DistanceVector(data.X, data.Y, data.CenterX, data.CenterY, data.Range);
    }

    private static int DistancePackAvx2(DistanceData data)
    {
        PackDistance(data);
        return DistanceAvx2(data.X, data.Y, data.CenterX, data.CenterY, data.Range);
    }

    private static void PackDistance(DistanceData data)
    {
        for (int i = 0; i < data.Candidates.Length; i++)
        {
            data.X[i] = data.Candidates[i].X;
            data.Y[i] = data.Candidates[i].Y;
        }
    }

    private static int DistanceVector(int[] x, int[] y, int centerX, int centerY, int range)
    {
        int width = Vector<int>.Count;
        int last = x.Length - x.Length % width;
        int count = 0;
        Vector<int> centerXVector = new(centerX);
        Vector<int> centerYVector = new(centerY);
        Vector<int> rangeVector = new(range);
        for (int i = 0; i < last; i += width)
        {
            Vector<int> dx = Vector.Abs(new Vector<int>(x, i) - centerXVector);
            Vector<int> dy = Vector.Abs(new Vector<int>(y, i) - centerYVector);
            Vector<int> within = Vector.LessThanOrEqual(Vector.Max(dx, dy), rangeVector);
            count -= Vector.Sum(within);
        }
        for (int i = last; i < x.Length; i++)
        {
            int distance = Math.Max(Math.Abs(x[i] - centerX), Math.Abs(y[i] - centerY));
            count += distance <= range ? 1 : 0;
        }
        return count;
    }

    private static int DistanceAvx2(int[] x, int[] y, int centerX, int centerY, int range)
    {
        if (!Avx2.IsSupported)
        {
            return DistanceScalar(x, y, centerX, centerY, range);
        }

        const int width = 8;
        int last = x.Length - x.Length % width;
        int count = 0;
        Vector256<int> centerXVector = Vector256.Create(centerX);
        Vector256<int> centerYVector = Vector256.Create(centerY);
        Vector256<int> rangeVector = Vector256.Create(range);
        Vector256<int> allBits = Vector256.Create(-1);
        ref int xReference = ref MemoryMarshal.GetArrayDataReference(x);
        ref int yReference = ref MemoryMarshal.GetArrayDataReference(y);
        for (int i = 0; i < last; i += width)
        {
            Vector256<int> dx = Avx2.Abs(Avx2.Subtract(
                Vector256.LoadUnsafe(ref xReference, (nuint)i), centerXVector)).AsInt32();
            Vector256<int> dy = Avx2.Abs(Avx2.Subtract(
                Vector256.LoadUnsafe(ref yReference, (nuint)i), centerYVector)).AsInt32();
            Vector256<int> outside = Avx2.CompareGreaterThan(Avx2.Max(dx, dy), rangeVector);
            count += CountTrueLanes(Avx2.Xor(outside, allBits));
        }
        for (int i = last; i < x.Length; i++)
        {
            int distance = Math.Max(Math.Abs(x[i] - centerX), Math.Abs(y[i] - centerY));
            count += distance <= range ? 1 : 0;
        }
        return count;
    }

    private static int VisibilityScalar(VisibilityData data)
    {
        int count = 0;
        for (int i = 0; i < data.X.Length; i++)
        {
            if (data.MapId[i] == data.RequiredMapId &&
                data.EntityId[i] != data.ExcludedEntityId &&
                (data.Layer[i] & data.AllowedLayers) != 0 &&
                (data.Faction[i] & data.ExcludedFaction) == 0 &&
                Math.Abs(data.X[i] - data.CenterX) <= data.Range &&
                Math.Abs(data.Y[i] - data.CenterY) <= data.Range)
            {
                count++;
            }
        }
        return count;
    }

    private static int VisibilityScalarAos(VisibilityData data)
    {
        int count = 0;
        foreach (VisibilityCandidate candidate in data.Candidates)
        {
            if (candidate.MapId == data.RequiredMapId &&
                candidate.EntityId != data.ExcludedEntityId &&
                (candidate.Layer & data.AllowedLayers) != 0 &&
                (candidate.Faction & data.ExcludedFaction) == 0 &&
                Math.Abs(candidate.X - data.CenterX) <= data.Range &&
                Math.Abs(candidate.Y - data.CenterY) <= data.Range)
            {
                count++;
            }
        }
        return count;
    }

    private static int VisibilityPackVector(VisibilityData data)
    {
        PackVisibility(data);
        return VisibilityVector(data);
    }

    private static int VisibilityPackAvx2(VisibilityData data)
    {
        PackVisibility(data);
        return VisibilityAvx2(data);
    }

    private static void PackVisibility(VisibilityData data)
    {
        for (int i = 0; i < data.Candidates.Length; i++)
        {
            VisibilityCandidate candidate = data.Candidates[i];
            data.X[i] = candidate.X;
            data.Y[i] = candidate.Y;
            data.MapId[i] = candidate.MapId;
            data.EntityId[i] = candidate.EntityId;
            data.Layer[i] = candidate.Layer;
            data.Faction[i] = candidate.Faction;
        }
    }

    private static int VisibilityVector(VisibilityData data)
    {
        int width = Vector<int>.Count;
        int last = data.X.Length - data.X.Length % width;
        int count = 0;
        Vector<int> allBits = new(-1);
        Vector<int> zero = Vector<int>.Zero;
        Vector<int> requiredMap = new(data.RequiredMapId);
        Vector<int> excludedEntity = new(data.ExcludedEntityId);
        Vector<int> allowedLayers = new(data.AllowedLayers);
        Vector<int> excludedFaction = new(data.ExcludedFaction);
        Vector<int> centerX = new(data.CenterX);
        Vector<int> centerY = new(data.CenterY);
        Vector<int> range = new(data.Range);
        for (int i = 0; i < last; i += width)
        {
            Vector<int> mask = Vector.Equals(new Vector<int>(data.MapId, i), requiredMap);
            mask &= Vector.Xor(Vector.Equals(new Vector<int>(data.EntityId, i), excludedEntity), allBits);
            mask &= Vector.Xor(Vector.Equals(new Vector<int>(data.Layer, i) & allowedLayers, zero), allBits);
            mask &= Vector.Equals(new Vector<int>(data.Faction, i) & excludedFaction, zero);
            mask &= Vector.LessThanOrEqual(Vector.Abs(new Vector<int>(data.X, i) - centerX), range);
            mask &= Vector.LessThanOrEqual(Vector.Abs(new Vector<int>(data.Y, i) - centerY), range);
            count -= Vector.Sum(mask);
        }
        count += VisibilityScalarTail(data, last);
        return count;
    }

    private static int VisibilityAvx2(VisibilityData data)
    {
        if (!Avx2.IsSupported)
        {
            return VisibilityScalar(data);
        }

        const int width = 8;
        int last = data.X.Length - data.X.Length % width;
        int count = 0;
        Vector256<int> allBits = Vector256.Create(-1);
        Vector256<int> zero = Vector256<int>.Zero;
        Vector256<int> requiredMap = Vector256.Create(data.RequiredMapId);
        Vector256<int> excludedEntity = Vector256.Create(data.ExcludedEntityId);
        Vector256<int> allowedLayers = Vector256.Create(data.AllowedLayers);
        Vector256<int> excludedFaction = Vector256.Create(data.ExcludedFaction);
        Vector256<int> centerX = Vector256.Create(data.CenterX);
        Vector256<int> centerY = Vector256.Create(data.CenterY);
        Vector256<int> range = Vector256.Create(data.Range);
        ref int mapReference = ref MemoryMarshal.GetArrayDataReference(data.MapId);
        ref int entityReference = ref MemoryMarshal.GetArrayDataReference(data.EntityId);
        ref int layerReference = ref MemoryMarshal.GetArrayDataReference(data.Layer);
        ref int factionReference = ref MemoryMarshal.GetArrayDataReference(data.Faction);
        ref int xReference = ref MemoryMarshal.GetArrayDataReference(data.X);
        ref int yReference = ref MemoryMarshal.GetArrayDataReference(data.Y);
        for (int i = 0; i < last; i += width)
        {
            Vector256<int> mask = Avx2.CompareEqual(
                Vector256.LoadUnsafe(ref mapReference, (nuint)i), requiredMap);
            mask = Avx2.And(mask, Avx2.Xor(Avx2.CompareEqual(
                Vector256.LoadUnsafe(ref entityReference, (nuint)i), excludedEntity), allBits));
            mask = Avx2.And(mask, Avx2.Xor(Avx2.CompareEqual(Avx2.And(
                Vector256.LoadUnsafe(ref layerReference, (nuint)i), allowedLayers), zero), allBits));
            mask = Avx2.And(mask, Avx2.CompareEqual(Avx2.And(
                Vector256.LoadUnsafe(ref factionReference, (nuint)i), excludedFaction), zero));
            mask = Avx2.And(mask, Avx2.Xor(Avx2.CompareGreaterThan(Avx2.Abs(Avx2.Subtract(
                Vector256.LoadUnsafe(ref xReference, (nuint)i), centerX)).AsInt32(), range), allBits));
            mask = Avx2.And(mask, Avx2.Xor(Avx2.CompareGreaterThan(Avx2.Abs(Avx2.Subtract(
                Vector256.LoadUnsafe(ref yReference, (nuint)i), centerY)).AsInt32(), range), allBits));
            count += CountTrueLanes(mask);
        }
        count += VisibilityScalarTail(data, last);
        return count;
    }

    private static int VisibilityScalarTail(VisibilityData data, int start)
    {
        int count = 0;
        for (int i = start; i < data.X.Length; i++)
        {
            if (data.MapId[i] == data.RequiredMapId &&
                data.EntityId[i] != data.ExcludedEntityId &&
                (data.Layer[i] & data.AllowedLayers) != 0 &&
                (data.Faction[i] & data.ExcludedFaction) == 0 &&
                Math.Abs(data.X[i] - data.CenterX) <= data.Range &&
                Math.Abs(data.Y[i] - data.CenterY) <= data.Range)
            {
                count++;
            }
        }
        return count;
    }

    private static int AbilityScalar(int[] baseValues, int[] deltas, int[] output)
    {
        for (int i = 0; i < baseValues.Length; i++)
        {
            output[i] = Math.Clamp(baseValues[i] + deltas[i], 0, ushort.MaxValue);
        }
        return SampleOutput(output);
    }

    private static int AbilityVector(int[] baseValues, int[] deltas, int[] output)
    {
        int width = Vector<int>.Count;
        int last = baseValues.Length - baseValues.Length % width;
        Vector<int> maximum = new(ushort.MaxValue);
        for (int i = 0; i < last; i += width)
        {
            Vector<int> sum = new Vector<int>(baseValues, i) + new Vector<int>(deltas, i);
            Vector.Min(Vector.Max(sum, Vector<int>.Zero), maximum).CopyTo(output, i);
        }
        for (int i = last; i < baseValues.Length; i++)
        {
            output[i] = Math.Clamp(baseValues[i] + deltas[i], 0, ushort.MaxValue);
        }
        return SampleOutput(output);
    }

    private static int AbilityAvx2(int[] baseValues, int[] deltas, int[] output)
    {
        if (!Avx2.IsSupported)
        {
            return AbilityScalar(baseValues, deltas, output);
        }

        const int width = 8;
        int last = baseValues.Length - baseValues.Length % width;
        Vector256<int> maximum = Vector256.Create((int)ushort.MaxValue);
        ref int baseReference = ref MemoryMarshal.GetArrayDataReference(baseValues);
        ref int deltaReference = ref MemoryMarshal.GetArrayDataReference(deltas);
        ref int outputReference = ref MemoryMarshal.GetArrayDataReference(output);
        for (int i = 0; i < last; i += width)
        {
            Vector256<int> sum = Avx2.Add(
                Vector256.LoadUnsafe(ref baseReference, (nuint)i),
                Vector256.LoadUnsafe(ref deltaReference, (nuint)i));
            Avx2.Min(Avx2.Max(sum, Vector256<int>.Zero), maximum)
                .StoreUnsafe(ref outputReference, (nuint)i);
        }
        for (int i = last; i < baseValues.Length; i++)
        {
            output[i] = Math.Clamp(baseValues[i] + deltas[i], 0, ushort.MaxValue);
        }
        return SampleOutput(output);
    }

    private static int SampleOutput(int[] output)
    {
        if (output.Length == 0)
        {
            return 0;
        }
        return unchecked(((output[0] * 397) ^ output[output.Length / 2]) * 397 ^ output[^1]);
    }

    private static int CountTrueLanes(Vector256<int> mask) =>
        BitOperations.PopCount((uint)Avx2.MoveMask(mask.AsByte())) / sizeof(int);

    private static void EnsureEqual(string scenario, int count, int expected, int actual)
    {
        if (expected != actual)
        {
            throw new InvalidOperationException(
                $"{scenario} count={count} scalar={expected} accelerated={actual}");
        }
    }

    private static void EnsureSequenceEqual(string scenario, int count, int[] expected, int[] actual)
    {
        if (!expected.AsSpan().SequenceEqual(actual))
        {
            throw new InvalidOperationException($"{scenario} count={count} output mismatch");
        }
    }

    private static void Shuffle<T>(IList<T> values, Random random)
    {
        for (int i = values.Count - 1; i > 0; i--)
        {
            int swap = random.Next(i + 1);
            (values[i], values[swap]) = (values[swap], values[i]);
        }
    }

    private static double Median(List<double> values)
    {
        double[] sorted = [.. values];
        Array.Sort(sorted);
        return sorted[sorted.Length / 2];
    }

    private sealed record DistanceData(
        DistanceCandidate[] Candidates,
        int[] X,
        int[] Y,
        int CenterX,
        int CenterY,
        int Range)
    {
        public static DistanceData Create(int count)
        {
            Random random = new(20260714 + count);
            DistanceCandidate[] candidates = new DistanceCandidate[count];
            int[] x = new int[count];
            int[] y = new int[count];
            for (int i = 0; i < count; i++)
            {
                x[i] = random.Next(-128, 129);
                y[i] = random.Next(-128, 129);
                candidates[i] = new DistanceCandidate(x[i], y[i]);
            }
            x[0] = 7;
            y[0] = -11;
            candidates[0] = new DistanceCandidate(x[0], y[0]);
            return new DistanceData(candidates, x, y, 7, -11, 12);
        }
    }

    private sealed record VisibilityData(
        VisibilityCandidate[] Candidates,
        int[] X,
        int[] Y,
        int[] MapId,
        int[] EntityId,
        int[] Layer,
        int[] Faction,
        int CenterX,
        int CenterY,
        int Range,
        int RequiredMapId,
        int ExcludedEntityId,
        int AllowedLayers,
        int ExcludedFaction)
    {
        public static VisibilityData Create(int count)
        {
            Random random = new(20260715 + count);
            VisibilityCandidate[] candidates = new VisibilityCandidate[count];
            int[] x = new int[count];
            int[] y = new int[count];
            int[] map = new int[count];
            int[] entity = new int[count];
            int[] layer = new int[count];
            int[] faction = new int[count];
            for (int i = 0; i < count; i++)
            {
                x[i] = random.Next(-64, 65);
                y[i] = random.Next(-64, 65);
                map[i] = random.Next(0, 4) == 0 ? 2 : 1;
                entity[i] = i + 1;
                layer[i] = 1 << random.Next(0, 4);
                faction[i] = 1 << random.Next(0, 4);
                candidates[i] = new VisibilityCandidate(x[i], y[i], map[i], entity[i], layer[i], faction[i]);
            }
            return new VisibilityData(candidates, x, y, map, entity, layer, faction, 3, -5, 12, 1, count / 2, 0b0111, 0b1000);
        }
    }

    private sealed record AbilityData(int[] BaseValues, int[] Deltas, int[] Output)
    {
        public static AbilityData Create(int count)
        {
            Random random = new(20260716 + count);
            int[] baseValues = new int[count];
            int[] deltas = new int[count];
            for (int i = 0; i < count; i++)
            {
                baseValues[i] = random.Next(0, ushort.MaxValue + 1);
                deltas[i] = random.Next(-10_000, 10_001);
            }
            return new AbilityData(baseValues, deltas, new int[count]);
        }
    }

    private readonly record struct MethodCase(string Name, bool Supported, Func<int> Action);

    private readonly record struct DistanceCandidate(int X, int Y);

    private readonly record struct VisibilityCandidate(
        int X,
        int Y,
        int MapId,
        int EntityId,
        int Layer,
        int Faction);
}

public sealed record VectorizationEvaluationReport(
    int SchemaVersion,
    DateTimeOffset CapturedAtUtc,
    string SourceRevision,
    bool Passed,
    VectorizationEnvironment Environment,
    VectorizationPolicy Policy,
    IReadOnlyList<VectorizationScenarioResult> Scenarios,
    IReadOnlyList<string> Limitations);

public sealed record VectorizationEnvironment(
    string Framework,
    string OperatingSystem,
    string Architecture,
    string Processor,
    int LogicalProcessorCount,
    bool VectorHardwareAccelerated,
    int VectorInt32Width,
    bool Vector256HardwareAccelerated,
    bool Avx2Supported);

public sealed record VectorizationPolicy(
    int Trials,
    int WarmupInvocations,
    int TargetElementsPerTrial,
    IReadOnlyList<int> Counts,
    string CorrectnessGate,
    string OrderingPolicy);

public sealed record VectorizationScenarioResult(
    string Id,
    string Kernel,
    string ProductionEvidence,
    IReadOnlyList<VectorizationSizeResult> Sizes);

public sealed record VectorizationSizeResult(
    int Count,
    int InvocationsPerTrial,
    int ExpectedResult,
    IReadOnlyList<VectorizationMethodResult> Methods);

public sealed record VectorizationMethodResult(
    string Method,
    bool Supported,
    double? MedianNanosecondsPerBatch,
    double? MedianNanosecondsPerElement,
    double? SpeedupVsScalar);

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(VectorizationEvaluationReport))]
internal sealed partial class VectorizationEvaluationJsonContext : JsonSerializerContext;
