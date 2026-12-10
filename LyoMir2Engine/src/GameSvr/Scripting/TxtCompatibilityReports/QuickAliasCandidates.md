# Quick alias candidates

Generated: 2026-07-03

Status is conservative: existing name coverage is treated as `ParameterVariant` until four-engine parameters and side effects are verified.

## Summary

| Status | Count |
|---|---:|
| AliasOnly | 27 |

## Details

| # | Name | TXT kind | Engines | Status | Target entry | Reason | Test plan | Source title |
|---:|---|---|---|---|---|---|---|---|
| 1 | `（主题）新增GM命令[!]` | GM命令桥接 | ApexM2, LingFeng, LingFengHaom2 | AliasOnly | TXT bridge to src/GameSvr/Command/Commands | Existing constant or GameCommand name can likely be bridged through TXT parsing/dispatch. | TXT parser and dispatch regression fixture. | 新增GM命令[!] |
| 2 | `（主题）用户游戏命令详解` | 用户命令桥接 | ApexM2, LingFeng, LingFengHaom2 | AliasOnly | TxtCompatibility adapter or explicit unsupported record | Existing constant or GameCommand name can likely be bridged through TXT parsing/dispatch. | TXT parser and dispatch regression fixture. | 用户游戏命令详解 |
| 3 | `DAY` | 脚本实例命令 | ApexM2, GeeM2, LingFeng, LingFengHaom2 | AliasOnly | TxtCompatibility adapter or explicit unsupported record | Existing constant or GameCommand name can likely be bridged through TXT parsing/dispatch. | TXT parser and dispatch regression fixture. | 机器人脚本 |
| 4 | `GAMEDIAMOND` | 条件检测命令 | ApexM2, GeeM2, LingFeng, LingFengHaom2 | AliasOnly | M2Share + ScriptSystem + NormNpc.Condition.cs + NormNpc.GotoLable.cs | Existing constant or GameCommand name can likely be bridged through TXT parsing/dispatch. | #IF branch regression fixture. | 检查金刚石数量 |
| 5 | `GAMEDIAMOND` | 执行动作命令 | ApexM2, GeeM2, LingFeng, LingFengHaom2 | AliasOnly | M2Share + ScriptSystem + NormNpc.Action.cs + NormNpc.GotoLable.cs | Existing constant or GameCommand name can likely be bridged through TXT parsing/dispatch. | #ACT/#ELSEACT side-effect regression fixture. | 调整金刚石数量 |
| 6 | `GAMEGIRD` | 条件检测命令 | ApexM2, GeeM2, LingFeng, LingFengHaom2 | AliasOnly | M2Share + ScriptSystem + NormNpc.Condition.cs + NormNpc.GotoLable.cs | Existing constant or GameCommand name can likely be bridged through TXT parsing/dispatch. | #IF branch regression fixture. | 检查金刚石数量 |
| 7 | `GAMEGIRD` | 执行动作命令 | ApexM2, GeeM2, LingFeng, LingFengHaom2 | AliasOnly | M2Share + ScriptSystem + NormNpc.Action.cs + NormNpc.GotoLable.cs | Existing constant or GameCommand name can likely be bridged through TXT parsing/dispatch. | #ACT/#ELSEACT side-effect regression fixture. | 调整金刚石数量 |
| 8 | `GAMEGLORY` | 脚本实例命令 | LingFeng, LingFengHaom2 | AliasOnly | TxtCompatibility adapter or explicit unsupported record | Existing constant or GameCommand name can likely be bridged through TXT parsing/dispatch. | TXT parser and dispatch regression fixture. | 自定义使用多级脚本 |
| 9 | `GAMEGLORY` | 条件检测命令 | ApexM2, GeeM2, LingFeng, LingFengHaom2 | AliasOnly | M2Share + ScriptSystem + NormNpc.Condition.cs + NormNpc.GotoLable.cs | Existing constant or GameCommand name can likely be bridged through TXT parsing/dispatch. | #IF branch regression fixture. | 检查金刚石数量 |
| 10 | `GAMEGLORY` | 执行动作命令 | ApexM2, GeeM2, LingFeng, LingFengHaom2 | AliasOnly | M2Share + ScriptSystem + NormNpc.Action.cs + NormNpc.GotoLable.cs | Existing constant or GameCommand name can likely be bridged through TXT parsing/dispatch. | #ACT/#ELSEACT side-effect regression fixture. | 调整人物的荣誉值[!] |
| 11 | `MAN` | 脚本实例命令 | ApexM2, LingFeng, LingFengHaom2 | AliasOnly | TxtCompatibility adapter or explicit unsupported record | Existing constant or GameCommand name can likely be bridged through TXT parsing/dispatch. | TXT parser and dispatch regression fixture. | 转职业变性脚本 |
| 12 | `MAN` | 条件检测命令 | ApexM2, LingFeng, LingFengHaom2 | AliasOnly | M2Share + ScriptSystem + NormNpc.Condition.cs + NormNpc.GotoLable.cs | Existing constant or GameCommand name can likely be bridged through TXT parsing/dispatch. | #IF branch regression fixture. | 检查对面人物的性别 |
| 13 | `MARKET_DEF` | 脚本实例命令 | ApexM2, LingFeng, LingFengHaom2 | AliasOnly | TxtCompatibility adapter or explicit unsupported record | Existing constant or GameCommand name can likely be bridged through TXT parsing/dispatch. | TXT parser and dispatch regression fixture. | 副本地图相关参数 |
| 14 | `MARKET_DEF` | 执行动作命令 | ApexM2, GeeM2, LingFeng, LingFengHaom2 | AliasOnly | M2Share + ScriptSystem + NormNpc.Action.cs + NormNpc.GotoLable.cs | Existing constant or GameCommand name can likely be bridged through TXT parsing/dispatch. | #ACT/#ELSEACT side-effect regression fixture. | 获取物品原始各项数据库字段值参数 |
| 15 | `MOB` | 其他TXT命令 | ApexM2, GeeM2, LingFeng, LingFengHaom2 | AliasOnly | TxtCompatibility adapter or explicit unsupported record | Existing constant or GameCommand name can likely be bridged through TXT parsing/dispatch. | TXT parser and dispatch regression fixture. | 国战系统命令汇总 |
| 16 | `REALIVE` | 执行动作命令 | ApexM2, GeeM2, LingFeng, LingFengHaom2 | AliasOnly | M2Share + ScriptSystem + NormNpc.Action.cs + NormNpc.GotoLable.cs | Existing constant or GameCommand name can likely be bridged through TXT parsing/dispatch. | #ACT/#ELSEACT side-effect regression fixture. | 复活人物 |
| 17 | `RECALLMOBEX` | 脚本实例命令 | ApexM2, GeeM2, LingFeng, LingFengHaom2 | AliasOnly | TxtCompatibility adapter or explicit unsupported record | Existing constant or GameCommand name can likely be bridged through TXT parsing/dispatch. | TXT parser and dispatch regression fixture. | 召唤指定怪物为宝宝,脚本召唤宝宝 |
| 18 | `SETMAPMODE` | 其他TXT命令 | GeeM2 | AliasOnly | TxtCompatibility adapter or explicit unsupported record | Existing constant or GameCommand name can likely be bridged through TXT parsing/dispatch. | TXT parser and dispatch regression fixture. | 国战系统命令汇总 |
| 19 | `SHUTUP` | 执行动作命令 | LingFeng, LingFengHaom2 | AliasOnly | M2Share + ScriptSystem + NormNpc.Action.cs + NormNpc.GotoLable.cs | Existing constant or GameCommand name can likely be bridged through TXT parsing/dispatch. | #ACT/#ELSEACT side-effect regression fixture. | 禁言、恢复发言 |
| 20 | `TAOIST` | 条件检测命令 | LingFeng, LingFengHaom2 | AliasOnly | M2Share + ScriptSystem + NormNpc.Condition.cs + NormNpc.GotoLable.cs | Existing constant or GameCommand name can likely be bridged through TXT parsing/dispatch. | #IF branch regression fixture. | 检测英雄职业 |
| 21 | `TAOIST` | 执行动作命令 | ApexM2, LingFeng, LingFengHaom2 | AliasOnly | M2Share + ScriptSystem + NormNpc.Action.cs + NormNpc.GotoLable.cs | Existing constant or GameCommand name can likely be bridged through TXT parsing/dispatch. | #ACT/#ELSEACT side-effect regression fixture. | 转换职业 |
| 22 | `TAOIST` | 脚本实例命令 | ApexM2, LingFeng, LingFengHaom2 | AliasOnly | TxtCompatibility adapter or explicit unsupported record | Existing constant or GameCommand name can likely be bridged through TXT parsing/dispatch. | TXT parser and dispatch regression fixture. | 转职业变性脚本 |
| 23 | `TESTSTATUS` | 脚本实例命令 | ApexM2, GeeM2, LingFeng, LingFengHaom2 | AliasOnly | TxtCompatibility adapter or explicit unsupported record | Existing constant or GameCommand name can likely be bridged through TXT parsing/dispatch. | TXT parser and dispatch regression fixture. | 改变人物状态脚本 |
| 24 | `WARRIOR` | 执行动作命令 | ApexM2, LingFeng, LingFengHaom2 | AliasOnly | M2Share + ScriptSystem + NormNpc.Action.cs + NormNpc.GotoLable.cs | Existing constant or GameCommand name can likely be bridged through TXT parsing/dispatch. | #ACT/#ELSEACT side-effect regression fixture. | 转换职业 |
| 25 | `WARRIOR` | 脚本实例命令 | ApexM2, LingFeng, LingFengHaom2 | AliasOnly | TxtCompatibility adapter or explicit unsupported record | Existing constant or GameCommand name can likely be bridged through TXT parsing/dispatch. | TXT parser and dispatch regression fixture. | 转职业变性脚本 |
| 26 | `WIZARD` | 执行动作命令 | ApexM2, LingFeng, LingFengHaom2 | AliasOnly | M2Share + ScriptSystem + NormNpc.Action.cs + NormNpc.GotoLable.cs | Existing constant or GameCommand name can likely be bridged through TXT parsing/dispatch. | #ACT/#ELSEACT side-effect regression fixture. | 转换职业 |
| 27 | `WIZARD` | 脚本实例命令 | ApexM2, LingFeng, LingFengHaom2 | AliasOnly | TxtCompatibility adapter or explicit unsupported record | Existing constant or GameCommand name can likely be bridged through TXT parsing/dispatch. | TXT parser and dispatch regression fixture. | 转职业变性脚本 |
