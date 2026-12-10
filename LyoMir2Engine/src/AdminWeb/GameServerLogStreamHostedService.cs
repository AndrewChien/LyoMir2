using System.Net.Http.Headers;
using System.Net.Http.Json;
using AdminContracts;
using AdminCore;
using Microsoft.Extensions.Options;

namespace AdminWeb;

public sealed class GameServerLogStreamHostedService : BackgroundService
{
    private readonly IHttpClientFactory httpClientFactory;
    private readonly AdminLogHubBroadcaster broadcaster;
    private readonly IAdminAuditSink auditSink;
    private readonly AdminGameServerLogStreamOptions options;
    private long lastSequence;
    private bool startupFailureLogged;

    public GameServerLogStreamHostedService(
        IHttpClientFactory httpClientFactory,
        AdminLogHubBroadcaster broadcaster,
        IAdminAuditSink auditSink,
        IOptions<AdminGameServerLogStreamOptions> options)
    {
        this.httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        this.broadcaster = broadcaster ?? throw new ArgumentNullException(nameof(broadcaster));
        this.auditSink = auditSink ?? throw new ArgumentNullException(nameof(auditSink));
        this.options = options?.Value ?? throw new ArgumentNullException(nameof(options));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Enabled)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var token = GameServerAdminApiTokenFile.ResolveToken(options.AdminApiToken, options.AdminApiTokenFilePath);
                if (string.IsNullOrWhiteSpace(token))
                {
                    await HandleFailureAsync("IssueGameSvrAdminToken", "未能自动读取共享的 GameSvr 管理令牌文件。", stoppingToken);
                    await DelayAsync(stoppingToken);
                    continue;
                }

                using var client = httpClientFactory.CreateClient();
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

                var requestUrl = options.GameServerAdminUrl.TrimEnd('/')
                    + "/logs/recent?take="
                    + Math.Clamp(options.Take, 1, 500)
                    + (lastSequence > 0 ? "&afterSequence=" + lastSequence : string.Empty);

                var response = await client.GetAsync(requestUrl, stoppingToken);
                if (!response.IsSuccessStatusCode)
                {
                    await HandleFailureAsync("GameSvrLogPoll", "StatusCode=" + (int)response.StatusCode, stoppingToken);
                    await DelayAsync(stoppingToken);
                    continue;
                }

                var entries = await response.Content.ReadFromJsonAsync<IReadOnlyList<GameServerAdminLogEntryDto>>(cancellationToken: stoppingToken)
                    ?? Array.Empty<GameServerAdminLogEntryDto>();

                if (entries.Count > 0)
                {
                    lastSequence = Math.Max(lastSequence, entries.Max(item => item.Sequence));
                    await broadcaster.BroadcastGameServerLogsAsync(entries, stoppingToken);
                }

                startupFailureLogged = false;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                await HandleFailureAsync("GameSvrLogPoll", ex.Message, stoppingToken);
            }

            await DelayAsync(stoppingToken);
        }
    }

    private async Task HandleFailureAsync(string action, string detail, CancellationToken cancellationToken)
    {
        if (startupFailureLogged)
        {
            return;
        }

        startupFailureLogged = true;
        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            Actor = "AdminWeb",
            Action = action,
            Target = "GameSvr",
            Result = "Failed",
            Detail = detail
        }, cancellationToken);
    }

    private Task DelayAsync(CancellationToken cancellationToken)
    {
        return Task.Delay(Math.Clamp(options.PollIntervalMilliseconds, 500, 10000), cancellationToken);
    }
}
