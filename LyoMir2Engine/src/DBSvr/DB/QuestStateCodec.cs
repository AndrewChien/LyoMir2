using System;

namespace DBSvr
{
    internal static class QuestStateCodec
    {
        public const int BufferSize = 128;

        public static string Encode(byte[] value)
        {
            return value == null || value.Length == 0
                ? string.Empty
                : Convert.ToBase64String(value);
        }

        public static byte[] Decode(string value)
        {
            var result = new byte[BufferSize];
            if (string.IsNullOrWhiteSpace(value))
            {
                return result;
            }

            try
            {
                var decoded = Convert.FromBase64String(value);
                Array.Copy(decoded, result, Math.Min(decoded.Length, result.Length));
            }
            catch
            {
                // Unknown legacy encodings are treated as an empty quest state until a migration rule is defined.
            }

            return result;
        }
    }
}
