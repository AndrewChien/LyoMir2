using System;
using System.Collections.Generic;

namespace SystemModule
{
    /// <summary>
    /// 生成随机数类。Authority 模式由分片/系统可回放随机流提供结果，旧接口保持兼容。
    /// </summary>
    public class RandomNumber
    {
        private static readonly object LegacySyncObject = new object();
        private static readonly object SingletonSyncObject = new object();
        private static Random random = new Random();
        private static RandomNumber singleton;

        private RandomNumber() { }

        public static RandomNumber GetInstance()
        {
            if (singleton == null)
            {
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(SingletonSyncObject, 90, "SystemModule/RandomNumber.cs :: SingletonSyncObject"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        if (singleton == null)
                        {
                            singleton = new RandomNumber();
                        }
                    }
                }
            }
            return singleton;
        }

        /// <summary>
        /// 从指定列表中随机取出指定个数整数以新列表返回
        /// </summary>
        /// <param name="sourceList">原列表</param>
        /// <param name="selectCount">要选取个数</param>
        /// <returns>新列表</returns>
        public IList<int> RandomSelect(IList<int> sourceList, int selectCount)
        {
            if (selectCount > sourceList.Count)
                throw new ArgumentOutOfRangeException("selectCount必需大于sourceList.Count");
            IList<int> resultList = new List<int>();
            for (int i = 0; i < selectCount; i++)
            {
                int nextIndex = GetRandomNumber(1, sourceList.Count);
                int nextNumber = sourceList[nextIndex - 1];
                sourceList.RemoveAt(nextIndex - 1);
                resultList.Add(nextNumber);
            }
            return resultList;
        }

        /// <summary>
        /// 生成一个整数大于等于最小值，小于等于最大值
        /// </summary>
        public int GetRandomNumber(int minValue, int maxValue)
        {
            return RandomStreamRuntime.NextInclusive(minValue, maxValue, LegacyNext);
        }

        /// <summary>
        /// 返回非负随机数。
        /// </summary>
        public int Random()
        {
            return RandomStreamRuntime.Next(LegacyNext);
        }

        /// <summary>
        /// 返回一个小于所指定最大值的非负随机数。
        /// </summary>
        public int Random(int Value)
        {
            return RandomStreamRuntime.Next(Value, LegacyNext);
        }

        /// <summary>
        /// 返回一个处于指定范围内的随机数，上界不包含在结果中。
        /// </summary>
        public int Random(int minValue, int maxValue)
        {
            return RandomStreamRuntime.Next(minValue, maxValue, LegacyNext);
        }

        private static int LegacyNext()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(LegacySyncObject, 89, "SystemModule/RandomNumber.cs :: LegacySyncObject"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return random.Next();
                }
            }
        }

        private static int LegacyNext(int maxValue)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(LegacySyncObject, 89, "SystemModule/RandomNumber.cs :: LegacySyncObject"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return random.Next(maxValue);
                }
            }
        }

        private static int LegacyNext(int minValue, int maxValue)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(LegacySyncObject, 89, "SystemModule/RandomNumber.cs :: LegacySyncObject"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return random.Next(minValue, maxValue);
                }
            }
        }
    }
}