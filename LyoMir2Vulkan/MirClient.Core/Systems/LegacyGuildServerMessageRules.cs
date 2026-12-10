namespace MirClient.Core.Systems;

public static class LegacyGuildServerMessageRules
{
    public static string? ResolveAddMemberFailure(int code) => code switch
    {
        1 => "你没有权利使用这个命令",
        2 => "想加入进来的成员应该来面对掌门人",
        3 => "对方已经加入我们的行会",
        4 => "对方已经加入其他行会",
        5 => "对方不允许加入行会",
        _ => null
    };

    public static string? ResolveDeleteMemberFailure(int code) => code switch
    {
        1 => "不能使用命令！",
        2 => "此人非本行会成员！",
        3 => "行会掌门人不能开除自己！",
        4 => "不能使用命令！",
        _ => null
    };

    public static string? ResolveRankUpdateFailure(int code) => code switch
    {
        -2 => "[提示信息] 掌门人位置不能为空",
        -3 => "[提示信息] 新的行会掌门人已经被传位",
        -4 => "[提示信息] 一个行会最多只能有二个掌门人",
        -5 => "[提示信息] 掌门人位置不能为空",
        -6 => "[提示信息] 不能添加成员/删除成员",
        -7 => "[提示信息] 职位重复或者出错",
        _ => null
    };

    public static string? ResolveMakeAllyResult(int code) => code switch
    {
        -1 => "您无此权限！",
        -2 => "结盟失败！",
        -3 => "行会结盟必须双方掌门人面对面！",
        -4 => "对方行会掌门人不允许结盟！",
        _ => null
    };

    public static string? ResolveBreakAllyResult(int code) => code switch
    {
        -1 => "解除结盟！",
        -2 => "此行会不是您行会的结盟行会！",
        -3 => "没有此行会！",
        _ => null
    };

    public static string ResolveBuildGuildOk() => "行会建立成功";

    public static string ResolveBuildGuildFailure(int code) => code switch
    {
        -1 => "您已经加入其它行会",
        -2 => "缺少创建费用",
        -3 => "你没有准备好需要的全部物品",
        _ => "创建行会失败！！！"
    };
}
