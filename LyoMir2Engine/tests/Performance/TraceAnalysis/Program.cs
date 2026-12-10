using System.Text.Json;
using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Etlx;

if (args.Length == 0 || args.Contains("--help", StringComparer.OrdinalIgnoreCase))
{
    Console.WriteLine("用法: Performance.TraceAnalysis <trace.nettrace> [--top 20] [--output report.json] [--markdown report.md]");
    return 0;
}

string tracePath = Path.GetFullPath(args[0]);
int top = ReadIntOption(args, "--top") ?? 20;
string? output = ReadOption(args, "--output");
string? markdownOutput = ReadOption(args, "--markdown");
if (!File.Exists(tracePath))
{
    Console.Error.WriteLine($"找不到 trace: {tracePath}");
    return 2;
}

Dictionary<string, long> cpuSamples = new(StringComparer.Ordinal);
Dictionary<string, AllocationAggregate> allocations = new(StringComparer.Ordinal);
Dictionary<string, long> contentions = new(StringComparer.Ordinal);
long totalCpuSamples = 0;
long totalAllocationBytes = 0;
long totalContentions = 0;

string etlxPath = Path.ChangeExtension(tracePath, ".etlx");
TraceLog.CreateFromEventPipeDataFile(tracePath, etlxPath, new TraceLogOptions { KeepAllEvents = true });
using (TraceLog traceLog = new(etlxPath))
using (TraceEventDispatcher source = traceLog.Events.GetSource())
{
    source.AllEvents += data =>
    {
        if (data.ProviderName.Equals("Microsoft-DotNETCore-SampleProfiler", StringComparison.Ordinal))
        {
            string frame = GetLeafFrame(data.CallStack());
            Increment(cpuSamples, frame, 1);
            totalCpuSamples++;
        }
    };

    source.Clr.GCAllocationTick += data =>
    {
        string frame = GetLeafFrame(data.CallStack());
        string typeName = string.IsNullOrWhiteSpace(data.TypeName) ? "<unknown type>" : data.TypeName;
        string key = $"{typeName} @ {frame}";
        long bytes = Math.Max(0, data.AllocationAmount64);
        if (!allocations.TryGetValue(key, out AllocationAggregate? aggregate))
        {
            aggregate = new AllocationAggregate(typeName, frame);
            allocations.Add(key, aggregate);
        }
        aggregate.SampledBytes += bytes;
        aggregate.Samples++;
        totalAllocationBytes += bytes;
    };

    source.Clr.ContentionStart += data =>
    {
        string frame = GetLeafFrame(data.CallStack());
        Increment(contentions, frame, 1);
        totalContentions++;
    };

    source.Process();
}
File.Delete(etlxPath);
if (totalCpuSamples == 0 || totalAllocationBytes == 0)
{
    throw new InvalidDataException("Trace 未包含可分析的 CPU 或分配样本，请检查采集 profile/provider。 ");
}

TraceHotspotReport report = new(
    1,
    DateTimeOffset.UtcNow,
    tracePath,
    totalCpuSamples,
    totalAllocationBytes,
    totalContentions,
    TakeTop(cpuSamples, top, totalCpuSamples),
    allocations.Values
        .OrderByDescending(x => x.SampledBytes)
        .ThenBy(x => x.TypeName, StringComparer.Ordinal)
        .Take(top)
        .Select(x => new AllocationHotspot(x.TypeName, x.Frame, x.SampledBytes, x.Samples,
            Percentage(x.SampledBytes, totalAllocationBytes)))
        .ToArray(),
    TakeTop(contentions, top, totalContentions));

