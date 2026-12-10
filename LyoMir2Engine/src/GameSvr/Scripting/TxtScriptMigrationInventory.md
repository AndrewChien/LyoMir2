# txt 脚本迁移清单

## 参考快照

参考引擎已复制到 `src/GameSvr/ScriptSystem/ReferenceOpenMir2`，只作为本项目内的迁移源快照使用；该目录在 `GameSvr.csproj` 中排除编译，避免未适配的 `OpenMir2` / `SystemModule.Actors` 抽象直接污染当前 `GameSvr` 类型体系。

当前项目只保留 `Txt` 与 `CSharp` 两种运行时脚本命令体系，并通过 `[Scripts] Mode=Txt|CSharp` 在运行时互斥选择一种；四引擎引入的所有命令、变量、触发和脚本语法均归入统一 TXT 链路，不再按 OpenMir2/TXT 或来源引擎细分兼容基线、运行模式或命令子类。

脚本体系实施口径：

- `Txt` 是四引擎命令迁移的唯一归属；GeeM2/ApexM2/翎风/HAOM2 的命令、变量、触发、GM/用户命令说明和 MapQuest 语法都进入同一套 TXT 解析、分派、执行、变量和触发链路。
- `CSharp` 是与 TXT 互斥的另一套运行模式，仅承载 C# 脚本 API、Hook、NPC 页和自定义命令；四引擎 TXT 命令不得迁入 C# 命令清单。
- `Mode=Txt` 时只加载和执行 TXT NPC/MapQuest/Robot_def 等文本脚本；`Mode=CSharp` 时只加载和执行 C# 脚本 API/Hook/自定义命令，不允许两套脚本体系同时运行或自动回退。
- “执行动作命令/条件检测命令/变量/触发/GM/用户/MapQuest”只表示 TXT 内部实施入口，不再表示独立运行时命令子体系；历史 OpenMir2/TXT 对照只用于追溯和防退化。
- 明细字段约束：`CommandFamily`、计划口径和运行配置只允许落到 `Txt` 或 `CSharp`；本清单记录的来源引擎、历史 OpenMir2 对照、处理器和 hook 仅用于溯源或实现定位，不得派生为 TXT 下级分类、兼容基线或运行模式。

核心脚本模块范围：

- `ScriptEngine/IScriptEngine.cs`
- `ScriptEngine/IScriptParsers.cs`
- `ScriptEngine/ScriptEngine.cs`
- `ScriptEngine/ScriptParsers.cs`
- `ScriptEngine/ProcessingBase.cs`
- `ScriptEngine/ScriptHelper.cs`
- `ScriptEngine/Consts/ConditionCode.cs`
- `ScriptEngine/Consts/ExecutionCode.cs`
- `ScriptEngine/Consts/GrobalVarCode.cs`
- `ScriptEngine/Consts/ScriptInfo.cs`
- `ScriptEngine/Processings/ConditionProcessingSys.cs`
- `ScriptEngine/Processings/ExecutionProcessingSys.cs`
- `ScriptEngine/Processings/GrobalVarProcessingSys.cs`

2026-06-29 快照核验：参考 `ScriptEngine` 13 个核心 `.cs` 文件已全部复制到 `src/GameSvr/ScriptSystem/ReferenceOpenMir2/ScriptEngine`，新增主干与 `Processings/*` 文件均与 `01-OpenMir2-C禁止修改/src/Modules/ScriptEngine` 对应文件 SHA256 一致。除 `Consts/*.cs` 继续按现有项目规则纳入编译外，其他参考主干仍由 `GameSvr.csproj` 排除编译；本轮只完成快照补齐，不把参考抽象适配接入视为完成。

命令桥接重点：

- `GameCommand/Commands/NpcScriptCommand.cs`
- `GameCommand/Commands/ReloadNpcCommand.cs`
- `GameCommand/Commands/ReloadLineNoticeCommand.cs`
- `GameCommand/Commands/ReloadMonItemsCommand.cs`
- `GameCommand/Commands/StartQuestCommand.cs`
- `GameCommand/Commands/ReloadRobotCommand.cs`
- `GameCommand/Commands/ReloadRobotManageCommand.cs`

2026-06-29 桥接核验：参考 `GameCommand/Commands/NpcScriptCommand.cs` 已复制到 `src/GameSvr/ScriptSystem/ReferenceOpenMir2/GameCommand/Commands/NpcScriptCommand.cs`，SHA256 与 `01-OpenMir2-C禁止修改/src/Modules/GameCommand/Commands/NpcScriptCommand.cs` 一致；该参考快照继续由 `GameSvr.csproj` 排除编译。运行时承接点为 `src/GameSvr/Command/Commands/NpcScriptCommand.cs`，已适配本项目 `BaseCommond` / `GameCommand("NpcScript")` / `DefaultCommand` 反射注册链路，按面对面对象解析商人或普通 NPC 的旧脚本路径，并通过 `ScriptModePolicy.CanRunTxtScript` 遵守 `ScriptRuntimeMode`。

2026-06-29 命令辅助快照核验：参考 `GameCommand` 根部辅助文件已复制到 `src/GameSvr/ScriptSystem/ReferenceOpenMir2/GameCommand`，包括 `CommandAttribute.cs`、`CommandHelp.cs`、`CommandSystem.cs`、`GameCommand.cs`、`GameCommands.cs`、`CommandSystem.csproj`、`Conf/GameCmdConf.cs`，均与 `01-OpenMir2-C禁止修改/src/Modules/GameCommand` 对应文件 SHA256 一致。该目录仍按 `GameSvr.csproj` 规则排除编译；本轮只补齐参考快照，不把 `CommandModule` 命令系统视为已经替换当前 `GameSvr.CommandSystem`。

直接耦合的支持类型：

- `src/SystemModule/ScriptInfo.cs`
- `src/SystemModule/Actors/IActor.cs`
- `src/SystemModule/Actors/IPlayerActor.cs`
- `src/SystemModule/Actors/INormNpc.cs`
- `src/SystemModule/Actors/IMerchant.cs`
- `src/SystemModule/ScriptFlagConst.cs`

## 本项目入口

- `src/GameSvr/ScriptSystem/ScriptSystem.cs`：当前 txt 脚本解析入口，负责 `LoadNpcScript`、`LoadScriptFile` 和 `#CALL` 展开。
- `src/GameSvr/Npcs/NormNpc.cs`：普通 NPC 脚本加载入口 `LoadNPCScript`。
- `src/GameSvr/Npcs/NormNpc.GotoLable.cs`：当前 txt NPC 对话执行入口 `GotoLable`。
- `src/GameSvr/Npcs/Merchant.cs`：商人脚本加载入口 `LoadMerchantScript`。
- `src/GameSvr/LocalDB.cs`：`MapQuest`、`QuestDiary`、`MonItems`、`MakeItem` 等 txt 资源加载入口。
- `src/GameSvr/M2Share.cs`：公告、名单、值表、运行目录等全局资源入口。
- `src/GameSvr/Command/Commands/NpcScriptCommand.cs`：面对面 NPC 脚本查看命令。
- `src/GameSvr/Command/Commands/ReloadNpcCommand.cs`：NPC / 商人重载命令。
- `src/GameSvr/Command/Commands/ReloadLineNoticeCommand.cs`：公告重载命令。
- `src/GameSvr/Command/Commands/ReloadMonItemsCommand.cs`：怪物掉落重载命令。
- `src/GameSvr/Command/Commands/StartQuestCommand.cs`：任务问答触发命令。

## 类型映射草表

| 参考引擎 | 本项目当前类型 |
|---|---|
| `SystemModule.Actors.INormNpc` | `GameSvr.NormNpc` / `GameSvr.Merchant` |
| `SystemModule.Actors.IPlayerActor` | `GameSvr.TPlayObject` |
| `SystemModule.ScriptInfo` | `GameSvr.TScript` |
| `SystemModule.SayingRecord` | `GameSvr.TSayingRecord` |
| `SystemModule.SayingProcedure` | `GameSvr.TSayingProcedure` |
| `SystemModule.QuestActionInfo` | `GameSvr.TQuestActionInfo` |
| `SystemModule.QuestConditionInfo` | `GameSvr.TQuestConditionInfo` |
| `ScriptSystem.GotoLabParams` | `NormNpc.GotoLable` 局部执行上下文 |

2026-06-30 支持类型适配核验：参考 `src/SystemModule/ScriptInfo.cs`、`src/SystemModule/ScriptFlagConst.cs` 与 `src/SystemModule/Actors/*` 已作为快照存在，运行时不直接编译未适配的 `SystemModule.Actors` 接口，而是由当前项目 `TScript`、`TQuestActionInfo`、`TQuestConditionInfo`、`TPlayObject`、`NormNpc`、`Merchant` 等类型按上表承接。该核验只表示脚本信息与支持类型已完成当前项目适配承接，不表示参考处理器整套抽象被替换接入。

后续适配原则：优先把参考处理器中缺失的命令行为迁到当前 `src/GameSvr/ScriptSystem` 和 `NormNpc.*` 局部链路，不先把整套参考抽象强行替换本项目业务模型。

## TXT 命令对照与历史参考

以下对照按历史参考引擎 `ExecutionCode` / `ConditionCode` 与当前项目 `M2Share` 字面命令常量做差集整理，仅用于追溯早期迁移来源和防退化；不表示当前项目存在独立 OpenMir2/TXT 兼容模式。当前四引擎命令迁移以根目录 `待迁移命令文档.md` 和 `四引擎脚本命令兼容迁移计划.md` 为准，全部归入同一套 TXT 解析、分派、执行、变量和触发链路。

2026-06-30 已建立逐项对照表：`src/GameSvr/Scripting/TxtScriptCommandComparison.md` 由 `src/GameSvr/Scripting/Update-TxtScriptCommandComparison.ps1` 生成，覆盖参考执行命令 413 条、条件命令 230 条，并分别记录 `M2Share` 常量、当前 txt 解析入口是否接受参考原名、`NormNpc.GotoLable` NPC 条件/动作分派是否存在对应 case、参考处理器 no-op / unsupported 兼容状态。当前统计：执行命令原名可解析 413/413，已解析且有 NPC 动作分派 413/413，参考 no-op 兼容 42 条；条件命令原名可解析 230/230，已解析且有 NPC 条件分派 230/230，参考 unsupported 21 条；对照表中“原名未解析”“已解析但无 NPC 分派”和“有分派但原名未解析”均已清零。该对照表只验收定义、解析和分派清单建立，不代表执行/条件业务实现已全量完成。

2026-06-30 解析入口补齐：已把 `PASTEMAP`、`MAKEDAMAGEZONE`、`CLEARZONE`、`READSTRINGSQL`、`INCVALUESQL`、`DECVALUESQL`、`UPDATEVALUESQL`、`DELUSERDATE`、`SETRANDOMNO`、`QUERYBAGITEMS` 这 10 个参考执行命令原名接到当前已有动作分派，把 `CHECKUSERDATE`、`ISHIGH` 这 2 个参考条件命令原名接到当前已有条件分派；本轮只补原名解析入口，不新增业务实现。

2026-06-30 分派补齐：已把 `SAVESLAVES` 接到 NPC 动作分派，按参考格式保存当前玩家有效宝宝到 `Envir/PetData/<角色名>.txt`；执行态 `CHECKUSERDATE` 按参考 no-op 兼容接到空分派，真实日期名单判断仍由条件态 `CHECKUSERDATE` 承担，不把执行态 no-op 计为业务完成。

2026-06-30 行为补齐：已把 `MONGENP` 接到 txt 解析和 NPC 动作分派，按参考参数 `地图 X Y 怪物名 范围 数量 名字颜色` 在指定地图坐标范围内生成怪物，并支持变量展开、最多 500 只、名字颜色 0-255 刷新。

2026-06-30 行为补齐：已把 `LOADGEN` 接到 txt 解析和 NPC 动作分派，按参考语义从 `Envir/MonGen` 追加加载指定刷怪配置文件，支持嵌套 `loadgen` include 和重复包含保护，新增刷新点插入运行时刷新表尾部占位项之前，不清空现有刷新配置。

2026-06-30 行为补齐：已把 `REFINEWEAPON`、`RESETREFINEWEAPON`、`WRITEWEAPONNAME` 接到 txt 解析和 NPC 动作分派，并把 `CHECKREFINEWEAPON` 接到 txt 条件解析和 NPC 条件分派。`REFINEWEAPON` 写入当前武器 `btValue[0/1/2/5]` 的 DC/MC/SC/准确属性并校验 DC+MC+SC 不超过 10，`RESETREFINEWEAPON` 清空同一组属性，`WRITEWEAPONNAME` 通过 `M2Share.ItemUnit` 写入/清除自定义物品名并持久化 `ItemNameList`，`CHECKREFINEWEAPON` 支持总炼化值、单项属性或精确 DC/MC/SC/准确组合判断。

2026-06-30 行为补齐：已把 `GETREPAIRCOST`、`REPAIRITEM`、`USEREMERGENCYCLOSE` 接到 txt 解析和 NPC 动作分派。`GETREPAIRCOST` 支持对话选中物品/装备选择器并按当前价格倍率计算修理费，可写变量或下发 `RM_SENDREPAIRCOST`；`REPAIRITEM` 支持普通/特殊修理、商人修理权限、绑定限制、扣金币、耐久刷新和 `RM_USERREPAIRITEM_*` 回包；`USEREMERGENCYCLOSE` 按参考语义设置玩家软关闭/紧急关闭状态。

2026-06-30 行为补齐：已把 `SYSMSG`、`EVENTMSG`、`SOUNDMSG`、`SPEAK` 接到 txt 解析和 NPC 动作分派。`SYSMSG` 支持可选颜色前缀和提示/公告样式文本，`EVENTMSG` 支持前后景色广播，`SOUNDMSG` 按参考兼容语义降级为文本提示并记录安全忽略日志，`SPEAK` 按当前工程现有 NPC 说话链发送并在脚本大对话打开时保持对话消息路径。

2026-06-30 行为补齐：已把 `SENDCMD`、`ADDSTR`、`FORMATSTR`、`GIVEEXP`、`GIVEEXPMAP`、`LOADVALUE`、`SAVEVALUE`、`SAVELOG` 接到 txt 解析和 NPC 动作分派。`SENDCMD` 复用参考 `GMEXECUTE` 语义临时提权执行 GM 命令；`ADDSTR` / `FORMATSTR` 写回脚本变量；`GIVEEXP` / `GIVEEXPMAP` 通过当前经验发放链路处理升级；`LOADVALUE` / `SAVEVALUE` 使用当前 `ConfFile` 保持 ini 编码检测与保存；`SAVELOG` 按参考格式追加脚本日志。

2026-06-30 行为补齐：已把 `INCFAME`、`DECFAME`、`SETFAME` 接到 txt 解析和 NPC 动作分派，并按参考声望语义映射到当前项目 `m_btCreditPoint`，支持变量展开后的增减/设置并夹取到 `0..255`。

2026-06-30 行为补齐：已把 `MOVETOGMEMAP`、`MAPMOVER` 接到 txt 解析和 NPC 动作分派，并补齐参考别名 `MOVEMAPPLAY`。两个命令共用当前脚本移动链路，按源地图筛选在线玩家后移动到目标地图，支持变量展开、随机落点和指定 X/Y 坐标。

2026-06-30 行为补齐：已把 `MAKEHEALZONE`、`MAKEDAMAGEZONE`、`CLEARZONE` 接到 txt 解析和 NPC 动作分派，并新增当前运行时 `ScriptZoneEvent`。治疗区只治疗玩家，伤害区复用 `RM_MAGSTRUCK_MINE` 伤害链路，清理命令按地图、坐标和范围关闭脚本区域事件；同时把区域命令内部执行码改到未占用区间，避免继续与旧 `DIV` / `MUL` 撞码。

2026-06-30 行为补齐：已把 `BUILDGUILD`、`GUILDWAR` 接到 txt 解析和 NPC 动作分派，并把两个命令内部执行码改到未占用区间，避免与旧 `CHECKPOSELEVEL` / `CHECKPOSEGENDER` 条件码撞码。`BUILDGUILD` 按脚本直建语义创建指定行会并刷新掌门行会信息；`GUILDWAR` 按当前玩家流程校验掌门、主服、目标行会、本会/联盟和金币后扣费申请行会战。

2026-06-30 行为补齐：已把 `DISSOLUTIONGUILD` 接到 txt 解析和 NPC 动作分派，按参考语义支持指定行会名或 `SELF` 当前行会，调用当前 `GuildManager.DelGuild` 解散行会并广播 `SS_206` 同步服务器组。

2026-06-30 解析入口补齐：已把 `RETURN` 原名接到当前已有 `BREAK` 动作分派，按参考 `RETURN -> ActionOfBreak` 语义中止当前脚本动作执行，不新增独立业务分支。

2026-06-30 条件行为补齐：已把 `CHECKFAME` 接到 txt 条件解析和 NPC 条件分派，按参考语义检查当前玩家声望（当前项目 `m_btCreditPoint`），支持变量展开后的比较值和 `= / == / > / < / >= / => / <= / =< / ! / != / <>` 比较符。

2026-06-30 条件行为补齐：已把 `CHECKMAGIC`、`CHKMAGICLEVEL`、`CHECKMONRECALL`、`CHECKHORSE`、`CHECKRIDING` 接到 txt 条件解析和 NPC 条件分派。技能条件复用当前技能表查找，召唤物条件支持总数、按名称计数和比较符，坐骑条件支持坐骑类型比较与当前骑乘状态判断。

2026-06-30 条件别名补齐：已把 `CHECKISONMAP`、`CHECKINSAFEZONE` 参考原名接到当前已有 `ISONMAP`、`INSAFEZONE` 条件链路，分别复用当前玩家地图名/地图文件名判断和安全区判断；旧脚本兼容名继续可解析。

2026-06-30 条件行为补齐：已把 `RANDOMEX`、`CHECKSERVER`、`ELARGE`、`ESMALL` 接到 txt 条件解析和 NPC 条件分派。`RANDOMEX` 按参考命中数/总数概率判断并支持变量参数，`CHECKSERVER` 复用当前服务器名判断，`ELARGE` / `ESMALL` 复用当前数值大于/小于判断。

2026-06-30 条件别名补齐：已把 `CHECKBONUS`、`CHECKMARRIAGE`、`CHECKCASTLEDOOROPEN` 参考原名接到当前已有积分点、结婚状态和城门状态条件链路。

2026-06-30 条件行为补齐：已把 `CHECKWEAPONLEVEL`、`CHECKACCESSORY`、`CHECKARMOR` 接到 txt 条件解析和 NPC 条件分派。武器等级条件复用当前武器 `btValue[0..2]` 与升级状态 `btValue[10]` 判断，饰品和衣服条件基于当前装备槽位、物品名和比较符判断。

2026-06-30 条件行为补齐：已把 `CANPROPOSECASTLEWAR`、`ISONCASTLEWAR`、`ISONREADYCASTLEWAR`、`TESTTEAM`、`CHECKMARRIAGERING` 接到 txt 条件解析和 NPC 条件分派。攻城条件复用当前城堡开战状态、待攻城申请列表和行会掌门判断，组队条件复用当前队伍成员列表，结婚戒指条件按参考语义映射到当前结婚流程启动状态 `m_boStartMarry`。

2026-06-30 行为补齐：已把 `PROPOSECASTLEWAR`、`ADDTOCASTLEWARLIST`、`ADDATTACKSABUKALL`、`FINISHCASTLEWAR`、`TINGWAR`、`CAPTURECASTLEFLAG`、`MAKECASTLEDOOR`、`REPAIRCASTLEDOOR`、`GETBACKCASTLEGOLD` 接到 txt 解析和 NPC 动作分派。攻城报名复用当前城堡待攻城列表并支持脚本传入目标行会/开战天数；已在 `TQuestActionInfo` 保留原始命令名，`ADDTOCASTLEWARLIST` 支持空行会或 `*` 全行会报名，`ADDATTACKSABUKALL` 按参考特例把所有行会加入指定城堡即时攻城列表；结束战役复用 `StopWallconquestWar()`，夺旗复用皇宫占领判定并同步城堡归属，造门/修门/取回城堡金币分别复用当前城门对象与城堡资金链路。

2026-06-30 行为补齐：已把 `TAKEBONUS`、`TINGCASTLEVISITOR`、`CLEARCASTLEOWNER` 接到 txt 原名解析和 NPC 动作分派。`TAKEBONUS` 复用当前属性点重置链路 `ActionOfRestBonusPoint`；`TINGCASTLEVISITOR` 按参考语义遍历沙巴克主城、皇宫、密道和扩展地图，把非城主行会玩家送回各自回城点；`CLEARCASTLEOWNER` 新增当前城堡清空归属实现，重置城主行会、刷新变更时间并保存配置。

2026-06-30 行为补齐：已把 `GETMARRIED`、`DIVORCE`、`CAPTURESAYING`、`CANCELMARRIAGERING` 接到 txt 原名解析和 NPC 动作分派。`GETMARRIED` 直接为两名在线角色建立婚姻关系并清理离婚离线提示；`DIVORCE` 复用当前婚姻状态和 `UnMarry.txt` 离线通知链路解除夫妻关系；`CAPTURESAYING` 按参考语义开启聊天过滤；`CANCELMARRIAGERING` 复用当前 `DELMARRY` 逻辑清空配偶显示名。

2026-06-30 行为补齐：已把 `CHANGEWEATHER`、`CLEARITEMMAP`、`CHANGEMAPATTR`、`RESETMAPATTR`、`GETBACKUPGITEM`、`SAVEPASSWD` 接到 txt 原名解析和 NPC 动作分派。`CHANGEWEATHER` 复用当前地图昼夜标志并向同图玩家广播昼夜变化；`CLEARITEMMAP` 按地图、坐标、范围和可选物品名清理地面掉落并同步隐藏；`CHANGEMAPATTR` / `RESETMAPATTR` 复用现有 `SETMAPMODE` 地图属性链路；`GETBACKUPGITEM` 复用当前商人升级武器取回链路；`SAVEPASSWD` 复用当前仓库密码设置状态机与锁定逻辑。

2026-06-30 行为补齐：已把 `CLEARMISSION`、`MONPWR`、`CHANGEMONLEVEL`、`APPLYMONMISSION`、`APPLYMONEX` 接到 txt 原名解析和 NPC 动作分派。`CLEARMISSION` 复用当前任务怪标记和全局任务坐标状态清理；`MONPWR` 与 `CHANGEMONLEVEL` 按参考语义批量改写指定地图怪物的等级或基础能力倍率；`APPLYMONMISSION` 复用当前 `MOBPLACE` 任务怪刷出链路；`APPLYMONEX` 复用当前 `MONGENEX` 指定点范围刷怪链路。

2026-06-30 行为补齐：已把 `READVALUESQL`、`READSTRINGSQL`、`WRITEVALUESQL`、`INCVALUESQL`、`DECVALUESQL`、`UPDATEVALUESQL` 接到 txt 原名解析和 NPC 动作分派，并新增当前项目版 `ScriptSqlExecutor`。这组六条命令改用了未占用内部执行码 `566-571` 以避开旧 `OPENYBDEAL` / `QUERYYBSELL` / `QUERYYBDEAL` / `DELAYGOTO` 撞码；读类命令支持把标量结果写回脚本变量，写类命令复用当前 SQLite / MySQL 配置建立连接并执行非查询 SQL。

2026-06-30 行为补齐：已把 `CREATENPC`、`MOVENPC` 接到 txt 原名解析和 NPC 动作分派。当前项目版实现以脚本商人 NPC 为承接对象：`CREATENPC` 复用现有 `Merchant` 初始化、运行时注册和脚本加载链路创建动态商人；`MOVENPC` 复用当前对象查找和 `SpaceMove()` 地图迁移链路移动脚本 NPC。

2026-06-30 行为补齐：已把 `OPENUSERMARKET`、`SETTYPEUSERMARKET`、`CHECKSOLDITEMSUSERMARKET` 接到 txt 原名解析和 NPC 动作分派。`OPENUSERMARKET` 当前项目版语义映射到现有 `ScriptApi.OpenNpcMarketPanel` / `OpenNpcConsignPanel`，分别打开普通买卖面板或寄售窗口；`SETTYPEUSERMARKET` 把筛选类型写入脚本变量并接入 `QUERYYBSELL` / `QUERYYBDEAL` 查询过滤逻辑，能够真实影响寄售出售和待购买记录返回；`CHECKSOLDITEMSUSERMARKET` 当前项目版语义映射到既有 `QUERYYBSELL` / `QUERYYBDEAL` / `SelectSellDate()` 链路，查询玩家寄售中的出售记录、待购买记录或最近交易结果。

