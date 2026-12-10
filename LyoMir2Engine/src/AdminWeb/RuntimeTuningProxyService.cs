using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AdminContracts;
using AdminCore;
using Microsoft.Extensions.Options;

namespace AdminWeb;

public sealed class RuntimeTuningProxyService
{
    public const string GameServerTarget = "RuntimeTuning:GameSvr";
    public const string DatabaseServerTarget = "RuntimeTuning:DBSvr";

    private static readonly JsonSerializerOptions AuditJsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IHttpClientFactory httpClientFactory;
    private readonly IAdminAuditSink auditSink;
    private readonly AdminRuntimeTuningProxyOptions options;

    public RuntimeTuningProxyService(
        IHttpClientFactory httpClientFactory,
        IAdminAuditSink auditSink,
        IOptions<AdminRuntimeTuningProxyOptions> options)
    {
        this.httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        this.auditSink = auditSink ?? throw new ArgumentNullException(nameof(auditSink));
        this.options = options?.Value ?? throw new ArgumentNullException(nameof(options));
    }

    public Task<GameServerRuntimeTuningSnapshotDto> GetGameServerAsync(CancellationToken cancellationToken) =>
        GetAsync<GameServerRuntimeTuningSnapshotDto>(RuntimeTuningProcess.GameServer, "/runtime/tuning", cancellationToken);

    public Task<GameServerRuntimeTuningPreviewDto> PreviewGameServerAsync(
        GameServerRuntimeTuningUpdateRequestDto request,
        CancellationToken cancellationToken) =>
        SendAsync<GameServerRuntimeTuningPreviewDto>(RuntimeTuningProcess.GameServer, HttpMethod.Post, "/runtime/tuning/preview", request, cancellationToken);

    public async Task<GameServerRuntimeTuningUpdateResultDto> UpdateGameServerAsync(
        string actor,
        string? clientIp,
        GameServerRuntimeTuningUpdateRequestDto request,
        CancellationToken cancellationToken)
    {
        GameServerRuntimeTuningSnapshotDto before = await GetGameServerAsync(cancellationToken);
        var forwarded = request with { Actor = NormalizeActor(actor) };
        try
        {
            GameServerRuntimeTuningUpdateResultDto result = await SendAsync<GameServerRuntimeTuningUpdateResultDto>(
                RuntimeTuningProcess.GameServer,
                HttpMethod.Put,
                "/runtime/tuning",
                forwarded,
                cancellationToken);
            await AppendAuditAsync(actor, clientIp, "UpdateGameServerRuntimeTuning", GameServerTarget, forwarded, result, before, result.Snapshot, null, cancellationToken);
            return result;
        }
        catch (Exception ex) when (ex is RuntimeTuningProxyException or HttpRequestException or InvalidOperationException)
        {
            await AppendAuditAsync(actor, clientIp, "UpdateGameServerRuntimeTuning", GameServerTarget, forwarded, null, before, null, ex, cancellationToken);
            throw;
        }
    }

    public Task<DatabaseServerRuntimeTuningSnapshotDto> GetDatabaseServerAsync(CancellationToken cancellationToken) =>
        GetAsync<DatabaseServerRuntimeTuningSnapshotDto>(RuntimeTuningProcess.DatabaseServer, "/runtime/tuning", cancellationToken);

    public Task<DatabaseServerRuntimeTuningPreviewDto> PreviewDatabaseServerAsync(
        DatabaseServerRuntimeTuningUpdateRequestDto request,
        CancellationToken cancellationToken) =>
        SendAsync<DatabaseServerRuntimeTuningPreviewDto>(RuntimeTuningProcess.DatabaseServer, HttpMethod.Post, "/runtime/tuning/preview", request, cancellationToken);

    public async Task<DatabaseServerRuntimeTuningUpdateResultDto> UpdateDatabaseServerAsync(
        string actor,
        string? clientIp,
        DatabaseServerRuntimeTuningUpdateRequestDto request,
        CancellationToken cancellationToken)
    {
        DatabaseServerRuntimeTuningSnapshotDto before = await GetDatabaseServerAsync(cancellationToken);
        var forwarded = request with { Actor = NormalizeActor(actor) };
        try
        {
            DatabaseServerRuntimeTuningUpdateResultDto result = await SendAsync<DatabaseServerRuntimeTuningUpdateResultDto>(
                RuntimeTuningProcess.DatabaseServer,
                HttpMethod.Put,
                "/runtime/tuning",
                forwarded,
                cancellationToken);
            await AppendAuditAsync(actor, clientIp, "UpdateDatabaseServerRuntimeTuning", DatabaseServerTarget, forwarded, result, before, result.Snapshot, null, cancellationToken);
            return result;
        }
        catch (Exception ex) when (ex is RuntimeTuningProxyException or HttpRequestException or InvalidOperationException)
        {
            await AppendAuditAsync(actor, clientIp, "UpdateDatabaseServerRuntimeTuning", DatabaseServerTarget, forwarded, null, before, null, ex, cancellationToken);
            throw;
        }
    }

