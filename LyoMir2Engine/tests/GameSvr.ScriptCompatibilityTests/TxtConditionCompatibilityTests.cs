using System.Reflection;
using System.Runtime.CompilerServices;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class TxtConditionCompatibilityTests
{
    private static readonly MethodInfo CheckUseItemStarsLevel =
        typeof(NormNpc).GetMethod(
            "ConditionOfCheckUseItemStarsLevel",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("TXT item upgrade count condition was not found.");

    [Theory]
    [InlineData(0, 0, ">", 4, true)]
    [InlineData(0, 0, "=", 5, true)]
    [InlineData(0, 0, "<", 5, false)]
    public void CheckItemUpgradeCountSupportsDialogItemMode(int mode, int where, string op, int count, bool expected)
    {
        var player = CreatePlayerWithDialogItem(CreateItem(1001, 5));
        var condition = CreateUpgradeCountCondition(mode, where, op, count);

        var result = InvokeCheckItemUpgradeCount(player, condition);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(1, 2, ">=", 8, true)]
    [InlineData(1, 2, "!=", 9, true)]
    [InlineData(1, 2, "=", 7, false)]
    public void CheckItemUpgradeCountSupportsEquippedItemMode(int mode, int where, string op, int count, bool expected)
    {
        var player = CreatePlayerWithEquippedItem(where, CreateItem(1002, 8));
        var condition = CreateUpgradeCountCondition(mode, where, op, count);

        var result = InvokeCheckItemUpgradeCount(player, condition);

        Assert.Equal(expected, result);
    }

    private static bool InvokeCheckItemUpgradeCount(TPlayObject player, TQuestConditionInfo condition)
    {
        var npc = (NormNpc)RuntimeHelpers.GetUninitializedObject(typeof(NormNpc));
        return (bool)CheckUseItemStarsLevel.Invoke(npc, new object[] { player, condition })!;
    }

    private static TPlayObject CreatePlayerWithDialogItem(TUserItem item)
    {
        var player = CreateBarePlayer();
        player.m_ItemList.Add(item);
        player.m_DlgUserItem = item;
        return player;
    }

    private static TPlayObject CreatePlayerWithEquippedItem(int where, TUserItem item)
    {
        var player = CreateBarePlayer();
        player.m_UseItems[where] = item;
        return player;
    }

    private static TPlayObject CreateBarePlayer()
    {
        var player = (TPlayObject)RuntimeHelpers.GetUninitializedObject(typeof(TPlayObject));
        player.m_ItemList = new List<TUserItem>();
        player.m_UseItems = new TUserItem[13];
        return player;
    }

    private static TUserItem CreateItem(int makeIndex, byte upgradeCount)
    {
        var item = new TUserItem
        {
            MakeIndex = makeIndex,
            wIndex = 1
        };
        item.btValue[9] = upgradeCount;
        return item;
    }

    private static TQuestConditionInfo CreateUpgradeCountCondition(int mode, int where, string op, int count)
    {
        return new TQuestConditionInfo
        {
            nCmdCode = M2Share.nSC_CHECKUSEITEMSTARSLEVEL,
            CommandName = M2Share.sSC_CHECKITEMUPGRADECOUNT,
            sParam1 = mode.ToString(),
            sParam2 = where.ToString(),
            sParam3 = op,
            sParam4 = count.ToString()
        };
    }
}