2026-06-30 核验补齐：已确认 `ADDNAMEDATETIMELIST`、`CLEARREMEMBER`、`SENDCENTERMSG`、`SENDCOLORMSG`、`SENDDELAYMSG`、`SETOFFTIMER`、`SETONTIMER`、`TAGMAPINFO`、`TAGMAPMOVE`、`GROUPMAPMOVE`、`GUILDMOVE`、`GUILDMAPMOVE`、`SETMASKED`、`RANDOMMOVE`、`GOHOME`、`OPENHOMEPAGE` 均已具备 txt 原名解析、NPC 动作分派和当前项目可承载实现；本轮只补迁移清单验收记录，不把 no-op 项计为真实业务实现。

2026-06-30 核验补齐：已确认 `KICKALL`、`KICKOFFLINE`、`SHOWEFFECT`、`ENABLESENDSAY`、`GETPOSENAME`、`GETOPPOSITEHUMNAME`、`ADDBLOCKIPLIST`、`CHANGEIPADDRESS`、`HORSERIDINGBAN`、`KILLSLAVENAME` 均已具备 txt 原名解析、NPC 动作分派和当前项目可承载实现；`GETOPPOSITEHUMNAME` 按参考引擎与 `GETPOSENAME` 共用取名实现。

2026-06-30 行为补齐：已修正 `CHANGESLAVENAMECOLOR` 的当前项目承接差异。原实现写入固定状态色 `m_boFixColor/m_nFixColorIdx`，不会按参考语义稳定改变召唤物名字色；本轮新增 `m_boScriptNameColor` 作为脚本指定怪物/宝宝名字色标记，并让 `CHANGESLAVENAMECOLOR`、`MONGENP`、`ReCallMobEx` 的显式名字色优先于默认宝宝等级色。

2026-06-30 核验补齐：已确认 `TAKEONITEM`、`GETUSERITEMNAME`、`TAKEOFFITEM`、`RECALLHUMAN`、`REGOTO`、`SENDMOVEMSG`、`TAKEMINE`、`TAKEITEMLIST`、`CANUSEITEM`、`CHANGEITEMDURA`、`CHANGEITEMVALUE`、`CHANGEHEARMSGCOLOR`、`CREATEGROUPFAIL`、`BINDBAGITEM`、`RANDOMUPGRADEITEM` 均已具备 txt 原名解析、NPC 动作分派和当前项目可承载实现；本轮额外接入参考别名 `AUTOTAKEONITEM` / `AUTOTAKEOFFITEM`。

2026-06-30 核验补齐：已确认 `LOCK`、`UNLOCK`、`OFFLINEPLAY`、`OPENBIGDIALOGBOX`、`CLOSEBIGDIALOGBOX`、`CHANGERECOMMENDGAMEGOLD`、`CHANGENEWSTATUS`、`CHANGEHUMABILITY`、`CHANGEUSEITEMSTARSLEVEL`、`CHANGEBAGITEMSTARSLEVEL`、`CLEARSTONEUPGRADE` 均已具备 txt 原名解析、NPC 动作分派和当前项目可承载实现。

2026-06-30 兼容补齐：已把 `ENABLECMD`、`ENTER_OK`、`ENTER_FAIL`、`MONADDITEM`、`CHANGEWEAPONATOM`、`CHANGEUSERNAME`、`SETGMEMAP`、`SETGMEPOINT`、`SETGMETIME`、`STARTNEWGME`、`FINISHGME`、`CONTINUEGME`、`SETGMEPLAYTIME`、`SETGMEPAUSETIME`、`SETGMELIMITUSER`、`SETEVENTMAP`、`RESETEVENTMAP`、`TESTREFINEPOINTS`、`TESTREFINEACCESSORIES`、`REFINEACCESSORIES`、`SETEVENTDAMAGE`、`SETITEMEVENT`、`REMOVEITEMEVENT`、`SNOW`、`GETDUELITEMS`、`PLAYSOUND`、`VIBRATION`、`GETCHALLENGEBAKITEM` 接到 txt 原名解析和 NPC 动作分派。该批命令在参考引擎中注册为 `no-op` 兼容命令，当前项目同步改用未占用内部执行码并落为空分派，不把它们计为真实业务功能实现。

2026-06-30 兼容补齐：已把 `STARTDAILYQUEST`、`CHECKDAILYQUEST`、`CHECKWEAPONATOM`、`CHECKWEAPONMCTYPE`、`CHECKREFINEITEM`、`HASWEAPONATOM`、`CANHAVESHOOTER`、`CHECKSHOOTER`、`CHECKSAVEDSHOOTER`、`CANCHARGESHOOTER`、`CHECKGMETERM`、`CHECKOPENGME`、`CHECKENTERGMEMAP`、`ONERROR`、`CHECKITEMLIMIT`、`CHECKITEMLIMITCOUNT`、`GETDUELMAP`、`CHECKMAPDUELING`、`CHECKHUMDUELING` 接到 txt 条件解析和 NPC 条件分派。该批条件在参考引擎中注册为 `unsupported`；后续已把每日任务、武器元素和炮台条件切回真实业务实现，仍缺少闭环的条件继续按失败兼容处理。

2026-06-30 边界复核：参考执行 `no-op` 兼容命令共 42 条，当前 `CHANGEITEMNEWADDVALUE` 已具备可承载的真实写入链路；其余 41 条仍只按参考空分派兼容处理。参考条件 `unsupported` 兼容命令共 21 条，当前 `CHECKITEMNEWADDVALUE` / `CHECKITEMNEWADDVALUECOUNT` 已具备可承载的真实判断链路。2026-07-01 已继续把每日任务、武器元素、炮台相关 no-op / unsupported 项切回真实实现；剩余空分派/失败兼容项不按真实业务迁移完成打勾。

2026-06-30 核验补齐：已逐项核验 `GIVESTATEITEM`、`SETITEMSTATE`、`ACTVARLIST`、`SORTHUMVARTOLIST`、`SORTHUMVARTOLISTEX`、`DUMMYLOGON`、`AILOGON`、`AILOGONEX`、`SETDUMMYCONFIGFILENAME`、`LOADDUMMYCONFIGFILE`、`DUMMYSTART`、`DUMMYSTOP`、`AISTART`、`AISTOP`、`DUMMYAUTOTARGET`、`AUTOUSEMAGIC`、`AUTOGOTOXY`、`GETCALLMOB`、`LINKPICKUPITEM` 的当前实现与参考语义。状态物品命令已落到物品状态掩码、背包发放、刷新和持久化；变量排序命令已落到 Envir 文件路径、在线人物变量聚合和排序写回；假人/AI 命令已落到 `AutoLoginRobotService`、`UsrEngn` AI 上线队列、活动假人批量启停/配置重载、自动锁目标、自动练技能和脚本自动寻路；召唤物叛变与拾取链接命令已落到玩家宝宝列表、拾取脚本上下文和对话物品 MakeIndex 承接。

2026-06-30 核验补齐：已逐项核验 `GIVEFOUNDRYITEM`、`SHOWFOUNDRYITEM`、`CHANGERANGEMONPOS`、`ADDRANDOMMAPGATE`、`DELRANDOMMAPGATE`、`GETRANDOMMAPGATE`、`GETMAPROUTEINFO`、`RECLAIMITEM`、`CHALLENGMAPMOVE`、`GOTOLABEL`、`GOTOLABELEX`、`HCALL`、`ADDGUILDNAMEDATELIST`、`DELGUILDNAMEDATELIST`、`GUILDMEMBERMAXLIMIT`、`SHOWRANKLEVLNAME`、`LOADROBOTCONFIG` 的当前实现与参考语义。铸造命令已落到配方展示、材料/成功率/背包检查和产物发放；随机地图门与路径查询已落到运行时 MapRoute 创建、删除、查询和变量回写；跨标签调用已落到队伍、行会、地图、范围和指定玩家脚本触发；行会日期名单、人数上限、称号显示和机器人脚本重载已落到当前配置、名单文件和 `RobotManage` 链路。

2026-06-30 行为补齐：已把 `SETAUTOGETEXP` 按参考语义接到自动泡点状态设置，时间、点数、安全区标记和地图名均支持脚本变量解析；安全区标记改为整数解析，避免脚本传入 `0` / `1` 一位参数时越界。

2026-06-30 参数解析补强：已对 `CREDITPOINT`、`CHANGEEXP`、`CHANGELEVEL`、`CHANGEPKPOINT`、`GAMEGOLD`、`GAMEPOINT`、`SKILLLEVEL`、`SETMEMBERLEVEL`、`SETMEMBERTYPE`、`AURAEPOINT`、`BUILDPOINT`、`GUILDCHIEFITEMCOUNT`、`FLOURISHPOINT`、`STABILITYPOINT`、`HUMANHP`、`HUMANMP`、`BONUSPOINT` 的操作符和数值参数使用脚本变量解析，并在缺参/非法操作符时返回脚本错误，避免直接索引异常；业务加减赋值规则保持原实现。

2026-07-03 命令迁移：已新增 `GOLDCOUNT` 为统一 TXT 动作命令，按四引擎语法 `GOLDCOUNT =|+|- 金币值` 操作玩家金币 `m_nGold`，范围限制为 0-2100000000，刷新金币显示并沿用金币日志审计；该命令不复用 `GAMEGOLD` 游戏币链路。

2026-07-03 命令迁移：已新增 `CALCPERCENT` 为统一 TXT 动作命令，按四引擎语法 `CalcPercent 值 百分比 结果变量` 计算 `值 * 百分比 / 100`，支持常量和脚本数值变量输入，并通过 `SetValValue` 写回数值变量；该命令不复用既有 `PERCENT` 的 `N1=(N2/N3)*100` 语义。

2026-07-03 命令迁移：已新增 `ADDCACHENAMELIST` 为统一 TXT 动作命令，按翎风缓存名单语义将当前玩家角色名加入 TXT 运行态内存名单缓存；该命令不复用 `ADDNAMELIST` 的磁盘名单写入链路，因此不会要求 `OprateOnDiskCmd.txt` 白名单，也不会直接落盘。

2026-07-03 命令迁移：已新增 `DELCACHENAMELIST` 为统一 TXT 动作命令，按翎风缓存名单语义将当前玩家角色名从 TXT 运行态内存名单缓存移除；该命令不复用 `DELNAMELIST` 的磁盘名单写入链路，因此不会要求 `OprateOnDiskCmd.txt` 白名单，也不会直接落盘。

2026-07-03 命令迁移：已新增 `CLEARCACHENAMELIST` 为统一 TXT 动作命令，按翎风缓存名单语义清空指定 TXT 运行态内存名单缓存；该命令不复用 `CLEARNAMELIST` 的磁盘名单清空链路，因此不会要求 `OprateOnDiskCmd.txt` 白名单，也不会直接落盘。

2026-07-03 命令迁移：已将 `ADDGUILD` 注册为统一 TXT 动作别名，桥接到现有 `BUILDGUILD` 解析码和 `ActionOfBuildGuild` 建会分派；四引擎语法 `AddGuild 行会名 Self` 会复用当前玩家为掌门的既有建会逻辑。

2026-07-03 命令迁移：已将 `ADDGUILDMEMBERCOUNT` 注册为统一 TXT 动作别名，桥接到现有 `GUILDMEMBERMAXLIMIT` 解析码和 `ActionOfGuildMemberMaxLimit` 行会人数上限分派；四引擎语法 `AddGuildMemberCount +/-/= 数量` 复用现有全局行会人数上限调整逻辑。

2026-07-04 命令迁移：已新增 `ADDHUMNEWVALUE` 为统一 TXT 动作命令，按四引擎语法 `AddHumNewValue 属性 +/-/= 值 [时间秒]` 写入当前玩家脚本隐藏元素属性槽，支持属性 `0..20`、变量展开、在线持续时间过期清理，并提供脚本值与装备 `btValue[0..]`/`DuraMax` 的合计读取入口；已补解析、元数据和运行态回归测试，具体元素战斗公式仍待后续按战斗模型接入。

2026-07-04 命令迁移：已新增 `ADDTOLIST` 为统一 TXT 动作命令，按翎风元素变量语法 `AddToList L$列表 值` 追加当前玩家脚本列表变量；值参数支持普通文本和变量展开，`<$STR(L$列表)>` 返回 `[a,b]`，`<$STR(L$列表[0])>` 与负下标可读取单项。已补解析、元数据和运行态回归测试；同族查询/插入/删除/排序命令继续按台账逐项迁移。

2026-07-04 命令迁移：已新增 `BAGITEMTOSTORAGE`、`BAGITEMTOSTORAGEIDX`、`BAGITEMTOSTORAGEMAKEINDEX`、`BAGITEMTOSTORAGEMAKEINDX` 为统一 TXT 动作命令，按四引擎语法将当前玩家背包物品放入普通仓或无限仓，并把实际存放数量写回变量。名称版支持带空格物品名和变量展开；Idx 版按 `wIndex` 匹配；MakeIndex/MakeIndx 版按唯一序列号匹配。普通仓复用现有 39 格容量和 `m_StorageItemList`/`StorageItems` 持久化链路；无限仓新增 `m_UnlimitedStorageItemList` 与 `THumInfoData.UnlimitedStorageItems`，复用 `TBL_Storages` 高位 `FLD_POSITION` 区间保存和回读。所有版本均复用禁存绑定/物品状态校验、背包删除通知和重量刷新，并补解析、元数据、普通仓仓满、无限仓保存快照和禁存状态回归测试。

2026-07-04 命令迁移：已新增 `CANCELHEROFORCEPEACEMODE` 为统一 TXT 动作命令，按四引擎语法 `CancelHeroForcePeaceMode 秒数` 解除当前玩家在线英雄的强制和平限制；正数秒写入主人运行态计时器并临时放开英雄 `m_boNoAttackMode`，到期后恢复命令前的强制和平状态，`0` 表示一直有效。受限英雄普通 AI 与旧客户端英雄合击校验均接入到期处理，并补解析、元数据、限时解除和到期恢复回归测试。

2026-07-03 命令迁移：已新增 `ADDMAXWEIGHT` 为统一 TXT 动作命令，按四引擎语法 `AddMaxWeight +/-/= 值` 调整玩家扩展背包最大重量，扩展值持久化到 `THumInfoData.nAddMaxBagWeight` 并在属性重算时叠加到 `m_WAbil.MaxWeight`；`<$AddMaxBW>` 返回扩展值，既有 `<$MAXBW>` 返回叠加后的总背包上限。

2026-07-03 命令迁移：已新增 `AUTOTAKEONITEMEX` 为统一 TXT 动作命令，按翎风语法 `AutoTakeOnItemEx 物品唯一ID 穿戴位置` 从玩家背包按 `TUserItem.MakeIndex` 定位物品，并复用现有玩家穿戴校验、绑定校验、装备互换、属性重算和外观刷新链路穿到指定装备位。

2026-07-03 命令迁移：已新增 `CHANGEBMZ` 为统一 TXT 动作命令，按四引擎语法 `ChangeBmz 新名字 原有名字` 修改当前玩家宝宝名；指定旧名时只改匹配宝宝，旧名为空时批量修改全部有效宝宝，并跳过附属英雄和非本玩家召唤物。

2026-07-03 命令迁移：已新增 `CHANGEDRESSEFFECT` 为统一 TXT 动作命令，按四引擎语法 `ChangeDressEffect 效果编号` 写入玩家 `m_btDressEffType`，通过现有 `GetFeatureEx()` 与 `FeatureChanged()` 外观刷新链路下发衣服/翅膀效果。

2026-07-04 命令迁移：已新增 `CHANGEAPPR` 为统一 TXT 动作命令，按四引擎语法 `changeAppr appr 时间(秒)` 给当前玩家建立临时怪物外观覆盖；通过 `FeatureChanged()` 下发怪物 `appr` feature，正数秒到期恢复人物外观，`0` 秒立即恢复。

2026-07-04 命令迁移：已新增 `CHANGEDAMAGEVALUE` 为统一 TXT 动作命令，并兼容 `Pet.ChangeDamageValue` 前缀写法；按四引擎语法 `ChangeDamageValue 类型 +/-/= 值` 在宝宝物理攻击/受击伤害上下文中改写当前伤害，类型 `0` 为固定值、类型 `1` 为百分比，非法类型、操作符、负值或缺少宝宝伤害上下文时按脚本动作错误处理。
2026-07-04 变量迁移：已新增 `<$H.LOYALPOINT>` 英雄忠诚度变量，`GetVariableText` 和 `GetMovDataHumanInfoValue` 均可读取；优先返回在线附属英雄 `m_nHeroLoyalPoint`，无在线英雄时回退受限英雄快照 `nLoyalPoint`，无英雄时返回 `0`。已补变量大小写和快照回退回归测试。

2026-07-04 变量迁移：已新增 `<$H.PKPOINT>` / `<$HEROPKPOINT>` 英雄 PK 点变量，`GetVariableText` 和 `GetMovDataHumanInfoValue` 均可读取；优先返回在线附属英雄 `m_nPkPoint`，无在线英雄时回退受限英雄快照 `nPKPoint`，无英雄时返回 `0`。已补大小写、英雄自身上下文、`MOV` 读取和快照回退回归测试。

2026-07-03 命令迁移：已新增 `CHANGEHEROJOB` 为统一 TXT 动作命令，按四引擎语法 `ChangeHeroJob 职业(0,1,2)` 修改当前玩家在线附属英雄职业，复用英雄能力刷新并同步受限英雄快照持久化链路。

2026-07-03 命令迁移：已新增 `CHANGEHEROLEVEL` 为统一 TXT 动作命令，按四引擎语法 `ChangeHeroLevel 操作符(+ - =) 级别(1-65535)` 调整当前玩家在线附属英雄等级，复用英雄能力刷新并同步受限英雄快照持久化链路。

2026-07-03 命令迁移：已新增 `CHANGEHEROPKPOINT` 为统一 TXT 动作命令，按四引擎语法 `ChangeHeroPkPoint + 100` 调整当前玩家在线附属英雄 PK 值；受限英雄快照同步新增 `nPKPoint` 字段，保证封存/重登后英雄 PK 值可恢复。

2026-06-30 参数解析补强：已对单值比较类条件 `CHECKBONUSPOINT` / `CHECKBONUS`、`CHECKEXP`、`CHECKGUILDFLOURISHPOINT`、`CHECKGUILDCHIEFITEMCOUNT`、`CHECKGUILDAURAEPOINT`、`CHECKGUILDBUILDPOINT`、`CHECKGUILDSTABILITYPOINT`、`CHECKGAMEGOLD`、`CHECKGAMEPOINT`、`CHECKGAMEGLORY`、`CASTLECHANGEDAY`、`CASTLEWARDAY`、`CHECKLEVELEX`、`CHECKMARRYCOUNT`、`CHECKMEMBERLEVEL`、`CHECKMEMBERTYPE`、`CHECKPOSELEVEL`、`CHECKSLAVECOUNT`、`CHECKCASTLEGOLD`、`CHECKCONTRIBUTION`、`CHECKCREDITPOINT`、`ONLINELONGMIN`、`CHECKONLINEPLAYCOUNT`、`PASSWORDERRORCOUNT` 的比较符和数值参数使用统一解析；支持脚本变量和 `>=` / `<=` / `!=` 等比较符，缺参/非法比较符返回脚本错误。

2026-06-30 参数解析补强：已对范围比较类条件 `CHECKHP`、`CHECKMP`、`CHECKDC`、`CHECKMC`、`CHECKSC` 的最小/最大比较符和值参数使用统一解析；支持脚本变量和 `>=` / `<=` / `!=` 等比较符，缺参/非法比较符返回脚本错误，避免旧实现直接索引 `sParam1[2]` 导致短参数越界。

2026-06-30 参数解析与语义补强：已对 `ISHIGH`、`CHECKITEMADDVALUE`、`CHECKGROUPCLASS`、`CHECKRANGEMONCOUNT` / `CHECKRANGEMONCOUNTEX`、`CHECKRENEWLEVEL`、`CHECKSLAVELEVEL`、`CHECKNAMEDATELIST`、`CHECKMAPHUMANCOUNT`、`CHECKMAPMONCOUNT` 的比较符、数量参数、可选怪物名和日期天数接入统一解析；同时恢复 `CHECKNAMEDATELIST` 的日期天数计算和变量回写，避免注释掉日期解析后永远落入 `int.MaxValue` 比较。

2026-07-01 行为补齐：已按参考 `TryNormalizeLegacyPrefixedCommand` / `TryResolvePrefixedTarget` 语义接通旧脚本前缀目标命令。解析入口会把 `H.GIVE`、`H.CheckJob`、`<$STR(S6)>.GAMEGOLD` 等写法剥离为真实命令并保存前缀目标；NPC 条件/动作分派会按前缀把命令临时派发到当前玩家、附属英雄、师徒/队伍玩家、宝宝玩家、ObjectId 或在线角色名目标，避免旧脚本中英雄/变量指定玩家命令落到错误对象。已同步补齐参考别名 `TAKEON -> TAKEONITEM`，支撑现有 `H.TakeOn` 脚本装备链路；本项只表示前缀目标分派能力完成，不表示全部执行/条件业务实现已完成。

2026-07-01 数据兼容别名补齐：已把当前实际 txt 脚本使用的 `CHECKHEROONLINE` 接到既有 `CHECKHEROGROUP` 条件链路，复用当前附属英雄在线/快照判断，支撑假人英雄火龙逻辑继续执行；该兼容名不改变参考条件清单统计。

2026-07-01 解析兼容补强：已让 txt 脚本加载器忽略单独的 `{` / `}` 块包裹行，避免 `QuestDiary` 旧脚本首尾块标记在 `#ACT` 段内被误当成未知动作命令并输出脚本错误；`{Quest ...}` / `{~Quest ...}` 任务块语义保持原处理。

2026-07-01 实际数据命令补强：已把当前 `DataAssets/Envir/QuestDiary/游戏登陆/登陆脚本.txt` 中实际出现的 `ADDLINELIST` 接入 txt 原名解析、NPC 动作分派和名单文本追加实现，复用 Envir 路径解析、变量替换与磁盘命令权限检查，用于记录 GM 登录行；对应删除命令 `DELLINELIST` 保持原实现。该项为当前数据中的真实命令缺口，不属于参考 no-op / unsupported 完成项。

2026-07-01 当前数据块扫描复核：按 `#IF` / `#ACT` / `#ELSEACT` 等脚本块状态扫描当前 `DataAssets/Envir`，实际动作命令 85 种、条件命令 54 种；剩余参考 `no-op` 执行兼容命令和 `unsupported` 条件兼容命令均未在当前动作/条件块中命中。粗略文本扫描命中的 `CHECKUSERDATE` 位于 `#IF` 条件态，已由真实名单日期条件实现承接；`#CALL`、`#AUTORUN`、`#SAY`、`#ELSESAY` 属于脚本结构段，`H.*`、`TAKEON`、`CHECKHEROONLINE`、`READRANDOMLINE`、`SETSCTIMER`、`KILLSCTIMER`、`OFFLINEPLAYEX` 等当前实际别名/前缀写法均已由解析入口或前缀目标分派承接。该结论只说明当前数据链路不再依赖剩余兼容空分派/失败项，不代表参考 413/230 全量业务实现可打勾。

2026-07-01 可复现扫描脚本补齐：已新增 `src/GameSvr/Scripting/Update-TxtScriptCommandUsage.ps1` 生成 `src/GameSvr/Scripting/TxtScriptCommandUsage.md`，扫描当前运行资产 `src/GameSvr/DataAssets/Envir` 下的 `MapQuest_def`、`Market_Def`、`Npc_Def`、`QuestDiary`、`Robot_def`，只统计 `#IF` / `#ACT` / `#ELSEACT` 脚本块首个英文命令 token。当前结果：扫描文件 540 个、含脚本块文件 135 个、动作命令 92 种 / 7395 次、条件命令 56 种 / 1856 次；剩余参考 `no-op` 动作和 `unsupported` 条件均为 0 命中。该报告用于当前数据链路复核，不代表参考 413/230 全量业务实现完成。

