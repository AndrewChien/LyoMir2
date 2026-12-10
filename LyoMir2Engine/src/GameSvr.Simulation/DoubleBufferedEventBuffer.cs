namespace GameSvr.Simulation;

/// <summary>
/// Fixed-capacity phase event buffer. Producers write one side; the next phase reads the other side after Swap.
/// </summary>
public sealed class DoubleBufferedEventBuffer<T> where T : unmanaged
{
    private T[] _writeBuffer;
    private T[] _readBuffer;
    private int _writeCount;
    private int _readCount;

    public DoubleBufferedEventBuffer(int capacity)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity));
        }

        _writeBuffer = new T[capacity];
        _readBuffer = new T[capacity];
    }

    public int Capacity => _writeBuffer.Length;

    public int PendingCount => _writeCount;

    public int ReadCount => _readCount;

    public long RejectedCount { get; private set; }

    public bool TryWrite(in T value)
    {
        if (_writeCount >= _writeBuffer.Length)
        {
            RejectedCount++;
            return false;
        }

        _writeBuffer[_writeCount++] = value;
        return true;
    }

    public ReadOnlySpan<T> SwapAndRead()
    {
        _readBuffer.AsSpan(0, _readCount).Clear();
        (_readBuffer, _writeBuffer) = (_writeBuffer, _readBuffer);
        _readCount = _writeCount;
        _writeCount = 0;
        return _readBuffer.AsSpan(0, _readCount);
    }

    public void CompleteRead()
    {
        _readBuffer.AsSpan(0, _readCount).Clear();
        _readCount = 0;
    }
}
