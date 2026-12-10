using SystemModule;

namespace GameSvr.Scripting
{
    internal static class GroupPickupAnnouncements
    {
        internal static Action<TPlayObject, string> MessageOverride { get; set; }

        public static void Notify(TPlayObject picker, MapItem mapItem, GoodItem item)
        {
            if (picker == null || mapItem?.UserItem == null || item == null || !item.ShowGroupPickup)
            {
                return;
            }

            if (!IsEligibleGroupPickup(picker, mapItem))
            {
                return;
            }

            TrySend(picker, BuildMessage(picker, mapItem, item));
        }

        private static bool IsEligibleGroupPickup(TPlayObject picker, MapItem mapItem)
        {
            if (picker.m_GroupOwner == null || !picker.IsGroupMember(picker))
            {
                return false;
            }

            if (mapItem.OfBaseObject == null)
            {
                return true;
            }

            return mapItem.OfBaseObject is TBaseObject owner && picker.IsGroupMember(owner);
        }

        private static string BuildMessage(TPlayObject picker, MapItem mapItem, GoodItem item)
        {
            var itemName = !string.IsNullOrWhiteSpace(mapItem.Name)
                ? mapItem.Name
                : item.Name;

            return (picker.m_sCharName ?? string.Empty) + " 拾取: {" + itemName + "}";
        }

        private static void TrySend(TPlayObject picker, string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            try
            {
                var sink = MessageOverride;
                if (sink != null)
                {
                    sink(picker, message);
                    return;
                }

                picker.SendGroupText(message);
            }
            catch
            {
                // 组队提示失败不能影响真实拾取流程。
            }
        }
    }
}
