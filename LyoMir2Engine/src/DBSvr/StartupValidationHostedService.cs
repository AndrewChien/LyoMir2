using Microsoft.Extensions.Hosting;
using System;
using System.Threading;
using System.Threading.Tasks;
using SystemModule.Common;

namespace DBSvr
{
    public sealed class StartupValidationHostedService : BackgroundService
    {
        private readonly IHostApplicationLifetime _lifetime;
        private readonly StartupValidationState _state;

        public StartupValidationHostedService(IHostApplicationLifetime lifetime, StartupValidationState state)
        {
            _lifetime = lifetime;
            _state = state;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var deadline = DateTime.UtcNow.Add(_state.Timeout);

            while (!stoppingToken.IsCancellationRequested)
            {
                if (!string.IsNullOrWhiteSpace(DBShare.StartupFailure))
                {
                    CompleteFailure("[StartupValidation] DBSvr Host 启动失败: " + DBShare.StartupFailure);
                    return;
                }

                if (DBShare.StartupReady)
                {
                    var provider = DatabaseConfig.NormalizeProviderName(DBShare.DbType);
                    var requiredProvider = DatabaseConfig.NormalizeProviderName(_state.RequiredProvider);
                    if (!provider.Equals(requiredProvider, StringComparison.OrdinalIgnoreCase))
                    {
                        CompleteFailure("[StartupValidation] DBSvr 已启动，但数据库类型不是预期值。"
                            + " Required=" + requiredProvider
                            + " Actual=" + provider);
                        return;
                    }

                    //var message = "[StartupValidation] DBSvr Host 启动验收通过。"
                    //    + " Provider=" + provider
                    //    + " Server=" + DBShare.sServerAddr + ":" + DBShare.nServerPort
                    //    + " Gate=" + DBShare.g_sGateAddr + ":" + DBShare.g_nGatePort;
                    //DBShare.MainOutMessage(message);
                    //_state.Succeed(message);
                    var message = "[StartupValidation] DBSvr Host startup validation passed. "
                        + "Provider=" + provider
                        + " Server=" + DBShare.sServerAddr + ":" + DBShare.nServerPort
                        + " Gate=" + DBShare.g_sGateAddr + ":" + DBShare.g_nGatePort;
                    DBShare.MainOutMessage(message);
                    _state.Succeed(message);
                    await DelayBeforeStop(stoppingToken);
                    _lifetime.StopApplication();
                    return;
                }

                if (DateTime.UtcNow >= deadline)
                {
                    CompleteFailure("[StartupValidation] DBSvr Host 启动超时，未进入 StartupReady 状态。");
                    return;
                }

                await Task.Delay(100, stoppingToken);
            }
        }

        private async Task DelayBeforeStop(CancellationToken stoppingToken)
        {
            try
            {
                await Task.Delay(500, stoppingToken);
            }
            catch (OperationCanceledException)
            {
            }
        }

        private void CompleteFailure(string message)
        {
            DBShare.MainOutMessage(message);
            _state.Fail(message);
            _lifetime.StopApplication();
        }
    }
}
