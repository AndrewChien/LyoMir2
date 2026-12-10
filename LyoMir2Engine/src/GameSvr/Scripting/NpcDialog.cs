using System.Text.RegularExpressions;

namespace GameSvr.Scripting
{
    public sealed class NpcDialog
    {
        private static readonly Regex ButtonRegex = new Regex(@"<.*?/(\@.*?)>", RegexOptions.Compiled);
        private readonly List<string> _lines = new List<string>();
        private readonly HashSet<string> _allowedPageKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public string RedirectToPageKey { get; private set; } = string.Empty;
        public IReadOnlyList<string> Lines => _lines;
        public IReadOnlyCollection<string> AllowedPageKeys => _allowedPageKeys;

        public void Say(string line)
        {
            _lines.Add(line ?? string.Empty);
        }

        public void Say(params string[] lines)
        {
            if (lines == null)
            {
                return;
            }

            for (var i = 0; i < lines.Length; i++)
            {
                Say(lines[i]);
            }
        }

        public void Button(string text, string gotoPageKey)
        {
            var label = NpcPageKeys.NormalizeLabel(gotoPageKey);
            _lines.Add("<" + (text ?? string.Empty) + "/" + label + ">");
            AllowPageKeyFromLabel(label);
        }

        public void Close(string text = "关闭")
        {
            Button(text, "@exit");
        }

        public void Allow(string pageKey)
        {
            var normalized = NpcPageKeys.NormalizePageKey(pageKey);
            if (!string.IsNullOrEmpty(normalized))
            {
                _allowedPageKeys.Add(normalized);
            }
        }

        public void Goto(string pageKey)
        {
            RedirectToPageKey = NpcPageKeys.NormalizePageKey(pageKey);
        }

        public void RequestInput(string inputPageKey)
        {
            var pageKey = NpcPageKeys.NormalizeInputPageKey(inputPageKey);
            if (string.IsNullOrEmpty(pageKey))
            {
                return;
            }

            Allow(pageKey);
            Goto(pageKey);
        }

        public void Clear()
        {
            _lines.Clear();
            _allowedPageKeys.Clear();
            RedirectToPageKey = string.Empty;
        }

        internal void ImportAllowedKeysFromLines()
        {
            for (var i = 0; i < _lines.Count; i++)
            {
                var line = _lines[i] ?? string.Empty;
                var match = ButtonRegex.Match(line);
                while (match.Success)
                {
                    var label = match.Groups[1].Captures[0].Value;
                    label = label.Split('/')[0];
                    AllowPageKeyFromLabel(label);
                    match = match.NextMatch();
                }
            }
        }

        private void AllowPageKeyFromLabel(string label)
        {
            if (string.IsNullOrWhiteSpace(label))
            {
                return;
            }

            _allowedPageKeys.Add(NpcPageKeys.NormalizePageKey(label));
        }
    }
}
