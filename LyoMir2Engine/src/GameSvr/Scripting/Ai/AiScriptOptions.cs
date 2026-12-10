namespace GameSvr.Scripting.Ai
{
    public sealed class AiScriptOptions
    {
        public bool Enabled { get; init; }
        public string Provider { get; init; } = string.Empty;
        public string ApiBaseUrl { get; init; } = string.Empty;
        public string Model { get; init; } = string.Empty;
        public string ApiKey { get; init; } = string.Empty;
        public string ApiKeyEnvironmentVariable { get; init; } = string.Empty;
        public int TimeoutSeconds { get; init; }
        public int MaxRetries { get; init; }
        public int RequestsPerMinute { get; init; }
        public int DocumentationMaxCharacters { get; init; }

        public string ResolveApiKey()
        {
            if (!string.IsNullOrWhiteSpace(ApiKey))
            {
                return ApiKey.Trim();
            }

            if (string.IsNullOrWhiteSpace(ApiKeyEnvironmentVariable))
            {
                return string.Empty;
            }

            return Environment.GetEnvironmentVariable(ApiKeyEnvironmentVariable.Trim())?.Trim() ?? string.Empty;
        }

        public static AiScriptOptions FromConfig(GameSvrConfig config = null)
        {
            config ??= M2Share.g_Config ?? new GameSvrConfig();

            return new AiScriptOptions
            {
                Enabled = config.AiScriptsEnabled,
                Provider = config.AiScriptsProvider,
                ApiBaseUrl = config.AiScriptsApiBaseUrl,
                Model = config.AiScriptsModel,
                ApiKey = config.AiScriptsApiKey,
                ApiKeyEnvironmentVariable = config.AiScriptsApiKeyEnvironmentVariable,
                TimeoutSeconds = Math.Max(1, config.AiScriptsTimeoutSeconds),
                MaxRetries = Math.Max(0, config.AiScriptsMaxRetries),
                RequestsPerMinute = Math.Max(1, config.AiScriptsRequestsPerMinute),
                DocumentationMaxCharacters = Math.Max(1024, config.AiScriptsDocumentationMaxChars)
            };
        }
    }
}
