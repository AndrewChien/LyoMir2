# Txt 脚本当前命令使用扫描

> 生成时间：2026-07-03 17:53:17
>
> 生成脚本：`src/GameSvr/Scripting/Update-TxtScriptCommandUsage.ps1`

## 口径

- 扫描当前运行资产 `src/GameSvr/DataAssets/Envir` 下的 `MapQuest_def`、`Market_Def`、`Npc_Def`、`QuestDiary`、`Robot_def`。
- 项目脚本运行模式只保留 `Txt` 与 `CSharp`，并通过 `[Scripts] Mode=Txt|CSharp` 互斥选择；本报告只描述当前 TXT 运行资产命中情况。
- 只统计 `#IF` 条件块、`#ACT` 和 `#ELSEACT` 动作块中的首个英文命令 token。
- 高频表保留 `H.GIVE`、`<$STR(S6)>.GAMEGOLD` 等原始前缀 token；兼容命中检测和汇总会按运行时解析规则剥离最后一个 `.` 前缀后再判断有效命令名。
- 名单、值表、商店数据等普通文本即使位于 `QuestDiary`，没有脚本块也不会计入。
- `CHECKUSERDATE` 在 `#IF` 条件块是已实现条件；执行态在参考引擎为 no-op，当前归类为“参考无业务语义”，只观测命中，不计入迁移缺口。
- 该报告用于判断当前数据链路命中情况，不代表既有 413/230 TXT 命令清单的全量业务实现完成。

## 汇总

| 扫描文件 | 含脚本块文件 | 动作命令种类 | 动作命令次数 | 条件命令种类 | 条件命令次数 | 未接动作命令种类 | 未接动作次数 | 未接条件命令种类 | 未接条件次数 | no-op 动作命令种类 | no-op 动作次数 | unsupported 条件命令种类 | unsupported 条件次数 | 参考无业务动作命令种类 | 参考无业务动作次数 |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 540 | 134 | 98 | 7775 | 56 | 2004 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |

## 当前数据未接动作命令

无。

## 当前数据未接条件命令

无。

## 剩余 no-op 动作命中

无。

## 剩余 no-op 动作出现位置

无。

## 剩余 unsupported 条件命中

无。

## 剩余 unsupported 条件出现位置

无。

## 参考无业务动作命中

无。

## 参考无业务动作出现位置

无。

## 高频动作命令 Top 50

| # | 命令 | 次数 |
|---:|---|---:|
| 1 | `BREAK` | 1226 |
| 2 | `SENDMSG` | 836 |
| 3 | `GOTO` | 596 |
| 4 | `TAKE` | 530 |
| 5 | `GIVE` | 524 |
| 6 | `MESSAGEBOX` | 424 |
| 7 | `GAMEGOLD` | 275 |
| 8 | `MONGEN` | 265 |
| 9 | `DELACCOUNTLIST` | 238 |
| 10 | `INC` | 214 |
| 11 | `MAPMOVE` | 167 |
| 12 | `ADDSKILL` | 165 |
| 13 | `CLOSE` | 147 |
| 14 | `BATCHDELAY` | 144 |
| 15 | `BATCHMOVE` | 144 |
| 16 | `MOV` | 144 |
| 17 | `GMEXECUTE` | 122 |
| 18 | `H.TAKEON` | 114 |
| 19 | `MOBPLACE` | 111 |
| 20 | `TAKEON` | 108 |
| 21 | `H.GIVE` | 90 |
| 22 | `GAMEPOINT` | 72 |
| 23 | `TAKEW` | 72 |
| 24 | `CALCVAR` | 64 |
| 25 | `SAVEVAR` | 64 |
| 26 | `UPGRADEDLGITEM` | 59 |
| 27 | `PARAM1` | 58 |
| 28 | `PARAM2` | 58 |
| 29 | `PARAM3` | 58 |
| 30 | `MOVR` | 50 |
| 31 | `SET` | 47 |
| 32 | `CREDITPOINT` | 45 |
| 33 | `DELAYCALL` | 42 |
| 34 | `MAP` | 42 |
| 35 | `GAMEGIRD` | 41 |
| 36 | `H.ADDSKILL` | 40 |
| 37 | `GAMEDIAMOND` | 37 |
| 38 | `UPGRADEITEMEX` | 33 |
| 39 | `PLAYDICE` | 24 |
| 40 | `LOADVAR` | 22 |
| 41 | `VAR` | 22 |
| 42 | `CLEARMAPMON` | 19 |
| 43 | `DELAYGOTO` | 18 |
| 44 | `MUL` | 13 |
| 45 | `QUERYVALUE` | 13 |
| 46 | `<$STR(S9)>.GAMEPOINT` | 10 |
| 47 | `<$STR(S9)>.SENDMSG` | 10 |
| 48 | `CLEARDELAYGOTO` | 9 |
| 49 | `ADDNAMELIST` | 8 |
| 50 | `MARRY` | 8 |