2026-07-01 当前数据兼容命中扫描补强：`Update-TxtScriptCommandUsage.ps1` 已把执行态 `CHECKUSERDATE` 纳入剩余 `no-op` 动作命中检测，并新增命中位置明细与 `-FailOnCompatibilityHits` 校验开关。按新口径重新生成 `TxtScriptCommandUsage.md` 后，当前运行资产仍为剩余 `no-op` 动作 0 种 / 0 次、`unsupported` 条件 0 种 / 0 次；条件态 `CHECKUSERDATE` 仍由真实名单日期判断承接，执行态未在当前 `#ACT` 块中命中。该结论只证明当前数据链路没有实际依赖剩余兼容占位，不代表全量 413/230 业务实现完成。

2026-07-01 当前数据兼容命中扫描口径补强：`Update-TxtScriptCommandUsage.ps1` 已按运行时前缀目标解析规则，在兼容命中检测时剥离最后一个 `.` 前缀后的有效命令名，同时高频统计表继续保留 `H.GIVE`、`<$STR(S6)>.GAMEGOLD` 等原始 token。带 `-FailOnCompatibilityHits` 重新扫描当前运行资产后，剩余 `no-op` 动作和 `unsupported` 条件仍均为 0 命中；该结论只证明当前数据未实际走到剩余兼容占位，不代表这些兼容项已完成真实业务迁移。

2026-07-01 当前数据变量前缀命令扫描补强：`Update-TxtScriptCommandUsage.ps1` 已不再跳过 `<$STR(...)>.COMMAND` 形式的动作行，当前扫描把充值/鲜花脚本中的 29 次变量前缀目标动作纳入统计，动作命令变为 101 种 / 7424 次；按有效命令名聚合后，剩余 `no-op` 动作和 `unsupported` 条件仍为 0 命中。该项只补强审计门禁，不表示剩余兼容项已完成真实业务迁移。

2026-07-01 当前数据解析/分派门禁补强：`Update-TxtScriptCommandUsage.ps1` 已新增 `-FailOnUnwiredCommands`，按运行时有效命令名聚合当前脚本块命令，并交叉校验 `ScriptSystem` 解析映射与 `NormNpc.GotoLable` NPC 分派 case。按新门禁扫描当前运行资产后，未接动作命令 0 种 / 0 次、未接条件命令 0 种 / 0 次；该结论只说明当前数据命令没有解析/分派缺口，不代表剩余 no-op / unsupported 兼容项已完成真实业务闭环。

2026-07-01 条件错误分支和参考无业务语义项迁移：已为 NPC 脚本错误建立最近错误上下文，`ScriptActionError` / `ScriptConditionError` 会按玩家记录命令名、错误类型、参数和 NPC 位置，`ONERROR` 条件可按最近错误、指定命令、`ALL` / `ERROR` / `IF` / `ACT` 过滤判断，并可把错误文本写回脚本变量；默认命中后清理上下文，`KEEP` 可保留用于后续分支，`@标签` 参数仅作为脚本分支位置提示，不当作命令过滤。执行态 `CHECKUSERDATE` 已复核为参考引擎 no-op 且当前项目无独立执行业务语义，条件态 `CHECKUSERDATE` 仍由日期名单判断真实承接；扫描统计已把执行态归类为“参考无业务语义”，只观测命中，不再计入剩余 no-op 迁移缺口。

2026-07-01 最终收口门禁：当前运行时剩余参考 `no-op` 动作缺口已归零，执行态 `CHECKUSERDATE` 作为参考无业务语义单独统计；剩余参考 `unsupported` 条件缺口已归零。`NormNpc` 中仅用于迁移期的 `ScriptReferenceNoOpAction` 空分派兼容分支和 `ScriptReferenceUnsupportedCondition` 失败兼容分支已删除，当前 NPC 分派不再依赖安全 no-op 或安全失败占位。`Update-TxtScriptCommandUsage.ps1 -FailOnCompatibilityHits -FailOnUnwiredCommands` 继续作为当前数据门禁，报告保留剩余 no-op / unsupported 命中表用于证明为 0；`TxtScriptCommandComparison.md` 的 `参考兼容` 列仍只表示参考引擎注册状态，不再等同当前迁移缺口。

2026-06-30 别名补齐：已把参考 `ScriptParsers.AddExecutionAlias` 中尚未进入当前解析入口的执行别名补到现有真实实现：`CHANGENATIONCREDIT -> CHANGERECOMMENDGAMEGOLD`、`READRANDOMLINE` / `GETRANDOMLINETEXT -> READRANDOMSTR`、`SETSCTIMER -> SETONTIMER`、`KILLSCTIMER -> SETOFFTIMER`、`CHANGEGUILDMEMBERMAXLIMITCOUNT -> GUILDMEMBERMAXLIMIT`、`MOVEMONTOPOS -> CHANGERANGEMONPOS`、`CHANGEITEMADDVALUE -> CHANGEITEMVALUE`、`GETITEMADDVALUE -> GETDLGITEMVALUE`、`CHANGEITEMNAMECOLOR -> CHANGEITEMS`、`SETITEMBIND -> BINDBAGITEM`、`SORTVARTOLIST -> ACTVARLIST`、`MAKEPOSION` / `MAKEPOISON -> CHANGENEWSTATUS`；2026-07-01 已继续补齐 `GAMEDIAMOND -> GAMEGOLD`、`GAMEGIRD -> GAMEPOINT`、`GAMEGLORY -> CHANGERECOMMENDGAMEGOLD`，其中 `GAMEGIRD` 已在当前回收脚本中实际使用。2026-07-03 已确认 `SETITEMBIND -> BINDBAGITEM` 作为统一 TXT 动作别名注册到 `M2Share.nSC_BINDBAGITEM` / `ActionOfBindBagItem` 分派，并补解析回归测试。2026-07-03 已确认 `CHANGEITEMNAMECOLOR -> CHANGEITEMS` 作为统一 TXT 动作别名注册到 `M2Share.nSC_CHANGEITEMS` / `ActionOfChangeItems` 两参数名字色分派，并补解析回归测试。2026-07-03 已确认 `CHANGEITEMADDVALUE -> CHANGEITEMVALUE` 作为统一 TXT 动作别名注册到 `M2Share.nSC_CHANGEITEMVALUE` / `ActionOfChangeItemValue` 分派，并补解析回归测试。2026-07-03 已确认 `SORTVARTOLIST -> ACTVARLIST` 作为统一 TXT 动作别名注册到 `M2Share.nSC_ACTVARLIST` / `ActionOfActVarList` 变量文件排序分派，并补解析回归测试。2026-07-03 已确认 `ADDTOCASTLEWARLIST` 作为统一 TXT 动作原名注册到 `M2Share.nSC_PROPOSECASTLEWAR` / `ActionOfProposeCastleWar` 加入攻城列表分派，并补解析回归测试。2026-07-03 已确认 `ADDATTACKSABUKALL` 作为统一 TXT 动作原名注册到 `M2Share.nSC_PROPOSECASTLEWAR` / `ActionOfProposeCastleWar` 所有行会即时攻城分派，并补解析回归测试。2026-07-03 已确认 `GUILDNOTICEMSG -> SENDCOLORMSG` 作为统一 TXT 动作别名注册到 `M2Share.nSC_SENDCOLORMSG` / `ActionOfSendColorMsg` 彩色消息分派，并补解析回归测试。2026-07-03 已确认 `SETSCTIMER -> SETONTIMER`、`KILLSCTIMER -> SETOFFTIMER` 作为统一 TXT 动作别名注册到个人定时器分派，并补解析回归测试。

2026-07-03 已确认 `GETRANDOMLINETEXT` / `READRANDOMLINE -> READRANDOMSTR` 作为统一 TXT 动作别名注册到 `M2Share.nSC_READRANDOMSTR` / `ActionOfReadRandomStr` 分派，并补齐 `<$STR(Sx)>` / `$STR(Sx)` / `Sx` 目标变量、随机行、正数指定行、负数倒数行和绝对路径标志兼容，已补解析、别名元数据和运行态回归测试。

2026-07-03 已确认 `MAKEPOSION` / `MAKEPOISON -> CHANGENEWSTATUS` 作为统一 TXT 动作别名注册到 `M2Share.nSC_CHANGENEWSTATUS` / `ActionOfChangeNewStatus` 分派，按当前 `MakePosion` 状态链路支持绿毒、红毒、麻痹状态类型、秒数和威力，并补解析、别名元数据和运行态回归测试。

2026-07-03 已确认 `MOVEMAPPLAY -> MOVETOGMEMAP` 作为统一 TXT 动作别名注册到 `M2Share.nSC_MOVETOGMEMAP` 分派，两参以上由 `NormNpc.GotoLable` 转入 `ActionOfMapMover` 源地图在线玩家批量移动链路，并补解析和别名元数据回归测试。

2026-07-03 已确认 `DELMAPROUTE -> CLEARPATH` 作为统一 TXT 动作别名注册到 `M2Share.nSC_CLEARPATH` / `ActionOfClearPath` 分派，按动态链接标示 `1-65535` 删除已登记地图动态链接，并补解析和别名元数据回归测试。

2026-07-03 已完成 `COPYFILE` 统一 TXT 动作迁移：新增 `M2Share.nSC_COPYFILE`、原名解析、`NormNpc.GotoLable` 分派和 `ActionOfCopyFile` 文件复制逻辑，支持源文件、目标文件、目标父目录自动创建和第三参 `1` 表示目标已存在不覆盖，并补解析、元数据和运行态回归测试。

2026-07-03 已完成 `DELTEXTLISTLINE` 统一 TXT 动作迁移：新增 `M2Share.nSC_DELTEXTLISTLINE`、原名解析、`NormNpc.GotoLable` 分派和 `ActionOfDelTextListLine` 按 0 基行号删除文本行逻辑，支持绝对路径标志，并补解析、元数据和运行态回归测试。

2026-07-03 已完成 `GETTEXTLINECOUNT` 统一 TXT 动作迁移：新增 `M2Share.nSC_GETTEXTLINECOUNT`、原名解析、`NormNpc.GotoLable` 分派和 `ActionOfGetTextLineCount` 文本行数读取逻辑，支持相对 Envir 路径和原始绝对路径，将文件总行数写回保存变量，并补解析、元数据和运行态回归测试。

2026-07-03 已完成 `INSERTLINE` 统一 TXT 动作迁移：新增 `M2Share.nSC_INSERTLINE`、原名解析、`NormNpc.GotoLable` 分派和 `ActionOfInsertLine` 文本指定行插入逻辑，支持 0 基行号、文件不存在失败、带空格内容合并和绝对路径标志，并补解析、元数据和运行态回归测试。

2026-07-03 已完成 `GETCACHERANDOMTEXT` 统一 TXT 动作迁移：新增 `M2Share.nSC_GETCACHERANDOMTEXT`、原名解析、`NormNpc.GotoLable` 分派和 `ActionOfGetCacheRandomText` 文本文件缓存读取逻辑，支持相对 Envir 路径和原始绝对路径、1 基指定行、随机行和保存变量写回，并补解析、元数据和运行态回归测试。

2026-07-03 已完成 `GETRANDOMTEXT` 统一 TXT 动作复核：保留既有 `M2Share.nSC_GETRANDOMTEXT`、原名解析和 `ActionOfGetRandomText` 分派，按来源同 `GETCACHERANDOMTEXT` 用法补齐原始绝对路径、1 基指定行、随机行和 `<$STR(Sx)>`/`Sx` 保存变量写回，并新增元数据、解析和运行态回归测试。

2026-07-03 已完成 `CHECKTEXTLIST` 统一 TXT 条件复核：保留既有 `M2Share.nSC_CHECKTEXTLIST`、原名解析和 `ConditionOfCheckTextList` 分派，按来源补齐 `文件名 + 检测字符串1 + 检测字符串2 + 是否绝对路径 + 是否区分大小写` 语法、双字符串空白字段匹配和 `''`/`""` 空字符串2，保留旧 `检测字符串 + 文件名` 参数顺序兜底，并新增元数据、解析和运行态回归测试。

2026-07-03 已完成 `ADDTEXTLIST` 统一 TXT 动作复核：保留既有 `M2Share.nSC_ADDTEXTLIST`、原名解析和 `ActionOfAddTextList` 分派，按来源补齐尾参 `0/1` 绝对路径标志处理，多参数文本继续拼接写入且不再把路径标志写入文本内容，并新增元数据、解析和运行态回归测试。

2026-07-03 已完成 `DELTEXTLIST` 统一 TXT 动作复核：保留既有 `M2Share.nSC_DELTEXTLIST`、原名解析和 `ActionOfDelTextList` 分派，按来源补齐尾参 `0/1` 绝对路径标志处理，支持多参数文本拼接与 `''`/`""` 空字符串占位，删除时不再把路径标志并入匹配文本，并新增元数据、解析和运行态回归测试。

2026-07-03 已完成 `ADDTEXTLISTEX` 统一 TXT 动作复核：保留既有 `M2Share.nSC_ADDTEXTLISTEX`、原名解析和 `ActionOfAddTextListEx` 分派，按来源补齐 `路径 + 文本 + 行号 + 可选绝对路径标志` 语法，从尾部识别行号与路径标志，按 0 基行号写入指定行，避免把行号并入文本或把路径标志当作行号，并新增元数据、解析和运行态回归测试。

2026-07-03 已完成 `CLEARNAMELIST` 统一 TXT 动作复核：保留既有 `M2Share.nSC_CLEARNAMELIST`、原名解析和 `ActionOfClearNameList` 分派，按来源补齐 `文件名 + 可选绝对路径标志` 语法，尾参 `1` 时按当前绝对/相对路径直接清空目标文件，尾参为空或 `0` 时沿用 Envir/NPC 路径解析，并新增元数据、解析和运行态回归测试。

2026-07-03 已完成 `CREATEFILE` 统一 TXT 动作复核：保留既有 `M2Share.nSC_CREATEFILE`、原名解析和 `ActionOfCreateFile` 分派，按来源确认 `文件名称` 创建在 Envir 目录中，自动创建父目录、已有文件不覆盖内容，并新增元数据、解析和运行态回归测试。

2026-07-03 已完成 `CHECKCONTAINSTEXTLIST` 统一 TXT 条件复核：保留既有 `M2Share.nSC_CHECKCONTAINSTEXTLIST`、原名解析和 `ConditionOfCheCkContAinsTextList` 分派，按来源确认 `文件名 + 字符串` 语法，目标字符串支持变量解析，逐行检测文件行是否包含目标字符串且大小写不敏感，并将元数据状态修正为原生命令已实现，`CHECKCACHECONTAINSTEXTLIST` 继续作为别名指向该入口。

2026-07-03 已完成 `FORCEDIRECTORIES` 统一 TXT 动作复核：保留既有 `M2Share.nSC_FORCEDIRECTORIES`、原名解析和 `ActionOfForceDirectories` 分派，按来源确认 `目录` 参数在 Envir 路径下递归创建目录，兼容前导反斜杠写法，并新增元数据、解析和运行态回归测试。

2026-07-03 已完成 `ADDNAMELIST`/`DELNAMELIST` 统一 TXT 动作复核：保留既有 `M2Share.nADDNAMELIST`、`M2Share.nDELNAMELIST`、原名解析和 NPC 分派前的 `OprateOnDiskCmd.txt` 白名单校验，按来源确认 `NameList.txt` 参数使用当前人物名增删名单文件，补齐父目录创建、大小写不敏感去重/删除，并新增元数据、解析和运行态回归测试。

2026-07-03 已完成 `ADDACCOUNTLIST`/`DELACCOUNTLIST`、`ADDIPLIST`/`DELIPLIST`、`ADDGUILDLIST`/`DELGUILDLIST` 统一 TXT 动作复核：保留既有原名解析、历史命令编号和 NPC 分派前 `OprateOnDiskCmd.txt` 白名单校验，确认账号、IP 和行会名分别复用名单增删 helper 写入对应列表文件，并新增元数据和解析回归测试；名单 helper 的落盘、去重、删除和父目录创建由同轮运行态测试覆盖。

2026-07-03 已完成 `WRITELINE` 统一 TXT 动作迁移：新增 `M2Share.nSC_WRITELINE`、原名解析、`NormNpc.GotoLable` 分派和 `ActionOfWriteLine` 文本指定行替换/追加逻辑；按来源支持 0 基行号、文件不存在失败、行号越界追加到末尾、带空格内容和尾参 `1` 绝对路径标志，保存后失效文本行缓存，并补解析、元数据、写后缓存刷新和运行态回归测试。

2026-07-03 已完成 `TEXTSPLIT` 统一 TXT 动作迁移：新增 `M2Share.nSC_TEXTSPLIT`、原名解析、`NormNpc.GotoLable` 分派和 `ActionOfTextSplit` 字符串分割写回逻辑；按来源 `分割符 + 源字符串 + 首个保存变量 + 数量保存变量` 支持字面值或变量源文本、从固定首变量开始递增写入分段结果、固定 `N1` 或 `N$名称` 命名数量变量写回，并补 `<$STR(N$名称)>` 读取、解析、元数据和运行态回归测试。

2026-07-03 已完成 `GETINTERVAL` 统一 TXT 动作迁移：新增 `M2Share.nSC_GETINTERVAL`、原名解析、`NormNpc.GotoLable` 分派和 `ActionOfGetInterval` 时间差计算写回逻辑；按来源支持 `<$DATETIME>` 当前时间、`yyyy-M-d,HH:mm:ss` 及常见日期时间格式解析，按年/月完整日历间隔与周/天/时/分/秒截断间隔写回固定或命名脚本变量，并补解析、元数据和运行态回归测试。

2026-07-03 已完成 `GETSTRINGPOSEX` / `CACHEGETSTRINGPOSEX` 统一 TXT 迁移：新增 `M2Share.nSC_GETSTRINGPOSEX`、`M2Share.nSC_CACHEGETSTRINGPOSEX`、动作/条件原名解析和 `NormNpc.GotoLable` 分派；共用文本查找写回逻辑支持相对/绝对路径、检测字符变量替换、默认包含匹配、尾参 `1` 完全匹配，命中时写回 0 基行号与整行内容，未命中写回 `9999999` 和空文本，缓存版复用文本行缓存，并补解析、元数据、真假分支和运行态缓存回归测试。

2026-07-03 已完成 `GETLISTSTRING` 统一 TXT 动作复核：保留现有 `M2Share.nSC_GETLISTSTRING`、原名解析和 `ActionOfGetListString` 分派，补齐来源语义中的 0 基行号读取、变量2可选、双变量按 `:` 分割写回、尾参 `0/1` 绝对路径标志和变量名归一化处理，并新增元数据、解析和运行态回归测试。

2026-07-03 已完成 `GETSTRINGPOS` 统一 TXT 动作复核：保留现有 `M2Share.nSC_GETSTRINGPOS`、原名解析和 `ActionOfGetStringPos` 分派，按来源补齐尾参 `0/1` 绝对路径标志处理，检测字符串由中间参数合并且不再把路径标志混入匹配文本，继续将列表位置写入 `N0`、未命中写入 `9999999`，并新增元数据、解析和运行态回归测试。

2026-07-03 已完成 `CACHEEXCHANGELINETEXT` 统一 TXT 动作迁移：新增 `M2Share.nSC_CACHEEXCHANGELINETEXT`、原名解析、`NormNpc.GotoLable` 分派和 `ActionOfCacheExchangeLineText` 缓存文本行交换逻辑；按来源 `文件名 + 行数1 + 变量1 + 行数2 + 变量2` 语义支持正数 1 基指定行、负数倒数行，交换文件两行后刷新文本行缓存并将交换后的行值写回脚本变量，已补解析、元数据和运行态缓存回归测试。

2026-07-03 已完成 `EXCHANGELINETEXT` 统一 TXT 动作迁移：新增 `M2Share.nSC_EXCHANGELINETEXT`、原名解析、`NormNpc.GotoLable` 分派和 `ActionOfExchangeLineText` 文本行交换逻辑；按来源 `文件名 + 行数1 + 变量1 + 行数2 + 变量2` 语义支持正数 1 基指定行、负数倒数行，交换文件两行后将交换后的行值写回脚本变量，并补解析、元数据和运行态回归测试。

2026-07-03 已完成 `DELCONFIGFILEITEM` 统一 TXT 动作迁移：新增 `M2Share.nSC_DELCONFIGFILEITEM`、原名解析、`NormNpc.GotoLable` 分派和 `ActionOfDelConfigFileItem` INI 配置项删除逻辑；`SystemModule.Common.ConfFile` 增加 `RemoveKey` 以复用现有编码检测、节/键大小写不敏感读取和保存链路，并补解析、元数据和运行态回归测试。

2026-07-03 已完成 `DELCONFIGFILESECTION` 统一 TXT 动作迁移：新增 `M2Share.nSC_DELCONFIGFILESECTION`、原名解析、`NormNpc.GotoLable` 分派和 `ActionOfDelConfigFileSection` INI 配置节删除逻辑；`SystemModule.Common.ConfFile` 增加 `RemoveSection` 以复用现有编码检测、节名大小写不敏感读取和保存链路，并补解析、元数据和运行态回归测试。

2026-07-03 已完成 `READCONFIGFILEITEM` 统一 TXT 动作迁移：新增 `M2Share.nSC_READCONFIGFILEITEM`、原名解析、`NormNpc.GotoLable` 分派和 `ActionOfReadConfigFileItem` INI 配置项读取逻辑；复用 `SystemModule.Common.ConfFile` 编码检测和节/键大小写不敏感读取链路，支持相对 Envir 路径、原始绝对路径、可选默认值、尾参 `1` 绝对路径标志和保存变量写回，并补解析、元数据和运行态回归测试。

2026-07-03 已完成 `WRITECONFIGFILEITEM` 统一 TXT 动作迁移：新增 `M2Share.nSC_WRITECONFIGFILEITEM`、原名解析、`NormNpc.GotoLable` 分派和 `ActionOfWriteConfigFileItem` INI 配置项写入逻辑；复用 `SystemModule.Common.ConfFile` 编码保持和保存链路，支持相对 Envir 路径、原始绝对路径、带空格写入值、尾参 `1` 绝对路径标志和自动创建父目录，并补解析、元数据和运行态回归测试。

2026-07-03 已完成 `READCACHECONFIGFILEITEM` 统一 TXT 动作迁移：新增 `M2Share.nSC_READCACHECONFIGFILEITEM`、原名解析、`NormNpc.GotoLable` 分派和 `ActionOfReadCacheConfigFileItem` INI 配置项缓存读取逻辑；按文件 `LastWriteTimeUtc + Length` 缓存 `ConfFile` 并在文件变化后自动重载，支持相对 Envir 路径、原始绝对路径、可选默认值、尾参 `1` 绝对路径标志和保存变量写回，并补解析、元数据和运行态回归测试。

2026-07-03 已完成 `WRITECACHECONFIGFILEITEM` 统一 TXT 动作迁移：新增 `M2Share.nSC_WRITECACHECONFIGFILEITEM`、原名解析、`NormNpc.GotoLable` 分派和 `ActionOfWriteCacheConfigFileItem` INI 配置项缓存写入逻辑；写入同一份缓存 `ConfFile` 并保存到磁盘，保存后刷新文件 `LastWriteTimeUtc + Length` 元数据，支持相对 Envir 路径、原始绝对路径、带空格写入值、尾参 `1` 绝对路径标志和自动创建父目录，并补解析、元数据和写后缓存读取回归测试。

2026-07-03 已完成 `DELCACHECONFIGFILEITEM` 统一 TXT 动作迁移：新增 `M2Share.nSC_DELCACHECONFIGFILEITEM`、原名解析、`NormNpc.GotoLable` 分派和 `ActionOfDelCacheConfigFileItem` INI 配置项缓存删除逻辑；支持相对 Envir 路径、原始绝对路径和尾参 `1` 绝对路径标志，按 `文件名 + 节名 + 键名` 删除目标键，保存后刷新 `ConfFile` 缓存元数据，并补解析、元数据和运行态回归测试。

