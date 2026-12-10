namespace GameSvr.Scripting
{
    public sealed class ScriptNameNormalizationValidationResult
    {
        private readonly List<string> _lines = new List<string>();
        private readonly List<string> _diagnostics = new List<string>();

        public IReadOnlyList<string> Lines => _lines;
        public IReadOnlyList<string> Diagnostics => _diagnostics;
        public int ErrorCount { get; private set; }
        public int WarningCount { get; private set; }
        public bool Success => ErrorCount == 0;

        internal void Ok(string message)
        {
            _lines.Add("OK " + message);
        }

        internal void Warn(string message)
        {
            WarningCount++;
            _lines.Add("WARN " + message);
        }

        internal void Error(string message)
        {
            ErrorCount++;
            _lines.Add("ERROR " + message);
        }

        internal void Diagnostic(string message)
        {
            _diagnostics.Add(message);
        }
    }
}
