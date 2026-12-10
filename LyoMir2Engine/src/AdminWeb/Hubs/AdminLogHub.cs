using Microsoft.AspNetCore.SignalR;

namespace AdminWeb.Hubs;

public sealed class AdminLogHub : Hub
{
    public Task SubscribeService(string serviceName)
    {
        if (string.IsNullOrWhiteSpace(serviceName))
        {
            return Task.CompletedTask;
        }

        return Groups.AddToGroupAsync(Context.ConnectionId, "service:" + serviceName.Trim());
    }
}
