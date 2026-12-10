namespace LyoMicroServer.Shared.Crypto;

public static class LockBoxCrypto
{
    private const int BlowfishBlockSize = 8;

    public const string DataHeaderKey = "7BB2FA4F-2A6A-4632-B72F-F98D440E8C36";
    public const string DataImageInfoKey = "CFBA39C1-72A6-4171-9FF0-CF1920DD76F3";

    public const string EncodeSourceKey =
        "68B3BEC3-3E37-4F02-9132-C378EB844C97-0228AE12-23CC-410E-9D5C-C8A92322C1D3" +
        "F4AF841D-13E6-4FE9-8BD4-834602A24ECA-4C4DBF5E-FAF6-4A82-9295-DA450A4A44A3" +
        "BB6EBA67-45F4-49EA-A67B-85A986871B6C-2DA4F723-0342-44A4-ABAF-5378403003A1";

    public const string EncodeSourceDataKey =
        "AA351A9D-1002-411B-8D88-AAB17A67BD033ED4D5-888E-4503-926E-AC742957F3FE885311B21B-2FE0-483F-9E41-1543B716576A";

    private static readonly object CipherCacheLock = new();
    private static readonly Dictionary<string, BlowfishCipher> CipherCache = new(StringComparer.Ordinal);

    public static string EncodeSource(string plaintext) => EncodeString(plaintext, EncodeSourceKey);
    public static string DecodeSource(string ciphertextBase64) => DecodeString(ciphertextBase64, EncodeSourceKey);

    public static string EncodeString(string plaintext, string key)
    {
        var bytes = Encoding.Unicode.GetBytes(plaintext);
        return EncodeDataToBase64(bytes, key);
    }

    public static string DecodeString(string ciphertextBase64, string key)
    {
        var bytes = DecodeDataFromBase64(ciphertextBase64, key);
        var evenLen = bytes.Length - (bytes.Length % 2);
        return evenLen == 0 ? string.Empty : Encoding.Unicode.GetString(bytes, 0, evenLen);
    }

    public static string EncodeDataToBase64(ReadOnlySpan<byte> plaintext, string key)
    {
        if (plaintext.IsEmpty)
        {
            return string.Empty;
        }

        var ciphertext = EncodeDataToBytes(plaintext, key);
        return Convert.ToBase64String(ciphertext);
    }

    public static byte[] DecodeDataFromBase64(string ciphertextBase64, string key)
    {
        if (string.IsNullOrEmpty(ciphertextBase64))
        {
            return [];
        }

        var ciphertext = Convert.FromBase64String(ciphertextBase64);
        return DecodeDataFromBytes(ciphertext, key);
    }

    public static byte[] EncodeDataToBytes(ReadOnlySpan<byte> plaintext, string key)
    {
        if (plaintext.IsEmpty)
        {
            return [];
        }

        var cipher = GetOrCreateCipher(key);
        var iv = RandomNumberGenerator.GetBytes(BlowfishBlockSize);

        var payloadLen = plaintext.Length;
        var result = new byte[BlowfishBlockSize + payloadLen];
        iv.CopyTo(result.AsSpan(0, BlowfishBlockSize));

        var payloadOut = result.AsSpan(BlowfishBlockSize);

        if (payloadLen < BlowfishBlockSize)
        {
            EncryptCfb8(cipher, iv, plaintext, payloadOut);
            return result;
        }

        EncryptCbcCts(cipher, iv, plaintext, payloadOut);
        return result;
    }

    public static byte[] DecodeDataFromBytes(ReadOnlySpan<byte> ciphertext, string key)
    {
        if (ciphertext.IsEmpty)
        {
            return [];
        }

        if (ciphertext.Length < BlowfishBlockSize)
        {
            throw new InvalidDataException("Ciphertext too short.");
        }

        var cipher = GetOrCreateCipher(key);

        var iv = ciphertext[..BlowfishBlockSize].ToArray();
        var payload = ciphertext[BlowfishBlockSize..];

        if (payload.IsEmpty)
        {
            return [];
        }

        var plaintext = new byte[payload.Length];

        if (payload.Length < BlowfishBlockSize)
        {
            DecryptCfb8(cipher, iv, payload, plaintext);
            return plaintext;
        }

        DecryptCbcCts(cipher, iv, payload, plaintext);
        return plaintext;
    }

