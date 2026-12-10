namespace AdminWeb;

public sealed class AdminGameServerLogStreamOptions
{
    public bool Enabled { get; set; }

    public string LocalApiTokenUrl { get; set; } = "http://127.0.0.1:5000/api/admin/local/token";

    public string GameServerAdminUrl { get; set; } = "http://127.0.0.1:18081";

    public string AdminApiToken { get; set; } = string.Empty;

    public string AdminApiTokenFilePath { get; set; } = string.Empty;

    public int PollIntervalMilliseconds { get; set; } = 1000;

    public int Take { get; set; } = 200;
}
