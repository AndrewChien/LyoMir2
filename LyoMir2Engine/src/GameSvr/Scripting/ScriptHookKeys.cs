using SystemModule;

namespace GameSvr.Scripting
{
    public static class ScriptHookKeys
    {
        public const string OnPlayerLogin = "hooks/player/login";
        public const string OnPlayerLevelUp = "hooks/player/levelup";
        public const string OnPlayerDie = "hooks/player/die";
        public const string OnPlayerRevive = "hooks/player/revive";
        public const string OnPlayerUseItem = "hooks/player/useitem";
        public const string OnPlayerOffline = "hooks/player/offline";
        public const string OnPlayerDaily = "hooks/player/daily";
        public const string OnPlayerTimer = "hooks/player/timer";
        public const string OnPlayerCustomCommand = "hooks/player/customcommand";
        public const string OnPlayerMapEnter = "hooks/player/mapenter";
        public const string OnPlayerMapCoord = "hooks/player/mapcoord";
        public const string OnPlayerRegionEnter = "hooks/player/region/enter";
        public const string OnPlayerRegionLeave = "hooks/player/region/leave";
        public const string OnPlayerMapTeleportBefore = "hooks/player/mapteleport/before";
        public const string OnPlayerMapTeleportAfter = "hooks/player/mapteleport/after";
        public const string OnPlayerDeathPenaltyBefore = "hooks/player/deathpenalty/before";
        public const string OnPlayerDeathPenaltyAfter = "hooks/player/deathpenalty/after";
        public const string OnPlayerKillPlayer = "hooks/player/killplayer";
        public const string OnPlayerKillMonster = "hooks/player/killmonster";
        public const string OnPlayerDamageBefore = "hooks/player/damage/before";
        public const string OnPlayerDamageAfter = "hooks/player/damage/after";
        public const string OnPlayerMagicCastBefore = "hooks/player/magic/before";
        public const string OnPlayerMagicCastAfter = "hooks/player/magic/after";
        public const string OnPlayerItemPickupCheck = "hooks/player/item/pickup/check";
        public const string OnPlayerItemUseCheck = "hooks/player/item/use/check";
        public const string OnPlayerAcceptQuest = "hooks/player/quest/accept";
        public const string OnPlayerFinishQuest = "hooks/player/quest/finish";
        public const string OnPlayerTrigger = "hooks/player/trigger";
        public const string OnClientEvent = "hooks/client/event";
        public const string OnMonsterSpawn = "hooks/monster/spawn";
        public const string OnMonsterDie = "hooks/monster/die";
        public const string OnMonsterDrop = "hooks/monster/drop";
        public const string OnMonsterRespawnBefore = "hooks/monster/respawn/before";
        public const string OnMonsterRespawnAfter = "hooks/monster/respawn/after";
        public const string OnMonsterAiTarget = "hooks/monster/ai/target";
        public const string OnMonsterAiSkill = "hooks/monster/ai/skill";
        public const string OnMonsterAiMove = "hooks/monster/ai/move";
        public const string OnShopPriceBefore = "hooks/economy/shop/price/before";
        public const string OnShopPriceAfter = "hooks/economy/shop/price/after";
        public const string OnMarketFeeBefore = "hooks/economy/market/fee/before";
        public const string OnMarketFeeAfter = "hooks/economy/market/fee/after";
        public const string OnMailCostBefore = "hooks/economy/mail/cost/before";
        public const string OnMailCostAfter = "hooks/economy/mail/cost/after";
        public const string OnEconomyRateBefore = "hooks/economy/rate/before";
        public const string OnEconomyRateAfter = "hooks/economy/rate/after";
        public const string OnActivityProgressBefore = "hooks/activity/progress/before";
        public const string OnActivityProgressAfter = "hooks/activity/progress/after";
        public const string OnActivityResultBefore = "hooks/activity/result/before";
        public const string OnActivityResultAfter = "hooks/activity/result/after";
        public const string OnActivityRewardBefore = "hooks/activity/reward/before";
        public const string OnActivityRewardAfter = "hooks/activity/reward/after";
        public const string OnRobotTick = "hooks/robot/tick";
        public const string OnLegacyQuestCondition = "hooks/legacy/quest/condition";
        public const string OnLegacyQuestAction = "hooks/legacy/quest/action";

        public static string OnPlayerUseItemShape(int itemShape)
        {
            return OnPlayerUseItem + "/" + itemShape;
        }

        public static string OnPlayerUseItemStdModeFunc(int aniCount)
        {
            return OnPlayerUseItem + "/stdmodefunc/" + aniCount;
        }

        public static string OnPlayerTimerIndex(int timerIndex)
        {
            return OnPlayerTimer + "/" + timerIndex;
        }