2026-07-03 已完成 `DELCACHECONFIGFILESECTION` 统一 TXT 动作迁移：新增 `M2Share.nSC_DELCACHECONFIGFILESECTION`、原名解析、`NormNpc.GotoLable` 分派和 `ActionOfDelCacheConfigFileSection` INI 配置节缓存删除逻辑；支持相对 Envir 路径、原始绝对路径和尾参 `1` 绝对路径标志，按 `文件名 + 节名` 删除目标节，保存后刷新 `ConfFile` 缓存元数据，并补解析、元数据和运行态回归测试。
2026-07-03 已完成 `CLEARVAR` 统一 TXT 动作迁移：新增 `M2Share.nSC_CLEARVAR`、原名解析、`NormNpc.GotoLable` 分派和 `ActionOfClearVar` 连续变量清空逻辑；按 `起始变量 + 数量` 在同一变量段内清空，数值变量置 `0`、字符串变量置空，并补解析、元数据和运行态回归测试。
2026-07-03 已完成 `CLEARVARP` 统一 TXT 动作迁移：新增 `M2Share.nSC_CLEARVARP`、原名解析、`NormNpc.GotoLable` 分派和 `ActionOfClearVarP` P 变量清空逻辑；按来源无参语法清空当前玩家 `P0-P99`，并补解析、元数据和运行态回归测试。
2026-07-03 已完成 `CLOSEMERCHANTBIGDLG` 统一 TXT 动作桥接：注册为 `CLOSEBIGDIALOGBOX` 的 TXT 动作别名，解析到 `M2Share.nSC_CLOSEBIGDIALOGBOX` 和 `ActionOfCloseBigDialogBox` 分派，关闭当前玩家脚本大对话框状态并下发商人对话关闭消息，已补解析、元数据和运行态回归测试。

2026-07-03 已完成 `REALIVE` 统一 TXT 动作迁移：新增 `M2Share.nSC_REALIVE`、原名解析、`NormNpc.GotoLable` 分派和 `ActionOfRealive` 当前玩家复活逻辑；按来源无参语法复活当前 `PlayObject`，补满 HP、清理死亡/幽灵状态，并复用现有 `TBaseObject.ReAlive()` 复活广播与 `@PLAYREVIVE` 回调链路，已补解析、元数据和运行态回归测试。

2026-06-30 行为补齐：已把非 no-op 执行命令 `MONRECALL`、`HORSECALL`、`KILLHORSE` 从空分派接到当前项目可承载实现。`MONRECALL` 复用 `RECALLMOB` 的宝宝召唤、叛变时间和名字变色链路；2026-06-30 已继续对齐参考参数解析，支持怪物名、等级、叛变时间、自动变色、固定颜色使用脚本变量并修复一位颜色参数越界风险；`HORSECALL` 按参考语义在已佩戴马牌时设置骑乘状态、刷新外观并触发 `@OnHorse`；`KILLHORSE` 按参考语义下马、刷新外观并触发 `@OffHorse`，不删除马牌或改变坐骑类型。

### 执行器清单缺口（0）
- 参考执行命令 413/413 已具备原名解析和 NPC 动作分派。

