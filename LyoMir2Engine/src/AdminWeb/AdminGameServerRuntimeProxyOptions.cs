namespace AdminWeb;

public sealed class AdminGameServerRuntimeProxyOptions
{
    public string LocalApiTokenUrl { get; set; } = "http://127.0.0.1:5000/api/admin/local/token";

    public string GameServerAdminUrl { get; set; } = "http://127.0.0.1:18081";

    public string AdminApiToken { get; set; } = string.Empty;

    public string AdminApiTokenFilePath { get; set; } = string.Empty;
}
