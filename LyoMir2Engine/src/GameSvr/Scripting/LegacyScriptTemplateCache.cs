namespace GameSvr.Scripting
{
    internal sealed class LegacyScriptTemplate
    {
        private readonly TScript[] _scripts;
        private readonly int[] _gotoLabels;
        private readonly int[] _merchantItemTypes;
        private readonly TGoods[] _merchantRefillGoods;
        private readonly int _merchantPriceRate;
        private readonly bool _merchantBuy;
        private readonly bool _merchantSell;
        private readonly bool _merchantMakeDrug;
        private readonly bool _merchantPrices;
        private readonly bool _merchantStorage;
        private readonly bool _merchantGetback;
        private readonly bool _merchantUpgradeNow;
        private readonly bool _merchantGetBackupNow;
        private readonly bool _merchantRepair;
        private readonly bool _merchantSpecialRepair;
        private readonly bool _merchantSendMessage;
        private readonly bool _merchantUseItemName;
        private readonly bool _merchantOfflineMessage;

        private LegacyScriptTemplate(NormNpc npc, bool merchantScript)
        {
            _scripts = npc.m_ScriptList?.Where(static script => script != null).ToArray() ?? Array.Empty<TScript>();
            _gotoLabels = npc.FGotoLable?.ToArray() ?? Array.Empty<int>();

            if (merchantScript && npc is Merchant merchant)
            {
                _merchantItemTypes = merchant.m_ItemTypeList?.ToArray() ?? Array.Empty<int>();
                _merchantRefillGoods = merchant.m_RefillGoodsList?.ToArray() ?? Array.Empty<TGoods>();
                _merchantPriceRate = merchant.m_nPriceRate;
                _merchantBuy = merchant.m_boBuy;
                _merchantSell = merchant.m_boSell;
                _merchantMakeDrug = merchant.m_boMakeDrug;
                _merchantPrices = merchant.m_boPrices;
                _merchantStorage = merchant.m_boStorage;
                _merchantGetback = merchant.m_boGetback;
                _merchantUpgradeNow = merchant.m_boUpgradenow;
                _merchantGetBackupNow = merchant.m_boGetBackupgnow;
                _merchantRepair = merchant.m_boRepair;
                _merchantSpecialRepair = merchant.m_boS_repair;
                _merchantSendMessage = merchant.m_boSendmsg;
                _merchantUseItemName = merchant.m_boUseItemName;
                _merchantOfflineMessage = merchant.m_boOffLineMsg;
            }
            else
            {
                _merchantItemTypes = Array.Empty<int>();
                _merchantRefillGoods = Array.Empty<TGoods>();
            }
        }

        public static LegacyScriptTemplate Capture(NormNpc npc, bool merchantScript)
        {
            ArgumentNullException.ThrowIfNull(npc);
            return new LegacyScriptTemplate(npc, merchantScript);
        }

        public void Apply(NormNpc npc, bool merchantScript)
        {
            ArgumentNullException.ThrowIfNull(npc);

            npc.m_ScriptList = new List<TScript>(_scripts);
            npc.FGotoLable = _gotoLabels.ToArray();

            if (merchantScript && npc is Merchant merchant)
            {
                merchant.m_ItemTypeList.Clear();
                for (var i = 0; i < _merchantItemTypes.Length; i++)
                {
                    merchant.m_ItemTypeList.Add(_merchantItemTypes[i]);
                }

                merchant.m_RefillGoodsList.Clear();
                for (var i = 0; i < _merchantRefillGoods.Length; i++)
                {
                    var goods = _merchantRefillGoods[i];
                    goods.dwRefillTick = 0;
                    merchant.m_RefillGoodsList.Add(goods);
                }

                merchant.m_nPriceRate = _merchantPriceRate;
                merchant.m_boBuy |= _merchantBuy;
                merchant.m_boSell |= _merchantSell;
                merchant.m_boMakeDrug |= _merchantMakeDrug;
                merchant.m_boPrices |= _merchantPrices;
                merchant.m_boStorage |= _merchantStorage;
                merchant.m_boGetback |= _merchantGetback;
                merchant.m_boUpgradenow |= _merchantUpgradeNow;
                merchant.m_boGetBackupgnow |= _merchantGetBackupNow;
                merchant.m_boRepair |= _merchantRepair;
                merchant.m_boS_repair |= _merchantSpecialRepair;
                merchant.m_boSendmsg |= _merchantSendMessage;
                merchant.m_boUseItemName |= _merchantUseItemName;
                merchant.m_boOffLineMsg |= _merchantOfflineMessage;
            }

            npc.RebuildLegacyScriptLookup();
        }
    }

    internal static class LegacyScriptTemplateCache
    {
        private sealed class Entry
        {
            public Entry(string key, LegacyScriptTemplate template)
            {
                Key = key;
                Template = template;
            }

            public string Key { get; }
            public LegacyScriptTemplate Template { get; set; }
        }

        private static readonly object Sync = new object();
        private static readonly Dictionary<string, LinkedListNode<Entry>> Entries =
            new Dictionary<string, LinkedListNode<Entry>>(StringComparer.OrdinalIgnoreCase);
        private static readonly LinkedList<Entry> Lru = new LinkedList<Entry>();

        public static int Count
        {
            get
            {
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(Sync, 37, "GameSvr/Scripting/LegacyScriptTemplateCache.cs :: Sync"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        TrimToCapacityLocked(CurrentCapacity);
                        return Entries.Count;
                    }
                }
            }
        }

        public static void Publish(NormNpc npc, string scriptPath, string scriptName, bool merchantScript)
        {
            var capacity = CurrentCapacity;
            if (capacity <= 0)
            {
                Clear();
                return;
            }

            var key = BuildKey(scriptPath, scriptName, merchantScript);
            var template = LegacyScriptTemplate.Capture(npc, merchantScript);
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(Sync, 37, "GameSvr/Scripting/LegacyScriptTemplateCache.cs :: Sync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    TrimToCapacityLocked(capacity);
                    if (Entries.TryGetValue(key, out var existing))
                    {
                        existing.Value.Template = template;
                        Lru.Remove(existing);
                        Lru.AddFirst(existing);
                    }
                    else
                    {
                        var node = new LinkedListNode<Entry>(new Entry(key, template));
                        Lru.AddFirst(node);
                        Entries.Add(key, node);
                        TrimToCapacityLocked(capacity);
                    }
                }
            }

            ScriptMainTickIsolationMetrics.RecordTemplatePublished();
        }

        public static bool TryApply(NormNpc npc, string scriptPath, string scriptName, bool merchantScript)
        {
            if (!TryGet(scriptPath, scriptName, merchantScript, out var template))
            {
                ScriptMainTickIsolationMetrics.RecordTemplateMiss();
                return false;
            }

            template.Apply(npc, merchantScript);
            ScriptMainTickIsolationMetrics.RecordTemplateHit();
            return true;
        }

        internal static bool Contains(string scriptPath, string scriptName, bool merchantScript)
        {
            return TryGet(scriptPath, scriptName, merchantScript, out _);
        }

        private static bool TryGet(string scriptPath, string scriptName, bool merchantScript, out LegacyScriptTemplate template)
        {
            var capacity = CurrentCapacity;
            if (capacity <= 0)
            {
                Clear();
                template = null;
                return false;
            }

            var key = BuildKey(scriptPath, scriptName, merchantScript);
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(Sync, 37, "GameSvr/Scripting/LegacyScriptTemplateCache.cs :: Sync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    TrimToCapacityLocked(capacity);
                    if (!Entries.TryGetValue(key, out var node))
                    {
                        template = null;
                        return false;
                    }

                    Lru.Remove(node);
                    Lru.AddFirst(node);
                    template = node.Value.Template;
                    return true;
                }
            }
        }

        private static string BuildKey(string scriptPath, string scriptName, bool merchantScript)
        {
            return (merchantScript ? "merchant|" : "npc|") + LegacyScriptKey.Build(scriptPath, scriptName);
        }

        private static int CurrentCapacity => Math.Max(0, M2Share.g_Config?.TxtScriptsTemplateCacheMaxEntries ?? 4096);

        private static void TrimToCapacityLocked(int capacity)
        {
            while (Entries.Count > capacity)
            {
                var last = Lru.Last;
                if (last == null)
                {
                    Entries.Clear();
                    break;
                }

                Lru.RemoveLast();
                Entries.Remove(last.Value.Key);
                ScriptMainTickIsolationMetrics.RecordTemplateEviction();
            }
        }

        private static void Clear()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(Sync, 37, "GameSvr/Scripting/LegacyScriptTemplateCache.cs :: Sync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (Entries.Count == 0)
                    {
                        return;
                    }

                    Entries.Clear();
                    Lru.Clear();
                }
            }
        }

        internal static void ResetForTests()
        {
            Clear();
        }
    }
}
