using System.Collections.Generic;

namespace DBSvr.DB.Schema
{
    internal sealed class SchemaMigration
    {
        public SchemaMigration(int version, string description, IReadOnlyList<string> statements)
        {
            Version = version;
            Description = description;
            Statements = statements;
        }

        public int Version { get; }

        public string Description { get; }

        public IReadOnlyList<string> Statements { get; }
    }
}
