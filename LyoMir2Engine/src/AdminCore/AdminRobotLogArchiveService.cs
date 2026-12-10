using System.Text;
using System.Text.Json;
using AdminContracts;

namespace AdminCore;

public sealed class AdminRobotLogArchiveService : IAdminRobotLogArchiveService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    private readonly AdminProjectOptions options;
    private readonly SemaphoreSlim gate = new(1, 1);

    public AdminRobotLogArchiveService(AdminProjectOptions options)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public async ValueTask<AdminRobotLogArchiveDto> GetArchiveAsync(int take = 500, CancellationToken cancellationToken = default)
    {
        var records = await ReadRecordsAsync(cancellationToken).ConfigureAwait(false);
        var normalizedTake = Math.Clamp(take, 1, 2000);
        return new AdminRobotLogArchiveDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            TotalHistoryCount = records.Count,
            Items = records
                .OrderByDescending(item => item.ObservedAtUtc)
                .ThenByDescending(item => item.ArchivedAtUtc)
                .Take(normalizedTake)
                .ToArray()
        };
    }

    public async ValueTask<AdminRobotLogArchiveCaptureResultDto> AppendObservedAsync(
        string actor,
        IReadOnlyList<AdminRobotLogArchiveEntryDto> entries,
        CancellationToken cancellationToken = default)
    {
        var submitted = entries?.Count ?? 0;
        if (entries is null || entries.Count == 0)
        {
            return new AdminRobotLogArchiveCaptureResultDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow
            };
        }

        var now = DateTimeOffset.UtcNow;
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var records = await ReadRecordsUnlockedAsync(cancellationToken).ConfigureAwait(false);
            var signatures = new HashSet<string>(
                records.Select(item => item.Signature).Where(item => !string.IsNullOrWhiteSpace(item)),
                StringComparer.OrdinalIgnoreCase);
            var accepted = new List<AdminRobotLogArchiveEntryDto>();

            foreach (var entry in entries)
            {
                var normalized = NormalizeEntry(entry, now);
                if (string.IsNullOrWhiteSpace(normalized.Signature))
                {
                    continue;
                }

                if (!signatures.Add(normalized.Signature))
                {
                    continue;
                }

                accepted.Add(normalized);
            }

            if (accepted.Count > 0)
            {
                Directory.CreateDirectory(options.AuditLogRoot);
                var builder = new StringBuilder();
                foreach (var item in accepted)
                {
                    builder.Append(JsonSerializer.Serialize(item, JsonOptions)).AppendLine();
                }

                await File.AppendAllTextAsync(ArchivePath, builder.ToString(), Utf8NoBom, cancellationToken).ConfigureAwait(false);
            }

            return new AdminRobotLogArchiveCaptureResultDto
            {
                GeneratedAtUtc = now,
                SubmittedCount = submitted,
                AddedCount = accepted.Count,
                SkippedDuplicateCount = submitted - accepted.Count
            };
        }
        finally
        {
            gate.Release();
        }
    }

    private string ArchivePath => Path.Combine(options.AuditLogRoot, "robot-log-archive.jsonl");

    private async ValueTask<IReadOnlyList<AdminRobotLogArchiveEntryDto>> ReadRecordsAsync(CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await ReadRecordsUnlockedAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }
    }

    private async ValueTask<IReadOnlyList<AdminRobotLogArchiveEntryDto>> ReadRecordsUnlockedAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(ArchivePath))
        {
            return Array.Empty<AdminRobotLogArchiveEntryDto>();
        }

        var result = new List<AdminRobotLogArchiveEntryDto>();
        var lines = await File.ReadAllLinesAsync(ArchivePath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            try
            {
                var record = JsonSerializer.Deserialize<AdminRobotLogArchiveEntryDto>(line, JsonOptions);
                if (record is not null)
                {
                    result.Add(record);
                }
            }
            catch (JsonException)
            {
            }
        }

        return result;
    }

    private static AdminRobotLogArchiveEntryDto NormalizeEntry(AdminRobotLogArchiveEntryDto entry, DateTimeOffset archivedAtUtc)
    {
        if (entry is null)
        {
            return new AdminRobotLogArchiveEntryDto();
        }

        var observedAtUtc = entry.ObservedAtUtc == default ? archivedAtUtc : entry.ObservedAtUtc.ToUniversalTime();
        var signature = NormalizeText(entry.Signature, 1200);
        if (string.IsNullOrWhiteSpace(signature))
        {
            signature = NormalizeText(string.Join("|",
                entry.TypeName,
                entry.Stage,
                entry.Category,
                entry.Source,
                entry.Target,
                entry.Severity,
                entry.Summary,
                entry.Detail), 1200);
        }

        return new AdminRobotLogArchiveEntryDto
        {
            ArchivedAtUtc = archivedAtUtc,
            ObservedAtUtc = observedAtUtc,
            Signature = signature,
            TypeName = NormalizeText(entry.TypeName, 80),
            Stage = NormalizeText(entry.Stage, 120),
            Category = NormalizeText(entry.Category, 120),
            Source = NormalizeText(entry.Source, 120),
            Target = NormalizeText(entry.Target, 160),
            Severity = NormalizeText(entry.Severity, 20),
            Summary = NormalizeText(entry.Summary, 500),
            Detail = NormalizeText(entry.Detail, 2000),
            SourceKind = string.IsNullOrWhiteSpace(entry.SourceKind)
                ? "后台观察归档"
                : NormalizeText(entry.SourceKind, 80)
        };
    }

    private static string NormalizeText(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var normalized = value.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Trim();
        return normalized.Length <= maxLength ? normalized : normalized[..maxLength];
    }
}
