using Microsoft.Extensions.Hosting;
using System.Threading;
using System.Threading.Tasks;
using SystemModule.Common;

namespace LoginSvr
{
    public class AppService : BackgroundService
    {
        private readonly AppServer _serverApp;

        private LogQueue _logQueue => LogQueue.Instance;
        private MasSocService _masSocService => MasSocService.Instance;
        private MonSocService _monSocService => MonSocService.Instance;
        private LoginService _loginService => LoginService.Instance;

        public AppService(AppServer appServer)
        {
            _serverApp = appServer;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            stoppingToken.Register(() => _logQueue.EnqueueDebugging($"LoginSvr is stopping."));
            await _loginService.StartConsumer();
        }

        public override Task StartAsync(CancellationToken cancellationToken)
        {
            _logQueue.EnqueueDebugging($"LoginSvr is starting.");
            LSShare.Initialization();
            _serverApp.Start();
            _loginService.LoadConfig();
            _monSocService.Start();
            _loginService.Start();
            _masSocService.Start();
            return base.StartAsync(cancellationToken);
        }

        public override Task StopAsync(CancellationToken cancellationToken)
        {
            _logQueue.EnqueueDebugging($"LoginSvr is stopping.");
            var drainTimeout = PendingSaveDrainPolicy.ResolveTimeout(message =>
            {
                _logQueue.Enqueue(message);
            });
            var policyLine = PendingSaveDrainPolicy.FormatPolicyLine("LoginSvr", drainTimeout);
            _logQueue.Enqueue(policyLine);
            var drainReport = new PendingSaveDrainReport("LoginSvr");
            var loginQueueDrained = _loginService.StopAndDrain(drainTimeout, cancellationToken);
            drainReport.Add("登录消息队列", loginQueueDrained, _loginService.DescribeDrainStateSnapshot());
            var accountSavesDrained = AccountDB.Instance.StopAndWaitForPendingAccountSaves(drainTimeout, cancellationToken);
            drainReport.Add("账号保存", accountSavesDrained, AccountDB.Instance.DescribeDrainStateSnapshot());
            drainReport.Log(message =>
            {
                _logQueue.Enqueue(message);
            });
            if (!drainReport.Success)
            {
                var guidance = PendingSaveDrainPolicy.FormatFailureGuidance("LoginSvr", drainTimeout);
                _logQueue.Enqueue(guidance);
            }
            return base.StopAsync(cancellationToken);
        }
    }
}
