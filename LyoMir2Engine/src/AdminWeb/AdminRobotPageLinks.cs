namespace AdminWeb;

public static class AdminRobotPageLinks
{
    public static string Root() => "/modules/robots";

    public static string Control(string? target = null)
    {
        return Build("/modules/robots/control", ("target", target));
    }

    public static string Runtime(string? character = null, string? status = null)
    {
        return Build("/modules/robots/runtime", ("character", character), ("status", status));
    }

    public static string Logs(string? keyword = null, string? type = null, string? severity = null, string? taskId = null)
    {
        return Build(
            "/modules/robots/logs",
            ("keyword", FirstText(keyword, taskId)),
            ("type", type),
            ("severity", severity),
            ("taskId", taskId));
    }

    public static string Recovery(string? target = null, string? lane = null, string? severity = null)
    {
        return Build("/modules/robots/recovery", ("target", target), ("lane", lane), ("severity", severity));
    }

    public static string Operations(string? keyword = null, string? result = null, string? action = null, long? auditId = null)
    {
        return Build(
            "/modules/robots/operations",
            ("keyword", keyword),
            ("result", result),
            ("action", action),
            ("auditId", auditId.HasValue && auditId.Value > 0 ? auditId.Value.ToString() : null));
    }

    private static string Build(string path, params (string Key, string? Value)[] parameters)
    {
        var query = parameters
            .Where(item => !string.IsNullOrWhiteSpace(item.Value))
            .Select(item => Uri.EscapeDataString(item.Key) + "=" + Uri.EscapeDataString(item.Value!.Trim()))
            .ToArray();

        return query.Length == 0 ? path : path + "?" + string.Join("&", query);
    }

    private static string? FirstText(params string?[] values)
    {
        return values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
    }
}
