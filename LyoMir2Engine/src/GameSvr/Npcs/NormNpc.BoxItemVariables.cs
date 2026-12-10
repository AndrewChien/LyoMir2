using System;
using SystemModule;

namespace GameSvr
{
    public partial class NormNpc
    {
        private bool TryGetDialogItemScriptVariableValue(TPlayObject PlayObject, string sVariable, out string sValue, out int nValue, out int nDataType)
        {
            sValue = string.Empty;
            nValue = 0;
            nDataType = 0;
            if (TryParseBoxItemScriptVariable(sVariable, out var boxIndex, out var boxFieldName))
            {
                return TryGetScriptItemFieldValue(GetScriptDlgBoxItem(PlayObject, boxIndex), boxFieldName, out sValue, out nValue, out nDataType);
            }

            if (TryParseSelectedDlgItemScriptVariable(sVariable, out var dlgFieldName))
            {
                return TryGetScriptItemFieldValue(GetSelectedDlgItem(PlayObject), dlgFieldName, out sValue, out nValue, out nDataType);
            }

            if (TryParseSelectedDlgItemDatabaseScriptVariable(sVariable, out var dbFieldName))
            {
                return TryGetScriptItemFieldValue(GetSelectedDlgItem(PlayObject), dbFieldName, out sValue, out nValue, out nDataType);
            }

            return false;
        }

        private TUserItem GetScriptDlgBoxItem(TPlayObject PlayObject, int boxIndex)
        {
            if (PlayObject == null || !TPlayObject.IsDlgBoxItemIndex(boxIndex))
            {
                return null;
            }

            var userItem = PlayObject.GetDlgBoxItem(boxIndex);
            if (userItem == null && boxIndex == 0)
            {
                userItem = GetSelectedDlgItem(PlayObject);
            }

            return userItem;
        }

        private static bool TryParseBoxItemScriptVariable(string sVariable, out int boxIndex, out string fieldName)
        {
            boxIndex = -1;
            fieldName = string.Empty;
            var value = (sVariable ?? string.Empty).Trim();
            const string prefix = "$BOXITEM[";
            if (!value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var closeIndex = value.IndexOf(']', prefix.Length);
            if (closeIndex <= prefix.Length)
            {
                return false;
            }

            var indexText = value[prefix.Length..closeIndex].Trim();
            if (!int.TryParse(indexText, out boxIndex) || !TPlayObject.IsDlgBoxItemIndex(boxIndex))
            {
                return false;
            }

            if (closeIndex + 1 >= value.Length || value[closeIndex + 1] != '.')
            {
                return false;
            }

            fieldName = value[(closeIndex + 2)..].Trim();
            return fieldName.Length > 0;
        }

        private static bool TryParseSelectedDlgItemDatabaseScriptVariable(string sVariable, out string fieldName)
        {
            fieldName = string.Empty;
            var value = (sVariable ?? string.Empty).Trim();
            if (value.Length < 2 || value[0] != '$')
            {
                return false;
            }

            var candidate = value[1..].Trim();
            switch (candidate.ToUpperInvariant())
            {
                case "ANICOUNT":
                case "LIGHT":
                case "NEED":
                case "NEEDLEVEL":
                case "OVERLAP":
                case "RESERVED":
                case "SOURCE":
                case "STOCK":
                case "STDMODE":
                case "WEIGHT":
                case "EXPAND1":
                case "EXPAND2":
                case "EXPAND3":
                case "AC2":
                case "COLOR":
                case "NAMECOLOR":
                case "DC2":
                case "MAC2":
                case "MC2":
                case "SC2":
                    fieldName = candidate;
                    return true;
                case "DURAMAX":
                    fieldName = "STDDURAMAX";
                    return true;
                case "LOOKS":
                    fieldName = "STDLOOKS";
                    return true;
                case "NAME":
                    fieldName = "STDNAME";
                    return true;
                case "SHAPE":
                    fieldName = "STDSHAPE";
                    return true;
                default:
                    return false;
            }
        }

        private static bool TryParseSelectedDlgItemScriptVariable(string sVariable, out string fieldName)
        {
            fieldName = string.Empty;
            var value = (sVariable ?? string.Empty).Trim();
            const string prefix = "$DLGITEM.";
            if (!value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            fieldName = value[prefix.Length..].Trim();
            return fieldName.Length > 0;
        }

        private static string GetBoxItemDisplayName(TUserItem userItem)
        {
            var customName = GetBoxItemCustomName(userItem);
            if (!string.IsNullOrEmpty(customName))
            {
                return customName;
            }

            return M2Share.UserEngine?.GetStdItemName(userItem.wIndex) ?? string.Empty;
        }

        private static string GetBoxItemCustomName(TUserItem userItem)
        {
            if (userItem == null || userItem.wIndex <= 0 || userItem.btValue == null || userItem.btValue.Length <= 13 || userItem.btValue[13] != 1)
            {
                return string.Empty;
            }

            return M2Share.ItemUnit?.GetCustomItemName(userItem.MakeIndex, userItem.wIndex) ?? string.Empty;
        }
    }
}
