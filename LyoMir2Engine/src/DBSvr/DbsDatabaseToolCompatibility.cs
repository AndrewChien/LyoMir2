using System;
using System.Linq;

namespace DBSvr
{
    internal static class DbsDatabaseToolCompatibility
    {
        private static readonly string[] ToolCommands =
        {
            "--migrate-mysql-to-sqlite",
            "--migrate-to-sqlite",
            "--migrate-sqlite-to-mysql",
            "--migrate-to-mysql",
            "--apply-schema-and-exit",
            "--validate-db-and-exit",
            "--validate-database-and-exit",
            "--validate-empty-schema-and-exit",
            "--validate-db-migration-roundtrip-and-exit",
            "--validate-db-connection-failure-and-exit",
            "--validate-db-resilience-and-exit",
            "--validate-db-pending-drain-and-exit",
            "--validate-play-data-roundtrip-and-exit",
            "--cleanup-temp-mysql-databases-and-exit",
            "--validate-mysql-connection-options-and-exit",
            "--validate-startup-and-exit"
        };

        public static bool IsDatabaseToolCommand(string[] args)
        {
            return args != null &&
                   ToolCommands.Any(command => args.Any(arg => string.Equals(arg, command, StringComparison.OrdinalIgnoreCase)));
        }
    }
}
