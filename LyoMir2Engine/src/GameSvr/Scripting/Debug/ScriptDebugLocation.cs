namespace GameSvr.Scripting.Debug
{
    public readonly struct ScriptDebugLocation : IEquatable<ScriptDebugLocation>
    {
        public ScriptDebugLocation(string filePath, int line, int column)
        {
            FilePath = filePath ?? string.Empty;
            Line = line;
            Column = column;
        }

        public string FilePath { get; }

        public int Line { get; }

        public int Column { get; }

        public bool IsValid => !string.IsNullOrWhiteSpace(FilePath) && Line > 0;

        public ScriptDebugBreakpoint ToBreakpoint()
        {
            return new ScriptDebugBreakpoint(FilePath, Line);
        }

        public bool Equals(ScriptDebugLocation other)
        {
            return Line == other.Line
                && Column == other.Column
                && string.Equals(FilePath, other.FilePath, StringComparison.OrdinalIgnoreCase);
        }

        public override bool Equals(object obj)
        {
            return obj is ScriptDebugLocation other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(StringComparer.OrdinalIgnoreCase.GetHashCode(FilePath ?? string.Empty), Line, Column);
        }

        public override string ToString()
        {
            return Column > 0 ? $"{FilePath}:{Line}:{Column}" : $"{FilePath}:{Line}";
        }
    }
}