Print(report);
if (output is not null)
{
    string outputPath = Path.GetFullPath(output);
    Directory.CreateDirectory(Path.GetDirectoryName(outputPath) ?? Environment.CurrentDirectory);
    File.WriteAllText(outputPath, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
    Console.WriteLine($"Result: {outputPath}");
}
if (markdownOutput is not null)
{
    string markdownPath = Path.GetFullPath(markdownOutput);
    Directory.CreateDirectory(Path.GetDirectoryName(markdownPath) ?? Environment.CurrentDirectory);
    File.WriteAllText(markdownPath, ToMarkdown(report));
    Console.WriteLine($"Markdown: {markdownPath}");
}

return 0;

static string GetLeafFrame(TraceCallStack? stack)
{
    for (TraceCallStack? current = stack; current is not null; current = current.Caller)
    {
        string method = current.CodeAddress?.FullMethodName ?? string.Empty;
        if (string.IsNullOrWhiteSpace(method) || method.StartsWith("UNMANAGED_CODE_TIME", StringComparison.Ordinal))
        {
            continue;
        }
        return method;
    }
    return "<unknown>";
}

static void Increment(Dictionary<string, long> values, string key, long amount)
{
    values.TryGetValue(key, out long current);
    values[key] = current + amount;
}

static Hotspot[] TakeTop(Dictionary<string, long> values, int count, long total) => values
    .OrderByDescending(x => x.Value)
    .ThenBy(x => x.Key, StringComparer.Ordinal)
    .Take(count)
    .Select(x => new Hotspot(x.Key, x.Value, Percentage(x.Value, total)))
    .ToArray();

static double Percentage(long value, long total) => total <= 0 ? 0 : value * 100d / total;

static void Print(TraceHotspotReport report)
{
    Console.WriteLine($"CPU samples={report.TotalCpuSamples}, sampled allocation bytes={report.TotalSampledAllocationBytes}, contentions={report.TotalContentions}");
    PrintRows("CPU", report.Cpu.Select(x => (x.Name, x.Value, x.Percent)));
    PrintRows("Allocation", report.Allocations.Select(x => ($"{x.TypeName} @ {x.Frame}", x.SampledBytes, x.Percent)));
    PrintRows("Contention", report.Contentions.Select(x => (x.Name, x.Value, x.Percent)));
}

static void PrintRows(string title, IEnumerable<(string Name, long Value, double Percent)> rows)
{
    Console.WriteLine($"\n[{title}]");
    int index = 0;
    foreach ((string name, long value, double percent) in rows)
    {
        Console.WriteLine($"{++index,2}. {value,12} {percent,7:F2}% {name}");
    }
    if (index == 0)
    {
        Console.WriteLine("(无样本)");
    }
}

static string ToMarkdown(TraceHotspotReport report)
{
    System.Text.StringBuilder text = new();
    text.AppendLine("# S1～S4 Trace 热点 Top 20");
    text.AppendLine();
    text.AppendLine($"- 采集时间（UTC）：{report.CapturedAtUtc:O}");
    text.AppendLine($"- CPU 样本：{report.TotalCpuSamples}");
    text.AppendLine($"- GC AllocationTick 采样字节：{report.TotalSampledAllocationBytes}");
    text.AppendLine($"- Monitor 锁竞争事件：{report.TotalContentions}");
    text.AppendLine();
    AppendHotspots(text, "CPU 热点", report.Cpu, "样本");
    AppendAllocations(text, report.Allocations);
    AppendHotspots(text, "锁竞争热点", report.Contentions, "事件");
    if (report.TotalContentions == 0)
    {
        text.AppendLine("本次固定负载未产生 Monitor 锁竞争事件，因此不存在可排序的锁竞争调用点；该结果不得解释为真实 GameSvr 已无锁竞争。");
        text.AppendLine();
    }
    return text.ToString().TrimEnd() + Environment.NewLine;
}

static void AppendHotspots(System.Text.StringBuilder text, string title, Hotspot[] rows, string valueTitle)
{
    text.AppendLine($"## {title}");
    text.AppendLine();
    text.AppendLine($"| # | {valueTitle} | 占比 | 方法 |");
    text.AppendLine("|---:|---:|---:|---|");
    for (int i = 0; i < rows.Length; i++)
    {
        text.AppendLine($"| {i + 1} | {rows[i].Value} | {rows[i].Percent:F2}% | {Escape(rows[i].Name)} |");
    }
    if (rows.Length == 0)
    {
        text.AppendLine("| - | 0 | 0.00% | 无样本 |");
    }
    text.AppendLine();
}

static void AppendAllocations(System.Text.StringBuilder text, AllocationHotspot[] rows)
{
    text.AppendLine("## 分配热点");
    text.AppendLine();
    text.AppendLine("| # | 采样字节 | 占比 | 样本 | 类型 | 分配调用点 |");
    text.AppendLine("|---:|---:|---:|---:|---|---|");
    for (int i = 0; i < rows.Length; i++)
    {
        AllocationHotspot row = rows[i];
        text.AppendLine($"| {i + 1} | {row.SampledBytes} | {row.Percent:F2}% | {row.Samples} | {Escape(row.TypeName)} | {Escape(row.Frame)} |");
    }
    text.AppendLine();
}

static string Escape(string value) => value.Replace("|", "\\|", StringComparison.Ordinal);
static string? ReadOption(string[] values, string name)
{
    int index = Array.FindIndex(values, x => x.Equals(name, StringComparison.OrdinalIgnoreCase));
    return index >= 0 && index + 1 < values.Length ? values[index + 1] : null;
}

static int? ReadIntOption(string[] values, string name)
{
    string? value = ReadOption(values, name);
    if (value is null)
    {
        return null;
    }
    return int.TryParse(value, out int parsed) && parsed > 0
        ? parsed
        : throw new ArgumentException($"{name} 必须是正整数。", name);
}


internal sealed class AllocationAggregate(string typeName, string frame)
{
    public string TypeName { get; } = typeName;
    public string Frame { get; } = frame;
    public long SampledBytes { get; set; }
    public long Samples { get; set; }
}

internal sealed record Hotspot(string Name, long Value, double Percent);
internal sealed record AllocationHotspot(string TypeName, string Frame, long SampledBytes, long Samples, double Percent);
internal sealed record TraceHotspotReport(
    int SchemaVersion,
    DateTimeOffset CapturedAtUtc,
    string TracePath,
    long TotalCpuSamples,
    long TotalSampledAllocationBytes,
    long TotalContentions,
    Hotspot[] Cpu,
    AllocationHotspot[] Allocations,
    Hotspot[] Contentions);