    private async Task<TResponse> GetAsync<TResponse>(
        RuntimeTuningProcess process,
        string relativeUrl,
        CancellationToken cancellationToken)
    {
        using HttpClient client = CreateAuthorizedClient(process);
        using HttpResponseMessage response = await client.GetAsync(relativeUrl, cancellationToken);
        return await ReadResponseAsync<TResponse>(process, response, cancellationToken);
    }

    private async Task<TResponse> SendAsync<TResponse>(
        RuntimeTuningProcess process,
        HttpMethod method,
        string relativeUrl,
        object body,
        CancellationToken cancellationToken)
    {
        using HttpClient client = CreateAuthorizedClient(process);
        using var request = new HttpRequestMessage(method, relativeUrl)
        {
            Content = JsonContent.Create(body)
        };
        using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
        return await ReadResponseAsync<TResponse>(process, response, cancellationToken);
    }

    private HttpClient CreateAuthorizedClient(RuntimeTuningProcess process)
    {
        HttpClient client = httpClientFactory.CreateClient();
        string baseUrl;
        string token;
        if (process == RuntimeTuningProcess.GameServer)
        {
            baseUrl = options.GameServerAdminUrl;
            token = GameServerAdminApiTokenFile.ResolveToken(
                options.GameServerAdminToken,
                options.GameServerAdminTokenFilePath);
        }
        else
        {
            baseUrl = options.DatabaseServerAdminUrl;
            token = GameServerAdminApiTokenFile.ResolveToken(
                options.DatabaseServerAdminToken,
                options.DatabaseServerAdminTokenFilePath);
        }

        if (string.IsNullOrWhiteSpace(token))
        {
            client.Dispose();
            throw new InvalidOperationException($"未能读取 {ProcessName(process)} 管理令牌文件。");
        }

        client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/", UriKind.Absolute);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task<TResponse> ReadResponseAsync<TResponse>(
        RuntimeTuningProcess process,
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            TResponse? payload = await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken: cancellationToken);
            return payload ?? throw new InvalidOperationException($"{ProcessName(process)} 管理接口返回空响应。");
        }

        string detail = await response.Content.ReadAsStringAsync(cancellationToken);
        throw new RuntimeTuningProxyException(ProcessName(process), response.StatusCode, detail);
    }

    private async Task AppendAuditAsync(
        string actor,
        string? clientIp,
        string action,
        string target,
        object request,
        object? result,
        object before,
        object? after,
        Exception? exception,
        CancellationToken cancellationToken)
    {
        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            Actor = NormalizeActor(actor),
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = action,
            Target = target,
            Result = exception is null ? "Success" : "Failed",
            Detail = JsonSerializer.Serialize(new { Request = request, Result = result }, AuditJsonOptions),
            BeforeSnapshot = JsonSerializer.Serialize(before, AuditJsonOptions),
            AfterSnapshot = after is null ? null : JsonSerializer.Serialize(after, AuditJsonOptions),
            Diff = after is null ? null : JsonSerializer.Serialize(new { Before = before, After = after }, AuditJsonOptions),
            Exception = exception?.Message
        }, cancellationToken);
    }

    private static string NormalizeActor(string actor) =>
        string.IsNullOrWhiteSpace(actor) ? "unknown" : actor.Trim();

    private static string ProcessName(RuntimeTuningProcess process) =>
        process == RuntimeTuningProcess.GameServer ? "GameSvr" : "DBSvr";

    private enum RuntimeTuningProcess
    {
        GameServer,
        DatabaseServer
    }
}

public sealed class RuntimeTuningProxyException : Exception
{
    public RuntimeTuningProxyException(string serviceName, HttpStatusCode statusCode, string detail)
        : base($"{serviceName} 运行参数请求失败: {detail}")
    {
        ServiceName = serviceName;
        StatusCode = statusCode;
        Detail = detail;
    }

    public string ServiceName { get; }

    public HttpStatusCode StatusCode { get; }

    public string Detail { get; }
}
