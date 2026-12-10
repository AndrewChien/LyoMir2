using System;
using System.Diagnostics;
using System.Net.Sockets;
using System.Threading;

namespace GameGate;

internal static class GatewayFlowControl
{
    internal static bool TryReserve(
        ref int globalCount,
        int globalCountLimit,
        ref long globalBytes,
        long globalByteLimit,
        ref int connectionCount,
        int connectionCountLimit,
        ref long connectionBytes,
        long connectionByteLimit,
        int bytes)
    {
        if (bytes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bytes));
        }

        if (!TryAddBounded(ref globalCount, 1, globalCountLimit))
        {
            return false;
        }
        if (!TryAddBounded(ref globalBytes, bytes, globalByteLimit))
        {
            Interlocked.Decrement(ref globalCount);
            return false;
        }
        if (!TryAddBounded(ref connectionCount, 1, connectionCountLimit))
        {
            Interlocked.Add(ref globalBytes, -bytes);
            Interlocked.Decrement(ref globalCount);
            return false;
        }
        if (!TryAddBounded(ref connectionBytes, bytes, connectionByteLimit))
        {
            Interlocked.Decrement(ref connectionCount);
            Interlocked.Add(ref globalBytes, -bytes);
            Interlocked.Decrement(ref globalCount);
            return false;
        }
        return true;
    }

    internal static void Release(
        ref int globalCount,
        ref long globalBytes,
        ref int connectionCount,
        ref long connectionBytes,
        int bytes)
    {
        long connectionBytesAfter = Interlocked.Add(ref connectionBytes, -bytes);
        int connectionCountAfter = Interlocked.Decrement(ref connectionCount);
        long globalBytesAfter = Interlocked.Add(ref globalBytes, -bytes);
        int globalCountAfter = Interlocked.Decrement(ref globalCount);
        if (connectionBytesAfter < 0
            || connectionCountAfter < 0
            || globalBytesAfter < 0
            || globalCountAfter < 0)
        {
            throw new InvalidOperationException("GameGate 流控额度释放失配。");
        }
    }

    internal static long ToTimestampTicks(TimeSpan duration)
    {
        double ticks = duration.TotalSeconds * Stopwatch.Frequency;
        return ticks >= long.MaxValue ? long.MaxValue : Math.Max(0, (long)ticks);
    }

    internal static bool IsExpired(long enqueuedTimestamp, long nowTimestamp, long maximumAgeTicks) =>
        maximumAgeTicks > 0
        && nowTimestamp >= enqueuedTimestamp
        && nowTimestamp - enqueuedTimestamp > maximumAgeTicks;

    internal static TimeSpan GetRemaining(
        long enqueuedTimestamp,
        long nowTimestamp,
        long maximumAgeTicks)
    {
        long elapsed = nowTimestamp >= enqueuedTimestamp
            ? nowTimestamp - enqueuedTimestamp
            : 0;
        long remaining = Math.Max(0, maximumAgeTicks - elapsed);
        return TimeSpan.FromSeconds((double)remaining / Stopwatch.Frequency);
    }

    internal static void Disconnect(TSessionInfo session, string reason)
    {
        if (session == null
            || Interlocked.CompareExchange(ref session.FlowControlDisconnected, 1, 0) != 0)
        {
            return;
        }

        Volatile.Write(ref session.FlowControlDisconnectReason, reason);
        GatewayMetrics.ConnectionDisconnected(reason);
        try
        {
            Socket socket = Volatile.Read(ref session.Socket);
            socket?.Close();
        }
        catch (SocketException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
    }

    private static bool TryAddBounded(ref int target, int value, int maximum)
    {
        int current = Volatile.Read(ref target);
        while (current <= maximum - value)
        {
            int observed = Interlocked.CompareExchange(ref target, current + value, current);
            if (observed == current)
            {
                return true;
            }
            current = observed;
        }
        return false;
    }

    private static bool TryAddBounded(ref long target, long value, long maximum)
    {
        long current = Interlocked.Read(ref target);
        while (current <= maximum - value)
        {
            long observed = Interlocked.CompareExchange(ref target, current + value, current);
            if (observed == current)
            {
                return true;
            }
            current = observed;
        }
        return false;
    }
}
