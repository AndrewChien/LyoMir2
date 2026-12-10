using StbImageSharp;

namespace MirClient.Assets.Images;

public sealed record PngImage(int Width, int Height, byte[] Bgra32)
{
    public static PngImage Read(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("PNG path is required.", nameof(filePath));

        filePath = Path.GetFullPath(filePath);
        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        ImageResult image = ImageResult.FromStream(stream, ColorComponents.RedGreenBlueAlpha);

        byte[] bgra = new byte[checked(image.Width * image.Height * 4)];
        ReadOnlySpan<byte> rgba = image.Data;

        int dst = 0;
        for (int src = 0; src < rgba.Length; src += 4)
        {
            bgra[dst + 0] = rgba[src + 2];
            bgra[dst + 1] = rgba[src + 1];
            bgra[dst + 2] = rgba[src + 0];
            bgra[dst + 3] = rgba[src + 3];
            dst += 4;
        }

        return new PngImage(image.Width, image.Height, bgra);
    }
}
