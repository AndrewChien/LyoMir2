using System;
using System.Buffers;

namespace SystemModule.Common
{
    public static class PooledByteBuffer
    {
        public static byte[] Rent(
            ArrayPool<byte> pool,
            int minimumLength,
            int maximumRequestedLength,
            string parameterName)
        {
            if (pool == null)
            {
                throw new ArgumentNullException(nameof(pool));
            }
            if (maximumRequestedLength <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumRequestedLength));
            }
            if (minimumLength < 0 || minimumLength > maximumRequestedLength)
            {
                throw new ArgumentOutOfRangeException(parameterName);
            }

            return pool.Rent(Math.Max(1, minimumLength));
        }

        public static void ClearAndReturn(ArrayPool<byte> pool, byte[] buffer, int usedLength)
        {
            if (pool == null)
            {
                throw new ArgumentNullException(nameof(pool));
            }
            if (buffer == null)
            {
                return;
            }

            int clearLength = Math.Min(Math.Max(usedLength, 0), buffer.Length);
            buffer.AsSpan(0, clearLength).Clear();
            pool.Return(buffer, clearArray: false);
        }
    }
}