        public static string OnPlayerCustomCommandName(string command)
        {
            return OnPlayerCustomCommand + "/" + (command ?? string.Empty);
        }

        public static string OnPlayerRegionEnterKey(string mapFileName, string regionKey)
        {
            return OnPlayerRegionEnter + "/" + (mapFileName ?? string.Empty) + "/" + (regionKey ?? string.Empty);
        }

        public static string OnPlayerRegionLeaveKey(string mapFileName, string regionKey)
        {
            return OnPlayerRegionLeave + "/" + (mapFileName ?? string.Empty) + "/" + (regionKey ?? string.Empty);
        }

        public static string OnPlayerMagicCastBeforeId(int magicId)
        {
            return OnPlayerMagicCastBefore + "/" + magicId;
        }

        public static string OnPlayerMagicCastAfterId(int magicId)
        {
            return OnPlayerMagicCastAfter + "/" + magicId;
        }

        public static string OnPlayerItemPickupCheckIndex(int itemIndex)
        {
            return OnPlayerItemPickupCheck + "/" + itemIndex;
        }

        public static string OnPlayerItemUseCheckIndex(int itemIndex)
        {
            return OnPlayerItemUseCheck + "/" + itemIndex;
        }

        public static string OnEconomyRateBeforeType(EconomyRateType type)
        {
            return OnEconomyRateBefore + "/" + FormatEconomyRateType(type);
        }

        public static string OnEconomyRateAfterType(EconomyRateType type)
        {
            return OnEconomyRateAfter + "/" + FormatEconomyRateType(type);
        }

        public static string OnShopPriceBeforeOperation(ShopPriceOperation operation)
        {
            return OnShopPriceBefore + "/" + FormatShopPriceOperation(operation);
        }

        public static string OnShopPriceAfterOperation(ShopPriceOperation operation)
        {
            return OnShopPriceAfter + "/" + FormatShopPriceOperation(operation);
        }

        public static string OnShopPriceBeforeNpc(ShopPriceOperation operation, int npcIndex)
        {
            return OnShopPriceBeforeOperation(operation) + "/" + npcIndex;
        }

        public static string OnShopPriceAfterNpc(ShopPriceOperation operation, int npcIndex)
        {
            return OnShopPriceAfterOperation(operation) + "/" + npcIndex;
        }

        public static string OnMarketFeeBeforeOperation(MarketFeeOperation operation)
        {
            return OnMarketFeeBefore + "/" + FormatMarketFeeOperation(operation);
        }

        public static string OnMarketFeeAfterOperation(MarketFeeOperation operation)
        {
            return OnMarketFeeAfter + "/" + FormatMarketFeeOperation(operation);
        }

        public static string OnMarketFeeBeforeNpc(MarketFeeOperation operation, int npcIndex)
        {
            return OnMarketFeeBeforeOperation(operation) + "/" + npcIndex;
        }

        public static string OnMarketFeeAfterNpc(MarketFeeOperation operation, int npcIndex)
        {
            return OnMarketFeeAfterOperation(operation) + "/" + npcIndex;
        }

        public static string OnMailCostBeforeOperation(MailCostOperation operation)
        {
            return OnMailCostBefore + "/" + FormatMailCostOperation(operation);
        }

        public static string OnMailCostAfterOperation(MailCostOperation operation)
        {
            return OnMailCostAfter + "/" + FormatMailCostOperation(operation);
        }

        public static string OnActivityProgressBeforeKey(ActivitySourceType sourceType, string activityKey)
        {
            return OnActivityProgressBefore + "/" + FormatActivitySourceType(sourceType) + "/" + (activityKey ?? string.Empty);
        }

        public static string OnActivityProgressAfterKey(ActivitySourceType sourceType, string activityKey)
        {
            return OnActivityProgressAfter + "/" + FormatActivitySourceType(sourceType) + "/" + (activityKey ?? string.Empty);
        }

        public static string OnActivityResultBeforeKey(ActivitySourceType sourceType, string activityKey)
        {
            return OnActivityResultBefore + "/" + FormatActivitySourceType(sourceType) + "/" + (activityKey ?? string.Empty);
        }

        public static string OnActivityResultAfterKey(ActivitySourceType sourceType, string activityKey)
        {
            return OnActivityResultAfter + "/" + FormatActivitySourceType(sourceType) + "/" + (activityKey ?? string.Empty);
        }

        public static string OnActivityRewardBeforeKey(ActivitySourceType sourceType, string activityKey)
        {
            return OnActivityRewardBefore + "/" + FormatActivitySourceType(sourceType) + "/" + (activityKey ?? string.Empty);
        }

