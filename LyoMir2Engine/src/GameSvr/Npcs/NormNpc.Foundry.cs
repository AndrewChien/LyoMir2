using System.Text;

namespace GameSvr
{
    public partial class NormNpc
    {
        private const string FoundryItemLabelPrefix = "@FoundryItem_";
        private const string FoundryShowItemLabelPrefix = "@ShowItem_";

        private static void SetFoundryContext(TPlayObject PlayObject, string itemName)
        {
            if (PlayObject == null)
            {
                return;
            }

            PlayObject.m_sFoundryItemName = itemName?.Trim() ?? string.Empty;
        }

        private static string GetFoundryItemName(TPlayObject PlayObject)
        {
            return PlayObject?.m_sFoundryItemName ?? string.Empty;
        }

        private static void SetFoundryShowItemText(TPlayObject PlayObject, string value)
        {
            if (PlayObject == null)
            {
                return;
            }

            PlayObject.m_sFoundryShowItemText = value ?? string.Empty;
        }

        private static string GetFoundryShowItemText(TPlayObject PlayObject)
        {
            return PlayObject?.m_sFoundryShowItemText ?? string.Empty;
        }

        private static string ResolveFoundryArgument(TPlayObject PlayObject, string value)
        {
            if (TryGetFoundryTokenName(value, out var tokenName))
            {
                if (string.Equals(tokenName, "SHOWITEM", StringComparison.OrdinalIgnoreCase))
                {
                    return GetFoundryShowItemText(PlayObject);
                }

                return GetFoundryItemName(PlayObject);
            }

            return value ?? string.Empty;
        }

        private static bool TryGetFoundryTokenName(string value, out string tokenName)
        {
            tokenName = string.Empty;
            var token = value?.Trim();
            if (string.IsNullOrEmpty(token))
            {
                return false;
            }

            if (token.Length > 2 && token[0] == '<' && token[token.Length - 1] == '>')
            {
                token = token.Substring(1, token.Length - 2).Trim();
            }

            if (string.Equals(token, "%FoundryItem", StringComparison.OrdinalIgnoreCase)
                || string.Equals(token, "%Item", StringComparison.OrdinalIgnoreCase)
                || string.Equals(token, "$FoundryItem", StringComparison.OrdinalIgnoreCase)
                || string.Equals(token, "$Item", StringComparison.OrdinalIgnoreCase))
            {
                tokenName = "FOUNDRYITEM";
                return true;
            }

            if (string.Equals(token, "$ShowItem", StringComparison.OrdinalIgnoreCase))
            {
                tokenName = "SHOWITEM";
                return true;
            }

            return false;
        }

        private static string BuildFoundryShowItemText(IList<TMakeItem> recipeItems)
        {
            var requirements = BuildFoundryMaterialRequirements(recipeItems);
            if (requirements.Count == 0)
            {
                return string.Empty;
            }

            var builder = new StringBuilder();
            for (var i = 0; i < requirements.Count; i++)
            {
                if (builder.Length > 0)
                {
                    builder.Append('\\');
                }

                builder.Append(requirements[i].Name);
                builder.Append('*');
                builder.Append(requirements[i].Count);
            }

            return builder.ToString();
        }

        private static bool PrepareFoundryLabelContext(TPlayObject PlayObject, string label, out string baseLabel)
        {
            baseLabel = string.Empty;
            if (string.IsNullOrWhiteSpace(label))
            {
                return false;
            }

            string prefix;
            if (label.StartsWith(FoundryItemLabelPrefix, StringComparison.OrdinalIgnoreCase))
            {
                prefix = FoundryItemLabelPrefix;
            }
            else if (label.StartsWith(FoundryShowItemLabelPrefix, StringComparison.OrdinalIgnoreCase))
            {
                prefix = FoundryShowItemLabelPrefix;
            }
            else
            {
                return false;
            }

            var itemName = label.Substring(prefix.Length).Trim();
            if (string.IsNullOrEmpty(itemName))
            {
                return false;
            }

            SetFoundryContext(PlayObject, itemName);
            if (string.Equals(prefix, FoundryShowItemLabelPrefix, StringComparison.OrdinalIgnoreCase))
            {
                var recipeItems = M2Share.GetMakeItemInfo(itemName);
                SetFoundryShowItemText(PlayObject, recipeItems == null || recipeItems.Count <= 0 ? string.Empty : BuildFoundryShowItemText(recipeItems));
            }

            baseLabel = prefix;
            return true;
        }
    }
}
