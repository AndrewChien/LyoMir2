#nullable enable
using System;
using System.Collections.Concurrent;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace SystemModule.Common
{
    /// <summary>
    /// 在不持有 Monitor 锁的情况下按 FIFO 串行执行可能阻塞的外部操作。
    /// 队列有硬上限，空闲时不占用专用线程；同一执行器内的重入保持 Monitor 的立即执行语义。
    /// </summary>
    public sealed class BoundedSerialExecutor
    {
        private static readonly WaitCallback DrainCallback = state => ((BoundedSerialExecutor)state!).Drain();

        [ThreadStatic]
        private static BoundedSerialExecutor? currentExecutor;

        private readonly ConcurrentQueue<IWorkItem> queue = new ConcurrentQueue<IWorkItem>();
        private readonly int capacity;
        private int queuedCount;
        private int drainScheduled;

        public BoundedSerialExecutor(int capacity = 1024)
        {
            if (capacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity));
            }

            this.capacity = capacity;
        }

        public int Capacity => capacity;

        public int PendingCount => Math.Max(0, Volatile.Read(ref queuedCount));

        public void Execute(Action operation)
        {
            if (operation == null)
            {
                throw new ArgumentNullException(nameof(operation));
            }

            if (ReferenceEquals(currentExecutor, this))
            {
                operation();
                return;
            }

            var item = new ActionWorkItem(operation);
            Enqueue(item);
            item.Wait();
        }

        public T Execute<T>(Func<T> operation)
        {
            if (operation == null)
            {
                throw new ArgumentNullException(nameof(operation));
            }

            if (ReferenceEquals(currentExecutor, this))
            {
                return operation();
            }

            var item = new FuncWorkItem<T>(operation);
            Enqueue(item);
            return item.Wait();
        }

        private void Enqueue(IWorkItem item)
        {
            int pending = Interlocked.Increment(ref queuedCount);
            if (pending > capacity)
            {
                Interlocked.Decrement(ref queuedCount);
                throw new InvalidOperationException($"串行外部操作队列已满，容量为 {capacity}。");
            }

            queue.Enqueue(item);
            ScheduleDrain();
        }

        private void ScheduleDrain()
        {
            if (Interlocked.CompareExchange(ref drainScheduled, 1, 0) != 0)
            {
                return;
            }

            if (!ThreadPool.QueueUserWorkItem(DrainCallback, this))
            {
                Drain();
            }
        }

        private void Drain()
        {
            BoundedSerialExecutor? previous = currentExecutor;
            currentExecutor = this;
            try
            {
                while (queue.TryDequeue(out IWorkItem? item))
                {
                    if (item is null)
                    {
                        Interlocked.Decrement(ref queuedCount);
                        continue;
                    }

                    try
                    {
                        item.Run();
                    }
                    finally
                    {
                        Interlocked.Decrement(ref queuedCount);
                    }
                }
            }
            finally
            {
                currentExecutor = previous;
                Volatile.Write(ref drainScheduled, 0);
                if (!queue.IsEmpty)
                {
                    ScheduleDrain();
                }
            }
        }

        private interface IWorkItem
        {
            void Run();
        }

        private sealed class ActionWorkItem : IWorkItem
        {
            private readonly Action operation;
            private readonly ManualResetEventSlim completed = new ManualResetEventSlim(false);
            private ExceptionDispatchInfo? error;

            public ActionWorkItem(Action operation)
            {
                this.operation = operation;
            }

            public void Run()
            {
                try
                {
                    operation();
                }
                catch (Exception exception)
                {
                    error = ExceptionDispatchInfo.Capture(exception);
                }
                finally
                {
                    completed.Set();
                }
            }

            public void Wait()
            {
                completed.Wait();
                completed.Dispose();
                error?.Throw();
            }
        }

        private sealed class FuncWorkItem<T> : IWorkItem
        {
            private readonly Func<T> operation;
            private readonly ManualResetEventSlim completed = new ManualResetEventSlim(false);
            private ExceptionDispatchInfo? error;
            private T result = default!;

            public FuncWorkItem(Func<T> operation)
            {
                this.operation = operation;
            }

            public void Run()
            {
                try
                {
                    result = operation();
                }
                catch (Exception exception)
                {
                    error = ExceptionDispatchInfo.Capture(exception);
                }
                finally
                {
                    completed.Set();
                }
            }

            public T Wait()
            {
                completed.Wait();
                completed.Dispose();
                error?.Throw();
                return result;
            }
        }
    }
}
