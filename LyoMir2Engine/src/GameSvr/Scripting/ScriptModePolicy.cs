namespace GameSvr.Scripting
{
    public static class ScriptModePolicy
    {
        public const string TxtConfigValue = "Txt";
        public const string CSharpConfigValue = "CSharp";

        public static ScriptRuntimeMode CurrentMode => GetMode(M2Share.g_Config);

        public static bool IsTxtMode => CurrentMode == ScriptRuntimeMode.Txt;

        public static bool IsCSharpMode => CurrentMode == ScriptRuntimeMode.CSharp;

        public static ScriptRuntimeMode GetMode(GameSvrConfig config)
        {
            if (config == null)
            {
                return ScriptRuntimeMode.Txt;
            }

            return TryParse(config.ScriptMode, out var mode)
                ? mode
                : ScriptRuntimeMode.Txt;
        }

        public static void ApplyToConfig(GameSvrConfig config)
        {
            if (config == null)
            {
                return;
            }

            var mode = GetMode(config);
            config.ScriptMode = ToConfigValue(mode);
            config.CSharpScriptsEnabled = mode == ScriptRuntimeMode.CSharp;
            config.CSharpScriptsSkipTxtNpcLoad = mode == ScriptRuntimeMode.CSharp;
        }

        public static bool TryParse(string value, out ScriptRuntimeMode mode)
        {
            var normalized = NormalizeToken(value);
            switch (normalized)
            {
                case "":
                case "txt":
                case "onlytxt":
                case "txtonly":
                case "仅txt":
                case "僅txt":
                    mode = ScriptRuntimeMode.Txt;
                    return true;
                case "csharp":
                case "cs":
                case "c#":
                case "onlycsharp":
                case "csharponly":
                case "onlyc#":
                case "c#only":
                case "仅c#":
                case "僅c#":
                    mode = ScriptRuntimeMode.CSharp;
                    return true;
                default:
                    mode = ScriptRuntimeMode.Txt;
                    return false;
            }
        }

        public static string ToConfigValue(ScriptRuntimeMode mode)
        {
            return mode == ScriptRuntimeMode.CSharp ? CSharpConfigValue : TxtConfigValue;
        }

        public static string GetDisplayName(ScriptRuntimeMode mode)
        {
            return mode == ScriptRuntimeMode.CSharp ? "仅 C#" : "仅 txt";
        }

        public static string GetCurrentDisplayName()
        {
            return GetDisplayName(CurrentMode);
        }

        public static bool ShouldRunTxt()
        {
            return CurrentMode == ScriptRuntimeMode.Txt;
        }

        public static bool CanRunTxtScript(string logicKey)
        {
            return ShouldRunTxt();
        }

        public static bool ShouldRunCSharp()
        {
            return CurrentMode == ScriptRuntimeMode.CSharp;
        }

        public static bool ShouldBlockTxtScript(string logicKey)
        {
            return CurrentMode == ScriptRuntimeMode.CSharp;
        }

        private static string NormalizeToken(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            return value
                .Trim()
                .Replace(" ", string.Empty, StringComparison.Ordinal)
                .Replace("-", string.Empty, StringComparison.Ordinal)
                .Replace("_", string.Empty, StringComparison.Ordinal)
                .ToLowerInvariant();
        }
    }
}
