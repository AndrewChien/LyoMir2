namespace GameSvr.Scripting
{
    public sealed class ScriptRegistry
    {
        internal readonly struct ScriptModuleCatalogEntry
        {
            public Type ModuleType { get; }
            public bool AutoRegister { get; }

            public ScriptModuleCatalogEntry(Type moduleType, bool autoRegister)
            {
                ModuleType = moduleType ?? throw new ArgumentNullException(nameof(moduleType));
                AutoRegister = autoRegister;
            }
        }

        private readonly Dictionary<string, Delegate> _handlers = new Dictionary<string, Delegate>(StringComparer.Ordinal);
        private readonly HashSet<string> _activeMapCoords = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _customCommands = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private IReadOnlyDictionary<string, ScriptModuleCatalogEntry> _moduleCatalog =
            new Dictionary<string, ScriptModuleCatalogEntry>(StringComparer.Ordinal);
        private readonly HashSet<string> _importedModuleKeys = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _importingModuleKeys = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _runtimeNameListStateKeys = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _runtimeValueTableStateKeys = new HashSet<string>(StringComparer.Ordinal);

        public ScriptRegistry()
        {
            Drops = new DropRegistry();
            Quests = new QuestRegistry();
            Recipes = new RecipeRegistry();
            Values = new ValueRegistry();
            NameLists = new NameListRegistry();
            Routes = new RouteRegistry();
            MapQuests = new MapQuestRegistry();
            TextFiles = new TextFileRegistry();
            Events = new ScriptEventRegistry();
            RootConfigs = new RootConfigRegistry();
            NpcShops = new NpcShopRegistry();
            Regions = new PlayerRegionRegistry();
            Npcs = new NpcRegistry(this);
        }

        public NpcRegistry Npcs { get; }
        public DropRegistry Drops { get; }
        public QuestRegistry Quests { get; }
        public RecipeRegistry Recipes { get; }
        public ValueRegistry Values { get; }
        public NameListRegistry NameLists { get; }
        public RouteRegistry Routes { get; }
        public MapQuestRegistry MapQuests { get; }
        public TextFileRegistry TextFiles { get; }
        public ScriptEventRegistry Events { get; }
        public RootConfigRegistry RootConfigs { get; }
        public NpcShopRegistry NpcShops { get; }
        public PlayerRegionRegistry Regions { get; }
        public IReadOnlyDictionary<string, Delegate> Handlers => _handlers;
        public int Count => _handlers.Count;
        public int HookCount => CountKeysWithPrefix("hooks/");
        public int NpcPageCount => CountKeysWithPrefix("npcs/");
        public int OtherHandlerCount => Math.Max(0, Count - HookCount - NpcPageCount);
        public int ActiveMapCoordCount => _activeMapCoords.Count;
        public int CustomCommandCount => _customCommands.Count;
        public int RuntimeNameListStateCount => _runtimeNameListStateKeys.Count;
        public int RuntimeValueTableStateCount => _runtimeValueTableStateKeys.Count;
        public int DefinitionCount =>
            Drops.Count
            + Quests.Count
            + Recipes.Count
            + Values.Count
            + NameLists.Count
            + Routes.Count
            + MapQuests.Count
            + TextFiles.Count
            + Events.Count
            + RootConfigs.Count
            + NpcShops.Count
            + Regions.Count;

        public string FormatRegistrationSummary()
        {
            return "handlers=" + Count
                + ", hooks=" + HookCount
                + ", npcPages=" + NpcPageCount
                + ", otherHandlers=" + OtherHandlerCount
                + ", defs=" + DefinitionCount
                + ", drops=" + Drops.Count
                + ", quests=" + Quests.Count
                + ", recipes=" + Recipes.Count
                + ", routes=" + Routes.Count
                + ", mapQuests=" + MapQuests.Count
                + ", nameLists=" + NameLists.Count
                + ", values=" + Values.Count
                + ", rootConfigs=" + RootConfigs.Count
                + ", textFiles=" + TextFiles.Count
                + ", events=" + Events.Count
                + ", npcShops=" + NpcShops.Count
                + ", regions=" + Regions.Count
                + ", customCommands=" + CustomCommandCount
                + ", mapCoords=" + ActiveMapCoordCount;
        }

        public void Register(string key, Delegate handler)
        {
            if (!LogicKey.TryNormalize(key, out var normalizedKey))
            {
                throw new ArgumentException("脚本注册 key 无效。", nameof(key));
            }

            _handlers[normalizedKey] = handler ?? throw new ArgumentNullException(nameof(handler));
        }

        public void RegisterDropTable(DropTableDefinition definition) => Drops.Register(definition);
        public void RegisterQuest(QuestDefinition definition) => Quests.Register(definition);
        public void RegisterRecipe(RecipeDefinition definition) => Recipes.Register(definition);
        public void RegisterValueTable(ValueTableDefinition definition) => Values.Register(definition);
        public void RegisterNameList(NameListDefinition definition) => NameLists.Register(definition);
        public void RegisterRoute(RouteDefinition definition) => Routes.Register(definition);
        public void RegisterMapQuest(MapQuestDefinition definition) => MapQuests.Register(definition);
        public void RegisterTextFile(TextFileDefinition definition) => TextFiles.Register(definition);
        public void RegisterEvent(ScriptEventDefinition definition) => Events.Register(definition);
        public void RegisterNpcShop(NpcShopDefinition definition) => NpcShops.Register(definition);
        public void RegisterPlayerRegion(PlayerRegionDefinition definition) => Regions.Register(definition);
        public void RegisterPlayerRegionRect(string mapFileName, string regionKey, int left, int top, int right, int bottom) =>
            Regions.RegisterRect(mapFileName, regionKey, left, top, right, bottom);
        public void RegisterPlayerRegionPolygon(string mapFileName, string regionKey, IReadOnlyList<PlayerRegionPoint> points) =>
            Regions.RegisterPolygon(mapFileName, regionKey, points);
        public void RegisterDisabledChars(DisabledCharsDefinition definition) => RootConfigs.RegisterDisabledChars(definition);
        public void RegisterLineMessages(LineMessageDefinition definition) => RootConfigs.RegisterLineMessages(definition);
        public void RegisterNotice(NoticeDefinition definition) => RootConfigs.RegisterNotice(definition);
        public void RegisterSetBuffs(SetBuffsDefinition definition) => RootConfigs.RegisterSetBuffs(definition);
        public void RegisterOnPlayerLogin(OnPlayerLoginHook handler) => Register(ScriptHookKeys.OnPlayerLogin, handler);
        public void RegisterOnPlayerLevelUp(OnPlayerLevelUpHook handler) => Register(ScriptHookKeys.OnPlayerLevelUp, handler);
        public void RegisterOnPlayerDie(OnPlayerDieHook handler) => Register(ScriptHookKeys.OnPlayerDie, handler);
        public void RegisterOnPlayerRevive(OnPlayerReviveHook handler) => Register(ScriptHookKeys.OnPlayerRevive, handler);
        public void RegisterOnPlayerUseItem(OnPlayerUseItemHook handler) => Register(ScriptHookKeys.OnPlayerUseItem, handler);
        public void RegisterOnPlayerOffline(OnPlayerOfflineHook handler) => Register(ScriptHookKeys.OnPlayerOffline, handler);
        public void RegisterOnPlayerDaily(OnPlayerDailyHook handler) => Register(ScriptHookKeys.OnPlayerDaily, handler);
        public void RegisterOnPlayerTimer(OnPlayerTimerHook handler) => Register(ScriptHookKeys.OnPlayerTimer, handler);
        public void RegisterOnPlayerCustomCommand(OnPlayerCustomCommandHook handler) => Register(ScriptHookKeys.OnPlayerCustomCommand, handler);
        public void RegisterOnPlayerMapEnter(OnPlayerMapEnterHook handler) => Register(ScriptHookKeys.OnPlayerMapEnter, handler);
        public void RegisterOnPlayerMapCoord(OnPlayerMapCoordHook handler) => Register(ScriptHookKeys.OnPlayerMapCoord, handler);
        public void RegisterOnPlayerRegionEnter(OnPlayerRegionEnterHook handler) => Register(ScriptHookKeys.OnPlayerRegionEnter, handler);
        public void RegisterOnPlayerRegionLeave(OnPlayerRegionLeaveHook handler) => Register(ScriptHookKeys.OnPlayerRegionLeave, handler);
        public void RegisterOnPlayerMapTeleportBefore(OnPlayerMapTeleportBeforeHook handler) => Register(ScriptHookKeys.OnPlayerMapTeleportBefore, handler);
        public void RegisterOnPlayerMapTeleportAfter(OnPlayerMapTeleportAfterHook handler) => Register(ScriptHookKeys.OnPlayerMapTeleportAfter, handler);
        public void RegisterOnPlayerDeathPenaltyBefore(OnPlayerDeathPenaltyBeforeHook handler) => Register(ScriptHookKeys.OnPlayerDeathPenaltyBefore, handler);
        public void RegisterOnPlayerDeathPenaltyAfter(OnPlayerDeathPenaltyAfterHook handler) => Register(ScriptHookKeys.OnPlayerDeathPenaltyAfter, handler);
        public void RegisterOnPlayerKillPlayer(OnPlayerKillPlayerHook handler) => Register(ScriptHookKeys.OnPlayerKillPlayer, handler);
        public void RegisterOnPlayerKillMonster(OnPlayerKillMonsterHook handler) => Register(ScriptHookKeys.OnPlayerKillMonster, handler);
        public void RegisterOnPlayerDamageBefore(OnPlayerDamageBeforeHook handler) => Register(ScriptHookKeys.OnPlayerDamageBefore, handler);
        public void RegisterOnPlayerDamageAfter(OnPlayerDamageAfterHook handler) => Register(ScriptHookKeys.OnPlayerDamageAfter, handler);
        public void RegisterOnPlayerMagicCastBefore(OnPlayerMagicCastBeforeHook handler) => Register(ScriptHookKeys.OnPlayerMagicCastBefore, handler);
        public void RegisterOnPlayerMagicCastAfter(OnPlayerMagicCastAfterHook handler) => Register(ScriptHookKeys.OnPlayerMagicCastAfter, handler);
        public void RegisterOnPlayerItemPickupCheck(OnPlayerItemPickupCheckHook handler) => Register(ScriptHookKeys.OnPlayerItemPickupCheck, handler);
        public void RegisterOnPlayerItemUseCheck(OnPlayerItemUseCheckHook handler) => Register(ScriptHookKeys.OnPlayerItemUseCheck, handler);
        public void RegisterOnPlayerAcceptQuest(OnPlayerAcceptQuestHook handler) => Register(ScriptHookKeys.OnPlayerAcceptQuest, handler);
        public void RegisterOnPlayerFinishQuest(OnPlayerFinishQuestHook handler) => Register(ScriptHookKeys.OnPlayerFinishQuest, handler);
        public void RegisterOnPlayerTrigger(OnPlayerTriggerHook handler) => Register(ScriptHookKeys.OnPlayerTrigger, handler);
        public void RegisterOnClientEvent(OnClientEventHook handler) => Register(ScriptHookKeys.OnClientEvent, handler);
        public void RegisterOnMonsterSpawn(OnMonsterSpawnHook handler) => Register(ScriptHookKeys.OnMonsterSpawn, handler);
        public void RegisterOnMonsterDie(OnMonsterDieHook handler) => Register(ScriptHookKeys.OnMonsterDie, handler);
        public void RegisterOnMonsterDrop(OnMonsterDropHook handler) => Register(ScriptHookKeys.OnMonsterDrop, handler);
        public void RegisterOnMonsterRespawnBefore(OnMonsterRespawnBeforeHook handler) => Register(ScriptHookKeys.OnMonsterRespawnBefore, handler);
        public void RegisterOnMonsterRespawnAfter(OnMonsterRespawnAfterHook handler) => Register(ScriptHookKeys.OnMonsterRespawnAfter, handler);
        public void RegisterOnMonsterAiTarget(OnMonsterAiTargetHook handler) => Register(ScriptHookKeys.OnMonsterAiTarget, handler);
        public void RegisterOnMonsterAiSkill(OnMonsterAiSkillHook handler) => Register(ScriptHookKeys.OnMonsterAiSkill, handler);
        public void RegisterOnMonsterAiMove(OnMonsterAiMoveHook handler) => Register(ScriptHookKeys.OnMonsterAiMove, handler);
        public void RegisterOnShopPriceBefore(OnShopPriceBeforeHook handler) => Register(ScriptHookKeys.OnShopPriceBefore, handler);
        public void RegisterOnShopPriceAfter(OnShopPriceAfterHook handler) => Register(ScriptHookKeys.OnShopPriceAfter, handler);
        public void RegisterOnMarketFeeBefore(OnMarketFeeBeforeHook handler) => Register(ScriptHookKeys.OnMarketFeeBefore, handler);
        public void RegisterOnMarketFeeAfter(OnMarketFeeAfterHook handler) => Register(ScriptHookKeys.OnMarketFeeAfter, handler);
        public void RegisterOnMailCostBefore(OnMailCostBeforeHook handler) => Register(ScriptHookKeys.OnMailCostBefore, handler);
        public void RegisterOnMailCostAfter(OnMailCostAfterHook handler) => Register(ScriptHookKeys.OnMailCostAfter, handler);
        public void RegisterOnEconomyRateBefore(OnEconomyRateBeforeHook handler) => Register(ScriptHookKeys.OnEconomyRateBefore, handler);
        public void RegisterOnEconomyRateAfter(OnEconomyRateAfterHook handler) => Register(ScriptHookKeys.OnEconomyRateAfter, handler);
        public void RegisterOnActivityProgressBefore(OnActivityProgressBeforeHook handler) => Register(ScriptHookKeys.OnActivityProgressBefore, handler);
        public void RegisterOnActivityProgressAfter(OnActivityProgressAfterHook handler) => Register(ScriptHookKeys.OnActivityProgressAfter, handler);
        public void RegisterOnActivityResultBefore(OnActivityResultBeforeHook handler) => Register(ScriptHookKeys.OnActivityResultBefore, handler);
        public void RegisterOnActivityResultAfter(OnActivityResultAfterHook handler) => Register(ScriptHookKeys.OnActivityResultAfter, handler);
        public void RegisterOnActivityRewardBefore(OnActivityRewardBeforeHook handler) => Register(ScriptHookKeys.OnActivityRewardBefore, handler);
        public void RegisterOnActivityRewardAfter(OnActivityRewardAfterHook handler) => Register(ScriptHookKeys.OnActivityRewardAfter, handler);
        public void RegisterOnRobotTick(OnRobotTickHook handler) => Register(ScriptHookKeys.OnRobotTick, handler);
        public void RegisterOnLegacyQuestCondition(OnLegacyQuestConditionHook handler) => Register(ScriptHookKeys.OnLegacyQuestCondition, handler);
        public void RegisterOnLegacyQuestAction(OnLegacyQuestActionHook handler) => Register(ScriptHookKeys.OnLegacyQuestAction, handler);

        internal void MarkRuntimeNameListState(string key)
        {
            if (LogicKey.TryNormalize(key, out var normalizedKey) && NameLists.TryGet(normalizedKey, out _))
            {
                _runtimeNameListStateKeys.Add(normalizedKey);
            }
        }

        internal void MarkRuntimeValueTableState(string key)
        {
            if (LogicKey.TryNormalize(key, out var normalizedKey) && Values.TryGet(normalizedKey, out _))
            {
                _runtimeValueTableStateKeys.Add(normalizedKey);
            }
        }

        internal void MergeRuntimeStateFrom(ScriptRegistry previousRegistry)
        {
            if (previousRegistry == null)
            {
                return;
            }

            foreach (var key in previousRegistry._runtimeNameListStateKeys)
            {
                if (!previousRegistry.NameLists.TryGet(key, out var previousList))
                {
                    continue;
                }

                if (NameLists.TryGet(key, out var currentList))
                {
                    MergeNameList(previousList, currentList);
                }
                else
                {
                    NameLists.Register(CloneNameList(previousList));
                }

                _runtimeNameListStateKeys.Add(key);
            }

            foreach (var key in previousRegistry._runtimeValueTableStateKeys)
            {
                if (!previousRegistry.Values.TryGet(key, out var previousTable))
                {
                    continue;
                }

                if (Values.TryGet(key, out var currentTable))
                {
                    MergeValueTable(previousTable, currentTable);
                }
                else
                {
                    Values.Register(CloneValueTable(previousTable));
                }

                _runtimeValueTableStateKeys.Add(key);
            }
        }

        internal IReadOnlyList<NameListDefinition> GetRuntimeNameListState()
        {
            var result = new List<NameListDefinition>();
            foreach (var key in _runtimeNameListStateKeys)
            {
                if (NameLists.TryGet(key, out var definition))
                {
                    result.Add(definition);
                }
            }

            return result;
        }

        internal IReadOnlyList<ValueTableDefinition> GetRuntimeValueTableState()
        {
            var result = new List<ValueTableDefinition>();
            foreach (var key in _runtimeValueTableStateKeys)
            {
                if (Values.TryGet(key, out var definition))
                {
                    result.Add(definition);
                }
            }

            return result;
        }

        internal void RestoreRuntimeNameListState(NameListDefinition definition)
        {
            if (definition == null)
            {
                return;
            }

            if (NameLists.TryGet(definition.Key, out var currentList))
            {
                MergeNameList(definition, currentList);
            }
            else
            {
                NameLists.Register(CloneNameList(definition));
            }

            _runtimeNameListStateKeys.Add(definition.Key);
        }

        internal void RestoreRuntimeValueTableState(ValueTableDefinition definition)
        {
            if (definition == null)
            {
                return;
            }

            if (Values.TryGet(definition.Key, out var currentTable))
            {
                MergeValueTable(definition, currentTable);
            }
            else
            {
                Values.Register(CloneValueTable(definition));
            }

            _runtimeValueTableStateKeys.Add(definition.Key);
        }

        public void RegisterCustomCommand(string commandName)
        {
            if (string.IsNullOrWhiteSpace(commandName))
            {
                throw new ArgumentException("commandName 不能为空。", nameof(commandName));
            }

            _customCommands.Add(commandName.Trim());
        }

        internal bool ContainsCustomCommand(string commandName)
        {
            if (string.IsNullOrWhiteSpace(commandName))
            {
                return false;
            }

            return _customCommands.Contains(commandName.Trim());
        }

        public void RegisterActiveMapCoord(string mapFileName, int x, int y)
        {
            if (string.IsNullOrWhiteSpace(mapFileName))
            {
                throw new ArgumentException("mapFileName 不能为空。", nameof(mapFileName));
            }

            if (x < 0 || y < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(x), "地图坐标不能小于 0。");
            }

            _activeMapCoords.Add(BuildActiveMapCoordKey(mapFileName, x, y));
        }

        internal bool ContainsActiveMapCoord(string mapFileName, int x, int y)
        {
            if (string.IsNullOrWhiteSpace(mapFileName) || x < 0 || y < 0)
            {
                return false;
            }

            return _activeMapCoords.Contains(BuildActiveMapCoordKey(mapFileName, x, y));
        }

        public void RegisterOnPlayerUseItem(int itemShape, OnPlayerUseItemHook handler)
        {
            if (itemShape < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(itemShape), "itemShape 不能小于 0。");
            }

            Register(ScriptHookKeys.OnPlayerUseItemShape(itemShape), handler);
        }

        public void RegisterOnPlayerStdModeFunc(int aniCount, OnPlayerUseItemHook handler)
        {
            if (aniCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(aniCount), "aniCount 不能小于 0。");
            }

            Register(ScriptHookKeys.OnPlayerUseItemStdModeFunc(aniCount), handler);
        }

        public void RegisterOnPlayerTimer(int timerIndex, OnPlayerTimerHook handler)
        {
            if (timerIndex < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(timerIndex), "timerIndex 不能小于 0。");
            }

            Register(ScriptHookKeys.OnPlayerTimerIndex(timerIndex), handler);
        }

        public void RegisterOnPlayerCustomCommand(string commandName, OnPlayerCustomCommandHook handler)
        {
            if (string.IsNullOrWhiteSpace(commandName))
            {
                throw new ArgumentException("commandName 不能为空。", nameof(commandName));
            }

            Register(ScriptHookKeys.OnPlayerCustomCommandName(commandName), handler);
        }

        public void RegisterOnPlayerRegionEnter(string mapFileName, string regionKey, OnPlayerRegionEnterHook handler)
        {
            if (string.IsNullOrWhiteSpace(mapFileName))
            {
                throw new ArgumentException("mapFileName 不能为空。", nameof(mapFileName));
            }

            if (string.IsNullOrWhiteSpace(regionKey))
            {
                throw new ArgumentException("regionKey 不能为空。", nameof(regionKey));
            }

            Register(ScriptHookKeys.OnPlayerRegionEnterKey(mapFileName, regionKey), handler);
        }

        public void RegisterOnPlayerRegionLeave(string mapFileName, string regionKey, OnPlayerRegionLeaveHook handler)
        {
            if (string.IsNullOrWhiteSpace(mapFileName))
            {
                throw new ArgumentException("mapFileName 不能为空。", nameof(mapFileName));
            }

            if (string.IsNullOrWhiteSpace(regionKey))
            {
                throw new ArgumentException("regionKey 不能为空。", nameof(regionKey));
            }

            Register(ScriptHookKeys.OnPlayerRegionLeaveKey(mapFileName, regionKey), handler);
        }

        public void RegisterOnPlayerMagicCastBefore(int magicId, OnPlayerMagicCastBeforeHook handler)
        {
            if (magicId < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(magicId), "magicId 不能小于 0。");
            }

            Register(ScriptHookKeys.OnPlayerMagicCastBeforeId(magicId), handler);
        }

        public void RegisterOnPlayerMagicCastAfter(int magicId, OnPlayerMagicCastAfterHook handler)
        {
            if (magicId < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(magicId), "magicId 不能小于 0。");
            }

            Register(ScriptHookKeys.OnPlayerMagicCastAfterId(magicId), handler);
        }

        public void RegisterOnPlayerItemPickupCheck(int itemIndex, OnPlayerItemPickupCheckHook handler)
        {
            if (itemIndex < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(itemIndex), "itemIndex 不能小于 0。");
            }

            Register(ScriptHookKeys.OnPlayerItemPickupCheckIndex(itemIndex), handler);
        }

        public void RegisterOnPlayerItemUseCheck(int itemIndex, OnPlayerItemUseCheckHook handler)
        {
            if (itemIndex < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(itemIndex), "itemIndex 不能小于 0。");
            }

            Register(ScriptHookKeys.OnPlayerItemUseCheckIndex(itemIndex), handler);
        }

        public void RegisterOnEconomyRateBefore(EconomyRateType type, OnEconomyRateBeforeHook handler)
        {
            Register(ScriptHookKeys.OnEconomyRateBeforeType(type), handler);
        }

        public void RegisterOnEconomyRateAfter(EconomyRateType type, OnEconomyRateAfterHook handler)
        {
            Register(ScriptHookKeys.OnEconomyRateAfterType(type), handler);
        }

        public void RegisterOnShopPriceBefore(ShopPriceOperation operation, OnShopPriceBeforeHook handler)
        {
            Register(ScriptHookKeys.OnShopPriceBeforeOperation(operation), handler);
        }

        public void RegisterOnShopPriceBefore(ShopPriceOperation operation, int npcIndex, OnShopPriceBeforeHook handler)
        {
            if (npcIndex <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(npcIndex), "npcIndex 必须大于 0。");
            }

            Register(ScriptHookKeys.OnShopPriceBeforeNpc(operation, npcIndex), handler);
        }

        public void RegisterOnShopPriceAfter(ShopPriceOperation operation, OnShopPriceAfterHook handler)
        {
            Register(ScriptHookKeys.OnShopPriceAfterOperation(operation), handler);
        }

        public void RegisterOnShopPriceAfter(ShopPriceOperation operation, int npcIndex, OnShopPriceAfterHook handler)
        {
            if (npcIndex <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(npcIndex), "npcIndex 必须大于 0。");
            }

            Register(ScriptHookKeys.OnShopPriceAfterNpc(operation, npcIndex), handler);
        }

        public void RegisterOnMarketFeeBefore(MarketFeeOperation operation, OnMarketFeeBeforeHook handler)
        {
            Register(ScriptHookKeys.OnMarketFeeBeforeOperation(operation), handler);
        }

        public void RegisterOnMarketFeeBefore(MarketFeeOperation operation, int npcIndex, OnMarketFeeBeforeHook handler)
        {
            if (npcIndex <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(npcIndex), "npcIndex 必须大于 0。");
            }

            Register(ScriptHookKeys.OnMarketFeeBeforeNpc(operation, npcIndex), handler);
        }

        public void RegisterOnMarketFeeAfter(MarketFeeOperation operation, OnMarketFeeAfterHook handler)
        {
            Register(ScriptHookKeys.OnMarketFeeAfterOperation(operation), handler);
        }

        public void RegisterOnMarketFeeAfter(MarketFeeOperation operation, int npcIndex, OnMarketFeeAfterHook handler)
        {
            if (npcIndex <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(npcIndex), "npcIndex 必须大于 0。");
            }

            Register(ScriptHookKeys.OnMarketFeeAfterNpc(operation, npcIndex), handler);
        }

        public void RegisterOnMailCostBefore(MailCostOperation operation, OnMailCostBeforeHook handler)
        {
            Register(ScriptHookKeys.OnMailCostBeforeOperation(operation), handler);
        }

        public void RegisterOnMailCostAfter(MailCostOperation operation, OnMailCostAfterHook handler)
        {
            Register(ScriptHookKeys.OnMailCostAfterOperation(operation), handler);
        }

        public void RegisterOnActivityProgressBefore(ActivitySourceType sourceType, string activityKey, OnActivityProgressBeforeHook handler)
        {
            EnsureActivityKey(activityKey);
            Register(ScriptHookKeys.OnActivityProgressBeforeKey(sourceType, activityKey), handler);
        }

        public void RegisterOnActivityProgressAfter(ActivitySourceType sourceType, string activityKey, OnActivityProgressAfterHook handler)
        {
            EnsureActivityKey(activityKey);
            Register(ScriptHookKeys.OnActivityProgressAfterKey(sourceType, activityKey), handler);
        }

        public void RegisterOnActivityResultBefore(ActivitySourceType sourceType, string activityKey, OnActivityResultBeforeHook handler)
        {
            EnsureActivityKey(activityKey);
            Register(ScriptHookKeys.OnActivityResultBeforeKey(sourceType, activityKey), handler);
        }

        public void RegisterOnActivityResultAfter(ActivitySourceType sourceType, string activityKey, OnActivityResultAfterHook handler)
        {
            EnsureActivityKey(activityKey);
            Register(ScriptHookKeys.OnActivityResultAfterKey(sourceType, activityKey), handler);
        }

        public void RegisterOnActivityRewardBefore(ActivitySourceType sourceType, string activityKey, OnActivityRewardBeforeHook handler)
        {
            EnsureActivityKey(activityKey);
            Register(ScriptHookKeys.OnActivityRewardBeforeKey(sourceType, activityKey), handler);
        }

        public void RegisterOnActivityRewardAfter(ActivitySourceType sourceType, string activityKey, OnActivityRewardAfterHook handler)
        {
            EnsureActivityKey(activityKey);
            Register(ScriptHookKeys.OnActivityRewardAfterKey(sourceType, activityKey), handler);
        }

        public void RegisterOnLegacyQuestCondition(int cmdCode, OnLegacyQuestConditionHook handler)
        {
            if (cmdCode <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(cmdCode), "cmdCode 必须大于 0。");
            }

            Register(ScriptHookKeys.OnLegacyQuestConditionCommand(cmdCode), handler);
        }

        public void RegisterOnLegacyQuestAction(int cmdCode, OnLegacyQuestActionHook handler)
        {
            if (cmdCode <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(cmdCode), "cmdCode 必须大于 0。");
            }

            Register(ScriptHookKeys.OnLegacyQuestActionCommand(cmdCode), handler);
        }

        public bool TryGetHandler<TDelegate>(string key, out TDelegate handler) where TDelegate : Delegate
        {
            handler = null;
            if (!LogicKey.TryNormalize(key, out var normalizedKey))
            {
                return false;
            }

            if (!_handlers.TryGetValue(normalizedKey, out var value))
            {
                return false;
            }

            handler = value as TDelegate;
            return handler != null;
        }

        public bool Contains(string key)
        {
            if (!LogicKey.TryNormalize(key, out var normalizedKey))
            {
                return false;
            }

            return _handlers.ContainsKey(normalizedKey);
        }

        internal void SetModuleCatalog(IReadOnlyDictionary<string, ScriptModuleCatalogEntry> catalog)
        {
            _moduleCatalog = catalog ?? new Dictionary<string, ScriptModuleCatalogEntry>(StringComparer.Ordinal);
            _importedModuleKeys.Clear();
            _importingModuleKeys.Clear();
        }

        public void Import(string moduleKey)
        {
            if (!LogicKey.TryNormalize(moduleKey, out var normalizedKey))
            {
                throw new ArgumentException("moduleKey 无效。", nameof(moduleKey));
            }

            var catalog = _moduleCatalog;
            if (catalog == null || catalog.Count == 0)
            {
                throw new InvalidOperationException("模块目录未初始化；Import 仅可在脚本加载/注册阶段使用。");
            }

            if (!catalog.TryGetValue(normalizedKey, out var entry))
            {
                throw new InvalidOperationException($"找不到脚本模块：{normalizedKey}");
            }

            if (entry.AutoRegister)
            {
                throw new InvalidOperationException($"脚本模块 {normalizedKey} 为 AutoRegister=true，不能 Import。");
            }

            ImportInternal(normalizedKey, entry.ModuleType);
        }

        public void Import<TModule>() where TModule : IScriptModule, new()
        {
            Import(new TModule());
        }

        public void Import(IScriptModule module)
        {
            if (module == null)
            {
                throw new ArgumentNullException(nameof(module));
            }

            module.Register(this);
        }

        private void ImportInternal(string normalizedKey, Type moduleType)
        {
            if (_importedModuleKeys.Contains(normalizedKey))
            {
                return;
            }

            if (!_importingModuleKeys.Add(normalizedKey))
            {
                throw new InvalidOperationException($"检测到脚本模块循环 Import：{normalizedKey}");
            }

            try
            {
                var instance = (IScriptModule)Activator.CreateInstance(moduleType);
                instance.Register(this);
                _importedModuleKeys.Add(normalizedKey);
            }
            finally
            {
                _importingModuleKeys.Remove(normalizedKey);
            }
        }

        private static NameListDefinition CloneNameList(NameListDefinition source)
        {
            var clone = new NameListDefinition(source.Key);
            MergeNameList(source, clone);
            return clone;
        }

        private static void MergeNameList(NameListDefinition source, NameListDefinition target)
        {
            foreach (var value in source.Values)
            {
                target.Add(value);
            }
        }

        private static ValueTableDefinition CloneValueTable(ValueTableDefinition source)
        {
            var clone = new ValueTableDefinition(source.Key, source.SourceFileName);
            MergeValueTable(source, clone);
            return clone;
        }

        private static void MergeValueTable(ValueTableDefinition source, ValueTableDefinition target)
        {
            foreach (var section in source.GetSections())
            {
                foreach (var value in section.Value)
                {
                    target.Set(section.Key, value.Key, value.Value);
                }
            }
        }

        private static void EnsureActivityKey(string activityKey)
        {
            if (string.IsNullOrWhiteSpace(activityKey))
            {
                throw new ArgumentException("activityKey 不能为空。", nameof(activityKey));
            }
        }

        private static string BuildActiveMapCoordKey(string mapFileName, int x, int y)
        {
            return (mapFileName ?? string.Empty).Trim() + "|" + x + "|" + y;
        }

        private int CountKeysWithPrefix(string prefix)
        {
            var count = 0;
            foreach (var key in _handlers.Keys)
            {
                if (key.StartsWith(prefix, StringComparison.Ordinal))
                {
                    count++;
                }
            }

            return count;
        }
    }
}
