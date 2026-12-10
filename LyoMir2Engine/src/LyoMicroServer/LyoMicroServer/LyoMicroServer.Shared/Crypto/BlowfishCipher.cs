namespace LyoMicroServer.Shared.Crypto;

internal sealed class BlowfishCipher
{
    private const int BlockSize = 8;
    private readonly uint[] _p = new uint[18];
    private readonly uint[] _s = new uint[4 * 256];

    public BlowfishCipher(ReadOnlySpan<byte> key)
    {
        if (key.Length is < 1 or > 56)
        {
            throw new ArgumentOutOfRangeException(nameof(key), key.Length, "Blowfish key length must be 1..56 bytes.");
        }

        Array.Copy(BlowfishConstants.PBoxOrg, _p, _p.Length);
        Array.Copy(BlowfishConstants.SBoxOrg, _s, _s.Length);
        KeySchedule(key);
    }

    public void EncryptBlock(ReadOnlySpan<byte> input, Span<byte> output)
    {
        if (input.Length != BlockSize)
        {
            throw new ArgumentOutOfRangeException(nameof(input), input.Length, "Blowfish block size must be 8 bytes.");
        }

        if (output.Length != BlockSize)
        {
            throw new ArgumentOutOfRangeException(nameof(output), output.Length, "Blowfish block size must be 8 bytes.");
        }

        var left = BinaryPrimitives.ReadUInt32BigEndian(input[..4]);
        var right = BinaryPrimitives.ReadUInt32BigEndian(input[4..]);

        Encrypt(ref left, ref right);

        BinaryPrimitives.WriteUInt32BigEndian(output[..4], left);
        BinaryPrimitives.WriteUInt32BigEndian(output[4..], right);
    }

    public void DecryptBlock(ReadOnlySpan<byte> input, Span<byte> output)
    {
        if (input.Length != BlockSize)
        {
            throw new ArgumentOutOfRangeException(nameof(input), input.Length, "Blowfish block size must be 8 bytes.");
        }

        if (output.Length != BlockSize)
        {
            throw new ArgumentOutOfRangeException(nameof(output), output.Length, "Blowfish block size must be 8 bytes.");
        }

        var left = BinaryPrimitives.ReadUInt32BigEndian(input[..4]);
        var right = BinaryPrimitives.ReadUInt32BigEndian(input[4..]);

        Decrypt(ref left, ref right);

        BinaryPrimitives.WriteUInt32BigEndian(output[..4], left);
        BinaryPrimitives.WriteUInt32BigEndian(output[4..], right);
    }

    private uint F(uint x)
    {
        var a = _s[(0 * 256) + (byte)(x >> 24)];
        var b = _s[(1 * 256) + (byte)(x >> 16)];
        var c = _s[(2 * 256) + (byte)(x >> 8)];
        var d = _s[(3 * 256) + (byte)x];

        unchecked
        {
            return ((a + b) ^ c) + d;
        }
    }

    private void Encrypt(ref uint left, ref uint right)
    {
        unchecked
        {
            var l = left ^ _p[0];
            var r = right;

            var j = 1;
            for (var i = 0; i < 8; i++)
            {
                r ^= F(l) ^ _p[j++];
                l ^= F(r) ^ _p[j++];
            }

            left = r ^ _p[17];
            right = l;
        }
    }

    private void Decrypt(ref uint left, ref uint right)
    {
        unchecked
        {
            var l = left ^ _p[17];
            var r = right;

            var j = 16;
            for (var i = 0; i < 8; i++)
            {
                r ^= F(l) ^ _p[j--];
                l ^= F(r) ^ _p[j--];
            }

            left = r ^ _p[0];
            right = l;
        }
    }

    private void KeySchedule(ReadOnlySpan<byte> key)
    {
        unchecked
        {
            var k = 0;
            for (var i = 0; i < _p.Length; i++)
            {
                uint word =
                    ((uint)key[(k + 0) % key.Length] << 24) |
                    ((uint)key[(k + 1) % key.Length] << 16) |
                    ((uint)key[(k + 2) % key.Length] << 8) |
                    key[(k + 3) % key.Length];

                _p[i] ^= word;

                k += 4;
                if (k >= key.Length)
                {
                    k -= key.Length;
                }
            }

            Span<byte> block = stackalloc byte[BlockSize];

            for (var i = 0; i <= 8; i++)
            {
                EncryptBlock(block, block);
                _p[i * 2] = BinaryPrimitives.ReadUInt32BigEndian(block[..4]);
                _p[i * 2 + 1] = BinaryPrimitives.ReadUInt32BigEndian(block[4..]);
            }

            for (var box = 0; box < 4; box++)
            {
                for (var i = 0; i < 128; i++)
                {
                    EncryptBlock(block, block);
                    _s[(box * 256) + i * 2] = BinaryPrimitives.ReadUInt32BigEndian(block[..4]);
                    _s[(box * 256) + i * 2 + 1] = BinaryPrimitives.ReadUInt32BigEndian(block[4..]);
                }
            }
        }
    }
}

