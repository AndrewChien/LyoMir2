namespace AdminWeb;

public sealed class AdminRuntimeTuningProxyOptions
{
    public string GameServerAdminUrl { get; set; } = "http://127.0.0.1:18081";

    public string GameServerAdminToken { get; set; } = string.Empty;

    public string GameServerAdminTokenFilePath { get; set; } = string.Empty;

    public string DatabaseServerAdminUrl { get; set; } = "http://127.0.0.1:18082";

    public string DatabaseServerAdminToken { get; set; } = string.Empty;

    public string DatabaseServerAdminTokenFilePath { get; set; } = string.Empty;
}
