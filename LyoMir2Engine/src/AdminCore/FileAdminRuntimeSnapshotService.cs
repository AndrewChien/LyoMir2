using System.Text.Json;
using AdminContracts;

namespace AdminCore;

public sealed class FileAdminRuntimeSnapshotService : IAdminRuntimeSnapshotService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private readonly AdminProjectOptions options;

    public FileAdminRuntimeSnapshotService(AdminProjectOptions options)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public async ValueTask<AdminRuntimeSnapshotRecordDto> CreateSnapshotAsync(
        string actor,
        string? clientIp,
        string service,
        string category,
        string target,
        string action,
        object payload,
        CancellationToken cancellationToken = default)
    {
        var snapshotId = Guid.NewGuid().ToString("N");
        var createdAtUtc = DateTimeOffset.UtcNow;
        var safeService = MakeSafeName(service, "UnknownService");
        var safeCategory = MakeSafeName(category, "General");
        var safeTarget = MakeSafeName(target, "runtime-target");
        var relativePath = Path.Combine(
            "RuntimeSnapshots",
            safeService,
            createdAtUtc.ToString("yyyyMMdd"),
            createdAtUtc.ToString("HHmmss") + "-" + snapshotId + "-" + safeCategory + "-" + safeTarget + ".json");
        var snapshotPath = Path.Combine(options.BackupRoot, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(snapshotPath) ?? options.BackupRoot);

        var document = new AdminRuntimeSnapshotPayloadDto
        {
            SnapshotId = snapshotId,
            CreatedAtUtc = createdAtUtc,
            Service = service,
            Category = category,
            Target = target,
            Actor = actor,
            ClientIp = clientIp,
            Action = action,
            Payload = JsonSerializer.SerializeToElement(payload, JsonOptions)
        };

        await File.WriteAllTextAsync(
            snapshotPath,
            JsonSerializer.Serialize(document, JsonOptions),
            cancellationToken).ConfigureAwait(false);

        return new AdminRuntimeSnapshotRecordDto
        {
            SnapshotId = snapshotId,
            CreatedAtUtc = createdAtUtc,
            Service = service,
            Category = category,
            Target = target,
            Actor = actor,
            ClientIp = clientIp,
            Action = action,
            SnapshotPath = snapshotPath,
            Summary = "已生成运行态恢复点，可用于人工比对与后续回滚实现。"
        };
    }

    public async ValueTask<IReadOnlyList<AdminRuntimeSnapshotRecordDto>> GetRecentSnapshotsAsync(
        string service,
        int take,
        CancellationToken cancellationToken = default)
    {
        var root = Path.Combine(options.BackupRoot, "RuntimeSnapshots", MakeSafeName(service, "UnknownService"));
        if (!Directory.Exists(root))
        {
            return Array.Empty<AdminRuntimeSnapshotRecordDto>();
        }

        var files = Directory
            .EnumerateFiles(root, "*.json", SearchOption.AllDirectories)
            .Select(path => new FileInfo(path))
            .OrderByDescending(info => info.LastWriteTimeUtc)
            .Take(Math.Clamp(take, 1, 200))
            .ToArray();

        var list = new List<AdminRuntimeSnapshotRecordDto>(files.Length);
        foreach (var file in files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var payload = await ReadSnapshotFileAsync(file.FullName, cancellationToken).ConfigureAwait(false);
            list.Add(new AdminRuntimeSnapshotRecordDto
            {
                SnapshotId = payload.SnapshotId,
                CreatedAtUtc = payload.CreatedAtUtc,
                Service = payload.Service,
                Category = payload.Category,
                Target = payload.Target,
                Actor = payload.Actor,
                ClientIp = payload.ClientIp,
                Action = payload.Action,
                SnapshotPath = file.FullName,
                Summary = "可用于单项运行态变量回滚。"
            });
        }

        return list;
    }

    public async ValueTask<AdminRuntimeSnapshotPayloadDto> ReadSnapshotAsync(
        string snapshotId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(snapshotId))
        {
            throw new ArgumentException("恢复点编号不能为空。", nameof(snapshotId));
        }

        var runtimeSnapshotRoot = Path.Combine(options.BackupRoot, "RuntimeSnapshots");
        if (!Directory.Exists(runtimeSnapshotRoot))
        {
            throw new FileNotFoundException("恢复点目录不存在。", runtimeSnapshotRoot);
        }

        var matchedPath = Directory
            .EnumerateFiles(runtimeSnapshotRoot, "*.json", SearchOption.AllDirectories)
            .FirstOrDefault(path => Path.GetFileName(path).Contains(snapshotId, StringComparison.OrdinalIgnoreCase));

        if (string.IsNullOrWhiteSpace(matchedPath))
        {
            throw new FileNotFoundException("未找到指定恢复点。", snapshotId);
        }

        return await ReadSnapshotFileAsync(matchedPath, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<AdminRuntimeSnapshotPayloadDto> ReadSnapshotFileAsync(string path, CancellationToken cancellationToken)
    {
        var json = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
        var payload = JsonSerializer.Deserialize<AdminRuntimeSnapshotPayloadDto>(json, JsonOptions);
        if (payload is null)
        {
            throw new InvalidOperationException("恢复点文件内容无效。");
        }

        return payload;
    }

    private static string MakeSafeName(string? value, string fallback)
    {
        var source = string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        var invalid = Path.GetInvalidFileNameChars();
        var chars = source
            .Select(ch => invalid.Contains(ch) || ch is ':' or '/' or '\\' or '*' or '?' or '"' or '<' or '>' or '|' ? '-' : ch)
            .ToArray();
        return new string(chars);
    }
}
