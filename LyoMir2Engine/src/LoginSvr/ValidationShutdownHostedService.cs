using Microsoft.Extensions.Hosting;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace LoginSvr
{
    internal sealed class ValidationShutdownOptions
    {
        public string StopWhenFileExists { get; set; }
    }

    internal sealed class ValidationShutdownHostedService : BackgroundService
    {
        private readonly IHostApplicationLifetime _lifetime;
        private readonly ValidationShutdownOptions _options;

        public ValidationShutdownHostedService(
            IHostApplicationLifetime lifetime,
            ValidationShutdownOptions options)
        {
            _lifetime = lifetime;
            _options = options;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var markerPath = _options?.StopWhenFileExists;
            if (string.IsNullOrWhiteSpace(markerPath))
            {
                return;
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                if (File.Exists(markerPath))
                {
                    LogQueue.Instance.Enqueue("[ValidationShutdown] 检测到停机哨兵文件，开始优雅停止 LoginSvr。");
                    _lifetime.StopApplication();
                    return;
                }

                try
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(100), stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
            }
        }
    }
}
