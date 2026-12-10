using AdminContracts;
using AdminWeb.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace AdminWeb;

public sealed class AdminLogHubBroadcaster
{
    private readonly IHubContext<AdminLogHub> hubContext;
    private readonly AdminLogStreamBuffer logStreamBuffer;

    public AdminLogHubBroadcaster(IHubContext<AdminLogHub> hubContext, AdminLogStreamBuffer logStreamBuffer)
    {
        this.hubContext = hubContext ?? throw new ArgumentNullException(nameof(hubContext));
        this.logStreamBuffer = logStreamBuffer ?? throw new ArgumentNullException(nameof(logStreamBuffer));
    }

    public Task BroadcastGameServerLogsAsync(IReadOnlyList<GameServerAdminLogEntryDto> entries, CancellationToken cancellationToken)
    {
        if (entries == null || entries.Count == 0)
        {
            return Task.CompletedTask;
        }

        logStreamBuffer.Append("GameSvr", entries);
        return hubContext.Clients.Group("service:GameSvr").SendAsync("logs", "GameSvr", entries, cancellationToken);
    }
}
