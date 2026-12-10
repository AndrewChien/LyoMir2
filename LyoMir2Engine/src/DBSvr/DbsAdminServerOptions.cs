namespace DBSvr
{
    public sealed class DbsAdminServerOptions
    {
        public bool Enabled { get; init; }

        public string Url { get; init; } = "http://127.0.0.1:18082";

        public string Token { get; init; } = string.Empty;

        public string TokenFilePath { get; init; } = string.Empty;
    }
}
