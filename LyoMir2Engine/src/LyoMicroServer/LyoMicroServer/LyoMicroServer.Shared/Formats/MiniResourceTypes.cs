namespace LyoMicroServer.Shared.Formats;

public static class MiniResourceTypes
{
    public const byte TypeImgWil = 1;
    public const byte TypeImgWzl = 2;
    public const byte TypeImgData = 3;
    public const byte TypeAnyFile = 4;

    public static bool IsResourceFileName(string fileName)
    {
        var ext = Path.GetExtension(fileName).ToUpperInvariant();
        return ext is ".WZL" or ".WIL" or ".WIS" or ".DATA" or ".7RES";
    }
}

