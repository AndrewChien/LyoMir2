namespace MirClient.Assets.PackData;

public sealed record PackDataImage(int Width, int Height, short Px, short Py, byte[] Bgra32, bool IsRealPng = false);
