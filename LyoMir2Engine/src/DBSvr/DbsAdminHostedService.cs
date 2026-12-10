using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using AdminContracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace DBSvr
{
    public sealed class DbsAdminHostedService : IHostedService
    {
        private readonly DbsAdminServerOptions _options;
        private readonly DbsRuntimeTuningService _runtimeTuningService;
        private readonly HumDataService _humDataService;
        private WebApplication _app;

        public DbsAdminHostedService(
            DbsAdminServerOptions options,
            DbsRuntimeTuningService runtimeTuningService,
            HumDataService humDataService)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
            _runtimeTuningService = runtimeTuningService ?? throw new ArgumentNullException(nameof(runtimeTuningService));
            _humDataService = humDataService ?? throw new ArgumentNullException(nameof(humDataService));
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            if (!_options.Enabled)
            {
                return;
            }

            string adminToken = GameServerAdminApiTokenFile.ResolveToken(_options.Token, _options.TokenFilePath);
            if (string.IsNullOrWhiteSpace(adminToken))
            {
                return;
            }

            var builder = WebApplication.CreateSlimBuilder();
            builder.WebHost.UseUrls(_options.Url);
            builder.Services.AddSingleton(_runtimeTuningService);
            builder.Services.AddSingleton(_humDataService);
            _app = builder.Build();
            _app.Use(async (context, next) =>
            {
                if (!IsLoopback(context))
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return;
                }

                if (!IsAuthorized(context, adminToken))
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return;
                }

                await next();
            });

            _app.MapGet("/health", (HumDataService service) => Results.Ok(new
            {
                status = DBShare.StartupReady ? "ready" : "starting",
                roleConnectionCount = service.ConnectedServerCount
            }));
            _app.MapGet("/runtime/tuning", (DbsRuntimeTuningService service) => Results.Ok(service.GetSnapshot()));
            _app.MapPost("/runtime/tuning/preview", async (HttpRequest request, DbsRuntimeTuningService service, CancellationToken token) =>
            {
                var payload = await request.ReadFromJsonAsync<DatabaseServerRuntimeTuningUpdateRequestDto>(cancellationToken: token);
                return payload is null
                    ? Results.BadRequest(new { error = "empty_request", message = "运行参数请求体不能为空。" })
                    : Results.Ok(service.Preview(payload));
            });
            _app.MapPut("/runtime/tuning", async (HttpRequest request, DbsRuntimeTuningService service, CancellationToken token) =>
            {
                var payload = await request.ReadFromJsonAsync<DatabaseServerRuntimeTuningUpdateRequestDto>(cancellationToken: token);
                if (payload is null)
                {
                    return Results.BadRequest(new { error = "empty_request", message = "运行参数请求体不能为空。" });
                }

                DatabaseServerRuntimeTuningUpdateResultDto result = service.Update(payload);
                if (result.VersionConflict)
                {
                    return Results.Conflict(result);
                }

                return result.Success ? Results.Ok(result) : Results.BadRequest(result);
            });

            try
            {
                await _app.StartAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                DBShare.MainOutMessage("[DBAdmin] 本机管理接口启动失败: " + ex.Message);
                await _app.DisposeAsync();
                _app = null;
            }
        }

        public async Task StopAsync(CancellationToken cancellationToken)
        {
            if (_app == null)
            {
                return;
            }

            await _app.StopAsync(cancellationToken);
            await _app.DisposeAsync();
            _app = null;
        }

        private static bool IsLoopback(HttpContext context)
        {
            IPAddress remoteIp = context.Connection.RemoteIpAddress;
            return remoteIp != null && IPAddress.IsLoopback(remoteIp);
        }

        private static bool IsAuthorized(HttpContext context, string token)
        {
            if (!context.Request.Headers.TryGetValue("Authorization", out var header))
            {
                return false;
            }

            return header.ToString().Equals("Bearer " + token, StringComparison.Ordinal);
        }
    }
}