### 剩余执行兼容边界说明
- 参考 `ExecutionProcessingSys.RegisterNoOpCompatibilityCommands` 中注册的 `no-op` 执行兼容命令共 42 条，参考引擎本身没有真实业务执行实现。
- 执行态 `CHECKUSERDATE` 已复核为参考无业务语义：当前保持空动作、输出一次性可观测日志，并从剩余 no-op 迁移缺口中剥离；真实日期名单判断仍由条件态 `CHECKUSERDATE` 承接。
- `CHANGEITEMNEWADDVALUE` 虽在参考 `no-op` 表中，但当前项目已接通 `TUserItem.btValue[0..13]` / `DuraMax` 的真实写入；因当前物品结构仍无完整 32 项元素/扩展字段承载，不按全量元素属性迁移口径打勾。
- 决斗物品返还和挑战备份物返还已由 `DuelChallengeRuntimeService` 承接为进程内运行态；不跨进程恢复，也不伪造数据库持久化。
- 2026-07-01 决斗和挑战返还迁移：`GETDUELITEMS` / `GETCHALLENGEBAKITEM` 已从参考 `no-op` 空分派切回真实执行码 `609` / `612`，由 `DuelChallengeRuntimeService` 管理进程内决斗奖池、挑战备份物品、胜负结束和返还清理。`GETDUELITEMS 物品名 数量 [地图]` 会从当前玩家背包扣押物品并登记到当前或指定地图决斗奖池，`GETDUELITEMS 物品名 数量 [地图] MAKE` 可登记由标准物品生成的奖励，无参或 `CLAIM` 则领取已结算奖池。`CHALLENGMAPMOVE 地图 X Y [备份物品名] [数量]` 会在传送前登记挑战态并可从背包扣押备份物品，`GETCHALLENGEBAKITEM`、死亡失败、离开挑战地图和下线都会返还备份物品。物品返还优先放入背包并刷新客户端，背包满时掉落在玩家脚下并写入 `[DuelChallenge]` 日志；状态限定为服务器进程内运行态，不伪造跨进程或数据库持久化。
- 2026-07-01 命令启停和对话确认迁移：`ENABLECMD` 已接通玩家级 NPC 命令标签启停状态，支持 `ENABLECMD @标签 0/1`、`ENABLECMD 0/1 @标签`、`ON/OFF` 等布尔写法，`*`/`ALL` 可作为全量门禁，并通过 `TBL_CHARACTER.FLD_ScriptCommandState` 文本快照持久化禁用标签集合。NPC 按钮点击会在 `LableIsCanJmp` 和外跳分派前检查门禁；被禁用时记录最近一次确认失败上下文并尝试进入 `@ENTER_FAIL`。`ENTER_OK` / `ENTER_FAIL` 会根据最近一次 NPC 命令选择成功或失败上下文，跳转到参数指定标签；无参数时默认分别尝试 `@ENTER_OK` / `@ENTER_FAIL`，用于当前 NPC 对话确认分支。
- 2026-07-01 每日任务迁移：`RANDSETDAILYQUEST` 已接通随机任务池，支持默认槽位单候选、`槽位 候选...`、逗号/分号/竖线/空白分隔候选和 `起始-结束` 范围候选；玩家每日记录按服务器本地日期 `yyyyMMdd` 重置，保存所选任务、状态和时间戳，并通过 `TBL_CHARACTER.FLD_DailyQuestState` 文本快照持久化。`STARTDAILYQUEST` 会把当前槽位任务置为 started 并同步 `QuestUnitOpen`，`CHECKDAILYQUEST` 会同步 `QuestUnit` 完成位后判断 none/assigned/started/completed 状态。
- 2026-07-01 角色外观颜色迁移：`HAIRCOLOR` / `WEARCOLOR` 已新增独立发色和衣服颜色运行态字段、`THumInfoData` 序列化字段、`TBL_CHARACTER.FLD_HairColor` / `FLD_WearColor` 数据库迁移与保存读取链路，并通过 `RM_APPEARANCECOLORCHANGED` / `SM_APPEARANCECOLORCHANGED` 刷新客户端；`HAIRRNDCOL` 复用发色字段，默认 0..15 随机，支持脚本参数范围随机。
- 2026-07-01 怪物携带物品迁移：`MONADDITEM` 已从参考 `no-op` 空分派切回真实执行码 `130`。完整参数为 `MONADDITEM 地图 X Y 范围 怪物名 物品名 [数量]`，在指定地图坐标范围内筛选未死亡、非幽灵、非召唤物且非 NPC/守卫的怪物；怪物名支持 `*` / `ALL` 全匹配，也支持 `|` 或 `,` 分隔多个名称。兼容简写 `MONADDITEM 怪物名 物品名 [数量]` 会在当前玩家地图按距离玩家最近的匹配怪物挂接物品，`MONADDITEM 地图 怪物名 物品名 [数量]` 会在指定地图按引擎怪物列表首个匹配目标挂接。生成物品复用标准物品复制、怪物掉落耐久随机化和现有随机极品逻辑，加入目标怪物 `m_ItemList`；怪物死亡时沿用 `ScatterBagItems` 通过 `DropItemDown` 散落。地图、坐标、怪物、物品或数量非法时输出脚本错误日志，不再静默按空分派吞掉。
- 2026-07-01 武器元素迁移：`TUserItem` 已新增 `WeaponAtomType`、`WeaponAtomPower`、`WeaponMagicType` 承载字段，并通过 protobuf、`TBL_ITEM` / `TBL_Storages` v13 迁移、保存读取、数据库往返自检、受限英雄快照、NPC 邮件包裹、活动奖励和复制构造保留元素状态。`CHANGEWEAPONATOM` 已从参考 `no-op` 空分派切回真实执行码 `132`，支持 `CHANGEWEAPONATOM 元素类型 操作符 数值 [魔法类型]` 默认当前武器，也支持 `CHANGEWEAPONATOM 选择器 元素类型 操作符 数值 [魔法类型]` 和无操作符的赋值简写；操作符为 `=` / `+` / `-`，元素类型支持 `NONE`、`FIRE`、`ICE`、`LIGHTNING`、`WIND`、`HOLY`、`DARK`、`PHANTOM` 或 `0..255` 数值，数值为 `0` 或元素类型为 `0` 时清除元素。写入后下发 `SendUpdateItem`，装备位触发能力和外观刷新；现有客户端物品包没有独立元素显示字段，本次不扩展客户端包结构。
- 2026-07-01 在线改名迁移：`CHANGEUSERNAME` 已从参考 `no-op` 空分派切回真实执行码 `141`。当前项目版语义限定为在线当前玩家改名，支持 `CHANGEUSERNAME 新名字`，也兼容 `CHANGEUSERNAME 当前名字 新名字`，第二种会校验旧名必须匹配当前在线对象，避免离线或跨玩家半改。事务边界覆盖数据库 `TBL_CHARACTER.FLD_CharName`、`TBL_HUMRECORD.FLD_CharName`、`TBL_ITEM.FLD_CHARNAME`、`TBL_CHARACTER_STATUS.FLD_CharName`，并同步 `TBL_CHARACTER.FLD_MasterName` / `FLD_DearName` 中引用旧名的师徒和夫妻关系；数据库改名经 DBSvr 协议执行，提交后刷新 DBSvr 角色聚合与角色列表快速索引，避免后续保存因旧索引走新增路径。GameSvr 会同步改写当前 pending save 队列和角色保存 journal 中的旧名快照；在线刷新、pending save 同步或行会成员文件写入失败时会反向回滚数据库和运行时快照。在线缓存会更新 `TPlayObject.m_sCharName`、夫妻/师徒在线引用、行会成员名和职位刷新，并通过 `RefShowName` / `RefRankInfo` 下发客户端名称/行会显示刷新。当前代码库未发现独立好友列表或排行表的持久化承载，日志侧记录 `[CHANGEUSERNAME] 旧名 -> 新名 PlayerId=...`，因此不伪造不存在的好友/排行迁移项。
- 2026-07-01 炮台系统迁移：`MAKESHOOTER` / `KILLSHOOTER` / `LEAVESHOOTER` / `CHARGESHOOTER` 已从参考 `no-op` 空分派切回真实执行码 `153` / `154` / `155` / `161`，并由 `ShooterRuntimeService` 管理运行态。炮台按玩家 ObjectId、角色名和脚本 key 建立归属，创建时调用 `UserEngine.RegenMonsterByName` 生成真实怪物对象、挂接当前或指定地图并刷新客户端；完整格式为 `MAKESHOOTER 怪物名 X Y 地图 [Key] [MaxCharge] [InitialCharge] [Saved]`，简写格式为 `MAKESHOOTER [Key] [怪物名] [MaxCharge] [InitialCharge] [Saved]`，默认怪物名为当前资产中已有掉落脚本对应的 `弓箭守卫`，脚本可显式指定实际怪物名。`KILLSHOOTER [Key]` 销毁并清运行态，`LEAVESHOOTER [Key] [SaveFlag]` 支持保存内存快照后移除地图对象，`CHARGESHOOTER [Key] [Amount] [GoldCost] [MaxCharge]` 支持充能上限和金币扣费。死亡、下线和地图传送会主动清理炮台；`LEAVESHOOTER key 1` 的保存态仅为运行期内存快照，支持 `CHECKSAVEDSHOOTER` 查询，但不会写数据库，也不会在进程重启后恢复，避免把未落地持久化的能力伪装为完整重登恢复。
- 2026-07-01 区域标记迁移：`SETAREAATTR` / `TESTFLAG` / `APPLYFLAG` / `PASTEFLAG` 已从参考 `no-op` 空分派切回真实执行码 `162` / `164` / `165` / `166`，并由 `AreaFlagRuntimeService` 管理运行期矩形地图格属性快照。`SETAREAATTR 地图 X Y 宽 高 属性 [Key] [Flag]` 会记录原始属性并写入 `MapCellinfo.Attribute`，属性支持 `0/Walk`、`1/HighWall`、`2/LowWall`；`TESTFLAG [Key]` 测试已保存快照，`TESTFLAG 地图 X Y 宽 高 [属性] [Key]` 可测试属性或捕获区域；`APPLYFLAG [Key] [属性|RESTORE]` 可重放快照、覆盖为指定属性或恢复原始属性；`PASTEFLAG SourceKey [地图] X Y [DestKey] [属性]` 可把源快照粘贴到目标坐标并建立目标快照。地图格修改立即影响 `CanWalk` / `CanWalkEx` / `IsValidCell` 等运行期通行判断；当前工程未发现客户端动态格子刷新协议或区域标记落盘规范，因此本能力限定为服务器进程内运行态，不跨进程恢复。
- 2026-07-01 GME 活动迁移：`SETGMEMAP` / `SETGMEPOINT` / `SETGMETIME` / `STARTNEWGME` / `FINISHGME` / `CONTINUEGME` / `SETGMEPLAYTIME` / `SETGMEPAUSETIME` / `SETGMELIMITUSER` 已从参考 `no-op` 空分派切回真实执行码 `200` / `201` / `209` / `202` / `204` / `205` / `206` / `207` / `208`，并由 `GmeRuntimeService` 管理默认或命名活动。活动状态包含地图、进入坐标、持续时间、游玩时间、暂停时间、人数限制、开启/暂停状态、开始/结束时间和已进入玩家集合，保存到 `Envir/RuntimeState/gme-state.json`，服务器重启后会恢复配置和开启状态。`MOVETOGMEMAP` 保留原两参数源地图批量移动语义；无目标地图参数时按 GME 活动进入点移动当前玩家，并计入人数限制。`CHECKGMETERM` 支持 `OPEN`、`PAUSED`、`TIME`、`PLAYTIME`、`PAUSETIME`、`LIMITUSER`、`USERCOUNT`、`REMAINING` 等字段比较，`CHECKOPENGME` 判断活动已开启且未暂停未过期，`CHECKENTERGMEMAP` 判断当前玩家是否可进入。
- 2026-07-01 事件地图和事件伤害迁移：`SETEVENTMAP` / `RESETEVENTMAP` / `SETEVENTDAMAGE` 已从参考 `no-op` 空分派切回真实执行码 `210` / `211` / `228`，并由 `EventMapRuntimeService` 管理事件地图、进入/离开标签和地图伤害规则。事件地图支持 `地图 [进入标签] [离开标签] [开关]` 与 `Key 地图 ...` 写法，玩家 `SpaceMove()` 成功跨地图后会按源地图离开标签、目标地图进入标签触发全局功能 NPC；未配置标签时只保留事件地图状态。事件伤害支持按地图配置 `PERCENT/RATE` 倍率、`ADD` 附加、`FIXED` 固定值和 `PHYSICAL` / `MAGIC` / `ALL` 范围，物理和魔法最终伤害结算后按受击者所在地图应用，`CLEAR` / `RESET` / `REMOVE` / `OFF` 可清理指定 key、地图或全部规则。状态保存到 `Envir/RuntimeState/event-map-state.json`；参考引擎本身没有更细的业务实现，当前不伪造客户端专用事件地图协议。
- 2026-07-04 宝宝物理伤害触发迁移：`@SlaveAttackDamage` / `@SlaveAttack` 已在宝宝造成物理伤害时触发，`@SlaveStruckDamage` / `@SlaveStruck` 已在宝宝受到物理伤害时触发；触发期间向主人玩家写入当前宝宝、目标和伤害值上下文，执行完成后恢复旧上下文并防止递归重入。`@SlaveMagicAttack` / `@SlaveMagicStruck` 尚未接入魔法伤害链路。
- 2026-07-01 首饰精炼和物品限制迁移：`TESTREFINEPOINTS` / `TESTREFINEACCESSORIES` / `REFINEACCESSORIES` 已从参考 `no-op` 空分派切回真实执行码 `220` / `222` / `223`，`CHECKREFINEITEM` / `CHECKITEMLIMIT` / `CHECKITEMLIMITCOUNT` 已从参考 `unsupported` 失败兼容切回真实条件码 `53` / `250` / `251`。首饰精炼复用当前 `TUserItem.btValue[0..13]`、`TBL_ITEM.FLD_VALUE0..13` 和 `GoodItem.ApplyUserItemInstanceParameters()` 的实例属性链路，支持项链、手镯、戒指、腰带、鞋子、宝石等装备槽，属性支持 `AC` / `MAC` / `DC` / `MC` / `SC` / `HIT` / `SPEED` 或数值索引，操作符支持 `=` / `+` / `-`；`REFINEACCESSORIES` 可追加背包材料名和数量，成功后扣除材料、刷新物品、人物能力和外观。`CHECKITEMLIMIT` / `CHECKITEMLIMITCOUNT` 使用 `Envir/CheckItemList.txt` 加载到 `M2Share.g_CheckItemList` 的规则，按物品名和一基 flag 列判断限制，数量条件统计玩家装备和背包中同名物品并支持标准比较符。
- 2026-07-01 脚本物品事件迁移：`SETITEMEVENT` / `REMOVEITEMEVENT` 已从参考 `no-op` 空分派切回真实执行码 `261` / `262`，并由 `ItemEventRuntimeService` 管理脚本物品事件注册表。事件状态保存到 `Envir/RuntimeState/item-event-state.json`，支持按 key、物品名、事件类型、地图、NPC、启用状态、触发上限和触发后移除规则保存；`REMOVEITEMEVENT` 可按 key、物品名或 `ALL` 移除并同步保存。触发入口已接入拾取、使用、穿戴、脱下、丢弃/销毁和地图事件格触碰，物品名支持 `*` / `ALL` / `ANY` 承接地图触碰等非物品场景；触发时向玩家上下文写入 `<$ITEMEVENTKEY>`、`<$ITEMEVENTNAME>`、`<$ITEMEVENTTYPE>`、`<$ITEMEVENTLABEL>`、`<$ITEMEVENTMAP>`、`<$ITEMEVENTNPC>`、`<$ITEMEVENTSOURCE>`、`<$ITEMEVENTMAKEINDEX>`，再调用目标 NPC 标签，NPC 缺省为功能 NPC。NPC 或标签触发失败时会输出 `[ItemEventRuntime] trigger failed` 日志，避免静默吞掉事件。
- 2026-07-01 天气、音效和震动迁移：`SNOW` / `PLAYSOUND` / `VIBRATION` 已从参考 `no-op` 空分派切回真实执行码 `608` / `610` / `611`。`SNOW` 由 `TMapFlag.boSnow` 承载地图雪状态，MapInfo 支持 `[SNOW]` 初始标志，脚本支持 `SNOW [地图] ON/OFF/0/1`，状态变化通过 `SM_DAYCHANGING.Series` 下发并在换图后刷新，从雪图离开时客户端会收到目标地图雪状态恢复。`PLAYSOUND` 通过历史兼容消息 `SM_PLAYSOUND=1110` 下发音效资源路径，支持 `SELF` / `MAP` / `ALL` / `RANGE` 范围、循环标志、播放次数和 `[PLAYSOUND]` 日志。`VIBRATION` 新增 `SM_VIBRATION=1111` / `RM_VIBRATION=10085`，下发强度、时长、次数和文本负载，支持同样的范围广播和 `[VIBRATION]` 日志。
- 2026-07-01 二次边界复核：已按剩余兼容项逐组检索当前运行时代码。天气、音效和震动已于本轮接通运行期状态和消息下发；决斗/挑战返还已补齐进程内状态、物品扣押/返还、胜负清理和条件判断，不再列为剩余兼容边界。
- 2026-07-01 最终收口：当前已无剩余参考 `no-op` 动作分派兼容分支；参考无业务语义的执行态 `CHECKUSERDATE` 使用独立日志口径，不再计入迁移缺口。
- 2026-07-04 已完成 `INC` / `DEC` / `EQUAL` 已存在命令复核：三者均注册统一 TXT 元数据并保持原名解析/NPC 分派。`INC` 支持固定数值变量和 `<$STR(...)>` 变量展开加法；`DEC` 支持固定数值变量减法、字符串变量删除首个匹配文本和 GB2312 字节区间删除；`EQUAL` 支持 `NOT` 取反、数值变量比较和字符串变量字面量比较，同时收紧固定变量 token 识别，避免 `aaa` 被误识别为 `A0`。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `LARGE` 已存在命令复核：注册统一 TXT 条件元数据并保持原名解析/NPC 条件分派；来源 `large p10 49` 归入 #IF 数值大于比较语义，复用 `LargeData` 支持固定变量、数字字符串变量和 `<$STR(...)>` 参数展开，条件取反由入口统一处理。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `CHECK` 已存在条件复核：注册统一 TXT 条件元数据并保持原名解析/NPC 分派，个人标识检测支持单个标识、逗号列表、连续范围和 `<$STR(...)>` 变量展开，所有标识匹配期望 `0/非0` 时通过；`SET` 批量设置和 `<$FLAG(n)>` 变量仍保持单独待办。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `CHECKBONUSPOINT` 已存在条件复核：注册统一 TXT 条件元数据并保持原名解析/NPC 分派，旧名 `CHECKBONUS` 作为条件别名；当前玩家已使用附加点加未分配附加点合计值支持 `= > <` 和点数变量展开，已修正旧实现误取 NPC 自身附加点的问题。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `CHECKFOUNDRYITEM` 已存在条件复核：注册统一 TXT 条件元数据并保持原名解析/NPC 条件分派，按物品名参数检测 `MakeItem` 配方；配方元数据覆盖等级、性别、职业、个人标识、任务和工具耐久，材料检查覆盖背包物品数量、材料耐久与金币等资源。已修正变量物品名被二次变量解析清空的问题，并补解析、元数据和运行态回归测试；`GIVEFOUNDRYITEM`、`SHOWFOUNDRYITEM`、`<$ShowItem>` 仍单独待办。
- 2026-07-04 已完成 `CHECKGAMEGOLD` 已存在条件复核：保持原名解析、`M2Share.nSC_CHECKGAMEGOLD` 和 `ConditionOfCheckGameGold` 分派，按当前玩家 `m_nGameGold` 游戏币/元宝余额比较；支持 `= > < >= <= !=` 比较符和值参数变量展开，`NOT`/`!` 取反由条件入口统一处理。已补解析、元数据和运行态回归测试；`CHECKGAMEDIAMOND` 别名项仍单独保留已完成。
- 2026-07-04 已完成 `CHECKGOLD` 已存在条件复核：注册统一 TXT 条件元数据并保持原名解析/NPC 分派，按当前玩家 `m_nGold` 金币余额执行单参数 `>=` 检测；金额支持脚本变量展开，非法或负数参数按条件错误失败处理，`NOT`/`!` 取反由条件入口统一处理。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `CHECKGUILDAURAEPOINT` 已存在条件复核：注册统一 TXT 条件元数据并保持原名解析/NPC 分派，按当前玩家所属行会 `Aurae` 人气度执行比较；支持 `= > < >= <= !=` 比较符和值参数变量展开，无行会时失败，`NOT`/`!` 取反由条件入口统一处理。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `CHECKGUILDBUILDPOINT` 已存在条件复核：注册统一 TXT 条件元数据并保持原名解析/NPC 分派，按当前玩家所属行会 `BuildPoint` 建筑度执行比较；支持 `= > < >= <= !=` 比较符和值参数变量展开，无行会时失败，`NOT`/`!` 取反由条件入口统一处理。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `CHECKGUILDFLOURISHPOINT` 已存在条件复核：注册统一 TXT 条件元数据并保持原名解析/NPC 分派，按当前玩家所属行会 `Flourishing` 繁荣度执行比较；支持 `= > < >= <= !=` 比较符和值参数变量展开，无行会时失败，`NOT`/`!` 取反由条件入口统一处理。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `CHECKGUILDSTABILITYPOINT` 已存在条件复核：注册统一 TXT 条件元数据并保持原名解析/NPC 分派，按当前玩家所属行会 `Stability` 安定度执行比较；支持 `= > < >= <= !=` 比较符和值参数变量展开，无行会时失败，`NOT`/`!` 取反由条件入口统一处理。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `CHECKHEROLOYAL` 条件命令迁移：新增统一 TXT 原名解析、`M2Share.nSC_CHECKHEROLOYAL`、NPC 条件分派和 `ConditionOfCheckHeroLoyal`；优先读取在线附属英雄忠诚度，离线时回退受限英雄快照 `nLoyalPoint`，支持比较符和值变量展开以及 `NOT`/`!` 取反。已补解析、元数据、在线英雄和快照回退回归测试。
- 2026-07-04 已完成 `CHECKGROUPMEMBERCOUNT` 条件命令桥接：注册统一 TXT 条件别名到 `CHECKGROUPCOUNT` / `M2Share.nSC_CHECKGROUPCOUNT`，复用队伍队长 `m_GroupMembers.Count` 比较语义，支持比较符和值变量展开、队员上下文和 `NOT`/`!` 取反。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `CHECKHUMINRANGE` 条件命令桥接：注册统一 TXT 条件别名到 `CHECKINMAPRANGE` / `M2Share.nSC_CHECKINMAPRANGE`，复用当前玩家地图坐标范围判断，支持地图名、坐标和范围变量展开以及 `NOT`/`!` 取反。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `CHECKOFFLINE` 条件命令桥接：注册统一 TXT 条件别名到 `ISOFFLINEMODE` / `M2Share.nSC_ISOFFLINEMODE`，修正旧解析误落 `OFFLINE` 动作码的问题，按当前玩家 `m_boOffLineFlag` 判断离线挂机状态并支持 `NOT`/`!` 取反。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `CHECKMAGICNAME` 条件命令桥接：注册统一 TXT 条件别名到 `CHECKMAGIC` / `M2Share.nSC_CHECKMAGIC`，复用当前玩家技能表存在判断，支持技能名、技能 ID 和变量展开以及 `NOT`/`!` 取反。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `CHECKONHORSE` 条件命令桥接：注册统一 TXT 条件别名到 `CHECKRIDING` / `M2Share.nSC_CHECKRIDING`，复用当前玩家 `m_boOnHorse` 骑乘状态判断，支持 `NOT`/`!` 取反。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `CHECKLUCKPOINT` 条件命令迁移和 `CHECKLUCKPOINTY` 别名桥接：新增统一 TXT 原名解析、`M2Share.nSC_CHECKLUCKPOINT`、NPC 条件分派和 `ConditionOfCheckLuckPoint`；按当前玩家 `m_nLuck` 幸运值比较，支持比较符、数量变量展开、单参数按 `>=` 比较以及 `NOT`/`!` 取反。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `CHECKSTRINGLENGTH` 条件命令桥接：注册统一 TXT 条件别名到 `CHECKTEXTLENGTH` / `M2Share.nSC_CHECKTEXTLENGTH`，复用脚本文本长度比较，非 ASCII 字符按 2 位计，支持文本变量、比较符、长度变量和 `NOT`/`!` 取反。已补解析、元数据和运行态回归测试；`TEXTLENGTH` / `TEXTLENGTHW` 动作命令仍单独待办。
- 2026-07-04 已完成 `CHECKUPGRADECOUNT` 条件命令桥接：注册统一 TXT 条件别名到 `CHECKITEMUPGRADECOUNT` / `M2Share.nSC_CHECKUSEITEMSTARSLEVEL`，复用装备位三参数星级比较分支，按 `btValue[9]` 检测星星数量，支持位置/数量变量和 `NOT`/`!` 取反。已补解析、元数据和运行态回归测试；`H.CHECKUPGRADECOUNT`、`GETUPGRADECOUNT` 和 `<$UPGRADECOUNT>` 仍单独待办。
- 2026-07-04 已完成 `CHECKUNDERWAR` 条件命令桥接：注册统一 TXT 条件别名到 `ISUNDERWAR` / `M2Share.nSC_ISUNDERWAR`，复用城堡攻城状态检测，按城堡名称、城堡索引或当前攻城区域解析 `TUserCastle.m_boUnderWar`，支持城堡名变量和 `NOT`/`!` 取反。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `HAIRSTYLE` 动作命令复核：注册统一 TXT 动作元数据，保留原名解析和 `M2Share.nSC_HAIRSTYLE` / `ActionOfChangeHairStyle` 分派；单参数发型值支持变量展开，合法范围 `0..127`，写入当前玩家 `m_btHair` 并刷新外观，越界值保持原发型不变。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `GUILDAURAEPOINT` 动作命令复核：注册统一 TXT 动作元数据，保留原名解析和 `M2Share.nSC_AURAEPOINT` / `ActionOfGuildAuraePoint` 分派；按当前玩家所属行会调整 `Aurae` 人气度，支持 `= + -` 控制符与变量展开，加法封顶、减法归零，无行会时仅提示不改值。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `GUILDBUILDPOINT` 动作命令复核：注册统一 TXT 动作元数据，保留原名解析和 `M2Share.nSC_BUILDPOINT` / `ActionOfGuildBuildPoint` 分派；按当前玩家所属行会调整 `BuildPoint` 建筑度，支持 `= + -` 控制符与变量展开，加法封顶、减法归零，无行会时仅提示不改值。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `GUILDFLOURISHPOINT` 动作命令复核：注册统一 TXT 动作元数据，保留原名解析和 `M2Share.nSC_FLOURISHPOINT` / `ActionOfGuildFlourishPoint` 分派；按当前玩家所属行会调整 `Flourishing` 繁荣度，支持 `= + -` 控制符与变量展开，加法封顶、减法归零，无行会时仅提示不改值。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `GUILDSTABILITYPOINT` 动作命令复核：注册统一 TXT 动作元数据，保留原名解析和 `M2Share.nSC_STABILITYPOINT` / `ActionOfGuildstabilityPoint` 分派；按当前玩家所属行会调整 `Stability` 安定度，支持 `= + -` 控制符与变量展开，加法封顶、减法归零，无行会时仅提示不改值。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `GUILDMAPMOVE` 动作命令复核：注册统一 TXT 动作元数据，保留原名解析和 `M2Share.nSC_GUILDMAPMOVE` / `ActionOfGuildMapMove` 分派；按行会掌门在线行会成员列表执行地图/X/Y传送，支持参数变量展开、最低等级可省略默认 0、死亡/幽灵成员过滤和成员去重。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `GUILDMOVE` 动作命令复核：注册统一 TXT 动作元数据，保留原名解析和 `M2Share.nSC_GUILDMOVE` / `ActionOfGuildMove` 分派；按行会掌门在线行会成员列表执行目标地图随机传送，支持地图和最低等级参数变量展开、最低等级可省略默认 0、死亡/幽灵成员过滤和成员去重。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `GUILDWAR` 动作命令复核：注册统一 TXT 动作元数据，保留原名解析和 `M2Share.nSC_GUILDWAR` / `ActionOfGuildWar` 分派；按目标行会名变量解析，要求当前玩家为本行会掌门且主服务器执行，校验目标行会存在、非本行会、非联盟行会和金币申请费用后，建立双方行会战争状态并广播跨服行会刷新消息。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `HUMANHP` 动作命令复核：注册统一 TXT 动作元数据，保留原名解析和 `M2Share.nSC_HUMANHP` / `ActionOfHumanHP` 分派；支持 `= + -` 控制符和值变量展开，按当前玩家 `m_WAbil.HP` 调整，减法归零、加法按 `MaxHP` 封顶，并修正大数加血 `ushort` 溢出和提示当前 HP 值。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `HUMANMP` 动作命令复核：注册统一 TXT 动作元数据，保留原名解析和 `M2Share.nSC_HUMANMP` / `ActionOfHumanMP` 分派；支持 `= + -` 控制符、数值/延时/执行次数/比例值变量展开，比例值按 `MaxMP` 的百分比、千分比、万分比换算，执行次数为空或 0 保持旧模式执行一次，延时参数通过对象延迟消息队列调度，并修正大数加蓝 `ushort` 溢出、当前 MP 刷新和提示当前 MP 值。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `ISDUPMODE` 条件命令复核：注册统一 TXT 条件元数据，保留原名解析、`M2Share.nSC_ISDUPMODE` 和 `ConditionOfIsDupMode` 分派；参数为空或 0 时检测当前坐标所有可见存活移动对象是否重叠，参数 1 时仅统计玩家对象，支持参数变量展开和 `NOT`/`!` 取反。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `ISGROUPMASTER` 条件命令复核：注册统一 TXT 条件元数据，保留原名解析和 `M2Share.nSC_ISGROUPMASTER` 分派，并将内联判断收敛为 `ConditionOfIsGroupMaster`；当前玩家存在组队归属且 `m_GroupOwner` 指向自身时通过，普通队员和未组队玩家不通过，支持 `NOT`/`!` 取反。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `ISGUILDMASTER` 条件命令复核：注册统一 TXT 条件元数据，保留原名解析、`M2Share.nSC_ISGUILDMASTER` 和 `ConditionOfCheckIsGuildMaster` 分派；当前玩家有行会且 `m_nGuildRankNo == 1` 时通过，普通成员和无行会玩家不通过，支持 `NOT`/`!` 取反。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `ISONMAP` 条件命令复核：注册统一 TXT 条件元数据，保留 `ISONMAP` / `CHECKISONMAP` 原名解析并统一到 `M2Share.nSC_CHECKISONMAP` 和 `ConditionOfCheckIsOnMap` 分派；地图参数支持 `<$...>` 占位符和裸变量名展开，按当前玩家地图名、地图文件名及当前地图环境名不区分大小写匹配，支持 `NOT`/`!` 取反。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `KICK` 动作命令复核：注册统一 TXT 动作元数据，保留原名解析、`M2Share.nSC_KICK` 和 `ActionOfKick` 分派；参数为空或 0 时按踢下线处理并清除离线挂机状态，参数 1 时按小退/软关闭处理，参数支持变量展开。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `KICKOFFLINE` 动作命令复核：注册统一 TXT 动作元数据，保留原名解析、`M2Share.nSC_KICKOFFLINE` 和 `ActionOfKickOffline` 分派；无参数执行时仅踢出离线挂机且非 AI 玩家，清除离线挂机标记和踢离线 tick，并设置 kick/reconnect/soft 标志；正常在线玩家与 AI 玩家保持不变。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `KILL` 动作命令复核：注册统一 TXT 动作元数据，保留原名解析、`M2Share.nSC_KILL` 和 `ActionOfKill` 分派；兼容 GeeM2 `KILL 0` 和四引擎 `1..4` 模式，`1`/`0` 为不显示凶手信息，`2` 为不掉物品且不显示凶手信息，`3` 为显示 NPC 凶手，`4` 为不掉物品且显示 NPC 凶手；清尸参数按来源对人物/英雄无效，仅校验 `0/1`，模式和清尸参数均支持变量展开。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `CHECKHEROONLINE` 条件命令迁移：从旧 `CHECKHEROGROUP` 别名中拆出独立统一 TXT 原名解析、`M2Share.nSC_CHECKHEROONLINE`、NPC 条件分派和 `ConditionOfCheckHeroOnline`；仅在线附属英雄且未死亡/未幽灵时通过，不再把离线受限英雄快照判为在线，支持英雄自身上下文和 `NOT`/`!` 取反。已补解析、元数据、在线英雄和快照离线回归测试。
- 2026-07-04 已完成 `CHECKHAVEHERO` 条件命令桥接：注册统一 TXT 条件元数据到 `CHECKHEROGROUP` / `M2Share.nSC_CHECKHEROGROUP`，保留在线附属英雄或受限英雄快照存在判断，并同步注册 `HAVEHERO`、`HAVHERO` 历史写法；已补解析、元数据、在线英雄、快照、无英雄和 `NOT`/`!` 取反回归测试。
- 2026-07-04 已完成 `CHECKHEROJOB` 条件命令迁移：新增统一 TXT 原名解析、`M2Share.nSC_CHECKHEROJOB`、NPC 条件分派和 `ConditionOfCheckHeroJob`；职业名复用 `CHECKJOB` 解析，支持普通文本与脚本变量，优先检测在线附属英雄职业，离线时回退受限英雄快照 `btJob`，支持英雄自身上下文和 `NOT`/`!` 取反。已补解析、元数据、在线英雄和快照回退回归测试。
- 2026-07-04 已完成 `CHECKHEROLEVEL` 条件命令迁移：新增统一 TXT 原名解析、`M2Share.nSC_CHECKHEROLEVEL`、NPC 条件分派和 `ConditionOfCheckHeroLevel`；优先检测在线附属英雄等级，离线时回退受限英雄快照 `Abil.Level`，支持比较符和值变量展开、英雄自身上下文以及 `NOT`/`!` 取反。已补解析、元数据、在线英雄和快照回退回归测试。
- 2026-07-04 已完成 `CHECKHEROPKPOINT` 条件命令迁移：新增统一 TXT 原名解析、`M2Share.nSC_CHECKHEROPKPOINT`、NPC 条件分派和 `ConditionOfCheckHeroPkPoint`；优先检测在线附属英雄 PK 点，离线时回退受限英雄快照 `nPKPoint`，支持比较符和值变量展开以及 `NOT`/`!` 取反。已补解析、元数据、在线英雄和快照回退回归测试。
- 2026-07-04 已完成 `CHECKISMASTER` 已存在条件复核：修正 `CHECKISMASTER`/`CHECKPOSEISMASTER` 历史反置字符串映射，注册统一 TXT 条件元数据并保持原名解析/NPC 分派，按当前玩家 `m_sMasterName` 非空且 `m_boMaster` 为真判断自己是否已是师傅；`NOT`/`!` 取反由条件入口统一处理。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `CHECKITEM` 已存在条件复核：注册统一 TXT 条件元数据并保持原名解析/NPC 分派，按当前玩家背包物品数量检测；物品名和值参数支持变量展开，参数 3 非 0 时启用名称部分匹配，参数 4 为 1 时额外检测改名装备名称；物品名字面量按文本处理，避免被旧 `S/N` 变量规则二次误判。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `ADDBATCH` / `BATCHDELAY` / `BATCHMOVE` 已存在命令复核：三者均注册统一 TXT 元数据并保持原名解析/NPC 分派。`ADDBATCH` 支持变量展开后的地图名并记录当前批量延迟，空地图名报脚本错误；`BATCHDELAY` 支持变量展开后的秒数、拒绝负数并按秒转毫秒夹到 `int.MaxValue`；`BATCHMOVE` 空队列安全 no-op，按累积延迟发送 `RM_10155` 随机移动延时消息，执行后清空队列并重置批量延迟。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `ADDFUNITEMDURA` 已存在命令复核：注册统一 TXT 元数据并保持原名解析/NPC 分派，面向刚使用的限次函数物品 `m_StdModeFunItem` 增加耐久次数，支持无参默认加 1 次和变量展开次数参数，按物品最大耐久封顶；函数物品使用链路会在标签执行后刷新背包物品。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `ADDNAMEDATETIMELIST` 已存在命令复核：注册统一 TXT 元数据并保持原名解析/NPC 分派，按当前人物名写入 Envir 相对名单文件，支持天/时/分偏移、缺省 0、拒绝负数，并对已有未过期记录按原到期时间续期。已补解析、元数据和运行态文件写入/续期回归测试。
- 2026-07-04 已完成 `ADDSKILL` 已存在命令复核：注册统一 TXT 元数据并保持普通玩家 `ActionOfAddSkill` 分派，技能名支持普通文本和显式变量，等级支持变量展开并夹取到 `0..3`，已学技能不重复添加；英雄 `H.ADDSKILL` 和删除类技能命令仍单独待办。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `ADDUSERDATE` 已存在命令复核：注册统一 TXT 元数据并保持 `GotoLable_AddUseDateList` 分派，按当前人物名写入 Envir 相对会员日期名单，记录今日日期，大小写不敏感避免重复，缺失父目录会自动创建。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `AUTOADDGAMEGOLD` 已存在命令复核：注册统一 TXT 元数据并保持 `ActionOfAutoAddGameGold` 分派，来源用法通过前置 `PARAM1`/`PARAM2` 传入自动增加点数和间隔秒，同时兼容 `START 点数 秒数` 行内参数兜底；`STOP` 关闭自动增加，间隔秒转毫秒时封顶到 `int.MaxValue`。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `AUTOGOTOXY` 已存在命令复核：注册统一 TXT 元数据并保持 `ActionOfAutoGotoXY` 分派，按 `地图 X Y` 解析目标，只对假人设置同地图可走坐标的脚本自动寻路；运行态继续由 `RobotPlayObject.TryScriptAutoGoto` 推进。已补解析与元数据回归测试。
- 2026-07-04 已完成 `AUTOSUBGAMEGOLD` 已存在命令复核：注册统一 TXT 元数据并保持 `ActionOfAutoSubGameGold` 分派，来源用法通过前置 `PARAM1`/`PARAM2` 传入自动扣除点数和间隔秒，同时兼容 `START 点数 秒数` 行内参数兜底；`STOP` 关闭自动扣除，间隔秒转毫秒时封顶到 `int.MaxValue`。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `AUTOUSEMAGIC` 已存在命令复核：注册统一 TXT 元数据并保持 `ActionOfAutoUseMagic` 分派，支持技能名、技能 ID 和变量展开设置假人自动练功技能；间隔秒转毫秒并封顶到 `int.MaxValue`，0 秒停止自动练功，运行态继续由 `RobotPlayObject.TryAutoTrainMagic` 校验非挂机、无目标和已学技能。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `BONUSPOINT` 已存在命令复核：注册统一 TXT 元数据并保持 `ActionOfBonusPoint` 分派，支持 `=|+ 点数` 和变量展开调整未分配属性点；点数限制为 `0..1000`，`-` 与越界值按脚本错误处理且不改变点数。已补解析、元数据和运行态回归测试；`CHECKBONUSPOINT`、`RESTBONUSPOINT`、`USEBONUSPOINT` 仍单独待办。
- 2026-07-04 已完成 `BREAK` 已存在命令复核：注册统一 TXT 元数据并修正 `M2Share.nBREAK` 分派为立即中止当前动作列表；来源可选标签参数会被解析保留但不触发跳转，`RETURN` 继续复用该分派。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `BREAKTIMERECALL` 已存在命令复核：注册统一 TXT 元数据并保持 `M2Share.nBREAKTIMERECALL` 分派，执行时清除当前玩家延时移动状态且不中止后续动作。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `CALCVAR` 已存在命令复核：注册统一 TXT 元数据并保持 `ActionOfCalcVar` 分派，支持 `HUMAN/GUILD/GLOBAL/ACCOUNT` 作用域内已声明动态变量运算；整数变量支持 `= + - * /` 和除零错误，字符串变量支持 `= + -`、变量展开赋值/拼接/删除和空值赋值。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `CHANGEEXP` 已存在命令复核：注册统一 TXT 元数据并保持 `ActionOfChangeExp` 分派，支持 `= + -` 调整当前人物升级经验、变量展开、加法经验消息和最近获得经验记录、扣减归零与加法封顶。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `CHANGEGENDER` 已存在命令复核：注册统一 TXT 元数据并保持 `ActionOfChangeGender` 分派，支持变量展开后的 `0/1`、`男/女`、`Man/WoMan`、`Male/Female` 参数，非法值报脚本错误，执行后刷新玩家外观广播。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `CHANGEGUILDMASTER` 已存在命令复核：注册统一 TXT 元数据并保持 `ActionOfChangeGuildMaster` 分派，支持变量展开后的目标行会名或 `SELF`，将当前玩家设为目标行会掌门，处理旧行会成员迁移、目标旧掌门降级、在线成员刷新、行会文件和组服同步。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `CHANGEHEARMSGCOLOR` 已存在命令复核：注册统一 TXT 元数据并保持 `ActionOfChangeHearMsgColor` 分派，支持变量展开后的分钟数和 `0..255` 前景色，0 分钟关闭临时色并恢复默认，分钟数防止毫秒溢出。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `CHANGEITEMDURA` 已存在命令复核：注册统一 TXT 元数据并保持 `ActionOfChangeItemDura` 分派，支持变量展开后的装备/选中物品定位、`= + -` 操作符和 `0..65000` 边界；第 4 参数为空或 `0` 时修改当前持久，传 `1` 时修改最大持久并在当前持久超过新上限时回压。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `CHANGEJOB` 已存在命令复核：注册统一 TXT 元数据并保持 `ActionOfChangeJob` 分派，职业名支持普通文本与变量展开，兼容 `Warrior/Warr`、`Wizard`、`Taoist/Taos`，非法职业报脚本错误，变更后重算等级能力并发送升级刷新消息。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `CHANGELEVEL` 已存在命令复核：注册统一 TXT 元数据并保持 `ActionOfChangeLevel` 分派，支持变量展开、`= + -` 和等级数 `1..500`，加法按 `MAXUPLEVEL=500` 封顶，减法沿用扣减归零语义，变更后重算等级能力并发送升级刷新消息。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `CHANGEHEROLOYAL` 动作命令迁移：新增统一 TXT 原名解析、`M2Share.nSC_CHANGEHEROLOYAL`、NPC 动作分派和在线附属英雄忠诚度运行态；支持 `+/-/=` 和 `0..10000` 边界，变更后同步受限英雄快照，并为快照/数据库往返补 `nLoyalPoint` 持久化字段。已补解析、元数据、运行态和快照恢复回归测试。
- 2026-07-04 已完成 `CHANGEMODE` 已存在命令复核：注册统一 TXT 元数据并保持 `ActionOfChangeMode` 分派，支持变量展开后的模式 `1..3` 和二参 `0/1` 显式关闭/开启，缺省开关时兼容旧脚本切换当前模式，非法模式或开关报脚本错误。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `CHANGENAMECOLOR` 已存在命令复核：注册统一 TXT 元数据并保持 `ActionOfChangeNameColor` 分派，支持变量展开后的颜色代码 `0..255`，执行后写入当前玩家名称颜色并刷新客户端，非法颜色报脚本错误。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `CHANGEPERMISSION` 已存在命令复核：注册统一 TXT 元数据并保持 `ActionOfChangePerMission` 分派，支持变量展开后的权限等级 `0..10`，执行后写入当前玩家权限，非法权限报脚本错误。已补解析、元数据和运行态回归测试。
- 2026-07-04 已完成 `CHANGEPKPOINT` 已存在命令复核：注册统一 TXT 元数据并保持 `ActionOfChangePkPoint` 分派，支持变量展开后的 `= + -` 操作符和非负 PK 点数，加法按 `int.MaxValue` 封顶，减法扣减归零，PK 等级变化时刷新名称颜色。已补解析、元数据和运行态回归测试。

