using System.Text.Json.Serialization;

namespace MiniResSrv;

public sealed record ServerFileConfig
{
    public string Path { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
}

public sealed record ServerConfig
{
    public string ListenAddress { get; init; } = "0.0.0.0";
    public int Port { get; init; } = 80;
    public string Password { get; init; } = string.Empty;

    public bool EnableBlacklist { get; init; }
    public bool AutoCompress { get; init; }
    public int BufferSize { get; init; } = 8192;

    public string ClientPath { get; init; } = string.Empty;
    public string WwwRoot { get; init; } = "wwwroot";
    public string ResourcesRoot { get; init; } = "Resources";

    public string WinRarPath { get; init; } = string.Empty;

    public List<ServerFileConfig> Files { get; init; } = [];
}

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    WriteIndented = true)]
[JsonSerializable(typeof(ServerConfig))]
internal partial class ServerConfigJsonContext : JsonSerializerContext;

