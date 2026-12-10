using System;
using System.Data;
using System.Globalization;

namespace GameSvr
{
    internal readonly struct GameDataRecord
    {
        private readonly IDataRecord _record;

        public GameDataRecord(IDataRecord record)
        {
            _record = record ?? throw new ArgumentNullException(nameof(record));
        }

        public string String(string name, string defaultValue = "")
        {
            var value = ValueOrNull(name);
            return value == null ? defaultValue : Convert.ToString(value, CultureInfo.InvariantCulture) ?? defaultValue;
        }

        public DateTime DateTime(string name, DateTime defaultValue = default)
        {
            var value = ValueOrNull(name);
            if (value == null)
            {
                return defaultValue;
            }

            if (value is DateTime dateTime)
            {
                return dateTime;
            }

            var text = Convert.ToString(value, CultureInfo.InvariantCulture);
            if (System.DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var invariantDateTime))
            {
                return invariantDateTime;
            }

            return System.DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.AssumeLocal, out var currentDateTime)
                ? currentDateTime
                : defaultValue;
        }

        public int Int32(string name, int defaultValue = 0)
        {
            return ClampToInt32(Int64(name, defaultValue));
        }

        public short Int16(string name, short defaultValue = 0)
        {
            var value = Int64(name, defaultValue);
            if (value > short.MaxValue)
            {
                return short.MaxValue;
            }

            if (value < short.MinValue)
            {
                return short.MinValue;
            }

            return (short)value;
        }

        public byte Byte(string name, byte defaultValue = 0)
        {
            var value = Int64(name, defaultValue);
            if (value <= byte.MinValue)
            {
                return byte.MinValue;
            }

            return value >= byte.MaxValue ? byte.MaxValue : (byte)value;
        }

        public ushort UInt16(string name, ushort defaultValue = 0)
        {
            var value = Int64(name, defaultValue);
            if (value <= ushort.MinValue)
            {
                return ushort.MinValue;
            }

            return value >= ushort.MaxValue ? ushort.MaxValue : (ushort)value;
        }

        private long Int64(string name, long defaultValue)
        {
            var value = ValueOrNull(name);
            if (value == null)
            {
                return defaultValue;
            }

            try
            {
                return Convert.ToInt64(value, CultureInfo.InvariantCulture);
            }
            catch
            {
                var text = Convert.ToString(value, CultureInfo.InvariantCulture);
                if (long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var longValue))
                {
                    return longValue;
                }

                return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var doubleValue)
                    ? ClampToInt64(doubleValue)
                    : defaultValue;
            }
        }

        private object ValueOrNull(string name)
        {
            var ordinal = FindOrdinal(name);
            if (ordinal < 0 || _record.IsDBNull(ordinal))
            {
                return null;
            }

            return _record.GetValue(ordinal);
        }

        private int FindOrdinal(string name)
        {
            for (var i = 0; i < _record.FieldCount; i++)
            {
                if (string.Equals(_record.GetName(i), name, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            throw new IndexOutOfRangeException("数据库结果缺少字段: " + name);
        }

        private static int ClampToInt32(long value)
        {
            if (value > int.MaxValue)
            {
                return int.MaxValue;
            }

            if (value < int.MinValue)
            {
                return int.MinValue;
            }

            return (int)value;
        }

        private static long ClampToInt64(double value)
        {
            if (value > long.MaxValue)
            {
                return long.MaxValue;
            }

            if (value < long.MinValue)
            {
                return long.MinValue;
            }

            return Convert.ToInt64(value);
        }
    }
}