### 已对齐的执行命令
- ENABLECMD（2026-07-01 已接通玩家级 NPC 命令标签启停门禁、最近选择上下文记录和 `FLD_ScriptCommandState` 持久化）
- ENTER_OK（2026-07-01 已接通最近一次 NPC 命令确认成功上下文的默认或指定标签跳转）
- ENTER_FAIL（2026-07-01 已接通最近一次 NPC 命令确认失败上下文的默认或指定标签跳转，并在禁用命令点击时尝试进入 `@ENTER_FAIL`）
- RANDSETDAILYQUEST（2026-07-01 已接通每日任务随机池选择、每日重置、玩家任务记录和 `FLD_DailyQuestState` 持久化）
- GIVESTATEITEM（2026-06-30 已核验按参考语义构建状态掩码、发放指定数量物品、写入状态表、刷新背包并持久化）
- SETITEMSTATE（2026-06-30 已核验按参考语义定位装备位/选中物品，支持清空、设置或按布尔参数开关状态位，并刷新装备显示）
- SENDCMD（2026-06-30 已按参考语义复用 `GMEXECUTE` 执行链，临时提升权限后执行脚本指定 GM 命令并恢复原权限）
- ADDBATCH（2026-07-04 已复核原名解析、`M2Share.nADDBATCH`、NPC 分派、变量展开地图名和当前批量延迟入队）
- BATCHDELAY（2026-07-04 已复核原名解析、`M2Share.nBATCHDELAY`、NPC 分派、变量展开秒数、负数错误和秒转毫秒边界）
- BATCHMOVE（2026-07-04 已复核原名解析、`M2Share.nBATCHMOVE`、NPC 分派、空队列 no-op、累积延时移动和执行后清空队列）
- INC（2026-07-04 已复核原名解析、`M2Share.nINC`、`IncInteger` 分派和固定数值变量/`<$STR(...)>` 变量展开加法）
- DEC（2026-07-04 已复核原名解析、`M2Share.nDEC`、`DecInteger` 分派、固定数值变量减法、字符串删除首个匹配文本和 GB2312 字节区间删除）
- CALCVAR（2026-07-04 已复核原名解析、`M2Share.nSC_CALCVAR`、`ActionOfCalcVar` 分派、动态变量整数/字符串运算、变量展开和空值赋值）
- CHANGEEXP（2026-07-04 已复核原名解析、`M2Share.nSC_CHANGEEXP`、`ActionOfChangeExp` 分派、`= + -` 当前经验调整、变量展开和封顶/归零边界）
- CHANGEGENDER（2026-07-04 已复核原名解析、`M2Share.nSC_CHANGEGENDER`、`ActionOfChangeGender` 分派、变量展开、数字/中英文性别参数和外观刷新）
- CHANGEDAMAGEVALUE / PET.CHANGEDAMAGEVALUE（2026-07-04 已接入统一 TXT 原名解析、`M2Share.nSC_CHANGEDAMAGEVALUE`、NPC 分派、宝宝物理伤害上下文和固定值/百分比伤害改写）
- CHANGEHEROLOYAL（2026-07-04 已接入统一 TXT 原名解析、`M2Share.nSC_CHANGEHEROLOYAL`、NPC 分派、在线附属英雄忠诚度 `+/-/=` 调整、`0..10000` 边界和受限英雄快照持久化）
- INCFAME（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和当前玩家声望增加，映射到 `m_btCreditPoint`）
- DECFAME（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和当前玩家声望减少，映射到 `m_btCreditPoint`）
- SETFAME（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和当前玩家声望设置，映射到 `m_btCreditPoint`）
- MOVETOGMEMAP（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和源地图在线玩家批量移动，并保留 `MOVEMAPPLAY` 别名）
- MAPMOVER（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和源地图在线玩家批量移动）
- MAKEHEALZONE（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和脚本治疗区事件）
- MAKEDAMAGEZONE（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和脚本伤害区事件）
- CLEARZONE（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和脚本区域事件范围清理）
- BUILDGUILD（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和脚本直建行会）
- GUILDWAR（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和行会战申请扣费流程）
- DISSOLUTIONGUILD（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和行会解散广播）
- RETURN（2026-06-30 已按参考语义接到当前 `BREAK` 动作分派，中止当前脚本动作执行）
- PROPOSECASTLEWAR / ADDTOCASTLEWARLIST / ADDATTACKSABUKALL（2026-06-30 已按参考语义接通原名解析、原始命令名保留、NPC 动作分派、指定城堡/行会/开战天数报名、空行会/`*` 全行会报名和所有行会即时攻城报名）
- FINISHCASTLEWAR（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和攻城战结束处理）
- TINGWAR（2026-06-30 已按参考语义接通原名解析，并复用 `FINISHCASTLEWAR` 的攻城战结束处理）
- CAPTURECASTLEFLAG（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和皇宫夺旗占领逻辑）
- MAKECASTLEDOOR（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和城门重建/复位逻辑）
- REPAIRCASTLEDOOR（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和城门修理扣款流程）
- GETBACKCASTLEGOLD（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和城堡金币提取流程）
- TAKEBONUS（2026-06-30 已按参考语义接通原名解析，并复用当前属性点重置动作 `ActionOfRestBonusPoint`）
- TINGCASTLEVISITOR（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和沙巴克相关地图访客清退流程）
- CLEARCASTLEOWNER（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和城堡归属清空保存流程）
- GETMARRIED（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和在线角色直设婚姻关系流程）
- DIVORCE（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和在线/离线配偶解除婚姻关系流程）
- CAPTURESAYING（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和聊天过滤开启）
- CANCELMARRIAGERING（2026-06-30 已按参考语义接通原名解析，并复用当前 `DELMARRY` 动作清空配偶显示名）
- CHANGEWEATHER（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和地图昼夜天气切换）
- CLEARITEMMAP（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和指定范围地面物品清理）
- CHANGEMAPATTR（2026-06-30 已按参考语义接通原名解析，并复用当前 `SETMAPMODE` 地图属性修改链路）
- RESETMAPATTR（2026-06-30 已按参考语义接通原名解析，并复用当前 `SETMAPMODE` 地图属性重置链路）
- GETBACKUPGITEM（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和商人升级武器取回流程）
- SAVEPASSWD（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和仓库密码设置/锁定流程）
- CLEARMISSION（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和任务怪/任务坐标状态清理）
- MONPWR（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和指定地图怪物能力倍率调整）
- CHANGEMONLEVEL（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和指定地图怪物等级批量修改）
- APPLYMONMISSION（2026-06-30 已按参考语义接通原名解析，并复用当前 `MOBPLACE` 任务怪刷出链路）
- APPLYMONEX（2026-06-30 已按参考语义接通原名解析，并复用当前 `MONGENEX` 指定点范围刷怪链路）
- READVALUESQL（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和 SQL 标量读取写回数值变量）
- READSTRINGSQL（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和 SQL 标量读取写回字符串变量）
- WRITEVALUESQL（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和 SQL 非查询执行）
- INCVALUESQL（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和 SQL 非查询执行）
- DECVALUESQL（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和 SQL 非查询执行）
- UPDATEVALUESQL（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和 SQL 非查询执行）
- CREATENPC（2026-06-30 已按当前项目可承载语义接通原名解析、NPC 动作分派和脚本商人 NPC 动态创建）
- MOVENPC（2026-06-30 已按当前项目可承载语义接通原名解析、NPC 动作分派和脚本 NPC 迁移）
- OPENUSERMARKET（2026-06-30 已按当前项目语义接通原名解析、NPC 动作分派和普通买卖/寄售面板打开）
- SETTYPEUSERMARKET（2026-06-30 已按当前项目语义接通原名解析、NPC 动作分派和寄售查询类型筛选）
- CHECKSOLDITEMSUSERMARKET（2026-06-30 已按当前项目语义接通原名解析、NPC 动作分派和寄售出售/购买/交易记录查询）
- SYSMSG（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和单人系统消息发送，支持可选颜色前缀与公告样式文本）
- EVENTMSG（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和全服广播，支持前后景色参数）
- SOUNDMSG（2026-06-30 已按参考兼容语义接通原名解析、NPC 动作分派；当前无客户端音效协议时仅下发文本提示并记录安全忽略日志）
- SPEAK（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和 NPC 说话链；脚本大对话开启时继续走对话消息路径）
- CHANGEWEAPONATOM（2026-07-01 已接通武器元素类型、强度和魔法类型写入，支持当前武器/显式选择器、`=` / `+` / `-` 操作符、清除语义、`TUserItem` / 数据库持久化和装备刷新）
- SETITEMEVENT（2026-07-01 已接通脚本物品事件注册表、状态保存、物品/地图/NPC/玩家上下文和标签触发）
- REMOVEITEMEVENT（2026-07-01 已接通按 key、物品名或 `ALL` 移除脚本物品事件并保存状态）
- MAKESHOOTER（2026-07-01 已从参考 no-op 切回真实执行码 `153`，支持按脚本 key 创建玩家归属炮台、生成真实怪物对象、地图挂接和客户端刷新）
- KILLSHOOTER（2026-07-01 已从参考 no-op 切回真实执行码 `154`，支持按脚本 key 销毁炮台、清理地图对象和运行态索引）
- LEAVESHOOTER（2026-07-01 已从参考 no-op 切回真实执行码 `155`，支持玩家离开炮台并可保存运行期内存快照；该快照不落库、不跨进程恢复）
- CHARGESHOOTER（2026-07-01 已从参考 no-op 切回真实执行码 `161`，支持炮台充能、上限调整和可选金币扣费）
- SETAREAATTR（2026-07-01 已从参考 no-op 切回真实执行码 `162`，支持矩形地图格属性写入、原始属性快照和运行期通行判断刷新）
- TESTFLAG（2026-07-01 已从参考 no-op 切回真实执行码 `164`，支持按 key 测试快照或按矩形区域测试/捕获地图格属性）
- APPLYFLAG（2026-07-01 已从参考 no-op 切回真实执行码 `165`，支持按 key 重放区域快照、覆盖属性或恢复原始属性）
- PASTEFLAG（2026-07-01 已从参考 no-op 切回真实执行码 `166`，支持把源区域快照复制到目标地图坐标并建立目标快照）
- SETGMEMAP（2026-07-01 已从参考 no-op 切回真实执行码 `200`，支持默认/命名 GME 活动地图设置并持久化）
- SETGMEPOINT（2026-07-01 已从参考 no-op 切回真实执行码 `201`，支持活动进入坐标设置、地图校验并持久化）
- STARTNEWGME（2026-07-01 已从参考 no-op 切回真实执行码 `202`，支持活动开启、结束时间计算和已进入玩家清空）
- FINISHGME（2026-07-01 已从参考 no-op 切回真实执行码 `204`，支持活动结束、暂停清理和进入人数清空）
- CONTINUEGME（2026-07-01 已从参考 no-op 切回真实执行码 `205`，支持活动继续或过期后按持续时间重新计算结束时间）
- SETGMEPLAYTIME（2026-07-01 已从参考 no-op 切回真实执行码 `206`，支持活动游玩时间字段设置并持久化）
- SETGMEPAUSETIME（2026-07-01 已从参考 no-op 切回真实执行码 `207`，支持活动暂停时间字段设置；`PAUSE` 参数可暂停当前活动）
- SETGMELIMITUSER（2026-07-01 已从参考 no-op 切回真实执行码 `208`，支持活动进入人数限制设置并持久化）
- SETGMETIME（2026-07-01 已从参考 no-op 切回真实执行码 `209`，支持活动持续时间设置和开启态结束时间刷新）
- SNOW（2026-07-01 已接通地图雪状态、MapInfo `[SNOW]` 标志、`SM_DAYCHANGING.Series` 雪状态下发和换图恢复）
- GETDUELITEMS（2026-07-01 已从参考 no-op 切回真实执行码 `609`，支持决斗押注/奖池登记、死亡/离图/下线结算和胜者领取）
- PLAYSOUND（2026-07-01 已接通 `SM_PLAYSOUND=1110` 音效路径下发，支持 SELF/MAP/ALL/RANGE、循环、次数和日志）
- VIBRATION（2026-07-01 已接通 `SM_VIBRATION=1111` 震动参数下发，支持 SELF/MAP/ALL/RANGE、强度、时长、次数和日志）
- GETCHALLENGEBAKITEM（2026-07-01 已从参考 no-op 切回真实执行码 `612`，支持挑战备份物品手动领取和生命周期返还）
- ADDSTR（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和字符串拼接变量写回）
- FORMATSTR（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和 `%1..%7` / `%s` / `%d` 格式替换变量写回）
- GIVEEXP（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和当前玩家经验发放，复用现有升级处理链路）
- GIVEEXPMAP（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和指定地图 / 全服玩家经验发放）
- LOADVALUE（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和 ini 值读取变量写回，并复用当前 `ConfFile` 编码检测）
- SAVEVALUE（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和 ini 值写入保存，并复用当前 `ConfFile` 编码保持）
- SAVELOG（2026-06-30 已按参考语义接通原名解析、NPC 动作分派和带时间/角色名的脚本日志追加）
- SETAUTOGETEXP（2026-06-30 已按参考语义接通原名解析、NPC 动作分派、自动泡点时间/点数/安全区/地图状态设置，支持脚本变量并修复一位安全区参数越界风险）
- MONRECALL（2026-06-30 已按参考语义复用 `RECALLMOB` 召唤宝宝实现，支持怪物名、等级、叛变时间和名字变色参数的脚本变量解析，并修复一位颜色参数越界风险）
- HORSECALL（2026-06-30 已按参考语义接通脚本上马，校验马牌、设置骑乘状态、刷新外观并触发 `@OnHorse`）
- KILLHORSE（2026-06-30 已按参考语义接通脚本下马，刷新外观并触发 `@OffHorse`，不删除马牌）
- MONGENP（2026-06-29 已按参考参数 `地图 X Y 怪物名 范围 数量 名字颜色` 生成指定地图范围怪物，并支持名字颜色刷新）
- LOADGEN（2026-06-29 已按参考语义追加加载 `Envir/MonGen` 下指定刷怪配置，支持嵌套 `loadgen` include）
- ADDNAMEDATETIMELIST（2026-07-04 已复核原名解析、`M2Share.nSC_ADDNAMEDATETIMELIST`、NPC 分派、Envir 相对名单写入、天/时/分偏移、缺省 0、负数拒绝和未过期记录续期）
- ADDSKILL（2026-07-04 已复核普通玩家练习技能语义、`M2Share.nSC_ADDSKILL`、NPC 分派、技能名变量展开、等级变量展开与 `0..3` 夹取、重复学习 no-op；`H.ADDSKILL`/删除类技能命令单独待办）
- ADDUSERDATE（2026-07-04 已复核会员日期名单写入语义、`M2Share.nADDUSERDATE`、NPC 分派、Envir 相对路径、当前人物名、今日日期、去重和父目录创建；`DELUSERDATE` 单独待办）
- ADDHUMNEWVALUE（2026-07-04 已完成统一 TXT 原名解析、`M2Share.nSC_ADDHUMNEWVALUE`、NPC 分派、人物脚本隐藏元素属性状态、可选持续时间过期和脚本/装备合计读取；具体元素战斗公式后续按战斗模型接入）
- ADDTOLIST（2026-07-04 已完成统一 TXT 原名解析、`M2Share.nSC_ADDTOLIST`、NPC 分派、玩家级 `L$` 列表变量追加、整体输出和下标读取；元素变量同族命令仍单独待办）
- AUTOADDGAMEGOLD（2026-07-04 已复核游戏币自动增加语义、`M2Share.nSC_AUTOADDGAMEGOLD`、NPC 分派、`PARAM1`/`PARAM2` 来源参数、行内点数/秒数兜底、`START`/`STOP` 状态切换和毫秒封顶）
- AUTOSUBGAMEGOLD（2026-07-04 已复核游戏币自动扣除语义、`M2Share.nSC_AUTOSUBGAMEGOLD`、NPC 分派、`PARAM1`/`PARAM2` 来源参数、行内点数/秒数兜底、`START`/`STOP` 状态切换和毫秒封顶）
- AUTOUSEMAGIC（2026-07-04 已复核假人自动练功语义、`M2Share.nSC_AUTOUSEMAGIC`、NPC 分派、技能名/技能 ID/变量展开、间隔秒转毫秒封顶、0 秒停止和 `TryAutoTrainMagic` 运行态校验）
- BONUSPOINT（2026-07-04 已复核调整未分配属性点语义、`M2Share.nSC_BONUSPOINT`、NPC 分派、`=|+` 操作、变量展开、`0..1000` 边界和非法输入脚本错误；相关检查/重置/使用加点命令单独待办）
- BREAK（2026-07-04 已复核基础流程中断语义、`M2Share.nBREAK`、NPC 分派、可选标签参数保留且执行时立即中止当前动作列表）
- BREAKTIMERECALL（2026-07-04 已复核清除延时移动语义、`M2Share.nBREAKTIMERECALL`、NPC 分派、清除 `m_boTimeRecall` 且不中止后续动作）
- CLEARREMEMBER（2026-06-30 已核验清理 `TAGMAPINFO` 保存的动态地图记忆，支持清空全部槽位或指定槽位）
- SENDCENTERMSG（2026-06-30 已核验中央消息发送，支持前后景色、发送范围、显示秒数、`%s/%m/%x/%y/%d` 替换和延时跳转标签）
- SENDCOLORMSG / GUILDNOTICEMSG（2026-06-30 已核验彩色系统消息发送，支持 SELF/GROUP/MAP/全服范围和前后景色参数；2026-07-03 已补统一 TXT 别名注册和解析回归测试）
- SENDDELAYMSG（2026-06-30 已核验延迟消息和标签跳转，支持 `%s` 秒数替换、字体颜色和切图清理标记）
- SETOFFTIMER（2026-07-03 已复核并补齐四引擎个人定时器语义，支持 `0-255` 槽位，关闭时清理 `AutoTimerStatus`、`AutoTimerTick` 与剩余执行次数）
- SETONTIMER（2026-07-03 已复核并补齐四引擎个人定时器语义，支持 `0-255` 槽位、秒间隔和可选执行次数；次数为空或 0 表示无限次，达到次数后自动关闭）
- SETRANDOMNO（2026-07-03 已复核并补齐四引擎随机验证码参数语义，空/0 生成纯数字，1 生成数字+小写字母，2 生成数字+大写字母，3 生成数字+大小写字母；长度沿用当前 4-6 位验证码习惯）
- VERIFYCODE（2026-07-04 已接入服务端验证码动作语义，`VERIFYCODE @标签` 建立待验证态，`VERIFYCODE @标签 输入值` 支持脚本输入或变量展开与当前 `<$RANDOMNO>` 精确校验，成功后设置通过态并跳转目标标签；当前不伪造客户端验证码弹窗协议）
- CHANGEAPPR（2026-07-04 已接入人物临时变身动作语义，`changeAppr appr 时间(秒)` 通过玩家运行态外观覆盖下发怪物 `appr` feature，正数秒到期恢复人物外观，`0` 秒立即恢复）
- SETRANKLEVELNAME（2026-07-03 已复核并补齐四引擎称号格式语义，支持整行称号文本和变量展开，将 `%s` 规范化为当前 `format` 使用的 `{0}`，写入玩家 `m_sRankLevelName` 并刷新显示名，已补统一 TXT 元数据、解析和运行态显示名回归测试）
- SETSCRIPTFLAG（2026-07-03 已复核并补齐四引擎脚本标记语义，支持标记位 `0` 切换脚本发送消息确认标志、标记位 `1` 切换装备改名标志，布尔参数支持 `0/1` 等脚本布尔写法，已补统一 TXT 元数据、解析和运行态字段切换回归测试）
- SETSTRINGBLANK（2026-07-03 已复核并补齐四引擎字符串补空格语义，支持 S/A 字符串变量、目标长度 1-100、格式 0 左补空格和 1 右补空格；中文按宽字符长度 2 计，已补统一 TXT 元数据、解析和运行态回归测试）
- SETSHOPITEMPRICERATE（2026-07-03 已复核并补齐四引擎商铺购买价格比例语义，支持 `1-100`，写入玩家运行态 `m_nShopItemPriceRate` 并由商人购买价格链路读取，已补统一 TXT 元数据、解析和运行态边界回归测试）
- TAGMAPINFO（2026-06-30 已核验记录当前地图名、X、Y 到玩家动态变量槽位）
- TAGMAPMOVE（2026-06-30 已核验读取动态变量槽位中的地图名与坐标并执行传送）
- GROUPMAPMOVE（2026-06-30 已核验队长按地图/X/Y/最低等级批量移动队伍成员，未组队时移动自身）
- GUILDMOVE（2026-06-30 已核验掌门按目标地图和最低等级批量随机移动在线行会成员）
- GUILDMAPMOVE（2026-06-30 已核验掌门按目标地图/X/Y/最低等级批量移动在线行会成员）
- SETMASKED（2026-06-30 已核验脚本隐身/观察模式开关，进入时发送消失消息并同步提示）
- RANDOMMOVE（2026-06-30 已核验指定地图或当前地图随机移动，支持 `*`/空参数回退当前地图）
- GOHOME（2026-06-30 已核验回城移动，优先使用玩家回城点，缺省时使用全局回城配置）
- OPENHOMEPAGE（2026-06-30 已核验打开主页/浏览器命令，向客户端下发 `SM_OPENBROWSER` 和变量展开后的 URL）
- KICKALL（2026-06-30 已核验踢出全部非 AI 在线玩家，设置踢线/重连/软关闭标志并清理离线挂机标记）
- KICKOFFLINE（2026-06-30 已核验只踢出离线挂机玩家，跳过 AI 与正常在线玩家）
- KILLMONEXPRATE（2026-07-04 已复核四引擎杀怪经验倍率语法，支持单参倍率简写、有效时间、保存剩余时间和提示抑制；保存态写入 `FLD_ScriptCommandState` 并在登录恢复、倒计时和保存前同步）
- KILLSLAVE（2026-07-04 已复核四引擎杀死宝宝语法，支持清尸开关、宝宝名过滤、无参/空名/`*`/`ALL` 全部击杀和单参数宝宝名兼容；命中后走 `Die()`，清尸为 `1` 时立即 `MakeGhost()`）
- SHOWEFFECT（2026-06-30 已核验在玩家当前位置创建 79-86 号地图事件特效，支持秒/毫秒显示时长并限制最大持续时间）
- ENABLESENDSAY（2026-06-30 已核验解除玩家禁言/过滤发言状态，并从临时与持久禁言名单移除）
- GETPOSENAME（2026-06-30 已核验读取玩家面对的角色名并写入脚本变量，缺省时写入 `????`）
- GETOPPOSITEHUMNAME（2026-06-30 已核验按参考语义与 `GETPOSENAME` 共用面对角色取名实现）
- ADDBLOCKIPLIST（2026-06-30 已核验把指定 IP 或 `SELF`/空参数对应玩家 IP 写入拒绝 IP 名单并持久化）
- CHANGEIPADDRESS（2026-06-30 已核验校验 IP/端口后向客户端发送 `RM_RECONNECTION` 重连地址）
- HORSERIDINGBAN（2026-06-30 已核验强制取消骑乘状态并刷新外观）
- KILLSLAVENAME（2026-06-30 已核验按名称击杀玩家召唤物，支持 `*`/`ALL` 全部击杀）
- SAVESLAVES（2026-06-29 已按参考语义接通 txt 解析、NPC 动作分派，并把当前玩家有效宝宝保存到 `Envir/PetData/<角色名>.txt`，格式为 `名称\炼制等级\经验等级`）
- REFINEWEAPON（2026-06-29 已接通 txt 解析、NPC 动作分派和当前武器 DC/MC/SC/准确属性写入，校验 DC+MC+SC 不超过 10，并刷新物品与人物能力）
- RESETREFINEWEAPON（2026-06-29 已接通 txt 解析、NPC 动作分派和当前武器炼化属性清空，并刷新物品与人物能力）
- WRITEWEAPONNAME（2026-06-29 已接通 txt 解析、NPC 动作分派和 `M2Share.ItemUnit` 自定义物品名写入/清除，支持默认武器与指定装备/选中物品）
- GETREPAIRCOST（2026-06-29 已接通 txt 解析、NPC 动作分派和对话选中物品/装备选择器修理费计算，可写变量或下发 `RM_SENDREPAIRCOST`）
- REPAIRITEM（2026-06-29 已接通 txt 解析、NPC 动作分派和普通/特殊修理，支持商人修理权限、绑定限制、扣金币、耐久刷新与客户端回包）
- USEREMERGENCYCLOSE（2026-06-29 已接通参考原名解析、NPC 动作分派和玩家软关闭/紧急关闭状态设置，保留 `LOGOUT` 别名）
- CHANGESLAVENAMECOLOR（2026-06-30 已补齐召唤物名字色显示承接，按名称写入脚本指定名字色并刷新客户端名字色；2026-07-04 已完成四引擎复核，注册统一 TXT 元数据并补变量展开、颜色边界和运行态回归测试）
- MAPKILLMONEXPRATE（2026-06-30 已核验按地图名或 `*` 设置地图杀怪经验倍率，0 可关闭地图倍率标记）
- SETITEMSLIGHT（2026-06-30 已核验按装备位置设置玩家装备光效并刷新外观，跳过衣服/武器/头盔槽位）
- SETITEMSLIGHTEX（2026-06-30 已核验复用 `SETITEMSLIGHT` 装备光效链路）
- SETSHOWITEMMSG（2026-06-30 已核验切换脚本物品缺失提示开关 `boShowScriptItemMsg`）
- SETSHOPITEMPRICERATE（2026-07-03 已补统一 TXT 元数据、解析和运行态边界回归测试；比例限制 `1-100`，写入玩家商铺购买价格倍率，商人购买价格链路会读取该倍率）
- GETDLGITEMVALUE（2026-06-30 已核验读取装备栏或对话框选中物品的附加属性/最大持久并写入脚本变量）
- TAKEDLGITEM（2026-06-30 已核验移除对话框选中的物品并清理选中状态）
- OPENUPGRADEDLG（2026-06-30 已核验打开装备升级物品选择框，并设置后续 `@UpgradeDlgItem` 标签）
- OPENITEMBOXEX（2026-06-30 已核验打开扩展物品选择框，按盒号跳转 `@GetBoxItemN` 并支持选择后取走物品）
- TAKEONITEM（2026-06-30 已核验按物品名创建装备并穿戴到指定装备位，原装备回包/掉落并刷新能力）
- GETUSERITEMNAME（2026-06-30 已核验读取指定装备位物品名/自定义名并写入脚本变量）
- TAKEOFFITEM（2026-06-30 已核验按装备位脱下物品到背包，检查交易/锁定/禁脱限制并触发 `@TakeOff物品名`）
- RECALLHUMAN（2026-06-30 已核验按角色名召回在线玩家到当前玩家附近）
- REGOTO（2026-06-30 已核验按角色名把当前玩家传送到目标玩家所在地图坐标）
- SENDMOVEMSG（2026-06-30 已核验移动字幕消息发送，支持目标范围、前后景色、Y 坐标、次数和变量展开文本）
- TAKEMINE（2026-06-30 已核验按矿石名称、数量和纯度从背包扣除矿石并同步删除）
- TAKEITEMLIST（2026-06-30 已核验按 `|` 分隔物品名批量扣背包物品，写回扣除数量并发放金币/元宝/积分/经验奖励）
- CANUSEITEM（2026-06-30 已核验切换玩家是否允许使用物品，空参数默认恢复允许）
- CHANGEITEMDURA（2026-07-04 已完成四引擎复核：注册统一 TXT 元数据，默认修改当前持久，第 4 参数为 1 时修改最大持久并回压当前持久，支持变量展开、= + - 与 0..65000 边界，刷新物品与装备状态）
- CHANGEJOB（2026-07-04 已完成四引擎复核：注册统一 TXT 元数据，职业名支持普通文本、变量展开、Warrior/Warr、Wizard、Taoist/Taos，变更后重算等级能力并发送升级刷新消息）
- CHANGELEVEL（2026-07-04 已完成四引擎复核：注册统一 TXT 元数据，支持 = + -、变量展开和等级数 1..500，加法封顶 500，变更后重算等级能力并发送升级刷新消息）
- CHANGEMODE（2026-07-04 已完成四引擎复核：注册统一 TXT 元数据，模式 1..3 控制管理员/无敌/观察模式，二参 0/1 显式开关并支持变量展开，一参兼容旧脚本切换当前模式）
- CHANGENAMECOLOR（2026-07-04 已完成四引擎复核：注册统一 TXT 元数据，颜色代码 0..255 支持变量展开，执行后刷新当前玩家名称颜色）
- CHANGEPERMISSION（2026-07-04 已完成四引擎复核：注册统一 TXT 元数据，权限等级 0..10 支持变量展开，执行后写入当前玩家权限）
- CHANGEPKPOINT（2026-07-04 已完成四引擎复核：注册统一 TXT 元数据，支持 = + -、变量展开、扣减归零、加法封顶 int.MaxValue，PK 等级变化时刷新名称颜色）
- CHANGEITEMVALUE（2026-06-30 已核验按装备位或对话框选中物品修改附加属性/最大持久并刷新客户端）
- CHANGEHEARMSGCOLOR（2026-07-04 已复核原名解析、`M2Share.nSC_CHANGEHEARMSGCOLOR`、`ActionOfChangeHearMsgColor` 分派、变量展开分钟/颜色、0 分钟恢复默认和颜色边界）
- CREATEGROUPFAIL（2026-06-30 已核验设置组队创建失败标记，供后续组队流程读取）
- BINDBAGITEM（2026-06-30 已核验按物品选择器设置/取消角色绑定，更新绑定名单并刷新物品）
- SETITEMBIND -> BINDBAGITEM（2026-07-03 已注册为统一 TXT 动作别名，桥接到现有物品绑定分派）
- RANDOMUPGRADEITEM（2026-06-30 已核验按物品选择器调用标准物品随机升级逻辑并刷新物品/装备能力）
- LOCK（2026-06-30 已核验按参考语义启用仓库/密码锁，检查系统开关、已有锁定和密码状态）
- UNLOCK（2026-06-30 已核验按参考语义进入密码解锁流程，处理失败次数、未设密码和重复解锁提示）
- OFFLINEPLAY（2026-06-30 已核验开启离线挂机经验状态，记录安全区、经验点数、踢线时间并通知客户端断开）
- OPENBIGDIALOGBOX（2026-06-30 已核验记录大对话框开启状态、载荷和头像 ID，后续对话消息按大框通道发送）
- CLOSEBIGDIALOGBOX（2026-06-30 已核验关闭大对话框状态并下发商人对话关闭消息）
- CHANGERECOMMENDGAMEGOLD（2026-06-30 已核验按 `=/+/-` 修改玩家荣誉/推荐点并刷新客户端积分显示）
- CHANGENEWSTATUS（2026-06-30 已核验按状态类型、秒数和强度施加毒/锁跑等新状态）
- CHANGEHUMABILITY（2026-06-30 已核验按位置和 `=/+/-` 修改临时人物能力，支持持续时间和过期清理）
- CHANGEUSEITEMSTARSLEVEL（2026-06-30 已核验修改装备位或对话框选中物品的升级次数并刷新能力）
- CHANGEBAGITEMSTARSLEVEL（2026-06-30 已核验修改背包物品升级次数并刷新物品）
- CLEARSTONEUPGRADE（2026-06-30 已核验清空装备位或对话框选中物品附加属性并刷新装备状态）
- ACTVARLIST（2026-06-30 已核验从 Envir 变量文件按指定变量读取名字/数值，支持升降序排序和名字/名字值两种保存格式）
- SORTVARTOLIST -> ACTVARLIST（2026-07-03 已注册为统一 TXT 动作别名，桥接到现有变量文件排序分派）
- SORTHUMVARTOLIST（2026-06-30 已核验聚合当前在线玩家变量值，排序后写出名字值列表，并可额外写出纯名字列表）
- SORTHUMVARTOLISTEX（2026-06-30 已核验从指定变量文件读取并按玩家变量排序，按保存模式写回目标列表）
- DUMMYLOGON（2026-06-30 已核验校验地图和坐标后从假人名单取名，写入 AI 登录队列并启动 AI 线程）
- AILOGON（2026-06-30 已核验作为参考别名复用 `DUMMYLOGON` 队列上线语义）
- AILOGONEX（2026-06-30 已核验作为参考别名复用 `DUMMYLOGON` 队列上线语义）
- SETDUMMYCONFIGFILENAME（2026-06-30 已核验按参考语义设置当前假人或全局假人配置文件名）
- LOADDUMMYCONFIGFILE（2026-06-30 已核验按参考语义重载当前假人配置，非假人上下文下批量重载活动假人配置）
- DUMMYSTART（2026-06-30 已核验按参考语义启动当前假人动态寻路，非假人上下文下启动所有活动假人）
- DUMMYSTOP（2026-06-30 已核验按参考语义停止当前假人，非假人上下文下停止所有活动假人）
- AISTART（2026-06-30 已核验作为参考别名复用 `DUMMYSTART` 启动语义）
- AISTOP（2026-06-30 已核验作为参考别名复用 `DUMMYSTOP` 停止语义）
- DUMMYAUTOTARGET（2026-06-30 已核验设置当前或全部活动假人的自动锁目标开关，并在 `RobotPlayObject.SearchTarget` 中生效）
- AUTOUSEMAGIC（2026-06-30 已核验设置假人自动练技能 ID 与间隔，运行态在 `TryAutoTrainMagic` 中按间隔施放）
- AUTOGOTOXY（2026-06-30 已核验校验同地图可走坐标后设置假人脚本自动寻路目标，运行态在 `TryScriptAutoGoto` 中推进；2026-07-04 已补统一 TXT 元数据和解析回归测试）
- GETCALLMOB（2026-06-30 已核验按名字遍历玩家宝宝列表，解除主从关系并按参考语义保留少量 HP、刷新名字色和显示）
- LINKPICKUPITEM（2026-06-30 已核验仅允许在拾取物品脚本上下文中使用，把刚拾取物品绑定到当前对话/当前物品 MakeIndex）
- LINKPICKUPITEM（2026-07-04 已补统一 TXT 动作元数据和回归测试，确认无参数、仅拾取触发上下文可绑定刚拾取物品，非上下文或找不到物品时记录脚本错误且不改当前绑定）
- LOADVAR（2026-07-04 已复核统一 TXT 动作元数据、原名解析和 NPC 动作分派；按 `LOADVAR 类型 变量名 文件名` 从 Envir INI 读取 `HUMAN/GUILD/GLOBAL/Account` 动态变量，支持已有变量覆盖和未声明变量自动创建，缺文件/缺键不创建变量并记录脚本错误）
- MAP（2026-07-04 已复核统一 TXT 动作元数据、原名解析和 NPC 随机传送分派；按 `MAP 地图名` 展开目标地图参数，下发 `RM_SPACEMOVE_FIRE` 后调用 `MapRandomMove` 随机进入目标地图；原台账摘要中的 `GetSlavePosition` 属于独立待办，未随本项打勾）
- MESSAGEBOX（2026-07-04 已复核统一 TXT 动作元数据、原名解析和 NPC 消息框分派；命令后的整段尾部文本作为提示内容，支持未加引号的空格文本和变量替换，并通过 `RM_MENU_OK` 下发）
- MOBFIREBURN（2026-07-04 已复核统一 TXT 动作元数据、原名解析和 NPC 火墙事件分派；按 `MOBFIREBURN 地图 X Y 类型 时间(秒) [伤害点数]` 创建目标地图 `FireBurnEvent`，时间转毫秒，伤害点数省略默认 1，并恢复玩家原地图上下文）
- GIVEFOUNDRYITEM（2026-06-30 已核验按参考语义读取铸造配方、校验材料和背包空间、按成功率消耗材料并发放产物）
- SHOWFOUNDRYITEM（2026-06-30 已核验按参考语义设置铸造上下文并生成配方材料展示文本）
- CHANGERANGEMONPOS（2026-06-30 已核验按怪物名和原坐标筛选目标怪物并移动到新坐标；已补齐参考别名 `MOVEMONTOPOS`）
- ADDRANDOMMAPGATE（2026-06-30 已核验支持命名/匿名随机地图门，校验源目标地图与坐标，创建单向或双向 MapRoute）
- DELRANDOMMAPGATE（2026-06-30 已核验支持按源地图坐标或门名/地图删除脚本随机地图门）
- GETRANDOMMAPGATE（2026-06-30 已核验按门名和源地图查询脚本随机地图门，并回写源坐标、目标地图和目标坐标）
- GETMAPROUTEINFO（2026-06-30 已核验查询 `ADDPATH` / `APPLYPATH` 建立的路径源点或目标点，并回写坐标与地图名）
- RECLAIMITEM（2026-06-30 已核验回收对话框选中/临时移除物品，优先放回背包，空间不足则落地并清空对话物品上下文）
- CHALLENGMAPMOVE（2026-06-30 已核验校验挑战地图和可走坐标后向玩家下发移动特效并传送）
- GOTOLABEL（2026-06-30 已核验按队伍、行会、当前地图或范围选择目标玩家并触发功能 NPC 标签）
- GOTOLABELEX（2026-06-30 已核验按队伍/行会目标集合叠加坐标范围过滤，并按脚本类型触发当前 NPC 或功能 NPC 标签）
- HCALL（2026-06-30 已核验按玩家名查找在线玩家并在当前 NPC/功能 NPC 上触发指定标签）
- ADDGUILDNAMEDATELIST（2026-06-30 已核验把当前玩家行会名写入日期名单文件）
- DELGUILDNAMEDATELIST（2026-06-30 已核验从日期名单文件删除当前玩家行会名）
- GUILDMEMBERMAXLIMIT（2026-06-30 已核验按 `=/+/-` 修改全局行会人数上限，并校验指定行会或 `SELF`；已补齐参考别名 `CHANGEGUILDMEMBERMAXLIMITCOUNT`）
- SHOWRANKLEVLNAME（2026-06-30 已核验切换全局等级称号显示开关，并刷新在线玩家显示名）
- LOADROBOTCONFIG（2026-06-30 已核验通过当前 `RobotManage.ReLoadRobot()` 重载机器人脚本配置，未初始化时按参考兼容忽略）
- ADDGUILDMEMBER（2026-07-04 已完成四引擎复核：注册统一 TXT 元数据，支持普通文本/显式变量行会名；人物名为空或 SELF 时加入当前玩家，校验在线、未入会、行会未满和非重复成员，并刷新显示与服务器组同步）
- DELGUILDMEMBER（2026-06-30 已核验从指定行会移除非掌门成员，并清理在线玩家行会状态）
- CHANGEGUILDMASTER（2026-07-04 已复核原名解析、`M2Share.nSC_CHANGEGUILDMASTER`、`ActionOfChangeGuildMaster` 分派、变量展开行会名、旧行会成员迁移、目标旧掌门降级、在线成员刷新、行会文件和组服同步）
- SPELL（2026-06-30 已核验按地图坐标范围广播技能效果并对合法目标施加脚本魔法伤害；与 `MAPSPELL` 共用实现）
- ADDMAPMAGICEVENT（2026-06-30 已核验创建定点脚本地图魔法事件，支持按时间或触发次数关闭）
- RANDOMADDMAPMAGICEVENT（2026-06-30 已核验在地图随机可走坐标批量创建脚本地图魔法事件）
- USEBONUSPOINT（2026-06-30 已核验按职业加点倍率增减/设置临时加点属性并刷新人物能力）
- SETDUMMYHERONAME（2026-06-30 已补齐并核验当前假人英雄名优先、全局英雄名兜底的参考语义）
- DELNPC（2026-06-30 已核验按 NPC 名和地图删除运行时商人/任务 NPC）
- TIMEOPEN（2026-06-30 已核验启动 `RobotManage` 计时脚本，未初始化时按参考兼容忽略）
- TIMECLOSE（2026-06-30 已核验停止 `RobotManage` 计时脚本，未初始化时按参考兼容忽略）
- ADDFUNITEMDURA（2026-07-04 已复核原名解析、`M2Share.nSC_ADDFUNITEMDURA`、NPC 分派、无参默认值、变量展开次数和最大耐久封顶）
- CHANGEMODEEX（2026-06-30 已核验支持 1-10 模式的无敌、隐身、临时能力、禁攻击和锁定效果，并在运行态按期恢复）
- STARTTAKEGOLD（2026-06-30 已核验面对面元宝/游戏币转账上下文，处理输入、余额、目标一致性和标签跳转）
- CHANGEITEMNEWADDVALUE（2026-06-29 已接通 txt 解析、NPC 动作分派和当前 `TUserItem.btValue[0..13]` / `DuraMax` 的真实写入；当前项目尚无完整 32 项元素/扩展字段承载，不按全量元素属性迁移口径打勾）
- CHANGEITEMS（2026-06-30 已接通两参数名字色写入和多参数 `TUserItem.btValue[0..13]` / `DuraMax` 写入；名字色使用 `ColorR/G/B` 持久字段承接并与 `CHANGEITEMNAMECOLOR` 别名共享实现，第一个元素类型参数在多参数属性写入路径仍保留兼容占位）
- OPENBOOK（2026-06-29 已按参考语义接通 txt 解析、NPC 动作分派和玩家运行期 `m_sLastScriptBookName` 记录，并按配置输出脚本客户端命令提示）
- OPENBOX（2026-06-29 已按参考语义接通 txt 解析、NPC 动作分派和玩家运行期 `m_sLastScriptBoxName` 记录，并按配置输出脚本客户端命令提示）
- SETOFFLINEPLAY（2026-07-01 已按参考语义从 `OFFLINE` 立即断线挂机中拆出，接通 txt 原名解析、NPC 动作分派和 `ON/OFF` 离线挂机标记开关；`OFF` 会同步清理离线踢出计时）