    public static void SelfTest()
    {
        // From LockBox's uTPLb_BlowFish.pas self-test:
        // key = "abcdefgh", plaintext = "12345678", ciphertext hex = "EE69A226ED1C0939" (big-endian).
        var key = Encoding.ASCII.GetBytes("abcdefgh");
        var plain = Encoding.ASCII.GetBytes("12345678");
        var expectedHex = "EE69A226ED1C0939";

        var cipher = new BlowfishCipher(key);
        Span<byte> outBuf = stackalloc byte[8];
        cipher.EncryptBlock(plain, outBuf);
        var actualHex = Convert.ToHexString(outBuf);

        if (!string.Equals(actualHex, expectedHex, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Blowfish self-test failed. Expected {expectedHex}, got {actualHex}.");
        }
    }

    private static BlowfishCipher GetOrCreateCipher(string key)
    {
        using (var __lyoLockScope = LyoMicroServer.Shared.Diagnostics.LockDiagnostics.Track(CipherCacheLock, 79, "LyoMicroServer/LyoMicroServer/LyoMicroServer.Shared/Crypto/LockBoxCrypto.cs :: CipherCacheLock"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (CipherCache.TryGetValue(key, out var cached))
                {
                    return cached;
                }

                var keyBytes = DeriveBlowfishKeyBytes(key);
                var cipher = new BlowfishCipher(keyBytes);
                CipherCache[key] = cipher;
                return cipher;
            }
        }
    }

    private static byte[] DeriveBlowfishKeyBytes(string password)
    {
        if (string.IsNullOrEmpty(password))
        {
            throw new ArgumentException("Password is required.", nameof(password));
        }

        var bytes = Encoding.Unicode.GetBytes(password);
        if (bytes.Length <= 56)
        {
            return bytes;
        }

        return SHA1.HashData(bytes);
    }

    private static void EncryptCfb8(BlowfishCipher cipher, ReadOnlySpan<byte> iv, ReadOnlySpan<byte> plaintext, Span<byte> output)
    {
        Span<byte> shift = stackalloc byte[BlowfishBlockSize];
        iv.CopyTo(shift);

        Span<byte> temp = stackalloc byte[BlowfishBlockSize];

        for (var i = 0; i < plaintext.Length; i++)
        {
            cipher.EncryptBlock(shift, temp);

            var c = (byte)(plaintext[i] ^ temp[0]);
            output[i] = c;

            shift[..^1].CopyTo(shift[1..]);
            shift[^1] = c;
        }
    }

    private static void DecryptCfb8(BlowfishCipher cipher, ReadOnlySpan<byte> iv, ReadOnlySpan<byte> ciphertext, Span<byte> output)
    {
        Span<byte> shift = stackalloc byte[BlowfishBlockSize];
        iv.CopyTo(shift);

        Span<byte> temp = stackalloc byte[BlowfishBlockSize];

        for (var i = 0; i < ciphertext.Length; i++)
        {
            cipher.EncryptBlock(shift, temp);

            var c = ciphertext[i];
            output[i] = (byte)(c ^ temp[0]);

            shift[..^1].CopyTo(shift[1..]);
            shift[^1] = c;
        }
    }

    private static void EncryptCbcCts(BlowfishCipher cipher, ReadOnlySpan<byte> iv, ReadOnlySpan<byte> plaintext, Span<byte> output)
    {
        Span<byte> prev = stackalloc byte[BlowfishBlockSize];
        iv.CopyTo(prev);
        Span<byte> x = stackalloc byte[BlowfishBlockSize];

        var fullBlocks = plaintext.Length / BlowfishBlockSize;
        var rem = plaintext.Length % BlowfishBlockSize;

        if (rem == 0)
        {
            for (var b = 0; b < fullBlocks; b++)
            {
                var inBlock = plaintext.Slice(b * BlowfishBlockSize, BlowfishBlockSize);
                Xor8(inBlock, prev, x);
                cipher.EncryptBlock(x, output.Slice(b * BlowfishBlockSize, BlowfishBlockSize));
                output.Slice(b * BlowfishBlockSize, BlowfishBlockSize).CopyTo(prev);
            }

            return;
        }

        // CBC with Ciphertext Stealing (CS1 variant), matching LockBox's StreamToBlock implementation.
        var prefixBlocks = fullBlocks - 1;
        for (var b = 0; b < prefixBlocks; b++)
        {
            var inBlock = plaintext.Slice(b * BlowfishBlockSize, BlowfishBlockSize);
            Xor8(inBlock, prev, x);
            cipher.EncryptBlock(x, output.Slice(b * BlowfishBlockSize, BlowfishBlockSize));
            output.Slice(b * BlowfishBlockSize, BlowfishBlockSize).CopyTo(prev);
        }

        var lastFull = plaintext.Slice(prefixBlocks * BlowfishBlockSize, BlowfishBlockSize);
        var lastPartial = plaintext.Slice(prefixBlocks * BlowfishBlockSize + BlowfishBlockSize, rem);

        Span<byte> cTemp = stackalloc byte[BlowfishBlockSize];
        {
            Xor8(lastFull, prev, x);
            cipher.EncryptBlock(x, cTemp);
        }

        Span<byte> pStar = stackalloc byte[BlowfishBlockSize];
        lastPartial.CopyTo(pStar);
        cTemp.Slice(rem).CopyTo(pStar.Slice(rem));

        Span<byte> cSteal = stackalloc byte[BlowfishBlockSize];
        {
            Xor8(pStar, prev, x);
            cipher.EncryptBlock(x, cSteal);
        }

        // Emit: CSteal (full block) + first rem bytes of CTemp (partial)
        cSteal.CopyTo(output.Slice(prefixBlocks * BlowfishBlockSize, BlowfishBlockSize));
        cTemp.Slice(0, rem).CopyTo(output.Slice(prefixBlocks * BlowfishBlockSize + BlowfishBlockSize, rem));
    }

    private static void DecryptCbcCts(BlowfishCipher cipher, ReadOnlySpan<byte> iv, ReadOnlySpan<byte> ciphertext, Span<byte> output)
    {
        Span<byte> prev = stackalloc byte[BlowfishBlockSize];
        iv.CopyTo(prev);
        Span<byte> x = stackalloc byte[BlowfishBlockSize];

        var fullBlocks = ciphertext.Length / BlowfishBlockSize;
        var rem = ciphertext.Length % BlowfishBlockSize;

        if (rem == 0)
        {
            for (var b = 0; b < fullBlocks; b++)
            {
                var cBlock = ciphertext.Slice(b * BlowfishBlockSize, BlowfishBlockSize);
                cipher.DecryptBlock(cBlock, x);
                Xor8(x, prev, output.Slice(b * BlowfishBlockSize, BlowfishBlockSize));
                cBlock.CopyTo(prev);
            }

            return;
        }

        // CBC with Ciphertext Stealing (CS1 variant), matching LockBox's StreamToBlock implementation.
        var prefixBlocks = fullBlocks - 1;
        for (var b = 0; b < prefixBlocks; b++)
        {
            var cBlock = ciphertext.Slice(b * BlowfishBlockSize, BlowfishBlockSize);
            cipher.DecryptBlock(cBlock, x);
            Xor8(x, prev, output.Slice(b * BlowfishBlockSize, BlowfishBlockSize));
            cBlock.CopyTo(prev);
        }

        var cSteal = ciphertext.Slice(prefixBlocks * BlowfishBlockSize, BlowfishBlockSize);
        var cPartial = ciphertext.Slice(prefixBlocks * BlowfishBlockSize + BlowfishBlockSize, rem);

        Span<byte> pStar = stackalloc byte[BlowfishBlockSize];
        {
            cipher.DecryptBlock(cSteal, x);
            Xor8(x, prev, pStar);
        }

        Span<byte> cTemp = stackalloc byte[BlowfishBlockSize];
        cPartial.CopyTo(cTemp);
        pStar.Slice(rem).CopyTo(cTemp.Slice(rem));

        Span<byte> pLastFull = stackalloc byte[BlowfishBlockSize];
        {
            cipher.DecryptBlock(cTemp, x);
            Xor8(x, prev, pLastFull);
        }

        // Emit: last full plaintext + first rem bytes of pStar (partial plaintext)
        pLastFull.CopyTo(output.Slice(prefixBlocks * BlowfishBlockSize, BlowfishBlockSize));
        pStar.Slice(0, rem).CopyTo(output.Slice(prefixBlocks * BlowfishBlockSize + BlowfishBlockSize, rem));
    }

    private static void Xor8(ReadOnlySpan<byte> a, ReadOnlySpan<byte> b, Span<byte> dst)
    {
        for (var i = 0; i < BlowfishBlockSize; i++)
        {
            dst[i] = (byte)(a[i] ^ b[i]);
        }
    }
}
