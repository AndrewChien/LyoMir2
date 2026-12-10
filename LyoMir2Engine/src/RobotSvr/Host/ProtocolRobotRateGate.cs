using System.Diagnostics;

namespace RobotSvr.Host;

internal sealed class ProtocolRobotRateGate
{
    private readonly SemaphoreSlim _reservationLock = new(1, 1);
    private readonly int _permitsPerSecond;
    private readonly double _burstCapacity;
    private double _availablePermits;
    private long _lastRefillTimestamp;

    public ProtocolRobotRateGate(int permitsPerSecond)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(permitsPerSecond, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(permitsPerSecond, 100000);
        _permitsPerSecond = permitsPerSecond;
        _burstCapacity = Math.Max(1d, permitsPerSecond / 100d);
        _availablePermits = _burstCapacity;
        _lastRefillTimestamp = Stopwatch.GetTimestamp();
    }

    public async ValueTask<bool> WaitAsync(CancellationToken cancellationToken = default)
    {
        bool throttled = false;
        while (true)
        {
            double waitSeconds;
            await _reservationLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                long now = Stopwatch.GetTimestamp();
                double elapsedSeconds = Math.Max(0, now - _lastRefillTimestamp)
                    / (double)Stopwatch.Frequency;
                _availablePermits = Math.Min(
                    _burstCapacity,
                    _availablePermits + elapsedSeconds * _permitsPerSecond);
                _lastRefillTimestamp = now;
                if (_availablePermits >= 1d)
                {
                    _availablePermits -= 1d;
                    return throttled;
                }

                waitSeconds = (1d - _availablePermits) / _permitsPerSecond;
            }
            finally
            {
                _reservationLock.Release();
            }

            throttled = true;
            TimeSpan delay = TimeSpan.FromSeconds(waitSeconds);
            if (delay < TimeSpan.FromMilliseconds(1))
            {
                delay = TimeSpan.FromMilliseconds(1);
            }

            await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
        }
    }
}
