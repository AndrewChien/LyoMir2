namespace MirClient.Core.LegacyUi;

public interface IMirLegacyHitMask
{
    int Width { get; }
    int Height { get; }
    bool IsOpaque(int x, int y);
}

public sealed class MirLegacyBgra32HitMask(int width, int height, byte[] bgra32) : IMirLegacyHitMask
{
    public int Width { get; } = width > 0 ? width : throw new ArgumentOutOfRangeException(nameof(width));
    public int Height { get; } = height > 0 ? height : throw new ArgumentOutOfRangeException(nameof(height));
    public byte[] Bgra32 { get; } = bgra32 ?? throw new ArgumentNullException(nameof(bgra32));

    public bool IsOpaque(int x, int y)
    {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height)
            return false;

        int expected = checked(Width * Height * 4);
        if (Bgra32.Length < expected)
            return false;

        int offset = ((y * Width) + x) * 4;
        uint value = (uint)(Bgra32[offset + 0] |
                            (Bgra32[offset + 1] << 8) |
                            (Bgra32[offset + 2] << 16) |
                            (Bgra32[offset + 3] << 24));
        return value > 0;
    }
}
