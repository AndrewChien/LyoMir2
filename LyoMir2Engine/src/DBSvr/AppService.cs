using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;
using SystemModule.Common;

namespace DBSvr
{
    public class AppService : BackgroundService
    {
        private readonly ILogger<AppService> _logger;
        private readonly UserSocService _userSocService;
        private readonly LoginSvrService _loginSvrService;
        private readonly HumDataService _dataService;
        private readonly ConfigManager _configManager;
        private readonly DbsDatabaseStartupOptions _databaseOptions;

        public AppService(
            ILogger<AppService> logger,
            UserSocService userSoc,
            LoginSvrService idSoc,
            HumDataService dataService,
            ConfigManager configManager,
            DbsDatabaseStartupOptions databaseOptions)
        {
            _logger = logger;
            _userSocService = userSoc;
            _loginSvrService = idSoc;
            _dataService = dataService;
            _configManager = configManager;
            _databaseOptions = databaseOptions;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                stoppingToken.Register(() => _logger.LogDebug($"DBSvr is stopping."));
                _userSocService.Start();
                _loginSvrService.Start();
                ValidationRuntimeOptions.ApplyLoginSession(_loginSvrService);
                _dataService.Start();
                await _userSocService.StartConsumer();
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
            }
        }

        public override Task StartAsync(CancellationToken cancellationToken)
        {
            try
            {
                _logger.LogDebug($"DBSvr is starting.");
                DBShare.StartupReady = false;
                DBShare.StartupFailure = string.Empty;
                DBShare.Initialization();
                _configManager.LoadConfig();
                _databaseOptions.Apply();
                DBShare.LoadConfig();
                DBShare.MainOutMessage("[数据库] " + DatabaseConfig.DescribeProvider(DBShare.DbType, DBShare.DBConnection));
                DBShare.MainOutMessage("服务器已启动...");
                DBShare.StartupReady = true;
                return base.StartAsync(cancellationToken);
            }
            catch (System.Exception ex)
            {
                DBShare.StartupReady = false;
                DBShare.StartupFailure = ex.Message;
                throw;
            }
        }

        public override Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogDebug($"DBSvr is stopping.");
            DBShare.StartupReady = false;
            var drainTimeout = PendingSaveDrainPolicy.ResolveTimeout(DBShare.MainOutMessage);
            DBShare.MainOutMessage(PendingSaveDrainPolicy.FormatPolicyLine("DBSvr", drainTimeout));
            var drainReport = new PendingSaveDrainReport("DBSvr");
            var gateQueueDrained = _userSocService.StopAndDrain(drainTimeout, cancellationToken);
            drainReport.Add("网关消息队列", gateQueueDrained, _userSocService.DescribeDrainStateSnapshot());
            var humDataDrained = _dataService.StopAndWaitForPendingSaves(drainTimeout, cancellationToken);
            drainReport.Add("角色数据保存", humDataDrained, _dataService.DescribeDrainStateSnapshot());
            drainReport.Log(DBShare.MainOutMessage);
            if (!drainReport.Success)
            {
                DBShare.MainOutMessage(PendingSaveDrainPolicy.FormatFailureGuidance("DBSvr", drainTimeout));
            }
            _loginSvrService.Stop();
            return base.StopAsync(cancellationToken);
        }
    }
}