## 高频条件命令 Top 50

| # | 命令 | 次数 |
|---:|---|---:|
| 1 | `CHECKITEM` | 390 |
| 2 | `CHECKACCOUNTLIST` | 238 |
| 3 | `EQUAL` | 181 |
| 4 | `CHECKGOLD` | 176 |
| 5 | `CHECKITEMADDVALUE` | 119 |
| 6 | `HOUR` | 108 |
| 7 | `CHECKLEVELEX` | 81 |
| 8 | `MIN` | 67 |
| 9 | `CHECKDLGITEMNAME` | 57 |
| 10 | `CHECKHUM` | 57 |
| 11 | `CHECKRANGEMONCOUNT` | 55 |
| 12 | `CHECKJOB` | 49 |
| 13 | `CHECKITEMW` | 37 |
| 14 | `CHECK` | 32 |
| 15 | `CHECKCREDITPOINT` | 27 |
| 16 | `CHECKGAMEGOLD` | 27 |
| 17 | `CHECKGAMEPOINT` | 24 |
| 18 | `CHECKLEVEL` | 22 |
| 19 | `CHECKMARRY` | 20 |
| 20 | `SMALL` | 19 |
| 21 | `CHECKGAMEDIAMOND` | 18 |
| 22 | `CHECKGAMEGIRD` | 18 |
| 23 | `CHECKMAPHUMANCOUNT` | 17 |
| 24 | `RANDOM` | 17 |
| 25 | `CHECKONLINE` | 14 |
| 26 | `GENDER` | 14 |
| 27 | `H.CHECKJOB` | 14 |
| 28 | `CHECKVAR` | 13 |
| 29 | `CHECKNAMELIST` | 12 |
| 30 | `LARGE` | 12 |
| 31 | `HAVEGUILD` | 9 |
| 32 | `CHECKDURAEVA` | 7 |
| 33 | `DAYOFWEEK` | 7 |
| 34 | `CHECKUSEITEM` | 5 |
| 35 | `ISADMIN` | 5 |
| 36 | `CHECKBAGGAGE` | 4 |
| 37 | `HAVEMASTER` | 4 |
| 38 | `CHECKPOSEDIR` | 3 |
| 39 | `CHECKPOSELEVEL` | 3 |
| 40 | `CHECKBAGSIZE` | 2 |
| 41 | `CHECKPOSEGENDER` | 2 |
| 42 | `CHECKPOSEMARRY` | 2 |
| 43 | `CHECKRENEWLEVEL` | 2 |
| 44 | `ISONMAP` | 2 |
| 45 | `CHECKDLGITEMADDVALUE` | 1 |
| 46 | `CHECKISMASTER` | 1 |
| 47 | `CHECKMASTER` | 1 |
| 48 | `CHECKPOSEMASTER` | 1 |
| 49 | `CHECKUSERDATE` | 1 |
| 50 | `ISCASTLEGUILD` | 1 |