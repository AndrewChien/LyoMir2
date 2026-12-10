using AdminContracts;

namespace AdminWeb;

public sealed class AdminLogStreamBuffer
{
    private const int DefaultCapacity = 500;

    private readonly object gate = new();
    private readonly Dictionary<string, List<GameServerAdminLogEntryDto>> recentEntriesByService = new(StringComparer.OrdinalIgnoreCase);

    public void Append(string serviceName, IReadOnlyList<GameServerAdminLogEntryDto> entries)
    {
        if (entries is null || entries.Count == 0)
        {
            return;
        }

        var normalizedServiceName = NormalizeServiceName(serviceName);
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(gate, 4, "AdminWeb/AdminLogStreamBuffer.cs :: gate"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (!recentEntriesByService.TryGetValue(normalizedServiceName, out var serviceEntries))
                {
                    serviceEntries = new List<GameServerAdminLogEntryDto>();
                    recentEntriesByService[normalizedServiceName] = serviceEntries;
                }

                for (var index = 0; index < entries.Count; index++)
                {
                    var entry = entries[index];
                    if (entry is null)
                    {
                        continue;
                    }

                    serviceEntries.Add(entry);
                }

                if (serviceEntries.Count > DefaultCapacity)
                {
                    serviceEntries.RemoveRange(0, serviceEntries.Count - DefaultCapacity);
                }
            }
        }
    }

    public IReadOnlyList<GameServerAdminLogEntryDto> GetRecent(string serviceName, int take)
    {
        take = Math.Clamp(take, 1, DefaultCapacity);
        var normalizedServiceName = NormalizeServiceName(serviceName);
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(gate, 4, "AdminWeb/AdminLogStreamBuffer.cs :: gate"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (!recentEntriesByService.TryGetValue(normalizedServiceName, out var serviceEntries) || serviceEntries.Count == 0)
                {
                    return Array.Empty<GameServerAdminLogEntryDto>();
                }

                var startIndex = Math.Max(0, serviceEntries.Count - take);
                return serviceEntries.Skip(startIndex).ToArray();
            }
        }
    }

    public int GetCount(string serviceName)
    {
        var normalizedServiceName = NormalizeServiceName(serviceName);
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(gate, 4, "AdminWeb/AdminLogStreamBuffer.cs :: gate"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                return recentEntriesByService.TryGetValue(normalizedServiceName, out var serviceEntries)
                    ? serviceEntries.Count
                    : 0;
            }
        }
    }

    private static string NormalizeServiceName(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? "Unknown" : value.Trim();
    }
}
