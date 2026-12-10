using SystemModule;
using SystemModule.Common;

namespace GameSvr
{
    public class ItemUnit
    {
        private IList<TItemName> _mItemNameList = null;

        public ItemUnit()
        {
            _mItemNameList = new List<TItemName>();
        }

        ~ItemUnit()
        {
            for (var i = 0; i < _mItemNameList.Count; i++)
            {
                _mItemNameList[i] = null;
            }
            _mItemNameList = null;
        }

        public string GetCustomItemName(int nMakeIndex, int nItemIndex)
        {
            var result = string.Empty;
            TItemName itemName;
            for (var i = _mItemNameList.Count - 1; i >= 0; i--)
            {
                itemName = _mItemNameList[i];
                if (itemName.nMakeIndex != nMakeIndex || itemName.nItemIndex != nItemIndex) continue;
                result = itemName.sItemName;
                break;
            }
            return result;
        }

        public bool AddCustomItemName(int nMakeIndex, int nItemIndex, string sItemName)
        {
            var result = false;
            TItemName itemName;
            for (var i = _mItemNameList.Count - 1; i >= 0; i--)
            {
                itemName = _mItemNameList[i];
                if (itemName.nMakeIndex == nMakeIndex && itemName.nItemIndex == nItemIndex)
                {
                    return result;
                }
            }
            itemName = new TItemName();
            itemName.nMakeIndex = nMakeIndex;
            itemName.nItemIndex = nItemIndex;
            itemName.sItemName = sItemName;
            _mItemNameList.Add(itemName);
            result = true;
            return result;
        }

        public void DelCustomItemName(int nMakeIndex, int nItemIndex)
        {
            for (var i = 0; i < _mItemNameList.Count; i++)
            {
                var itemName = _mItemNameList[i];
                if (itemName.nMakeIndex == nMakeIndex && itemName.nItemIndex == nItemIndex)
                {
                    itemName = null;
                    _mItemNameList.RemoveAt(i);
                    return;
                }
            }
        }

        /// <summary>
        /// 加载自定义物品名称
        /// </summary>
        public void LoadCustomItemName()
        {
            string sLineText;
            var sMakeIndex = string.Empty;
            var sItemIndex = string.Empty;
            var sItemName = string.Empty;
            var sFileName = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sEnvirDir, "ItemNameList.txt");
            var loadList = new StringList();
            if (File.Exists(sFileName))
            {
                _mItemNameList.Clear();
                loadList.LoadFromFile(sFileName);
                for (var i = 0; i < loadList.Count; i++)
                {
                    sLineText = loadList[i].Trim();
                    sLineText = HUtil32.GetValidStr3(sLineText, ref sMakeIndex, new string[] { " ", "\t" });
                    sLineText = HUtil32.GetValidStr3(sLineText, ref sItemIndex, new string[] { " ", "\t" });
                    sLineText = HUtil32.GetValidStr3(sLineText, ref sItemName, new string[] { " ", "\t" });
                    var nMakeIndex = HUtil32.Str_ToInt(sMakeIndex, -1);
                    var nItemIndex = HUtil32.Str_ToInt(sItemIndex, -1);
                    if (nMakeIndex < 0 || nItemIndex < 0) continue;
                    var itemName = new TItemName();
                    itemName.nMakeIndex = nMakeIndex;
                    itemName.nItemIndex = nItemIndex;
                    itemName.sItemName = sItemName;
                    _mItemNameList.Add(itemName);
                }
            }
            else
            {
                loadList.SaveToFile(sFileName);
            }
            loadList = null;
        }

        /// <summary>
        /// 保存自定义物品名称
        /// </summary>
        public void SaveCustomItemName()
        {
            var sFileName = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sEnvirDir, "ItemNameList.txt");
            var saveList = new StringList();
            for (var i = _mItemNameList.Count - 1; i >= 0; i--)
            {
                var itemName = _mItemNameList[i];
                saveList.Add(itemName.nMakeIndex + "\t" + itemName.nItemIndex + "\t" + itemName.sItemName);
            }
            saveList.SaveToFile(sFileName);
            saveList = null;
        }

        /// <summary>
        /// 获取物品名称颜色
        /// </summary>
        /// <param name="UserItem"></param>
        /// <returns></returns>
        public int GetItemAddValuePointColor(TUserItem UserItem)
        {
            if (UserItem == null)
            {
                return 0;
            }

            if (M2Share.UserEngine.GetStdItem(UserItem.wIndex) == null)
            {
                return 0;
            }

            return 255;
        }

    }

    public class ItmUnit
    {
        /// <summary>
        /// 获取自定义装备名称
        /// </summary>
        /// <param name="userItem"></param>
        /// <returns></returns>
        public static string GetItemName(TUserItem userItem)
        {
            var result = string.Empty;
            if (userItem == null)
            {
                return result;
            }
            if (userItem.btValue[13] == 1)
            {
                result = M2Share.ItemUnit.GetCustomItemName(userItem.MakeIndex, userItem.wIndex);
            }
            else if (userItem.btValue[13] == 2)
            {
                // Dynamic skill book name: embed MagicID in btValue[0..1] so we can restore the name without relying
                // on external ItemNameList.txt. This is useful when the std item DB doesn't contain separate entries
                // for each skill book (e.g., GM "@制造 烈火剑法 1").
                var std = M2Share.UserEngine.GetStdItem(userItem.wIndex);
                if (std != null && std.StdMode == 4)
                {
                    ushort magicId = (ushort)(userItem.btValue[0] | (userItem.btValue[1] << 8));
                    if (magicId != 0)
                    {
                        var magic = M2Share.UserEngine.FindMagic(magicId);
                        if (magic != null && !string.IsNullOrEmpty(magic.sMagicName))
                        {
                            result = magic.sMagicName;
                        }
                    }
                }
            }
            if (string.IsNullOrEmpty(result))
            {
                result = M2Share.UserEngine.GetStdItemName(userItem.wIndex);
            }
            return result;
        }
    }
}