### 已对齐的执行命令别名
- `ACTREPAIRALL` -> `REPAIRALL`（2026-07-03 已注册为统一 TXT 动作别名，桥接到全身装备修复分派并补解析回归测试）
- `OFFLINEPLAYEX` -> `OFFLINE`
- `LOGOUT` -> `USEREMERGENCYCLOSE`
- `OPENSHOPDLG` -> `OPENUSERMARKET`
- `OPENSNDASHOPDLG` -> `OPENUSERMARKET`
- `ACTMISSION` -> `MISSION`
- `GIVEEX` -> `GIVE`
- `MOVEDATA` / `MOVEX` -> `MOV`
- `PKZONEX` -> `PKZONE`
- `ADDTOCASTLEWARLIST` -> `PROPOSECASTLEWAR`（2026-07-03 已确认保留原始命令名以启用加入攻城列表分派）
- `ADDATTACKSABUKALL` -> `PROPOSECASTLEWAR`（2026-07-03 已确认保留原始命令名以启用所有行会即时攻城分派）
- `AUTOTAKEONITEM` -> `TAKEONITEM`
- `AUTOTAKEOFFITEM` -> `TAKEOFFITEM`
- `CHANGEITEMNAMECOLOR` -> `CHANGEITEMS`（2026-07-03 已确认两参数名字色写入分派）
- `CHANGEITEMADDVALUE` -> `CHANGEITEMVALUE`（2026-07-03 已确认四参数附加属性写入分派）
- `SORTVARTOLIST` -> `ACTVARLIST`（2026-07-03 已确认五参数变量文件排序分派）
- `GUILDNOTICEMSG` -> `SENDCOLORMSG`（2026-07-03 已确认前景色、背景色、消息文本和可选范围分派）
- `SETSCTIMER` -> `SETONTIMER`（2026-07-03 已确认个人定时器槽位、秒间隔和可选执行次数分派）
- `KILLSCTIMER` -> `SETOFFTIMER`（2026-07-03 已确认个人定时器停止分派）

### 已对齐的条件命令
- CHECK（2026-07-04 已复核个人标识检测语义，支持 `CHECK 1 1` 和 `CHECK [1,2,4-6,<$STR(N1)>] 1` 批量检测，所有标识匹配期望 `0/非0` 时通过）
- CHECKBONUSPOINT（2026-07-04 已复核附加属性点检测语义，按当前玩家已使用附加点加未分配附加点合计值比较，旧名 `CHECKBONUS` 作为条件别名）
- CHECKHEROJOB（2026-07-04 已接入统一 TXT 原名解析、`M2Share.nSC_CHECKHEROJOB`、NPC 条件分派、职业名变量展开、在线附属英雄职业判断和受限英雄快照回退）
- CHECKHEROLEVEL（2026-07-04 已接入统一 TXT 原名解析、`M2Share.nSC_CHECKHEROLEVEL`、NPC 条件分派、在线附属英雄等级比较和受限英雄快照回退）
- CHECKHEROLOYAL（2026-07-04 已接入统一 TXT 原名解析、`M2Share.nSC_CHECKHEROLOYAL`、NPC 条件分派、在线附属英雄忠诚度比较和受限英雄快照回退）
- CHECKHEROONLINE（2026-07-04 已从 `CHECKHEROGROUP` 拆出独立条件，按在线附属英雄且未死亡/未幽灵判断，不再把离线快照判为在线）
- CHECKHEROPKPOINT（2026-07-04 已接入统一 TXT 原名解析、`M2Share.nSC_CHECKHEROPKPOINT`、NPC 条件分派、在线附属英雄 PK 点比较和受限英雄快照回退）
- CHECKITEM（2026-07-04 已复核背包物品数量检测，支持物品名/数量变量、参数 3 部分匹配、参数 4 改名装备名称检测和 `NOT`/`!` 取反）
- CHECKITEMADDVALUE（2026-07-04 已复核附加属性检测，支持位置/属性/比较符/值变量展开，`-1` 与 `boxitem0..boxitem7` 走当前对话选中物品，装备槽 `0..12` 读取穿戴物品，`13..51` 当前无承载槽位时不满足，并支持第 5 参数保存当前值）
- CHECKITEMBIND（2026-07-04 已复核物品绑定记录检测，按位置检查账号/IP/角色绑定记录，支持位置变量、`-1`/OK 框和 `boxitem0..7` 对话选中物品）
- CHECKITEMSTATE（2026-07-04 已复核装备状态位检测，支持位置/项目变量、项目 `0..6`、`-1`/OK 框和 `boxitem0..7` 对话选中物品）
- CHECKJOB / H.CHECKJOB（2026-07-04 已复核职业检测条件，支持职业名变量展开、`Taos` 缩写、`H.` 英雄前缀目标桥接、未知职业失败和 `NOT`/`!` 取反）
- CHECKRANDOMNO（2026-07-03 已复核随机验证码检测语义，优先使用 OK 框输入比对当前 `<$RANDOMNO>`，也支持脚本参数/变量展开后比对）
- EQUAL（2026-07-04 已复核原名解析、`M2Share.nEQUAL`、`EqualData` 分派、`NOT EQUAL P0 5` 取反、数值变量比较和 `S` 字符变量字面量比较）
- CHECKFAME（2026-06-30 已按参考语义接通原名解析、NPC 条件分派和当前玩家声望比较）
- CHECKMAGIC（2026-06-30 已按参考语义接通原名解析、NPC 条件分派和当前玩家技能存在判断）
- CHKMAGICLEVEL（2026-06-30 已按参考语义接通原名解析、NPC 条件分派和当前玩家技能等级精确判断）
- CHECKMONRECALL（2026-06-30 已按参考语义接通原名解析、NPC 条件分派和召唤物总数/名称计数判断）
- CHECKHORSE（2026-06-30 已按参考语义接通原名解析、NPC 条件分派和坐骑类型判断）
- CHECKRIDING（2026-06-30 已按参考语义接通原名解析、NPC 条件分派和骑乘状态判断）
- RANDOMEX（2026-06-30 已按参考语义接通原名解析、NPC 条件分派和命中数/总数概率判断）
- CHECKSERVER（2026-06-30 已按参考语义接通原名解析、NPC 条件分派和服务器名判断）
- LARGE（2026-07-04 已复核统一 TXT 条件元数据、原名解析、NPC 条件分派和数值大于比较，支持固定变量、数字字符串变量、`<$STR(...)>` 参数展开和条件取反）
- ELARGE（2026-06-30 已按参考语义接通原名解析、NPC 条件分派和数值大于判断）
- ESMALL（2026-06-30 已按参考语义接通原名解析、NPC 条件分派和数值小于判断）
- CHECKBONUS（2026-06-30 已按参考语义接通原名解析，复用当前 `CHECKBONUSPOINT` 积分点判断与 NPC 条件分派）
- CHECKMARRIAGE（2026-06-30 已按参考语义接通原名解析，复用当前 `CHECKMARRY` 结婚状态判断与 NPC 条件分派）
- CHECKCASTLEDOOROPEN（2026-06-30 已按参考语义接通原名解析，复用当前 `CHECKCASTLEDOOR` 城门状态判断与 NPC 条件分派）
- CHECKWEAPONLEVEL（2026-06-30 已按参考语义接通原名解析、NPC 条件分派和当前武器升级属性判断）
- CHECKACCESSORY（2026-06-30 已按参考语义接通原名解析、NPC 条件分派和已装备饰品数量/名称判断）
- CHECKARMOR（2026-06-30 已按参考语义接通原名解析、NPC 条件分派和已穿戴衣服名称/数量判断）
- CANPROPOSECASTLEWAR（2026-06-30 已按参考语义接通原名解析、NPC 条件分派和当前城堡可申请攻城判断）
- ISONCASTLEWAR（2026-06-30 已按参考语义接通原名解析、NPC 条件分派和当前城堡开战状态判断）
- ISONREADYCASTLEWAR（2026-06-30 已按参考语义接通原名解析、NPC 条件分派和待攻城申请状态判断）
- TESTTEAM（2026-06-30 已按参考语义接通原名解析、NPC 条件分派和组队/队伍人数判断）
- CHECKMARRIAGERING（2026-06-30 已按参考语义接通原名解析、NPC 条件分派和结婚流程启动状态判断）
- CHECKGAMEGLORY（2026-06-30 已核验 txt 条件解析、NPC 条件分派和当前玩家充值/游戏荣耀点比较）
- CHECKMAPNAME（2026-06-30 已核验 txt 条件解析、NPC 条件分派和当前地图名判断）
- CHECKBAGITEMINLIST（2026-06-30 已核验 txt 条件解析、NPC 条件分派和背包物品名单文件匹配）
- CHECKGUILDMEMBER（2026-06-30 已核验 txt 条件解析、NPC 条件分派和指定行会成员存在判断）
- CHECKGUILDNAMEDATELIST（2026-06-30 已核验 txt 条件解析、NPC 条件分派和行会名单日期文件判断）
- CHECKNAMEDATETIMELIST（2026-06-30 已核验 txt 条件解析、NPC 条件分派和角色名单日期时间文件判断）
- CHECKCONTAINSTEXT（2026-06-30 已核验 txt 条件解析、NPC 条件分派和变量展开后的文本包含判断）
- CHECKCONTAINSTEXTLIST（2026-06-30 已核验 txt 条件解析、NPC 条件分派和名单文件包含判断）
- CHECKCONTAINSTEXTLISTEX（2026-06-30 已核验 txt 条件解析、NPC 条件分派和名单文件扩展包含判断）
- CHECKTEXTLIST（2026-07-03 已按四引擎来源复核 TXT 条件解析、NPC 条件分派、变量展开、双字段匹配、绝对路径和大小写模式）
- CHECKTEXTLENGTH（2026-06-30 已核验 txt 条件解析、NPC 条件分派和文本长度比较）
- COMPARETEXT（2026-06-30 已核验 txt 条件解析、NPC 条件分派和变量展开后的文本相等判断）
- CHECKBAGITEMSTARSLEVEL（2026-06-30 已核验 txt 条件解析、NPC 条件分派和背包物品星级判断）
- CHECKUSEITEMBIND（2026-06-30 已核验 txt 条件解析、NPC 条件分派和装备位物品绑定状态判断）
- CHECKUSEITEMSTARSLEVEL（2026-06-30 已核验 txt 条件解析、NPC 条件分派和装备位物品星级判断）
- CHECKITEMNAMECOLOR（2026-06-30 已补齐并核验名字色 RGB 承载、数据库读写和条件判定；与 `CHANGEITEMNAMECOLOR` / `CHANGEITEMS` 两参数写入闭环）
- CHECKITEMDURA（2026-06-30 已核验 txt 条件解析、NPC 条件分派和选中/指定物品耐久比较）
- CHECKREFINEWEAPON（2026-06-29 已接通 txt 条件解析、NPC 条件分派和当前武器炼化属性判断，支持总值、单项属性与 DC/MC/SC/准确精确组合）
- CHECKSIGNMAP（2026-06-30 已核验 txt 条件解析、NPC 条件分派和地图标记判断）
- CHECKISONMAP（2026-06-30 已按参考语义接通原名解析，复用当前 `ISONMAP` 地图判断与 NPC 条件分派）
- CHECKMASKED（2026-06-30 已核验 txt 条件解析、NPC 条件分派和遮罩状态判断）
- CHECKDEATH（2026-06-30 已核验 txt 条件解析、NPC 条件分派和当前玩家死亡状态判断）
- INCASTLEWARAREA（2026-06-30 已核验 txt 条件解析、NPC 条件分派和当前坐标是否处于攻城区域判断，支持指定城堡名）
- CHECKINCURRRECT（2026-06-30 已核验 txt 条件解析、NPC 条件分派和当前坐标范围判断）
- CHECKRECALL（2026-06-30 已核验 txt 条件解析、NPC 条件分派和目标玩家所在地图召回限制判断）
- ISUNDERWAR（2026-06-30 已核验 txt 条件解析、NPC 条件分派和城堡开战状态判断）
- CHECKGUILDMEMBERMAXLIMIT（2026-06-30 已核验 txt 条件解析、NPC 条件分派和行会人数上限配置比较）
- CHECKCANUSEITEM（2026-06-30 已核验 txt 条件解析、NPC 条件分派和玩家可使用物品状态判断）
- CHECKINSAFEZONE（2026-06-30 已按参考语义接通原名解析，复用当前 `INSAFEZONE` 安全区判断与 NPC 条件分派）
- CHECKMAPMOVE（2026-06-30 已核验 txt 条件解析、NPC 条件分派和指定地图坐标可走判断）
- CHECKCURRTARGETRACE（2026-06-30 已核验 txt 条件解析、NPC 条件分派和当前目标/最近攻击者种族比较）
- CHECKPKPOINTEX（2026-06-30 已核验 txt 条件解析、NPC 条件分派和当前玩家 PK 等级比较）
- CHECKSKILL（2026-06-30 已核验 txt 条件解析、NPC 条件分派和技能等级比较；当前项目无强化等级承载时非 0 强化等级按不满足处理）
- INDEXOF（2026-06-30 已核验 txt 条件解析、NPC 条件分派、名单文件查找和索引变量写回）
- CHECKDLGITEMTYPE（2026-06-30 已核验 txt 条件解析、NPC 条件分派和对话选中物品类型判断；`CHECKPUTITEMTYPE` 共用该实现）
- CHECKTAKEONITEM（2026-06-30 已核验 txt 条件解析、NPC 条件分派和穿戴触发物品名判断）
- CHECKTAKEOFFITEM（2026-06-30 已核验 txt 条件解析、NPC 条件分派和脱下触发物品名判断）
- CHECKUPGRADEITEMS（2026-06-30 已核验 txt 条件解析，复用当前 `CHECKUSEITEMSTARSLEVEL` 装备升级/星级处理器并支持旧式四参数写法）

