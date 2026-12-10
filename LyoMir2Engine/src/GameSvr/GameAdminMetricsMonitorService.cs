using System.Diagnostics;
using AdminContracts;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace GameSvr;

internal sealed class GameAdminMetricsMonitorService : BackgroundService
{
    private readonly GameAdminMetricsService _metricsService;
    private readonly GameOverloadProtection _overloadProtection;
    private readonly ILogger<GameAdminMetricsMonitorService> _logger;
    private readonly Dictionary<string, GameServerAdminAlertDto> _activeAlerts =
        new(StringComparer.Ordinal);
    private readonly HashSet<string> _currentIds = new(StringComparer.Ordinal);
    private readonly List<string> _recovered = new();

    public GameAdminMetricsMonitorService(
        GameAdminMetricsService metricsService,
        GameOverloadProtection overloadProtection,
        ILogger<GameAdminMetricsMonitorService> logger)
    {
        _metricsService = metricsService;
        _overloadProtection = overloadProtection;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        TimeSpan observerInterval = _metricsService.GcPollingInterval <= _metricsService.AlertPollingInterval
            ? _metricsService.GcPollingInterval
            : _metricsService.AlertPollingInterval;
        using var timer = new PeriodicTimer(observerInterval);
        long lastGcSampleTimestamp = Stopwatch.GetTimestamp();
        long lastAlertSampleTimestamp = lastGcSampleTimestamp;
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
            {
                long nowTimestamp = Stopwatch.GetTimestamp();
                if (Stopwatch.GetElapsedTime(lastGcSampleTimestamp, nowTimestamp)
                    >= _metricsService.GcPollingInterval)
                {
                    _metricsService.ObserveGcPauses();
                    lastGcSampleTimestamp = nowTimestamp;
                }

                if (Stopwatch.GetElapsedTime(lastAlertSampleTimestamp, nowTimestamp)
                    >= _metricsService.AlertPollingInterval)
                {
                    ObserveAlerts();
                    lastAlertSampleTimestamp = nowTimestamp;
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private void ObserveAlerts()
    {
        try
        {
            GameServerAdminMetricsSnapshotDto snapshot = _metricsService.GetSnapshot();
            GameOverloadTransition transition = _overloadProtection.Evaluate(snapshot);
            if (transition.Changed)
            {
                _logger.LogWarning(
                    "[OVERLOAD-STATE-REQUESTED] version={Version} before={Before} after={After} reason={Reason} signals={Signals}",
                    transition.Version,
                    GameOverloadProtection.StateKey(transition.Before),
                    GameOverloadProtection.StateKey(transition.After),
                    transition.Reason,
                    string.Join(",", transition.Signals));
            }

            _currentIds.Clear();
            foreach (GameServerAdminAlertDto alert in snapshot.Alerts.Items)
            {
                if (!alert.IsActive)
                {
                    continue;
                }

                _currentIds.Add(alert.Id);
                if (_activeAlerts.TryAdd(alert.Id, alert))
                {
                    _logger.LogWarning(
                        "[OPERATIONAL-ALERT] id={AlertId} severity={Severity} scope={Scope} observed={Observed} threshold={Threshold} unit={Unit} message={Message}",
                        alert.Id,
                        alert.Severity,
                        alert.Scope,
                        alert.ObservedValue,
                        alert.Threshold,
                        alert.Unit,
                        alert.Message);
                }
                else
                {
                    _activeAlerts[alert.Id] = alert;
                }
            }

            _recovered.Clear();
            foreach (KeyValuePair<string, GameServerAdminAlertDto> active in _activeAlerts)
            {
                if (!_currentIds.Contains(active.Key))
                {
                    _recovered.Add(active.Key);
                    _logger.LogInformation(
                        "[OPERATIONAL-ALERT-RECOVERED] id={AlertId} severity={Severity} scope={Scope}",
                        active.Key,
                        active.Value.Severity,
                        active.Value.Scope);
                }
            }

            foreach (string alertId in _recovered)
            {
                _activeAlerts.Remove(alertId);
            }
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "运维告警采样失败。");
        }
    }
}
