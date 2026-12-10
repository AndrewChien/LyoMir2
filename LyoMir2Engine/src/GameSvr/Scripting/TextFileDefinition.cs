namespace GameSvr.Scripting
{
    public sealed class TextFileDefinition
    {
        public string Key { get; }
        private readonly List<string> _lines = new List<string>();
        public IReadOnlyList<string> Lines => _lines;

        public TextFileDefinition(string key)
        {
            Key = LogicKey.NormalizeOrThrow(key);
        }

        public TextFileDefinition AddLine(string line)
        {
            _lines.Add(line ?? string.Empty);
            return this;
        }

        public TextFileDefinition AddLines(IEnumerable<string> lines)
        {
            if (lines == null)
            {
                return this;
            }

            foreach (var line in lines)
            {
                _lines.Add(line ?? string.Empty);
            }

            return this;
        }

        public TextFileDefinition SetLines(IEnumerable<string> lines)
        {
            _lines.Clear();
            return AddLines(lines);
        }
    }
}