### 已对齐的条件命令别名
- `CHECKGAMEDIAMOND` -> `CHECKGAMEGOLD`
- `CHECKGAMEGIRD` -> `CHECKGAMEPOINT`
- `CHECKMAGICNAME` -> `CHECKMAGIC`（2026-07-04 已注册为统一 TXT 条件别名，桥接到当前玩家技能存在判断）
- `CHECKONHORSE` -> `CHECKRIDING`（2026-07-04 已注册为统一 TXT 条件别名，桥接到当前玩家骑乘状态判断）
- `CHECKLUCKPOINTY` -> `CHECKLUCKPOINT`（2026-07-04 已注册为统一 TXT 条件别名，桥接到当前玩家幸运值比较）
- `CHECKSTRINGLENGTH` -> `CHECKTEXTLENGTH`（2026-07-04 已注册为统一 TXT 条件别名，桥接到脚本文本长度比较）
- `CHECKUPGRADECOUNT` -> `CHECKITEMUPGRADECOUNT`（2026-07-04 已注册为统一 TXT 条件别名，桥接到装备位星级比较）
- `CHECKUNDERWAR` -> `ISUNDERWAR`（2026-07-04 已注册为统一 TXT 条件别名，桥接到城堡攻城状态检测）
- `CHECKGROUPMEMBERCOUNT` -> `CHECKGROUPCOUNT`（2026-07-04 已注册为统一 TXT 条件别名，桥接到组队人数比较分派）
- `CHECKHUMINRANGE` -> `CHECKINMAPRANGE`（2026-07-04 已注册为统一 TXT 条件别名，桥接到当前玩家地图坐标范围判断）
- `CHECKOFFLINE` -> `ISOFFLINEMODE`（2026-07-04 已注册为统一 TXT 条件别名，桥接到离线挂机状态判断）
- `CHECKNATIONCREDIT` -> `CHECKGAMEGLORY`
- `CHECKPUTITEMTYPE` -> `CHECKDLGITEMTYPE`
- `ISSPACELOCK` -> `ISLOCKSTORAGE`

### 条件器缺口（0）
- 参考条件命令 230/230 已具备原名解析和 NPC 条件分派；剩余参考 unsupported 条件已完成真实判断或剥离为参考无业务语义。

### 剩余条件缺口核验说明
- 参考 `ConditionProcessingSys` 中注册的 `unsupported` 条件共 21 条，参考引擎本身按失败/不支持处理；当前 `CHECKITEMNEWADDVALUE` / `CHECKITEMNEWADDVALUECOUNT`、每日任务、武器元素、炮台、GME、首饰精炼、物品限制和决斗/挑战条件已具备可承载的真实判断链路，未列入剩余缺口。
- `ONERROR` 已由 NPC 最近脚本错误上下文承接，可判断错误存在、按命令/类型过滤、把错误文本写入变量，并按默认清理或 `KEEP` 保留上下文；不再按失败兼容处理。
- 2026-07-01 二次边界复核：`CHECKREFINEITEM` 已由首饰实例属性链路承接，`CHECKITEMLIMIT` / `CHECKITEMLIMITCOUNT` 已由 `CheckItemList.txt` 规则承接；`GETDUELMAP` / `CHECKMAPDUELING` / `CHECKHUMDUELING` 已由 `DuelChallengeRuntimeService` 的进程内决斗状态承接，不再按失败兼容处理。
- 2026-07-01 最终收口：当前已无剩余参考 `unsupported` 条件失败兼容分支；后续若新增未实现条件，应显式加入待办而不是复用安全失败占位。

### 本轮新增已对齐的条件命令
- CANVERIFYCODE（2026-07-04 已按来源 `#IF` 用法接入统一 TXT 条件解析和 NPC 条件分派，当前玩家不存在未完成验证码请求时通过）
- CHECKVERIFYCODE（2026-07-04 已按验证码完成标签内检测用法接入统一 TXT 条件解析和 NPC 条件分派，读取当前玩家本轮验证码通过态）
- ONERROR（2026-07-01 已接通最近脚本错误上下文判断，支持命令/类型过滤、变量回写、默认清理和 `KEEP` 保留）
- STARTDAILYQUEST（2026-07-01 已接通每日任务启动判断，启动时写入玩家每日记录并同步 `QuestUnitOpen`）
- CHECKDAILYQUEST（2026-07-01 已接通每日任务状态判断，支持 none/assigned/started/completed 并同步 `QuestUnit` 完成位）
- CHECKWEAPONATOM（2026-07-01 已接通当前武器元素类型和强度判断，支持默认当前武器、显式选择器、元素名/数值和比较符）
- CHECKWEAPONMCTYPE（2026-07-01 已接通当前武器魔法类型判断，支持默认当前武器、显式选择器、元素名/数值和比较符）
- HASWEAPONATOM（2026-07-01 已接通当前武器元素存在判断，要求元素类型与强度均大于 0）
- CANHAVESHOOTER（2026-07-01 已接通炮台创建资格判断，按玩家和脚本 key 检查当前无存活炮台）
- CHECKSHOOTER（2026-07-01 已接通当前炮台状态判断，支持存在判断和 `CHARGE`、`MAXCHARGE`、`X`、`Y`、`DIR`、`SAVED`、`ALIVE`、`OBJECTID` 等字段比较）
- CHECKSAVEDSHOOTER（2026-07-01 已接通已保存炮台运行期内存快照判断；该保存态不落库、不跨进程恢复）
- CANCHARGESHOOTER（2026-07-01 已接通炮台充能资格判断，检查炮台存在、未满充能和可选金币费用）
- CHECKGMETERM（2026-07-01 已接通 GME 活动字段比较，支持默认/命名活动和 `OPEN`、`PAUSED`、`TIME`、`PLAYTIME`、`PAUSETIME`、`LIMITUSER`、`USERCOUNT`、`REMAINING` 等字段）
- CHECKOPENGME（2026-07-01 已接通 GME 活动开启状态判断，要求已开启、未暂停且未过期）
- CHECKENTERGMEMAP（2026-07-01 已接通当前玩家 GME 进入资格判断，包含活动开启、进入点配置和人数限制）
- CHECKFOUNDRYITEM（2026-07-04 已复核条件语义、元数据注册和运行态锻造配方检查，支持变量物品名、等级/性别/职业/标识/任务/工具耐久、背包材料和金币资源检测）
- CHECKGAMEGOLD（2026-07-04 已复核条件语义、原名解析和运行态游戏币/元宝余额比较，支持比较符和值变量展开及 `NOT`/`!` 取反）
- CHECKGOLD（2026-07-04 已复核条件语义、元数据注册和运行态金币余额单参数检测，支持金额变量展开及 `NOT`/`!` 取反）
- CHECKGUILDAURAEPOINT（2026-07-04 已复核条件语义、元数据注册和运行态行会人气度比较，支持比较符和值变量展开、无行会失败及 `NOT`/`!` 取反）
- CHECKGUILDBUILDPOINT（2026-07-04 已复核条件语义、元数据注册和运行态行会建筑度比较，支持比较符和值变量展开、无行会失败及 `NOT`/`!` 取反）
- CHECKGUILDFLOURISHPOINT（2026-07-04 已复核条件语义、元数据注册和运行态行会繁荣度比较，支持比较符和值变量展开、无行会失败及 `NOT`/`!` 取反）
- CHECKGUILDSTABILITYPOINT（2026-07-04 已复核条件语义、元数据注册和运行态行会安定度比较，支持比较符和值变量展开、无行会失败及 `NOT`/`!` 取反）
- CHECKISMASTER（2026-07-04 已复核条件语义、元数据注册和运行态当前玩家师傅身份判断，修正与 `CHECKPOSEISMASTER` 的历史反置字符串映射并支持 `NOT`/`!` 取反）
- CHECKITEM（2026-07-04 已复核条件语义、元数据注册和运行态背包物品数量检测，支持变量物品名/数量、部分匹配、改名装备名称检测和 `NOT`/`!` 取反）
- CHECKITEMADDVALUE（2026-07-04 已复核条件语义、元数据注册和运行态附加属性检测，支持变量位置/属性/比较值、`boxitem0..7` 对话选中物品兼容、装备槽边界和保存变量回写）
- CHECKITEMBIND（2026-07-04 已复核条件语义、元数据注册和运行态物品绑定记录检测，支持位置变量、对话选中物品兼容、装备槽边界和 `NOT`/`!` 取反）
- CHECKITEMSTATE（2026-07-04 已复核条件语义、元数据注册和运行态装备状态位检测，支持位置/项目变量、对话选中物品兼容、装备槽边界和 `NOT`/`!` 取反）
- CHECKJOB / H.CHECKJOB（2026-07-04 已复核条件语义、元数据注册和运行态职业检测，`H.` 由通用前缀目标解析到英雄，`WARRIOR`/`WIZARD`/`TAOIST` 仅作为职业参数枚举）
- CHECKDUMMYCOUNT（2026-06-30 已核验 txt 条件解析、NPC 条件分派和当前在线假人数量比较）
- CHECKLISTCOUNT（2026-06-30 已核验 txt 条件解析、NPC 条件分派和名单文件有效行数比较）
- CHECKHUMBAG（2026-06-30 已核验 txt 条件解析、NPC 条件分派和指定在线玩家背包空格数比较）
- CHECKHEROGROUP（2026-06-30 已核验 txt 条件解析、NPC 条件分派和当前玩家英雄/英雄快照存在判断）
- CHECKKILLSLAVENAME（2026-06-30 已核验 txt 条件解析、NPC 条件分派和最近击杀宝宝名判断，支持命中后清空）
- CHECKMAPDUMMYCOUNT（2026-06-30 已核验 txt 条件解析、NPC 条件分派和指定地图假人数量比较）
- CHECKIPUTTEM（2026-06-30 已核验 txt 条件解析、NPC 条件分派和对话选中/投入物品存在判断）
- CHECKITEMADDVALUEEX（2026-06-30 已核验 txt 条件解析、NPC 条件分派和装备附加属性合计比较）
- CHECKMEMORYITEM（2026-06-30 已核验 txt 条件解析、NPC 条件分派和对话选中记忆类物品判断）
- CHECKMINE（2026-06-30 已核验 txt 条件解析、NPC 条件分派和背包矿石名称/耐久数量检查）
- CHECKRANGEROUPCOUNT（2026-06-30 已核验 txt 条件解析、NPC 条件分派和队伍成员同图范围数量比较）
- CHECKSLAVERANGE（2026-06-30 已核验 txt 条件解析、NPC 条件分派和指定宝宝与玩家距离比较）
- CHECKSTATIONTIME（2026-06-30 已核验 txt 条件解析、NPC 条件分派和玩家在线停留分钟数比较）
- CHECKRANGEMAPMAGICEVENTCOUNT（2026-06-30 已核验 txt 条件解析、NPC 条件分派和指定地图范围脚本魔法事件数量比较）
- CHECKITEMNEWADDVALUE（2026-06-29 已接通 txt 条件解析、NPC 条件分派和当前 `TUserItem.btValue[0..13]` / `DuraMax` 判断）
- CHECKITEMNEWADDVALUECOUNT（2026-06-29 已接通 txt 条件解析、NPC 条件分派和当前 `TUserItem.btValue[0..13]` 累计值判断）

### 本轮新增已对齐的条件命令别名
- `CHECKCACHECONTAINSTEXTLIST` -> `CHECKCONTAINSTEXTLIST`（2026-07-03 已注册为统一 TXT 条件别名，解析到现有文本列表包含检测分派；缓存加速语义当前复用既有检测）
- `CHECKGAMEDIAMOND` -> `CHECKGAMEGOLD`（2026-07-03 已注册为统一 TXT 条件别名，桥接到现有游戏币检测分派）
- `CHECKGAMEGIRD` -> `CHECKGAMEPOINT`（2026-07-03 已注册为统一 TXT 条件别名，桥接到现有游戏点检测分派）
- `CHECKHAVEHERO` -> `CHECKHEROGROUP`（2026-07-04 已注册为统一 TXT 条件别名，桥接到英雄/英雄快照存在判断）
- `HAVEHERO` -> `CHECKHEROGROUP`（2026-07-04 已注册为统一 TXT 条件别名，桥接到英雄/英雄快照存在判断）
- `HAVHERO` -> `CHECKHEROGROUP`（2026-07-04 已注册为统一 TXT 条件别名，桥接到英雄/英雄快照存在判断；低置信脚本实例条目仍不单独打勾）

### 本轮新增已对齐的动作命令别名
- `SETMAPMODE` -> `SETMPAMODE`（2026-07-03 已注册为统一 TXT 动作别名，桥接到项目既有历史拼写常量、`M2Share.nSC_SETMAPMODE` 解析和 `ActionOfSetMapMode` 分派）
- `AUTOTAKEOFFITEM` -> `TAKEOFFITEM`（2026-07-03 已注册为统一 TXT 动作别名，桥接到现有脱装备分派，并兼容四引擎“装备名 + 位置”两参数写法）
- `AUTOTAKEONITEM` -> `TAKEONITEM`（2026-07-03 已注册为统一 TXT 动作别名，桥接到现有穿装备分派）
- `TAKEON` -> `TAKEONITEM`（2026-07-03 已注册为统一 TXT 动作别名，桥接到现有穿装备分派）
- `GAMEDIAMOND` -> `GAMEGOLD`（2026-07-03 已注册为统一 TXT 动作别名，桥接到现有游戏币分派）
- `GAMEGIRD` -> `GAMEPOINT`（2026-07-03 已注册为统一 TXT 动作别名，桥接到现有游戏点分派）
- `GAMEGLORY` -> `CHANGERECOMMENDGAMEGOLD`（2026-07-03 已注册为统一 TXT 动作别名，桥接到现有荣耀/充值点分派）
- `CHANGENATIONCREDIT` -> `CHANGERECOMMENDGAMEGOLD`（2026-07-03 已注册为统一 TXT 动作别名，桥接到现有荣耀/充值点分派）
- `CHANGEHUMCREDITEX` -> `CHANGERECOMMENDGAMEGOLD`（2026-07-03 已注册为统一 TXT 动作别名，桥接到现有荣誉值分派并复用 `m_nPayMentPoint` 持久化链路）
- `CHANGEGUILDMEMBERMAXLIMITCOUNT` -> `GUILDMEMBERMAXLIMIT`（2026-07-03 已注册为统一 TXT 动作别名，桥接到现有行会人数上限分派）
- `MOVEMONTOPOS` -> `CHANGERANGEMONPOS`（2026-07-03 已注册为统一 TXT 动作别名，桥接到现有范围怪物移动分派）

### 上下文分派
- 当前已接通的上下文分派入口以运行时业务代码为准；`src/GameSvr/Scripting/*Validator.cs` 已按项目维护原则移除，不再作为迁移验收依据。
- 后续若需记录更具体的 hook / handler 承接点，只作为 TXT 内部实施入口备注，不作为 TXT 命令子体系或运行模式拆分；仍在验证中的分派不得误记为已完成。

### 模式收口
- 2026-07-03 已明确当前项目只保留 `Txt` 与 `CSharp` 两种脚本命令体系；四引擎命令全部属于 `Txt`，不新增来源引擎运行模式，也不再保留单独 OpenMir2/TXT 兼容基线，TXT 下不再按来源引擎或历史基线拆分子体系。
- 2026-07-03 本明细继续只记录统一 TXT 链路中的实施入口和处理器；若条目来自 GeeM2/ApexM2/翎风/HAOM2 或 OpenMir2 参考，只能在备注中作为来源，不得新增兼容基线、运行模式或 TXT 子类。
- 2026-06-29 已删除 `TxtFallbackPolicy`，脚本 txt 是否可运行统一改为 `ScriptModePolicy.CanRunTxtScript(...)`。
- 2026-06-29 已删除 `CSharpScriptsFallbackToTxt` 与 `CSharpScriptsNoTxtFallback*` 过渡配置字段，并从 `AdminFeatureCatalog.json` 移除对应静态配置项。
- 2026-06-29 已把 `ValidateNoTxtStartup` 改名为 `ValidateScriptModeStartup`，日志前缀改为 `ScriptModeStartup` / `ModeBlock`。
- 2026-06-29 已修正机器人自动运行脚本：`仅 C#` 模式只调用 C# 机器人钩子，不再在 Continue 后继续跳转旧 txt 标签；`仅 txt` 模式仍走 txt `Robot_def`。

### 变量替换
- 当前变量替换主链路已收敛到 `NormNpc` / `Merchant` 的公共替换入口。
- `ReplaceVariableText` 已抽到 `NpcTextReplaceHelper.ReplaceFirstIgnoreCase`。
- 2026-06-30 已补齐参考 `GrobalVarCode` 中 `$160..$173` 的定义与预解析映射：`$GUILDMEMBERMAXLIMIT`、`$DEALGOLDPLAY`、`$SHOWITEM`、`$GAMEGLORY`、`$CURRRTARGETNAME`、`$GETEXP`、`$REVIVALTIME`、`$CURRRUSEMAGICID`、`$SCATTERITEMNAME`、`$SCATTERITEMOWNERNAME`、`$SCATTERITEMMAPNAME`、`$SCATTERITEMMAPDESC`、`$SCATTERITEMX`、`$SCATTERITEMY`。
- 2026-06-30 已把上述变量接入 `GetVariableText`、`GetValValue` 整型/字符串读取和 `MOV` 人物信息读取；变量名与数字别名都可用于对话文本、动作参数和条件参数。
- 2026-06-30 已新增玩家运行态字段承接最近获得经验、最近施法魔法 ID 和最近散落物品上下文；经验发放、`CHANGEEXP +`、玩家施法、角色掉落和脚本 `THROWITEM` 均会写入对应变量来源。
- 2026-07-03 已复核 `<$RANDOMNO>` 变量占位符通过 `GetLineVariableText` / `GetVariableText` 返回当前玩家 `m_sRandomNo`，与 `SETRANDOMNO` / `CHECKRANDOMNO` 验证码闭环一致，并补运行态回归测试。
- 2026-07-04 已接入宝宝伤害上下文变量：`<$CurSlaveFullName>` 返回完整宝宝名，`<$CurSlaveTargetName>` 返回当前目标过滤名，`<$DamageValue>` / `<$Pet.DamageValue>` 返回当前物理伤害值；普通文本替换与 `MOV`/变量读取路径均可使用。`<$CurSlaveName>` 已在物理上下文可读，但台账项需等 `@SlaveMagicAttack` 完成后再打勾。
- 2026-07-04 已接入英雄 PK 点变量：`<$H.PKPOINT>` / `<$HEROPKPOINT>` 返回在线附属英雄 `m_nPkPoint` 或受限英雄快照 `nPKPoint`，普通文本替换和 `MOV` 人物信息读取路径均可使用。
- `ScriptApi` / `ScriptManager` 未在当前检索中确认存在同类变量替换入口，不再写成已散落事实。

### 路径归一化
- `LogicKey.TryNormalizePath` 统一了脚本相关路径的基础归一化规则。
- `LegacyScriptKey.Build` / `BuildFilePath` 统一了旧 txt 脚本逻辑 key 与文件路径构造。
- `RuntimeNameListCatalog`、`RuntimeRootConfigCatalog`、`TxtUsageTracker` 已复用同一套路径归一化口径。
- `src/GameSvr/ScriptSystem/ScriptSystem.cs` 里 `#CALL` 递归缓存也已改为按归一化后的文件路径收口，并使用忽略大小写字典避免重复展开偏差。
