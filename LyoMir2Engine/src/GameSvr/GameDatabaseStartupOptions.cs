namespace GameSvr
{
    public sealed class GameDatabaseStartupOptions
    {
        public string Provider { get; set; }

        public string MySqlConnectionString { get; set; }

        public string SqliteConnectionString { get; set; }

        public string ActiveConnectionString { get; set; }

        public string ExpectedDbServerProvider { get; set; }

        public string DbAddress { get; set; }

        public int? DbPort { get; set; }

        public string IdServerAddress { get; set; }

        public int? IdServerPort { get; set; }

        public string GateAddress { get; set; }

        public int? GatePort { get; set; }

        public string MsgServerAddress { get; set; }

        public int? MsgServerPort { get; set; }
    }
}