        public static string OnActivityRewardAfterKey(ActivitySourceType sourceType, string activityKey)
        {
            return OnActivityRewardAfter + "/" + FormatActivitySourceType(sourceType) + "/" + (activityKey ?? string.Empty);
        }

        public static string OnNpcPage(string npcFileName, string pageKey)
        {
            return "NPCs/" + npcFileName + "/" + pageKey;
        }

        public static string OnLegacyQuestConditionCommand(int cmdCode)
        {
            return OnLegacyQuestCondition + "/" + cmdCode;
        }

        public static string OnLegacyQuestActionCommand(int cmdCode)
        {
            return OnLegacyQuestAction + "/" + cmdCode;
        }

        private static string FormatEconomyRateType(EconomyRateType type)
        {
            return type switch
            {
                EconomyRateType.Experience => "experience",
                EconomyRateType.Drop => "drop",
                _ => ((int)type).ToString()
            };
        }

        private static string FormatShopPriceOperation(ShopPriceOperation operation)
        {
            return operation switch
            {
                ShopPriceOperation.Buy => "buy",
                ShopPriceOperation.Sell => "sell",
                _ => ((int)operation).ToString()
            };
        }

        private static string FormatMarketFeeOperation(MarketFeeOperation operation)
        {
            return operation switch
            {
                MarketFeeOperation.Listing => "listing",
                MarketFeeOperation.Commission => "commission",
                MarketFeeOperation.Purchase => "purchase",
                MarketFeeOperation.Gift => "gift",
                _ => ((int)operation).ToString()
            };
        }

        private static string FormatMailCostOperation(MailCostOperation operation)
        {
            return operation switch
            {
                MailCostOperation.Preview => "preview",
                MailCostOperation.Send => "send",
                _ => ((int)operation).ToString()
            };
        }

        private static string FormatActivitySourceType(ActivitySourceType sourceType)
        {
            return sourceType switch
            {
                ActivitySourceType.Conquest => "conquest",
                ActivitySourceType.Dragon => "dragon",
                _ => ((int)sourceType).ToString()
            };
        }
    }

