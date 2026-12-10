using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using GameSvr.Configs;
using GameSvr.Scripting;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class UserShopFunctionTriggerCompatibilityTests
{
    private static readonly object GlobalStateLock = new();
    private const string CreateMyShopLabel = "@\u521B\u5EFA\u4E2A\u4EBA\u5546\u5E97";
    private const string PublicUserShopBuyerName = "*";

    private static readonly MethodInfo QuestActionParser =
        typeof(ScriptSystem).GetMethod(
            "LoadScriptFile_QuestAction",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("TXT action parser was not found.");

    private static readonly MethodInfo QuestConditionParser =
        typeof(ScriptSystem).GetMethod(
            "LoadScriptFile_QuestCondition",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("TXT condition parser was not found.");

    private static readonly MethodInfo CheckMyShopCondition =
        typeof(NormNpc).GetMethod(
            "ConditionOfCheckMyShop",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("CHECKMYSHOP condition handler was not found.");

    private static readonly MethodInfo CheckShopNameCondition =
        typeof(NormNpc).GetMethod(
            "ConditionOfCheckShopName",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("CHECKSHOPNAME condition handler was not found.");

    private static readonly MethodInfo CreateMyShopAction =
        typeof(NormNpc).GetMethod(
            "ActionOfCreateMyShop",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("CREATEMYSHOP action handler was not found.");

    private static readonly MethodInfo ForbidMyShopAction =
        typeof(NormNpc).GetMethod(
            "ActionOfForbidMyShop",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("FORBIDMYSHOP action handler was not found.");

    private static readonly MethodInfo OpenUserMarketAction =
        typeof(NormNpc).GetMethod(
            "ActionOfOpenUserMarket",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("OPENUSERMARKET action handler was not found.");

    private static readonly MethodInfo ShopStallAction =
        typeof(NormNpc).GetMethod(
            "ActionOfShopStall",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("SHOPSTALL action handler was not found.");

    private static readonly MethodInfo HeroM2AddUserItemAction =
        typeof(NormNpc).GetMethod(
            "ActionOfHeroM2AddUserItem",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("HEROM2ADDUSERITEM action handler was not found.");

    private static readonly MethodInfo HeroM2DelUserItemAction =
        typeof(NormNpc).GetMethod(
            "ActionOfHeroM2DelUserItem",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("HEROM2DELUSERITEM action handler was not found.");

    private static readonly MethodInfo HeroM2StartShopStallAction =
        typeof(NormNpc).GetMethod(
            "ActionOfHeroM2StartShopStall",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("HEROM2STARTSHOPSTALL action handler was not found.");

    private static readonly MethodInfo HeroM2StopShopStallAction =
        typeof(NormNpc).GetMethod(
            "ActionOfHeroM2StopShopStall",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("HEROM2STOPSHOPSTALL action handler was not found.");

    private static readonly FieldInfo ScriptLabelListField =
        typeof(TPlayObject).GetField("m_CanJmpScriptLableList", BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("TPlayObject script label list field was not found.");

    [Fact]
    public void UserShopCommandsParseAndExposeMetadata()
    {
        var checkMyShop = ParseCondition("CHECKMYSHOP");
        Assert.Equal(M2Share.nSC_CHECKMYSHOP, checkMyShop.nCmdCode);
        Assert.Equal(M2Share.sSC_CHECKMYSHOP, checkMyShop.CommandName);
        AssertMetadata(M2Share.sSC_CHECKMYSHOP, TxtEngineCommandKind.Condition, "M2Share.nSC_CHECKMYSHOP", 0, 0);

        var checkShopName = ParseCondition("CHECKSHOPNAME <$STR(S1)>");
        Assert.Equal(M2Share.nSC_CHECKSHOPNAME, checkShopName.nCmdCode);
        Assert.Equal(M2Share.sSC_CHECKSHOPNAME, checkShopName.CommandName);
        AssertMetadata(M2Share.sSC_CHECKSHOPNAME, TxtEngineCommandKind.Condition, "M2Share.nSC_CHECKSHOPNAME", 1, 1);

        Assert.False(TryParseAction("SHOPNAMEFILTER", out _));
        Assert.False(TryParseCondition("SHOPNAMEFILTER", out _));

        var createMyShop = ParseAction("CREATEMYSHOP <$STR(S1)>");
        Assert.Equal(M2Share.nSC_CREATEMYSHOP, createMyShop.nCmdCode);
        Assert.Equal(M2Share.sSC_CREATEMYSHOP, createMyShop.CommandName);
        AssertMetadata(M2Share.sSC_CREATEMYSHOP, TxtEngineCommandKind.Execution, "M2Share.nSC_CREATEMYSHOP", 1, 1);

        var forbidMyShop = ParseAction("ForbidMyShop");
        Assert.Equal(M2Share.nSC_FORBIDMYSHOP, forbidMyShop.nCmdCode);
        Assert.Equal(M2Share.sSC_FORBIDMYSHOP, forbidMyShop.CommandName);
        AssertMetadata(M2Share.sSC_FORBIDMYSHOP, TxtEngineCommandKind.Execution, "M2Share.nSC_FORBIDMYSHOP", 0, 0);

        var shopStall = ParseAction("SHOPSTALL");
        Assert.Equal(M2Share.nSC_SHOPSTALL, shopStall.nCmdCode);
        Assert.Equal(M2Share.sSC_SHOPSTALL, shopStall.CommandName);
        AssertMetadata(M2Share.sSC_SHOPSTALL, TxtEngineCommandKind.Execution, "M2Share.nSC_SHOPSTALL", 0, 0);

        var heroM2AddUserItem = ParseAction("HeroM2AddUserItem ShopStallBlade 88 1");
        Assert.Equal(M2Share.nSC_HEROM2ADDUSERITEM, heroM2AddUserItem.nCmdCode);
        Assert.Equal(M2Share.sSC_HEROM2ADDUSERITEM, heroM2AddUserItem.CommandName);
        AssertMetadata(M2Share.sSC_HEROM2ADDUSERITEM, TxtEngineCommandKind.Execution, "M2Share.nSC_HEROM2ADDUSERITEM", 3, 3);

        var heroM2DelUserItem = ParseAction("HeroM2DelUserItem ShopStallBlade");
        Assert.Equal(M2Share.nSC_HEROM2DELUSERITEM, heroM2DelUserItem.nCmdCode);
        Assert.Equal(M2Share.sSC_HEROM2DELUSERITEM, heroM2DelUserItem.CommandName);
        AssertMetadata(M2Share.sSC_HEROM2DELUSERITEM, TxtEngineCommandKind.Execution, "M2Share.nSC_HEROM2DELUSERITEM", 1, 1);

        var heroM2StartShopStall = ParseAction("HeroM2StartShopStall Script Robot Shop");
        Assert.Equal(M2Share.nSC_HEROM2STARTSHOPSTALL, heroM2StartShopStall.nCmdCode);
        Assert.Equal(M2Share.sSC_HEROM2STARTSHOPSTALL, heroM2StartShopStall.CommandName);
        AssertMetadata(M2Share.sSC_HEROM2STARTSHOPSTALL, TxtEngineCommandKind.Execution, "M2Share.nSC_HEROM2STARTSHOPSTALL", 0, -1);

        var heroM2StopShopStall = ParseAction("HeroM2StopShopStall");
        Assert.Equal(M2Share.nSC_HEROM2STOPSHOPSTALL, heroM2StopShopStall.nCmdCode);
        Assert.Equal(M2Share.sSC_HEROM2STOPSHOPSTALL, heroM2StopShopStall.CommandName);
        AssertMetadata(M2Share.sSC_HEROM2STOPSHOPSTALL, TxtEngineCommandKind.Execution, "M2Share.nSC_HEROM2STOPSHOPSTALL", 0, 0);
    }

    [Fact]
    public void CheckShopNameDetectsOnlineShopNameAndCreateFailsOnDuplicate()
    {
        lock (GlobalStateLock)
        {
            var previousUserEngine = M2Share.UserEngine;
            var previousFunctionNpc = M2Share.g_FunctionNPC;
            var previousConfig = M2Share.g_Config;
            var previousScriptManager = M2Share.CSharpScriptManager;

            try
            {
                M2Share.g_Config = new GameSvrConfig { ScriptMode = ScriptModePolicy.TxtConfigValue };
                M2Share.CSharpScriptManager = null;
                var userEngine = new UserEngine();
                M2Share.UserEngine = userEngine;
                var existingOwner = CreateScriptPlayer("ExistingShopOwner");
                existingOwner.bo_YBDEAL = true;
                existingOwner.m_sMyShopName = "AccessoryShop";
                AddOnlinePlayer(userEngine, existingOwner);

                var npc = CreateActionNpc();
                var player = CreateScriptPlayer("DuplicateShopPlayer");
                player.m_sString[1] = "AccessoryShop";
                M2Share.g_FunctionNPC = CreateFunctionNpc(
                    ("@CreateMyShopFail", new[] { ParseAction("MOV N8 1"), ParseAction("MOV S18 <$UserShopName>") }));

                Assert.True(InvokeCondition(CheckShopNameCondition, npc, player, ParseCondition("CHECKSHOPNAME AccessoryShop")));
                Assert.False(InvokeCondition(CheckShopNameCondition, npc, player, ParseCondition("CHECKSHOPNAME OtherShop")));

                InvokeAction(CreateMyShopAction, npc, player, ParseAction("CREATEMYSHOP <$STR(S1)>"));

                Assert.False(player.bo_YBDEAL);
                Assert.Equal(string.Empty, player.m_sMyShopName);
                Assert.Equal("1", M2Share.g_FunctionNPC.GetLineVariableText(player, "<$STR(N8)>"));
                Assert.Equal("AccessoryShop", player.m_sString[18]);
            }
            finally
            {
                M2Share.CSharpScriptManager = previousScriptManager;
                M2Share.g_Config = previousConfig;
                M2Share.g_FunctionNPC = previousFunctionNpc;
                M2Share.UserEngine = previousUserEngine;
            }
        }
    }

    [Fact]
    public void CreateMyShopTriggersCreateOkFailLabelsAndCheckMyShop()
    {
        lock (GlobalStateLock)
        {
            var previousFunctionNpc = M2Share.g_FunctionNPC;
            var previousConfig = M2Share.g_Config;
            var previousScriptManager = M2Share.CSharpScriptManager;

            try
            {
                M2Share.g_Config = new GameSvrConfig { ScriptMode = ScriptModePolicy.TxtConfigValue };
                M2Share.CSharpScriptManager = null;
                var npc = CreateActionNpc();
                var player = CreateScriptPlayer("CreateShopPlayer");
                player.m_sString[1] = "AccessoryShop";
                M2Share.g_FunctionNPC = CreateFunctionNpc(
                    (CreateMyShopLabel, new[] { ParseAction("MOV N1 1"), ParseAction("MOV S10 <$UserShopName>") }),
                    ("@CreateMyShopOK", new[] { ParseAction("MOV N2 1"), ParseAction("MOV S11 <$UserShopName>") }),
                    ("@CreateMyShopFail", new[] { ParseAction("MOV N3 1"), ParseAction("MOV S12 <$UserShopName>") }));

                InvokeAction(CreateMyShopAction, npc, player, ParseAction("CREATEMYSHOP <$STR(S1)>"));

                Assert.True(player.bo_YBDEAL);
                Assert.Equal("AccessoryShop", player.m_sMyShopName);
                Assert.True(InvokeCondition(CheckMyShopCondition, npc, player, ParseCondition("CHECKMYSHOP")));
                Assert.Equal("1", M2Share.g_FunctionNPC.GetLineVariableText(player, "<$STR(N1)>"));
                Assert.Equal("1", M2Share.g_FunctionNPC.GetLineVariableText(player, "<$STR(N2)>"));
                Assert.Equal("0", M2Share.g_FunctionNPC.GetLineVariableText(player, "<$STR(N3)>"));
                Assert.Equal("AccessoryShop", player.m_sString[10]);
                Assert.Equal("AccessoryShop", player.m_sString[11]);

                InvokeAction(CreateMyShopAction, npc, player, ParseAction("CREATEMYSHOP <$STR(S1)>"));

                Assert.Equal("1", M2Share.g_FunctionNPC.GetLineVariableText(player, "<$STR(N3)>"));
                Assert.Equal("AccessoryShop", player.m_sString[12]);
            }
            finally
            {
                M2Share.CSharpScriptManager = previousScriptManager;
                M2Share.g_Config = previousConfig;
                M2Share.g_FunctionNPC = previousFunctionNpc;
            }
        }
    }

    [Fact]
    public void CreateMyShopRunsCurrentShopNameFilterLabelForDeniedName()
    {
        lock (GlobalStateLock)
        {
            var previousFunctionNpc = M2Share.g_FunctionNPC;
            var previousShopNameFilters = M2Share.g_ShopNameFilterList;
            var previousConfig = M2Share.g_Config;
            var previousScriptManager = M2Share.CSharpScriptManager;

            try
            {
                M2Share.g_Config = new GameSvrConfig { ScriptMode = ScriptModePolicy.TxtConfigValue };
                M2Share.CSharpScriptManager = null;
                M2Share.g_ShopNameFilterList = new List<string> { "Denied" };
                M2Share.g_FunctionNPC = CreateFunctionNpc(
                    ("@CreateMyShopFail", new[] { ParseAction("MOV N9 1") }));
                var npc = CreateFunctionNpc(
                    (M2Share.sSHOPNAMEFILTER, new[] { ParseAction("MOV N10 1"), ParseAction("MOV S19 <$UserShopName>") }));
                var player = CreateScriptPlayer("FilteredShopPlayer");
                player.m_sString[1] = "DeniedShop";

                InvokeAction(CreateMyShopAction, npc, player, ParseAction("CREATEMYSHOP <$STR(S1)>"));

                Assert.False(player.bo_YBDEAL);
                Assert.Equal(string.Empty, player.m_sMyShopName);
                Assert.Equal("0", M2Share.g_FunctionNPC.GetLineVariableText(player, "<$STR(N9)>"));
                Assert.Equal("1", npc.GetLineVariableText(player, "<$STR(N10)>"));
                Assert.Equal("DeniedShop", player.m_sString[19]);
                Assert.DoesNotContain(M2Share.sSC_CREATEMYSHOP, GetScriptErrorContextText(npc, player));
            }
            finally
            {
                M2Share.CSharpScriptManager = previousScriptManager;
                M2Share.g_Config = previousConfig;
                M2Share.g_ShopNameFilterList = previousShopNameFilters;
                M2Share.g_FunctionNPC = previousFunctionNpc;
            }
        }
    }

    [Fact]
    public void StartMyShopAndShopStallTriggersCanUseForbidMyShop()
    {
        lock (GlobalStateLock)
        {
            var previousFunctionNpc = M2Share.g_FunctionNPC;
            var previousSellOffItems = M2Share.sSellOffItemList;
            var previousConfig = M2Share.g_Config;
            var previousScriptManager = M2Share.CSharpScriptManager;

            try
            {
                M2Share.g_Config = new GameSvrConfig { ScriptMode = ScriptModePolicy.TxtConfigValue };
                M2Share.CSharpScriptManager = null;
                var npc = CreateActionNpc();
                var player = CreateScriptPlayer("ForbidShopPlayer");
                player.bo_YBDEAL = true;
                player.m_sMyShopName = "PotionShop";
                M2Share.g_FunctionNPC = CreateFunctionNpc(
                    ("@StartMyShop", new[] { ParseAction("MOV N4 1"), ParseAction("MOV S13 <$UserShopName>"), ParseAction("FORBIDMYSHOP") }),
                    ("@ShopStall", new[] { ParseAction("MOV N5 1"), ParseAction("MOV S14 <$UserShopName>"), ParseAction("FORBIDMYSHOP") }));

                InvokeAction(OpenUserMarketAction, npc, player, ParseAction("OPENUSERMARKET 1"));
                InvokeAction(ShopStallAction, npc, player, ParseAction("SHOPSTALL"));

                Assert.Equal("1", M2Share.g_FunctionNPC.GetLineVariableText(player, "<$STR(N4)>"));
                Assert.Equal("1", M2Share.g_FunctionNPC.GetLineVariableText(player, "<$STR(N5)>"));
                Assert.Equal("PotionShop", player.m_sString[13]);
                Assert.Equal("PotionShop", player.m_sString[14]);
                Assert.False(player.m_boMyShopScriptContext);
                Assert.False(player.m_boScriptForbidMyShop);
                Assert.DoesNotContain(player.m_MsgList, message => message.wIdent == Grobal2.RM_SENDDEALOFFFORM);
            }
            finally
            {
                M2Share.CSharpScriptManager = previousScriptManager;
                M2Share.g_Config = previousConfig;
                M2Share.g_FunctionNPC = previousFunctionNpc;
            }
        }
    }

    [Fact]
    public void QueryMyShopFailRunsWhenShopStallHasNoCreatedShop()
    {
        lock (GlobalStateLock)
        {
            var previousFunctionNpc = M2Share.g_FunctionNPC;
            var previousSellOffItems = M2Share.sSellOffItemList;
            var previousConfig = M2Share.g_Config;
            var previousScriptManager = M2Share.CSharpScriptManager;

            try
            {
                M2Share.g_Config = new GameSvrConfig { ScriptMode = ScriptModePolicy.TxtConfigValue };
                M2Share.CSharpScriptManager = null;
                M2Share.sSellOffItemList = new List<TDealOffInfo>();
                var npc = CreateActionNpc();
                var player = CreateScriptPlayer("QueryMyShopFailPlayer");
                M2Share.g_FunctionNPC = CreateFunctionNpc(
                    ("@QueryMyShopFail", new[] { ParseAction("MOV N6 1"), ParseAction("MOV S15 <$UserShopName>") }));

                InvokeAction(ShopStallAction, npc, player, ParseAction("SHOPSTALL"));

                Assert.False(player.bo_YBDEAL);
                Assert.Equal("1", M2Share.g_FunctionNPC.GetLineVariableText(player, "<$STR(N6)>"));
                Assert.Equal("QueryMyShopFailPlayer", player.m_sString[15]);
            }
            finally
            {
                M2Share.CSharpScriptManager = previousScriptManager;
                M2Share.g_Config = previousConfig;
                M2Share.g_FunctionNPC = previousFunctionNpc;
                M2Share.sSellOffItemList = previousSellOffItems;
            }
        }
    }

    [Fact]
    public void ClientSellOffStartRunsShopStallAndCanBeForbidden()
    {
        lock (GlobalStateLock)
        {
            var previousUserEngine = M2Share.UserEngine;
            var previousItemUnit = M2Share.ItemUnit;
            var previousFunctionNpc = M2Share.g_FunctionNPC;
            var previousSellOffItems = M2Share.sSellOffItemList;
            var previousConfig = M2Share.g_Config;
            var previousScriptManager = M2Share.CSharpScriptManager;

            try
            {
                M2Share.g_Config = new GameSvrConfig
                {
                    ScriptMode = ScriptModePolicy.TxtConfigValue,
                    sGameGoldName = "GameGold"
                };
                M2Share.CSharpScriptManager = null;
                var userEngine = new UserEngine();
                userEngine.StdItemList.Add(new GoodItem { Name = "Dummy" });
                userEngine.StdItemList.Add(new GoodItem { Name = "ShopStallBlade", StdMode = 5, DuraMax = 1000 });
                M2Share.UserEngine = userEngine;
                M2Share.ItemUnit = new ItemUnit();
                M2Share.sSellOffItemList = new List<TDealOffInfo>();
                var seller = CreateScriptPlayer("SellOffShopStallSeller");
                seller.m_nGameGold = 1000;
                var item = new TUserItem { wIndex = 1, MakeIndex = 89001, Dura = 1000, DuraMax = 1000 };
                seller.AddSellOffStagingItemForValidation(item);
                M2Share.g_FunctionNPC = CreateFunctionNpc(
                    ("@ShopStall", new[] { ParseAction("MOV N7 1"), ParseAction("MOV S16 <$UserShopName>"), ParseAction("FORBIDMYSHOP") }));

                seller.ClientSellOffEndForValidation("Buyer", 88, 0, 0);

                Assert.Empty(M2Share.sSellOffItemList);
                Assert.Contains(seller.m_ItemList, bagItem => bagItem.MakeIndex == 89001);
                Assert.Equal("1", M2Share.g_FunctionNPC.GetLineVariableText(seller, "<$STR(N7)>"));
                Assert.Equal("SellOffShopStallSeller", seller.m_sString[16]);
                Assert.False(seller.m_boMyShopScriptContext);
                Assert.False(seller.m_boScriptForbidMyShop);
            }
            finally
            {
                M2Share.CSharpScriptManager = previousScriptManager;
                M2Share.g_Config = previousConfig;
                M2Share.UserEngine = previousUserEngine;
                M2Share.ItemUnit = previousItemUnit;
                M2Share.g_FunctionNPC = previousFunctionNpc;
                M2Share.sSellOffItemList = previousSellOffItems;
            }
        }
    }

    [Fact]
    public void ForbidMyShopOutsideShopTriggerReportsScriptError()
    {
        var npc = CreateActionNpc();
        var player = CreateScriptPlayer("ForbidShopErrorPlayer");

        InvokeAction(ForbidMyShopAction, npc, player, ParseAction("FORBIDMYSHOP"));

        Assert.Contains(M2Share.sSC_FORBIDMYSHOP, GetScriptErrorContextText(npc, player));
        Assert.False(player.m_boScriptForbidMyShop);
    }

    [Fact]
    public void HeroM2ShopStallListsTargetRobotItemsAndPublicBuyerCanPurchaseWithMoneyTypes()
    {
        using var durabilityBypass = MarketAssetTransactionCoordinator.BeginValidationBypass();
        lock (GlobalStateLock)
        {
            var previousUserEngine = M2Share.UserEngine;
            var previousItemUnit = M2Share.ItemUnit;
            var previousFunctionNpc = M2Share.g_FunctionNPC;
            var previousSellOffItems = M2Share.sSellOffItemList;
            var previousConfig = M2Share.g_Config;
            var previousScriptManager = M2Share.CSharpScriptManager;
            var previousCommonDb = M2Share.CommonDB;

            try
            {
                M2Share.g_Config = new GameSvrConfig
                {
                    ScriptMode = ScriptModePolicy.TxtConfigValue,
                    sGameGoldName = "GameGold",
                    sGamePointName = "GamePoint",
                    nHumanMaxGold = int.MaxValue,
                    nItemNumber = 91000
                };
                M2Share.CSharpScriptManager = null;
                M2Share.CommonDB = null;
                var userEngine = CreateHeroM2ShopUserEngine();
                M2Share.UserEngine = userEngine;
                M2Share.ItemUnit = new ItemUnit();
                M2Share.sSellOffItemList = new List<TDealOffInfo>();
                var npc = CreateActionNpc();
                var manager = CreateScriptPlayer("HeroM2ShopManager");
                var seller = CreateScriptPlayer("HeroM2RobotSeller");
                var buyer = CreateScriptPlayer("HeroM2Buyer");
                seller.m_nGamePoint = 0;
                seller.m_nGold = 0;
                buyer.m_nGamePoint = 1000;
                buyer.m_nGold = 1000;
                manager.m_TargetCret = seller;
                AddOnlinePlayer(userEngine, seller);

                InvokeAction(HeroM2AddUserItemAction, npc, manager, ParseAction("HeroM2AddUserItem ShopStallBlade 120 1"));
                InvokeAction(HeroM2AddUserItemAction, npc, manager, ParseAction("HeroM2AddUserItem ShopStallRing 340 2"));
                InvokeAction(HeroM2StartShopStallAction, npc, manager, ParseAction("HeroM2StartShopStall Script Robot Shop"));

                Assert.True(seller.bo_YBDEAL);
                Assert.Equal("Script Robot Shop", seller.m_sMyShopName);
                Assert.Equal(0, seller.SellOffStagingItemCountForValidation());
                Assert.Equal(2, M2Share.sSellOffItemList.Count);
                var bladeDeal = Assert.Single(M2Share.sSellOffItemList, deal => deal.UseItems[0].wIndex == 1);
                var ringDeal = Assert.Single(M2Share.sSellOffItemList, deal => deal.UseItems[0].wIndex == 2);
                Assert.Equal("HeroM2RobotSeller", bladeDeal.sDealCharName);
                Assert.Equal(PublicUserShopBuyerName, bladeDeal.sBuyCharName);
                Assert.Equal(120, bladeDeal.nSellGold);
                Assert.Equal(1, bladeDeal.nMoneyType);
                Assert.Equal(PublicUserShopBuyerName, ringDeal.sBuyCharName);
                Assert.Equal(340, ringDeal.nSellGold);
                Assert.Equal(2, ringDeal.nMoneyType);
                Assert.True(buyer.SellOffInTime(1));

                buyer.ClientBuySellOffItemForValidation(seller.m_sCharName);

                Assert.Equal(2, ringDeal.N);
                Assert.Equal("HeroM2Buyer", ringDeal.sBuyCharName);
                Assert.Equal(1000, buyer.m_nGamePoint);
                Assert.Equal(660, buyer.m_nGold);
                Assert.Equal(0, seller.m_nGamePoint);
                Assert.Equal(340, seller.m_nGold);
                Assert.Contains(buyer.m_ItemList, item => item.MakeIndex == ringDeal.UseItems[0].MakeIndex);

                buyer.ClientBuySellOffItemForValidation(seller.m_sCharName);

                Assert.Equal(2, bladeDeal.N);
                Assert.Equal("HeroM2Buyer", bladeDeal.sBuyCharName);
                Assert.Equal(880, buyer.m_nGamePoint);
                Assert.Equal(660, buyer.m_nGold);
                Assert.Equal(120, seller.m_nGamePoint);
                Assert.Equal(340, seller.m_nGold);
                Assert.Contains(buyer.m_ItemList, item => item.MakeIndex == bladeDeal.UseItems[0].MakeIndex);
            }
            finally
            {
                M2Share.CSharpScriptManager = previousScriptManager;
                M2Share.g_Config = previousConfig;
                M2Share.UserEngine = previousUserEngine;
                M2Share.ItemUnit = previousItemUnit;
                M2Share.g_FunctionNPC = previousFunctionNpc;
                M2Share.sSellOffItemList = previousSellOffItems;
                M2Share.CommonDB = previousCommonDb;
            }
        }
    }

    [Fact]
    public void BeginHeroM2ItemUpTriggerCanStopHeroM2ShopStallListing()
    {
        lock (GlobalStateLock)
        {
            var previousUserEngine = M2Share.UserEngine;
            var previousItemUnit = M2Share.ItemUnit;
            var previousFunctionNpc = M2Share.g_FunctionNPC;
            var previousSellOffItems = M2Share.sSellOffItemList;
            var previousConfig = M2Share.g_Config;
            var previousScriptManager = M2Share.CSharpScriptManager;
            var previousCommonDb = M2Share.CommonDB;

            try
            {
                M2Share.g_Config = new GameSvrConfig
                {
                    ScriptMode = ScriptModePolicy.TxtConfigValue,
                    sGameGoldName = "GameGold",
                    sGamePointName = "GamePoint",
                    nHumanMaxGold = int.MaxValue,
                    nItemNumber = 93000
                };
                M2Share.CSharpScriptManager = null;
                M2Share.CommonDB = null;
                M2Share.UserEngine = CreateHeroM2ShopUserEngine();
                M2Share.ItemUnit = new ItemUnit();
                M2Share.sSellOffItemList = new List<TDealOffInfo>();
                var npc = CreateActionNpc();
                var seller = CreateScriptPlayer("HeroM2TriggerSeller");
                M2Share.g_FunctionNPC = CreateFunctionNpc(
                    ("@BeginHeroM2ItemUp", new[]
                    {
                        ParseAction("MOV S1 <$CURITEMNAME>"),
                        ParseAction("MOV S2 <$G_CURITEMNAME>"),
                        ParseAction("MOV S3 <$CURITEMPRICES>"),
                        ParseAction("MOV S4 <$CURITEMMONEYTYPE>"),
                        ParseAction("MOV S5 <$CURITEMMONEYTYPEVALUE>"),
                        ParseAction("MOV S6 <$CURITEMOVERLAPCOUNT>"),
                        ParseAction("MOV S7 <$CURUSERNAME>"),
                        ParseAction("MOV S8 <$USERSHOPNAME>"),
                        ParseAction("STOPSHOPITEM")
                    }));

                InvokeAction(HeroM2AddUserItemAction, npc, seller, ParseAction("HeroM2AddUserItem ShopStallBlade 120 1"));
                InvokeAction(HeroM2StartShopStallAction, npc, seller, ParseAction("HeroM2StartShopStall Trigger Shop"));

                Assert.Empty(M2Share.sSellOffItemList);
                Assert.False(seller.bo_YBDEAL);
                Assert.Equal(1, seller.SellOffStagingItemCountForValidation());
                Assert.Equal("ShopStallBlade", seller.m_sString[1]);
                Assert.Equal("ShopStallBlade", seller.m_sString[2]);
                Assert.Equal("120", seller.m_sString[3]);
                Assert.Equal("GamePoint", seller.m_sString[4]);
                Assert.Equal("1", seller.m_sString[5]);
                Assert.Equal("1", seller.m_sString[6]);
                Assert.Equal("HeroM2TriggerSeller", seller.m_sString[7]);
                Assert.Equal("HeroM2TriggerSeller", seller.m_sString[8]);
                Assert.False(seller.m_boUserShopItemScriptContext);
                Assert.False(seller.m_boScriptStopShopItem);
            }
            finally
            {
                M2Share.CSharpScriptManager = previousScriptManager;
                M2Share.g_Config = previousConfig;
                M2Share.UserEngine = previousUserEngine;
                M2Share.ItemUnit = previousItemUnit;
                M2Share.g_FunctionNPC = previousFunctionNpc;
                M2Share.sSellOffItemList = previousSellOffItems;
                M2Share.CommonDB = previousCommonDb;
            }
        }
    }

    [Fact]
    public void HeroM2ShopStallStillListsWhenBeginHeroM2ItemUpLabelIsMissing()
    {
        using var durabilityBypass = MarketAssetTransactionCoordinator.BeginValidationBypass();
        lock (GlobalStateLock)
        {
            var previousUserEngine = M2Share.UserEngine;
            var previousItemUnit = M2Share.ItemUnit;
            var previousFunctionNpc = M2Share.g_FunctionNPC;
            var previousSellOffItems = M2Share.sSellOffItemList;
            var previousConfig = M2Share.g_Config;
            var previousScriptManager = M2Share.CSharpScriptManager;
            var previousCommonDb = M2Share.CommonDB;

            try
            {
                M2Share.g_Config = new GameSvrConfig
                {
                    ScriptMode = ScriptModePolicy.TxtConfigValue,
                    sGameGoldName = "GameGold",
                    nHumanMaxGold = int.MaxValue,
                    nItemNumber = 94000
                };
                M2Share.CSharpScriptManager = null;
                M2Share.CommonDB = null;
                M2Share.UserEngine = CreateHeroM2ShopUserEngine();
                M2Share.ItemUnit = new ItemUnit();
                M2Share.sSellOffItemList = new List<TDealOffInfo>();
                M2Share.g_FunctionNPC = CreateFunctionNpc(
                    ("@BeginShopItemUp", new[]
                    {
                        ParseAction("MOV N1 1"),
                        ParseAction("STOPSHOPITEM")
                    }));
                var npc = CreateActionNpc();
                var seller = CreateScriptPlayer("HeroM2MissingLabelSeller");

                InvokeAction(HeroM2AddUserItemAction, npc, seller, ParseAction("HeroM2AddUserItem ShopStallBlade 120 0"));
                InvokeAction(HeroM2StartShopStallAction, npc, seller, ParseAction("HeroM2StartShopStall Missing Label Shop"));

                var deal = Assert.Single(M2Share.sSellOffItemList);
                Assert.True(seller.bo_YBDEAL);
                Assert.Equal("Missing Label Shop", seller.m_sMyShopName);
                Assert.Equal(0, seller.SellOffStagingItemCountForValidation());
                Assert.Equal("HeroM2MissingLabelSeller", deal.sDealCharName);
                Assert.Equal(PublicUserShopBuyerName, deal.sBuyCharName);
                Assert.Equal(120, deal.nSellGold);
                Assert.Equal(0, deal.nMoneyType);
                Assert.Equal(0, seller.m_nInteger[1]);
                Assert.False(seller.m_boUserShopItemScriptContext);
                Assert.False(seller.m_boScriptStopShopItem);
            }
            finally
            {
                M2Share.CSharpScriptManager = previousScriptManager;
                M2Share.g_Config = previousConfig;
                M2Share.UserEngine = previousUserEngine;
                M2Share.ItemUnit = previousItemUnit;
                M2Share.g_FunctionNPC = previousFunctionNpc;
                M2Share.sSellOffItemList = previousSellOffItems;
                M2Share.CommonDB = previousCommonDb;
            }
        }
    }

    [Fact]
    public void HeroM2DelAndStopShopStallRemoveStagedAndListedPublicItems()
    {
        using var durabilityBypass = MarketAssetTransactionCoordinator.BeginValidationBypass();
        lock (GlobalStateLock)
        {
            var previousUserEngine = M2Share.UserEngine;
            var previousItemUnit = M2Share.ItemUnit;
            var previousFunctionNpc = M2Share.g_FunctionNPC;
            var previousSellOffItems = M2Share.sSellOffItemList;
            var previousConfig = M2Share.g_Config;
            var previousScriptManager = M2Share.CSharpScriptManager;
            var previousCommonDb = M2Share.CommonDB;

            try
            {
                M2Share.g_Config = new GameSvrConfig
                {
                    ScriptMode = ScriptModePolicy.TxtConfigValue,
                    sGameGoldName = "GameGold",
                    nHumanMaxGold = int.MaxValue,
                    nItemNumber = 92000
                };
                M2Share.CSharpScriptManager = null;
                M2Share.CommonDB = null;
                M2Share.UserEngine = CreateHeroM2ShopUserEngine();
                M2Share.ItemUnit = new ItemUnit();
                M2Share.sSellOffItemList = new List<TDealOffInfo>();
                var npc = CreateActionNpc();
                var seller = CreateScriptPlayer("HeroM2StopSeller");

                InvokeAction(HeroM2AddUserItemAction, npc, seller, ParseAction("HeroM2AddUserItem ShopStallBlade 110 0"));
                InvokeAction(HeroM2AddUserItemAction, npc, seller, ParseAction("HeroM2AddUserItem ShopStallRing 220 0"));
                Assert.Equal(2, seller.SellOffStagingItemCountForValidation());

                InvokeAction(HeroM2DelUserItemAction, npc, seller, ParseAction("HeroM2DelUserItem ShopStallRing"));

                Assert.Equal(1, seller.SellOffStagingItemCountForValidation());
                InvokeAction(HeroM2StartShopStallAction, npc, seller, ParseAction("HeroM2StartShopStall Stop Shop"));
                var listedBlade = Assert.Single(M2Share.sSellOffItemList);
                Assert.Equal(PublicUserShopBuyerName, listedBlade.sBuyCharName);
                Assert.Empty(seller.m_ItemList);

                InvokeAction(HeroM2AddUserItemAction, npc, seller, ParseAction("HeroM2AddUserItem ShopStallRing 330 0"));
                InvokeAction(HeroM2StartShopStallAction, npc, seller, ParseAction("HeroM2StartShopStall Stop Shop"));
                Assert.Equal(2, M2Share.sSellOffItemList.Count);

                InvokeAction(HeroM2DelUserItemAction, npc, seller, ParseAction("HeroM2DelUserItem ShopStallBlade"));

                Assert.Single(M2Share.sSellOffItemList);
                Assert.Contains(seller.m_ItemList, item => item.MakeIndex == listedBlade.UseItems[0].MakeIndex);
                Assert.DoesNotContain(M2Share.sSellOffItemList, deal => deal.UseItems[0].wIndex == 1);

                var remainingDeal = Assert.Single(M2Share.sSellOffItemList);
                InvokeAction(HeroM2StopShopStallAction, npc, seller, ParseAction("HeroM2StopShopStall"));

                Assert.Empty(M2Share.sSellOffItemList);
                Assert.Contains(seller.m_ItemList, item => item.MakeIndex == remainingDeal.UseItems[0].MakeIndex);
                Assert.Contains(seller.m_ItemList, item => item.wIndex == 1);
                Assert.Contains(seller.m_ItemList, item => item.wIndex == 2);
            }
            finally
            {
                M2Share.CSharpScriptManager = previousScriptManager;
                M2Share.g_Config = previousConfig;
                M2Share.UserEngine = previousUserEngine;
                M2Share.ItemUnit = previousItemUnit;
                M2Share.g_FunctionNPC = previousFunctionNpc;
                M2Share.sSellOffItemList = previousSellOffItems;
                M2Share.CommonDB = previousCommonDb;
            }
        }
    }

    private static TQuestActionInfo ParseAction(string script)
    {
        Assert.True(TryParseAction(script, out var info));
        return info;
    }

    private static TQuestConditionInfo ParseCondition(string script)
    {
        Assert.True(TryParseCondition(script, out var info));
        return info;
    }

    private static bool TryParseAction(string script, out TQuestActionInfo info)
    {
        var parser = new ScriptSystem();
        info = new TQuestActionInfo();
        return (bool)QuestActionParser.Invoke(parser, new object[] { script, info })!;
    }

    private static bool TryParseCondition(string script, out TQuestConditionInfo info)
    {
        var parser = new ScriptSystem();
        info = new TQuestConditionInfo();
        return (bool)QuestConditionParser.Invoke(parser, new object[] { script, info })!;
    }

    private static void InvokeAction(MethodInfo action, NormNpc npc, TPlayObject player, TQuestActionInfo actionInfo)
    {
        action.Invoke(npc, new object[] { player, actionInfo });
    }

    private static bool InvokeCondition(MethodInfo condition, NormNpc npc, TPlayObject player, TQuestConditionInfo conditionInfo)
    {
        return (bool)condition.Invoke(npc, new object[] { player, conditionInfo })!;
    }

    private static void AssertMetadata(string commandName, TxtEngineCommandKind kind, string targetHandler, int minArgs, int maxArgs)
    {
        Assert.True(TxtEngineCommandRegistry.TryResolve(commandName, kind, out var resolution));
        Assert.NotNull(resolution.Metadata);
        Assert.Equal(targetHandler, resolution.Metadata.TargetHandler);
        Assert.Equal(minArgs, resolution.Metadata.MinimumParameterCount);
        Assert.Equal(maxArgs, resolution.Metadata.MaximumParameterCount);
        Assert.Equal(TxtEngineCommandImplementationStatus.Implemented, resolution.Metadata.ImplementationStatus);
    }

    private static Merchant CreateFunctionNpc(params (string Label, TQuestActionInfo[] Actions)[] labels)
    {
        var npc = (Merchant)RuntimeHelpers.GetUninitializedObject(typeof(Merchant));
        npc.m_sCharName = "QFunction";
        npc.m_sFilePath = M2Share.sMarket_Def;
        npc.m_sScript = "QFunction";
        npc.m_sMapName = "0";
        npc.m_ScriptList = new List<TScript>
        {
            new()
            {
                boQuest = false,
                RecordList = labels.ToDictionary(
                    label => label.Label,
                    label => new TSayingRecord
                    {
                        sLabel = label.Label,
                        boExtJmp = false,
                        ProcedureList = new List<TSayingProcedure>
                        {
                            new()
                            {
                                ConditionList = new List<TQuestConditionInfo>(),
                                ActionList = new List<TQuestActionInfo>(label.Actions),
                                ElseActionList = new List<TQuestActionInfo>(),
                                sSayMsg = string.Empty,
                                sElseSayMsg = string.Empty
                            }
                        }
                    },
                    StringComparer.OrdinalIgnoreCase)
            }
        };
        InitializeScriptErrorContext(npc);
        return npc;
    }

    private static NormNpc CreateActionNpc()
    {
        var npc = (NormNpc)RuntimeHelpers.GetUninitializedObject(typeof(NormNpc));
        npc.m_sCharName = "UserShopNpc";
        npc.m_sFilePath = M2Share.sNpc_def;
        npc.m_sMapName = "0";
        npc.m_ScriptList = new List<TScript>();
        InitializeScriptErrorContext(npc);
        return npc;
    }

    private static TPlayObject CreateScriptPlayer(string name)
    {
        var player = (TPlayObject)RuntimeHelpers.GetUninitializedObject(typeof(TPlayObject));
        player.m_sCharName = name;
        player.m_btRaceServer = Grobal2.RC_PLAYOBJECT;
        player.bo2B9 = true;
        player.m_Abil = new TAbility();
        player.m_WAbil = new TAbility();
        player.m_Abil.MaxWeight = 100;
        player.m_WAbil.MaxWeight = 100;
        player.m_AddAbil = new TAddAbility();
        player.m_nVal = new int[1000];
        player.m_nMval = new int[1000];
        player.m_DyVal = new int[1000];
        player.m_nSval = new string[100];
        player.m_nInteger = new int[1000];
        player.m_sString = new string[1000];
        player.m_ServerStrVal = new string[100];
        player.m_ServerIntVal = new int[100];
        player.m_ItemList = new List<TUserItem>();
        player.m_MsgList = new List<SendMessage>();
        player.m_DynamicVarList = new Dictionary<string, TDynamicVar>(StringComparer.OrdinalIgnoreCase);
        player.m_ScriptListVars = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        player.m_ScriptDictVars = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        player.m_sMyShopName = string.Empty;
        player.m_sScriptMyShopName = string.Empty;
        player.m_sScriptUserShopName = string.Empty;
        ScriptLabelListField.SetValue(player, new Hashtable(StringComparer.OrdinalIgnoreCase));
        return player;
    }

    private static UserEngine CreateHeroM2ShopUserEngine()
    {
        var userEngine = new UserEngine();
        userEngine.StdItemList.Add(new GoodItem { Name = "ShopStallBlade", StdMode = 5, DuraMax = 1000, Weight = 1 });
        userEngine.StdItemList.Add(new GoodItem { Name = "ShopStallRing", StdMode = 22, DuraMax = 500, Weight = 1 });
        return userEngine;
    }

    private static void AddOnlinePlayer(UserEngine userEngine, TPlayObject player)
    {
        Assert.IsAssignableFrom<IList<TPlayObject>>(userEngine.PlayObjects).Add(player);
    }

    private static string GetScriptErrorContextText(NormNpc npc, TPlayObject player)
    {
        var tryGetContext = typeof(NormNpc).GetMethod("TryGetScriptErrorContext", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("script error context reader was not found.");
        var args = new object?[] { player, "*", null };
        if (!(bool)tryGetContext.Invoke(npc, args)!)
        {
            return string.Empty;
        }

        var context = args[2];
        return context?.GetType().GetMethod("ToScriptText", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            ?.Invoke(context, Array.Empty<object>()) as string ?? string.Empty;
    }

    private static void InitializeScriptErrorContext(NormNpc npc)
    {
        var lockField = typeof(NormNpc).GetField("ScriptErrorContextLock", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Script error context lock was not found.");
        var contextsField = typeof(NormNpc).GetField("ScriptErrorContexts", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Script error context dictionary was not found.");

        lockField.SetValue(npc, new object());
        contextsField.SetValue(npc, Activator.CreateInstance(contextsField.FieldType, StringComparer.OrdinalIgnoreCase));
    }
}
