using Microsoft.Extensions.Hosting;
using SystemModule.Common;

namespace GameSvr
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
                if (M2Share.boStartReady)
                {
                    var provider = DatabaseConfig.NormalizeProviderName(M2Share.g_Config.sDBType);
                    var requiredProvider = DatabaseConfig.NormalizeProviderName(_state.RequiredProvider);
                    if (!provider.Equals(requiredProvider, StringComparison.OrdinalIgnoreCase))
                    {
                        CompleteFailure("[StartupValidation] GameSvr 已启动，但数据库类型不是预期值。"
                            + " Required=" + requiredProvider
                            + " Actual=" + provider);
                        return;
                    }

                    //var message = "[StartupValidation] GameSvr Host 启动验收通过。"
                    //    + " Provider=" + provider
                    //    + " Gate=" + M2Share.g_Config.sGateAddr + ":" + M2Share.g_Config.nGatePort
                    //    + " DB=" + M2Share.g_Config.sDBAddr + ":" + M2Share.g_Config.nDBPort;
                    //M2Share.MainOutMessage(message);
                    //_state.Succeed(message);
                    await DelayBeforeStop(stoppingToken);
                    _lifetime.StopApplication();
                    return;
                }

                if (DateTime.UtcNow >= deadline)
                {
                    CompleteFailure("[StartupValidation] GameSvr Host 启动超时，未进入 boStartReady 状态。");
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
            M2Share.ErrorMessage(message);
            _state.Fail(message);
            _lifetime.StopApplication();
        }
    }
}
