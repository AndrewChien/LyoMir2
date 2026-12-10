using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

namespace SystemModule.Common
{
    public enum JournalDurability
    {
        BufferedSnapshot = 0,
        CriticalTransaction = 1
    }

    public readonly struct DurableJournalWriteResult
    {
        public DurableJournalWriteResult(JournalDurability durability, int bytes, long flushMilliseconds, long totalMilliseconds)
        {
            Durability = durability;
            Bytes = bytes;
            FlushMilliseconds = flushMilliseconds;
            TotalMilliseconds = totalMilliseconds;
        }

        public JournalDurability Durability { get; }
        public int Bytes { get; }
        public long FlushMilliseconds { get; }
        public long TotalMilliseconds { get; }
    }

    public readonly struct DurableJournalMetricsSnapshot
    {
        public DurableJournalMetricsSnapshot(long writes, long criticalWrites, long bytes, long flushMilliseconds, long failures)
        {
            Writes = writes;
            CriticalWrites = criticalWrites;
            Bytes = bytes;
            FlushMilliseconds = flushMilliseconds;
            Failures = failures;
        }

        public long Writes { get; }
        public long CriticalWrites { get; }
        public long Bytes { get; }
        public long FlushMilliseconds { get; }
        public long Failures { get; }
    }

    public static class DurableJournalFile
    {
        private const int BufferSize = 64 * 1024;
        private static long _writes;
        private static long _criticalWrites;
        private static long _bytes;
        private static long _flushMilliseconds;
        private static long _failures;

        public static DurableJournalWriteResult WriteAtomically(
            string finalFilePath,
            string content,
            Encoding encoding,
            JournalDurability durability)
        {
            if (string.IsNullOrWhiteSpace(finalFilePath))
            {
                throw new ArgumentException("最终 journal 路径不能为空。", nameof(finalFilePath));
            }

            encoding ??= Encoding.UTF8;
            byte[] payload = encoding.GetBytes(content ?? string.Empty);
            string absolutePath = Path.GetFullPath(finalFilePath);
            string tempFilePath = absolutePath + ".tmp";
            var totalStopwatch = Stopwatch.StartNew();
            long flushMilliseconds = 0;
            try
            {
                string directory = Path.GetDirectoryName(absolutePath);
                if (!string.IsNullOrWhiteSpace(directory))
                {
                    Directory.CreateDirectory(directory);
                }
                FileOptions options = durability == JournalDurability.CriticalTransaction
                    ? FileOptions.WriteThrough | FileOptions.SequentialScan
                    : FileOptions.SequentialScan;
                using (var stream = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write, FileShare.None, BufferSize, options))
                {
                    stream.Write(payload, 0, payload.Length);
                    var flushStopwatch = Stopwatch.StartNew();
                    stream.Flush(flushToDisk: durability == JournalDurability.CriticalTransaction);
                    flushMilliseconds += flushStopwatch.ElapsedMilliseconds;
                }

                if (File.Exists(absolutePath))
                {
                    File.Replace(tempFilePath, absolutePath, destinationBackupFileName: null);
                }
                else
                {
                    File.Move(tempFilePath, absolutePath);
                }
                if (durability == JournalDurability.CriticalTransaction)
                {
                    using var committedStream = new FileStream(
                        absolutePath, FileMode.Open, FileAccess.ReadWrite, FileShare.Read, BufferSize, FileOptions.WriteThrough);
                    var flushStopwatch = Stopwatch.StartNew();
                    committedStream.Flush(flushToDisk: true);
                    flushMilliseconds += flushStopwatch.ElapsedMilliseconds;
                }

                Interlocked.Increment(ref _writes);
                if (durability == JournalDurability.CriticalTransaction)
                {
                    Interlocked.Increment(ref _criticalWrites);
                }
                Interlocked.Add(ref _bytes, payload.Length);
                Interlocked.Add(ref _flushMilliseconds, flushMilliseconds);
                return new DurableJournalWriteResult(durability, payload.Length, flushMilliseconds, totalStopwatch.ElapsedMilliseconds);
            }
            catch
            {
                Interlocked.Increment(ref _failures);
                try
                {
                    if (File.Exists(tempFilePath))
                    {
                        File.Delete(tempFilePath);
                    }
                }
                catch
                {
                }
                throw;
            }
        }

        public static DurableJournalMetricsSnapshot GetMetrics()
        {
            return new DurableJournalMetricsSnapshot(
                Interlocked.Read(ref _writes),
                Interlocked.Read(ref _criticalWrites),
                Interlocked.Read(ref _bytes),
                Interlocked.Read(ref _flushMilliseconds),
                Interlocked.Read(ref _failures));
        }

        public static void ResetMetricsForValidation()
        {
            Interlocked.Exchange(ref _writes, 0);
            Interlocked.Exchange(ref _criticalWrites, 0);
            Interlocked.Exchange(ref _bytes, 0);
            Interlocked.Exchange(ref _flushMilliseconds, 0);
            Interlocked.Exchange(ref _failures, 0);
        }
    }
}
