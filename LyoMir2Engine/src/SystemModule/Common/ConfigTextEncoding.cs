using System;
using System.IO;
using System.Text;

namespace SystemModule.Common
{
    public enum ConfigTextEncodingKind
    {
        LegacyChinese,
        Utf8NoBom,
        Utf8Bom
    }

    public sealed class ConfigTextEncodingInfo
    {
        internal ConfigTextEncodingInfo(ConfigTextEncodingKind kind, Encoding encoding, string displayName)
        {
            Kind = kind;
            Encoding = encoding;
            DisplayName = displayName;
        }

        public ConfigTextEncodingKind Kind { get; }

        public Encoding Encoding { get; }

        public string DisplayName { get; }
    }

    public static class ConfigTextEncoding
    {
        private static readonly Encoding Utf8Strict = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        private static readonly Encoding Utf8Bom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);

        public static ConfigTextEncodingInfo LegacyChinese { get; } =
            new ConfigTextEncodingInfo(ConfigTextEncodingKind.LegacyChinese, GetLegacyChineseEncoding(), "GB2312/GBK");

        public static ConfigTextEncodingInfo Utf8WithoutBom { get; } =
            new ConfigTextEncodingInfo(ConfigTextEncodingKind.Utf8NoBom, Utf8NoBom, "UTF-8");

        public static ConfigTextEncodingInfo Utf8WithBom { get; } =
            new ConfigTextEncodingInfo(ConfigTextEncodingKind.Utf8Bom, Utf8Bom, "UTF-8 BOM");

        public static ConfigTextEncodingInfo DetectFile(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName) || !File.Exists(fileName))
            {
                return LegacyChinese;
            }

            byte[] bytes;
            try
            {
                bytes = File.ReadAllBytes(fileName);
            }
            catch
            {
                return LegacyChinese;
            }

            if (bytes.Length == 0)
            {
                return LegacyChinese;
            }

            if (HasUtf8Bom(bytes))
            {
                return Utf8WithBom;
            }

            if (TryDecode(Utf8Strict, bytes) && ContainsNonAscii(bytes))
            {
                return Utf8WithoutBom;
            }

            return LegacyChinese;
        }

        public static StreamReader OpenReader(string fileName, ConfigTextEncodingInfo encodingInfo)
        {
            encodingInfo ??= LegacyChinese;
            return new StreamReader(
                File.Open(fileName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite),
                encodingInfo.Encoding,
                detectEncodingFromByteOrderMarks: true);
        }

        public static StreamWriter OpenWriter(string fileName, ConfigTextEncodingInfo encodingInfo)
        {
            encodingInfo ??= LegacyChinese;
            return new StreamWriter(
                File.Open(fileName, FileMode.Truncate, FileAccess.Write, FileShare.ReadWrite),
                encodingInfo.Encoding);
        }

        private static bool HasUtf8Bom(byte[] bytes)
        {
            return bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF;
        }

        private static bool ContainsNonAscii(byte[] bytes)
        {
            for (var i = 0; i < bytes.Length; i++)
            {
                if (bytes[i] >= 0x80)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool TryDecode(Encoding encoding, byte[] bytes)
        {
            try
            {
                encoding.GetString(bytes);
                return true;
            }
            catch (DecoderFallbackException)
            {
                return false;
            }
        }

        private static Encoding GetLegacyChineseEncoding()
        {
            return LegacyProtocolEncoding.Gb2312;
        }
    }
}
