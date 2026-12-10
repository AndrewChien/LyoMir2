using Microsoft.Extensions.Hosting;

namespace GameSvr
{
    internal sealed class ValidationShutdownOptions
    {
        public string ServiceName { get; set; }

        public string StopWhenFileExists { get; set; }

        public Action<string> Log { get; set; }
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
                    var serviceName = string.IsNullOrWhiteSpace(_options.ServiceName)
                        ? "GameSvr"
                        : _options.ServiceName;
                    (_options.Log ?? Console.WriteLine)("[ValidationShutdown] 检测到停机哨兵文件，开始优雅停止 " + serviceName + "。");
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