    public delegate ScriptHookResult OnPlayerLoginHook(ScriptContext context, TPlayObject player);
    public delegate ScriptHookResult OnPlayerLevelUpHook(ScriptContext context, TPlayObject player, int previousLevel, int currentLevel);
    public delegate ScriptHookResult OnPlayerDieHook(ScriptContext context, TPlayObject player, TBaseObject lastHitter);
    public delegate ScriptHookResult OnPlayerReviveHook(ScriptContext context, TPlayObject player);
    public delegate ScriptHookResult OnPlayerUseItemHook(ScriptContext context, TPlayObject player, TUserItem userItem, GoodItem stdItem);
    public delegate ScriptHookResult OnPlayerOfflineHook(ScriptContext context, TPlayObject player);
    public delegate ScriptHookResult OnPlayerDailyHook(ScriptContext context, TPlayObject player);
    public delegate ScriptHookResult OnPlayerTimerHook(ScriptContext context, TPlayObject player, int timerIndex);
    public delegate ScriptHookResult OnPlayerCustomCommandHook(ScriptContext context, TPlayObject player, string commandName, string[] args);
    public delegate ScriptHookResult OnPlayerMapEnterHook(ScriptContext context, TPlayObject player, string mapFileName);
    public delegate ScriptHookResult OnPlayerMapCoordHook(ScriptContext context, TPlayObject player, string mapFileName, int x, int y);
    public delegate ScriptHookResult OnPlayerRegionEnterHook(ScriptContext context, TPlayObject player, PlayerRegionEvent e);
    public delegate ScriptHookResult OnPlayerRegionLeaveHook(ScriptContext context, TPlayObject player, PlayerRegionEvent e);
    public delegate ScriptHookResult OnPlayerMapTeleportBeforeHook(ScriptContext context, TPlayObject player, PlayerMapTeleportRequest request);
    public delegate ScriptHookResult OnPlayerMapTeleportAfterHook(ScriptContext context, TPlayObject player, PlayerMapTeleportResult result);
    public delegate ScriptHookResult OnPlayerDeathPenaltyBeforeHook(ScriptContext context, TPlayObject player, PlayerDeathPenaltyRequest request);
    public delegate ScriptHookResult OnPlayerDeathPenaltyAfterHook(ScriptContext context, TPlayObject player, PlayerDeathPenaltyResult result);
    public delegate ScriptHookResult OnPlayerKillPlayerHook(ScriptContext context, TPlayObject killer, TPlayObject victim);
    public delegate ScriptHookResult OnPlayerKillMonsterHook(ScriptContext context, TPlayObject killer, TBaseObject monster);
    public delegate ScriptHookResult OnPlayerDamageBeforeHook(ScriptContext context, TPlayObject player, PlayerDamageRequest request);
    public delegate ScriptHookResult OnPlayerDamageAfterHook(ScriptContext context, TPlayObject player, PlayerDamageResult result);
    public delegate ScriptHookResult OnPlayerMagicCastBeforeHook(ScriptContext context, TPlayObject player, PlayerMagicCastRequest request);
    public delegate ScriptHookResult OnPlayerMagicCastAfterHook(ScriptContext context, TPlayObject player, PlayerMagicCastResult result);
    public delegate ScriptHookResult OnPlayerItemPickupCheckHook(ScriptContext context, TPlayObject player, PlayerItemPickupCheckRequest request);
    public delegate ScriptHookResult OnPlayerItemUseCheckHook(ScriptContext context, TPlayObject player, PlayerItemUseCheckRequest request);
    public delegate ScriptHookResult OnPlayerAcceptQuestHook(ScriptContext context, TPlayObject player, int questIndex);
    public delegate ScriptHookResult OnPlayerFinishQuestHook(ScriptContext context, TPlayObject player, int questIndex);
    public delegate ScriptHookResult OnPlayerTriggerHook(ScriptContext context, TPlayObject player, string triggerKey);
    public delegate ScriptHookResult OnClientEventHook(ScriptContext context, TPlayObject player, object payload);
    public delegate ScriptHookResult OnMonsterSpawnHook(ScriptContext context, TBaseObject monster, MonGenInfo monGen);
    public delegate ScriptHookResult OnMonsterDieHook(ScriptContext context, TBaseObject monster, TBaseObject lastHitter);
    public delegate ScriptHookResult OnMonsterDropHook(ScriptContext context, TBaseObject monster, TBaseObject dropOwner);
    public delegate ScriptHookResult OnMonsterRespawnBeforeHook(ScriptContext context, MonsterRespawnRequest request);
    public delegate ScriptHookResult OnMonsterRespawnAfterHook(ScriptContext context, MonsterRespawnResult result);
    public delegate ScriptHookResult OnMonsterAiTargetHook(ScriptContext context, TBaseObject monster, MonsterAiTargetSelectRequest request);
    public delegate ScriptHookResult OnMonsterAiSkillHook(ScriptContext context, TBaseObject monster, MonsterAiSkillSelectRequest request);
    public delegate ScriptHookResult OnMonsterAiMoveHook(ScriptContext context, TBaseObject monster, MonsterAiMoveRequest request);
    public delegate ScriptHookResult OnShopPriceBeforeHook(ScriptContext context, ShopPriceRequest request);
    public delegate ScriptHookResult OnShopPriceAfterHook(ScriptContext context, ShopPriceResult result);
    public delegate ScriptHookResult OnMarketFeeBeforeHook(ScriptContext context, MarketFeeRequest request);
    public delegate ScriptHookResult OnMarketFeeAfterHook(ScriptContext context, MarketFeeResult result);
    public delegate ScriptHookResult OnMailCostBeforeHook(ScriptContext context, MailCostRequest request);
    public delegate ScriptHookResult OnMailCostAfterHook(ScriptContext context, MailCostResult result);
    public delegate ScriptHookResult OnEconomyRateBeforeHook(ScriptContext context, EconomyRateRequest request);
    public delegate ScriptHookResult OnEconomyRateAfterHook(ScriptContext context, EconomyRateResult result);
    public delegate ScriptHookResult OnActivityProgressBeforeHook(ScriptContext context, ActivityProgressRequest request);
    public delegate ScriptHookResult OnActivityProgressAfterHook(ScriptContext context, ActivityProgressResult result);
    public delegate ScriptHookResult OnActivityResultBeforeHook(ScriptContext context, ActivityResultRequest request);
    public delegate ScriptHookResult OnActivityResultAfterHook(ScriptContext context, ActivityResult result);
    public delegate ScriptHookResult OnActivityRewardBeforeHook(ScriptContext context, ActivityRewardRequest request);
    public delegate ScriptHookResult OnActivityRewardAfterHook(ScriptContext context, ActivityRewardResult result);
    public delegate ScriptHookResult OnRobotTickHook(ScriptContext context, TPlayObject robot, string label, DateTime now);
    public delegate ScriptHookResult OnLegacyQuestConditionHook(ScriptContext context, NormNpc npc, TPlayObject player, TQuestConditionInfo condition, ref bool result);
    public delegate ScriptHookResult OnLegacyQuestActionHook(ScriptContext context, NormNpc npc, TPlayObject player, TQuestActionInfo action, ref bool result);
    public delegate bool OnNpcPageHook(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog);
    public delegate bool OnNpcInputHook(ScriptContext context, TPlayObject player, NpcPageCall call, string input, NpcDialog dialog);
}
