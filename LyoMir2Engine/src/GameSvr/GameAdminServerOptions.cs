namespace GameSvr;

public sealed class GameAdminServerOptions
{
    public bool Enabled { get; init; }

    public string Url { get; init; } = "http://127.0.0.1:18081";

    public string Token { get; init; } = string.Empty;

    public string TokenFilePath { get; init; } = string.Empty;
}
