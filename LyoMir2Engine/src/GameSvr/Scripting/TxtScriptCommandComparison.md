# Txt 脚本命令对照表

> 生成时间：2026-07-01 19:12:15
>
> 生成脚本：`src/GameSvr/Scripting/Update-TxtScriptCommandComparison.ps1`

## 口径

- `参考命令` 来自 `ReferenceOpenMir2/ScriptEngine/Consts/ExecutionCode.cs` 与 `ConditionCode.cs` 的 `ScriptDefName`。
- `M2Share 常量` 表示当前项目存在同名字面命令常量；这不等价于解析或业务实现完成。
- `原名解析` 表示 `src/GameSvr/ScriptSystem/ScriptSystem.cs` 当前 txt 解析入口接受参考命令原名。
- `NPC 分派` 表示 `src/GameSvr/Npcs/NormNpc.GotoLable.cs` 当前 NPC 条件/动作执行 switch 存在对应数值 case。
- `参考兼容` 标记来自参考处理器中的 no-op / unsupported 注册，只说明参考引擎也没有真实业务实现。
- `说明` 可补充当前项目已承载的部分真实行为；若当前结构缺少完整字段、协议或状态闭环，仍不能据此判定全量业务迁移完成。

## 汇总

| 类别 | 参考定义 | 原名可解析 | 原名未解析 | 已解析且有 NPC 分派 | 已解析但无 NPC 分派 | 常量/分派存在但原名未解析 | 参考兼容缺口 |
|---|---:|---:|---:|---:|---:|---:|---:|
| 执行动作 | 413 | 413 | 0 | 413 | 0 | 0 | 42 |
| 条件判断 | 230 | 230 | 0 | 230 | 0 | 0 | 21 |

## 执行命令逐项对照

| # | 参考命令 | 参考值 | M2Share 常量 | 原名解析 | 解析值 | NPC 分派 | 参考兼容 | 说明 |
|---:|---|---:|---|---|---|---|---|---|
| 1 | `SET` | 1 | sSET | 是 | 1 | 是 |  |  |
| 2 | `TAKE` | 2 | sTAKE | 是 | 2 | 是 |  |  |
| 3 | `GIVE` | 3 | sSC_GIVE | 是 | 3 | 是 |  |  |
| 4 | `TAKEW` | 4 | sTAKEW | 是 | 4 | 是 |  |  |
| 5 | `CLOSE` | 5 | sCLOSE | 是 | 5 | 是 |  |  |
| 6 | `RESET` | 6 | sRESET | 是 | 6 | 是 |  |  |
| 7 | `SETOPEN` | 7 | sSETOPEN | 是 | 7 | 是 |  |  |
| 8 | `SETUNIT` | 8 | sSETUNIT | 是 | 8 | 是 |  |  |
| 9 | `RESETUNIT` | 9 | sRESETUNIT | 是 | 9 | 是 |  |  |
| 10 | `BREAK` | 10 | sBREAK | 是 | 10 | 是 |  |  |
| 11 | `TIMERECALL` | 11 | sTIMERECALL | 是 | 11 | 是 |  |  |
| 12 | `PARAM1` | 12 | sSC_PARAM1 | 是 | 12 | 是 |  |  |
| 13 | `PARAM2` | 13 | sSC_PARAM2 | 是 | 13 | 是 |  |  |
| 14 | `PARAM3` | 14 | sSC_PARAM3 | 是 | 14 | 是 |  |  |
| 15 | `PARAM4` | 15 | sSC_PARAM4 | 是 | 15 | 是 |  |  |
| 16 | `EXEACTION` | 16 | sSC_EXEACTION | 是 | 16 | 是 |  |  |
| 17 | `MAPMOVE` | 17 | sMAPMOVE | 是 | 19 | 是 |  |  |
| 18 | `MAP` | 18 | sMAP | 是 | 20 | 是 |  |  |
| 19 | `TAKECHECKITEM` | 19 | sTAKECHECKITEM | 是 | 21 | 是 |  |  |
| 20 | `MONGEN` | 20 | sMONGEN | 是 | 22 | 是 |  |  |
| 21 | `MONGENP` | 21 | sSC_MONGENP | 是 | 23 | 是 |  |  |
| 22 | `MONCLEAR` | 22 | sMONCLEAR | 是 | 24 | 是 |  |  |
| 23 | `MOV` | 23 | sMOV | 是 | 25 | 是 |  |  |
| 24 | `INC` | 24 | sINC | 是 | 26 | 是 |  |  |
| 25 | `DEC` | 25 | sDEC | 是 | 27 | 是 |  |  |
| 26 | `SUM` | 26 | sSUM | 是 | 28 | 是 |  |  |
| 27 | `DIV` | 27 | sSC_DIV | 是 | 241 | 是 |  |  |
| 28 | `MUL` | 28 | sSC_MUL | 是 | 242 | 是 |  |  |
| 29 | `PERCENT` | 29 | sSC_PERCENT | 是 | 243 | 是 |  |  |
| 30 | `BREAKTIMERECALL` | 30 | sBREAKTIMERECALL | 是 | 29 | 是 |  |  |
| 31 | `SENDMSG` | 31 | sSENDMSG | 是 | 30 | 是 |  |  |
| 32 | `CHANGEMODE` | 32 | sCHANGEMODE, sSC_CHANGEMODE | 是 | 325 | 是 |  |  |
| 33 | `CHANGEMODEEX` | 33 | sSC_CHANGEMODEEX | 是 | 553 | 是 |  |  |
| 34 | `PKPOINT` | 34 | sPKPOINT | 是 | 32 | 是 |  |  |
| 35 | `CHANGEXP` | 35 | sCHANGEXP | 是 | 33 | 是 |  |  |
| 36 | `RECALLMOB` | 36 | sSC_RECALLMOB | 是 | 21 | 是 |  |  |
| 37 | `MOVR` | 37 | sMOVR | 是 | 50 | 是 |  |  |
| 38 | `EXCHANGEMAP` | 38 | sEXCHANGEMAP | 是 | 51 | 是 |  |  |
| 39 | `RECALLMAP` | 39 | sRECALLMAP | 是 | 52 | 是 |  |  |
| 40 | `ADDBATCH` | 40 | sADDBATCH | 是 | 53 | 是 |  |  |
| 41 | `BATCHDELAY` | 41 | sBATCHDELAY | 是 | 54 | 是 |  |  |
| 42 | `BATCHMOVE` | 42 | sBATCHMOVE | 是 | 55 | 是 |  |  |
| 43 | `PLAYDICE` | 43 | sPLAYDICE | 是 | 56 | 是 |  |  |
| 44 | `PASTEMAP` | 44 | sSC_PASTEMAP | 是 | 374 | 是 |  |  |
| 45 | `LOADGEN` | 45 | sSC_LOADGEN | 是 | 45 | 是 |  |  |
| 46 | `ADDNAMELIST` | 46 | sADDNAMELIST | 是 | 57 | 是 |  |  |
| 47 | `DELNAMELIST` | 47 | sDELNAMELIST | 是 | 58 | 是 |  |  |
| 48 | `ADDGUILDLIST` | 48 | sADDGUILDLIST | 是 | 59 | 是 |  |  |
| 49 | `DELGUILDLIST` | 49 | sDELGUILDLIST | 是 | 60 | 是 |  |  |
| 50 | `ADDACCOUNTLIST` | 50 | sADDACCOUNTLIST | 是 | 61 | 是 |  |  |
| 51 | `DELACCOUNTLIST` | 51 | sDELACCOUNTLIST | 是 | 62 | 是 |  |  |
| 52 | `ADDIPLIST` | 52 | sADDIPLIST | 是 | 63 | 是 |  |  |
| 53 | `DELIPLIST` | 53 | sDELIPLIST | 是 | 64 | 是 |  |  |
| 54 | `GOQUEST` | 54 | sGOQUEST | 是 | 100 | 是 |  |  |
| 55 | `ENDQUEST` | 55 | sENDQUEST | 是 | 101 | 是 |  |  |
| 56 | `GOTO` | 56 | sGOTO | 是 | 102 | 是 |  |  |
| 57 | `HAIRCOLOR` | 57 | sSC_HAIRCOLOR | 是 | 104 | 是 | no-op | 当前已接通角色发色字段、持久化和外观颜色刷新消息 |
| 58 | `WEARCOLOR` | 58 | sSC_WEARCOLOR | 是 | 105 | 是 | no-op | 当前已接通角色衣服颜色字段、持久化和外观颜色刷新消息 |
| 59 | `HAIRSTYLE` | 59 | sSC_HAIRSTYLE | 是 | 106 | 是 |  |  |
| 60 | `MONRECALL` | 60 | sSC_MONRECALL | 是 | 107 | 是 |  |  |
| 61 | `HORSECALL` | 61 | sSC_HORSECALL | 是 | 108 | 是 |  |  |
| 62 | `HAIRRNDCOL` | 62 | sSC_HAIRRNDCOL | 是 | 109 | 是 | no-op | 当前已复用角色发色字段实现随机发色、持久化和刷新 |
| 63 | `RANDSETDAILYQUEST` | 63 | sSC_RANDSETDAILYQUEST | 是 | 110 | 是 | no-op | 当前已接通每日任务随机池选择、玩家每日记录和持久化 |
| 64 | `REFINEWEAPON` | 64 | sSC_REFINEWEAPON | 是 | 113 | 是 |  |  |
| 65 | `RECALLGROUPMEMBERS` | 65 | sSC_RECALLGROUPMEMBERS | 是 | 117 | 是 |  |  |
| 66 | `MAPTING` | 66 | sSC_MAPTING | 是 | 118 | 是 |  |  |
| 67 | `WRITEWEAPONNAME` | 67 | sSC_WRITEWEAPONNAME | 是 | 119 | 是 |  |  |
| 68 | `ENABLECMD` | 68 | sSC_ENABLECMD | 是 | 121 | 是 | no-op | 当前已接通玩家级 NPC 命令标签启停、门禁和持久化 |
| 69 | `LINEMSG` | 69 | sSC_LINEMSG | 是 | 122 | 是 |  |  |
| 70 | `EVENTMSG` | 70 | sSC_EVENTMSG | 是 | 123 | 是 |  |  |
| 71 | `SOUNDMSG` | 71 | sSC_SOUNDMSG | 是 | 124 | 是 |  |  |
| 72 | `SETMISSION` | 72 | sSC_SETMISSION | 是 | 313 | 是 |  |  |
| 73 | `CLEARMISSION` | 73 | sSC_CLEARMISSION | 是 | 126 | 是 |  |  |
| 74 | `MONPWR` | 74 | sSC_MONPWR | 是 | 127 | 是 |  |  |
| 75 | `ENTER_OK` | 75 | sSC_ENTER_OK | 是 | 128 | 是 | no-op | 当前已接通最近一次 NPC 命令确认成功上下文的分支跳转 |
| 76 | `ENTER_FAIL` | 76 | sSC_ENTER_FAIL | 是 | 129 | 是 | no-op | 当前已接通最近一次 NPC 命令确认失败上下文的分支跳转 |
| 77 | `MONADDITEM` | 77 | sSC_MONADDITEM | 是 | 130 | 是 | no-op | 当前已接通指定地图/范围或当前地图最近匹配怪物的携带物品挂接，死亡沿用怪物包裹散落 |
| 78 | `CHANGEWEATHER` | 78 | sSC_CHANGEWEATHER | 是 | 131 | 是 |  |  |
| 79 | `CHANGEWEAPONATOM` | 79 | sSC_CHANGEWEAPONATOM | 是 | 132 | 是 | no-op | 当前已接通武器元素类型、强度、魔法类型写入和持久化 |
| 80 | `GETREPAIRCOST` | 80 | sSC_GETREPAIRCOST | 是 | 134 | 是 |  |  |
| 81 | `KILLHORSE` | 81 | sSC_KILLHORSE | 是 | 133 | 是 |  |  |
| 82 | `REPAIRITEM` | 82 | sSC_REPAIRITEM | 是 | 135 | 是 |  |  |
| 83 | `USEREMERGENCYCLOSE` | 83 | sSC_USEREMERGENCYCLOSE | 是 | 138 | 是 |  |  |
| 84 | `BUILDGUILD` | 84 | sSC_BUILDGUILD | 是 | 564 | 是 |  |  |
| 85 | `GUILDWAR` | 85 | sSC_GUILDWAR | 是 | 565 | 是 |  |  |
| 86 | `CHANGEUSERNAME` | 86 | sSC_CHANGEUSERNAME | 是 | 141 | 是 | no-op | 当前已接通在线当前玩家改名、数据库事务、在线刷新和失败回滚 |
| 87 | `CHANGEMONLEVEL` | 87 | sSC_CHANGEMONLEVEL | 是 | 142 | 是 |  |  |
| 88 | `DROPITEMMAP` | 88 | sDROPITEMMAP, sSC_DROPITEMMAP | 是 | 384 | 是 |  |  |
| 89 | `CLEARITEMMAP` | 89 | sSC_CLEARITEMMAP | 是 | 170 | 是 |  |  |
| 90 | `PROPOSECASTLEWAR` | 90 | sSC_PROPOSECASTLEWAR | 是 | 144 | 是 |  |  |
| 91 | `FINISHCASTLEWAR` | 91 | sSC_FINISHCASTLEWAR | 是 | 145 | 是 |  |  |
| 92 | `MOVENPC` | 92 | sSC_MOVENPC | 是 | 146 | 是 |  |  |
| 93 | `SPEAK` | 93 | sSC_SPEAK | 是 | 147 | 是 |  |  |
| 94 | `SENDCMD` | 94 | sSC_SENDCMD | 是 | 148 | 是 |  |  |
| 95 | `INCFAME` | 95 | sSC_INCFAME | 是 | 149 | 是 |  |  |
| 96 | `DECFAME` | 96 | sSC_DECFAME | 是 | 150 | 是 |  |  |
| 97 | `CAPTURECASTLEFLAG` | 97 | sSC_CAPTURECASTLEFLAG | 是 | 151 | 是 |  |  |
| 98 | `MAKESHOOTER` | 98 | sSC_MAKESHOOTER | 是 | 153 | 是 | no-op |  |
| 99 | `KILLSHOOTER` | 99 | sSC_KILLSHOOTER | 是 | 154 | 是 | no-op |  |
| 100 | `LEAVESHOOTER` | 100 | sSC_LEAVESHOOTER | 是 | 155 | 是 | no-op |  |
| 101 | `CHANGEMAPATTR` | 101 | sSC_CHANGEMAPATTR | 是 | 157 | 是 |  |  |
| 102 | `RESETMAPATTR` | 102 | sSC_RESETMAPATTR | 是 | 158 | 是 |  |  |
| 103 | `MAKECASTLEDOOR` | 103 | sSC_MAKECASTLEDOOR | 是 | 159 | 是 |  |  |
| 104 | `REPAIRCASTLEDOOR` | 104 | sSC_REPAIRCASTLEDOOR | 是 | 160 | 是 |  |  |
| 105 | `CHARGESHOOTER` | 105 | sSC_CHARGESHOOTER | 是 | 161 | 是 | no-op |  |
| 106 | `SETAREAATTR` | 106 | sSC_SETAREAATTR | 是 | 162 | 是 | no-op |  |
| 107 | `TESTFLAG` | 107 | sSC_TESTFLAG | 是 | 164 | 是 | no-op |  |
| 108 | `APPLYFLAG` | 108 | sSC_APPLYFLAG | 是 | 165 | 是 | no-op |  |
| 109 | `PASTEFLAG` | 109 | sSC_PASTEFLAG | 是 | 166 | 是 | no-op |  |
| 110 | `GETBACKCASTLEGOLD` | 110 | sSC_GETBACKCASTLEGOLD | 是 | 167 | 是 |  |  |
| 111 | `GETBACKUPGITEM` | 111 | sSC_GETBACKUPGITEM | 是 | 168 | 是 |  |  |
| 112 | `TINGWAR` | 112 | sSC_TINGWAR | 是 | 169 | 是 |  |  |
| 113 | `SAVEPASSWD` | 113 | sSC_SAVEPASSWD | 是 | 171 | 是 |  |  |
| 114 | `CREATENPC` | 114 | sSC_CREATENPC | 是 | 172 | 是 |  |  |
| 115 | `TAKEBONUS` | 115 | sSC_TAKEBONUS | 是 | 346 | 是 |  |  |
| 116 | `SYSMSG` | 116 | sSC_SYSMSG | 是 | 174 | 是 |  |  |
| 117 | `LOADVALUE` | 117 | sSC_LOADVALUE | 是 | 175 | 是 |  |  |
| 118 | `SAVEVALUE` | 118 | sSC_SAVEVALUE | 是 | 176 | 是 |  |  |
| 119 | `SAVELOG` | 119 | sSC_SAVELOG | 是 | 177 | 是 |  |  |
| 120 | `GETMARRIED` | 120 | sSC_GETMARRIED | 是 | 178 | 是 |  |  |
| 121 | `DIVORCE` | 121 | sSC_DIVORCE | 是 | 189 | 是 |  |  |
| 122 | `CAPTURESAYING` | 122 | sSC_CAPTURESAYING | 是 | 190 | 是 |  |  |
| 123 | `CANCELMARRIAGERING` | 123 | sSC_CANCELMARRIAGERING | 是 | 191 | 是 |  |  |
| 124 | `OPENUSERMARKET` | 124 | sSC_OPENUSERMARKET | 是 | 192 | 是 |  |  |
| 125 | `SETTYPEUSERMARKET` | 125 | sSC_SETTYPEUSERMARKET | 是 | 193 | 是 |  |  |
| 126 | `SETSHOPITEMPRICERATE` | 126 | sSC_SETSHOPITEMPRICERATE | 是 | 474 | 是 |  |  |
| 127 | `CHECKSOLDITEMSUSERMARKET` | 127 | sSC_CHECKSOLDITEMSUSERMARKET | 是 | 194 | 是 |  |  |
| 128 | `SETGMEMAP` | 128 | sSC_SETGMEMAP | 是 | 200 | 是 | no-op |  |
| 129 | `SETGMEPOINT` | 129 | sSC_SETGMEPOINT | 是 | 201 | 是 | no-op |  |
| 130 | `SETGMETIME` | 130 | sSC_SETGMETIME | 是 | 209 | 是 | no-op |  |
| 131 | `STARTNEWGME` | 131 | sSC_STARTNEWGME | 是 | 202 | 是 | no-op |  |
| 132 | `MOVETOGMEMAP` | 132 | sSC_MOVETOGMEMAP | 是 | 203 | 是 |  |  |
| 133 | `FINISHGME` | 133 | sSC_FINISHGME | 是 | 204 | 是 | no-op |  |
| 134 | `CONTINUEGME` | 134 | sSC_CONTINUEGME | 是 | 205 | 是 | no-op |  |
| 135 | `SETGMEPLAYTIME` | 135 | sSC_SETGMEPLAYTIME | 是 | 206 | 是 | no-op |  |
| 136 | `SETGMEPAUSETIME` | 136 | sSC_SETGMEPAUSETIME | 是 | 207 | 是 | no-op |  |
| 137 | `SETGMELIMITUSER` | 137 | sSC_SETGMELIMITUSER | 是 | 208 | 是 | no-op |  |
| 138 | `SETEVENTMAP` | 138 | sSC_SETEVENTMAP | 是 | 210 | 是 | no-op |  |
| 139 | `RESETEVENTMAP` | 139 | sSC_RESETEVENTMAP | 是 | 211 | 是 | no-op |  |
| 140 | `TESTREFINEPOINTS` | 140 | sSC_TESTREFINEPOINTS | 是 | 220 | 是 | no-op |  |
| 141 | `RESETREFINEWEAPON` | 141 | sSC_RESETREFINEWEAPON | 是 | 221 | 是 |  |  |
| 142 | `TESTREFINEACCESSORIES` | 142 | sSC_TESTREFINEACCESSORIES | 是 | 222 | 是 | no-op |  |
| 143 | `REFINEACCESSORIES` | 143 | sSC_REFINEACCESSORIES | 是 | 223 | 是 | no-op |  |
| 144 | `APPLYMONMISSION` | 144 | sSC_APPLYMONMISSION | 是 | 314 | 是 |  |  |
| 145 | `MAPMOVER` | 145 | sSC_MAPMOVER | 是 | 226 | 是 |  |  |
| 146 | `ADDSTR` | 146 | sSC_ADDSTR | 是 | 227 | 是 |  |  |
| 147 | `SETEVENTDAMAGE` | 147 | sSC_SETEVENTDAMAGE | 是 | 228 | 是 | no-op |  |
| 148 | `FORMATSTR` | 148 | sSC_FORMATSTR | 是 | 229 | 是 |  |  |
| 149 | `CLEARPATH` | 149 | sSC_CLEARPATH | 是 | 230 | 是 |  |  |
| 150 | `ADDPATH` | 150 | sSC_ADDPATH | 是 | 231 | 是 |  |  |
| 151 | `APPLYPATH` | 151 | sSC_APPLYPATH | 是 | 232 | 是 |  |  |
| 152 | `MAPSPELL` | 152 | sSC_MAPSPELL | 是 | 233 | 是 |  |  |
| 153 | `GIVEEXP` | 153 | sSC_GIVEEXP | 是 | 234 | 是 |  |  |
| 154 | `GROUPMOVE` | 154 | sSC_GROUPMOVE | 是 | 235 | 是 |  |  |
| 155 | `GIVEEXPMAP` | 155 | sSC_GIVEEXPMAP | 是 | 236 | 是 |  |  |
| 156 | `APPLYMONEX` | 156 | sSC_APPLYMONEX | 是 | 237 | 是 |  |  |
| 157 | `CLEARNAMELIST` | 157 | sSC_CLEARNAMELIST | 是 | 238 | 是 |  |  |
| 158 | `TINGCASTLEVISITOR` | 158 | sSC_TINGCASTLEVISITOR | 是 | 239 | 是 |  |  |
| 159 | `MAKEHEALZONE` | 159 | sSC_MAKEHEALZONE | 是 | 561 | 是 |  |  |
| 160 | `MAKEDAMAGEZONE` | 160 | sSC_MAKEDAMAGEZONE | 是 | 562 | 是 |  |  |
| 161 | `CLEARZONE` | 161 | sSC_CLEARZONE | 是 | 563 | 是 |  |  |
| 162 | `READVALUESQL` | 162 | sSC_READVALUESQL | 是 | 566 | 是 |  |  |
| 163 | `READSTRINGSQL` | 163 | sSC_READSTRINGSQL | 是 | 567 | 是 |  |  |
| 164 | `WRITEVALUESQL` | 164 | sSC_WRITEVALUESQL | 是 | 568 | 是 |  |  |
| 165 | `INCVALUESQL` | 165 | sSC_INCVALUESQL | 是 | 569 | 是 |  |  |
| 166 | `DECVALUESQL` | 166 | sSC_DECVALUESQL | 是 | 570 | 是 |  |  |
| 167 | `UPDATEVALUESQL` | 167 | sSC_UPDATEVALUESQL | 是 | 571 | 是 |  |  |
| 168 | `KILLSLAVE` | 168 | sSC_KILLSLAVE | 是 | 260 | 是 |  |  |
| 169 | `SETITEMEVENT` | 169 | sSC_SETITEMEVENT | 是 | 261 | 是 | no-op | 当前已接通脚本物品事件注册表、状态保存、物品/地图/NPC/玩家上下文和标签触发 |
| 170 | `REMOVEITEMEVENT` | 170 | sSC_REMOVEITEMEVENT | 是 | 262 | 是 | no-op | 当前已接通按 key、物品名或 ALL 移除脚本物品事件并保存状态 |
| 171 | `RETURN` | 171 | sSC_RETURN | 是 | 10 | 是 |  |  |
| 172 | `CLEARCASTLEOWNER` | 172 | sSC_CLEARCASTLEOWNER | 是 | 270 | 是 |  |  |
| 173 | `DISSOLUTIONGUILD` | 173 | sSC_DISSOLUTIONGUILD | 是 | 271 | 是 |  |  |
| 174 | `CHANGEGENDER` | 174 | sSC_CHANGEGENDER | 是 | 272 | 是 |  |  |
| 175 | `SETFAME` | 175 | sSC_SETFAME | 是 | 273 | 是 |  |  |
| 176 | `CHANGELEVEL` | 176 | sSC_CHANGELEVEL | 是 | 300 | 是 |  |  |
| 177 | `MARRY` | 177 | sSC_MARRY | 是 | 301 | 是 |  |  |
| 178 | `UNMARRY` | 178 | sSC_UNMARRY | 是 | 302 | 是 |  |  |
| 179 | `GETMARRY` | 179 | sSC_GETMARRY | 是 | 303 | 是 |  |  |
| 180 | `GETMASTER` | 180 | sSC_GETMASTER | 是 | 304 | 是 |  |  |
| 181 | `CLEARSKILL` | 181 | sSC_CLEARSKILL | 是 | 305 | 是 |  |  |
| 182 | `DELNOJOBSKILL` | 182 | sSC_DELNOJOBSKILL | 是 | 306 | 是 |  |  |
| 183 | `DELSKILL` | 183 | sSC_DELSKILL | 是 | 307 | 是 |  |  |
| 184 | `ADDSKILL` | 184 | sSC_ADDSKILL | 是 | 308 | 是 |  |  |
| 185 | `SKILLLEVEL` | 185 | sSC_SKILLLEVEL | 是 | 309 | 是 |  |  |
| 186 | `CHANGEPKPOINT` | 186 | sSC_CHANGEPKPOINT | 是 | 310 | 是 |  |  |
| 187 | `CHANGEEXP` | 187 | sSC_CHANGEEXP | 是 | 311 | 是 |  |  |
| 188 | `CHANGEJOB` | 188 | sSC_CHANGEJOB | 是 | 312 | 是 |  |  |
| 189 | `MISSION` | 189 | sSC_MISSION | 是 | 313 | 是 |  |  |
| 190 | `MOBPLACE` | 190 | sSC_MOBPLACE | 是 | 314 | 是 |  |  |
| 191 | `SETMEMBERTYPE` | 191 | sSC_SETMEMBERTYPE | 是 | 315 | 是 |  |  |
| 192 | `SETMEMBERLEVEL` | 192 | sSC_SETMEMBERLEVEL | 是 | 316 | 是 |  |  |
| 193 | `GAMEGOLD` | 193 | sSC_GAMEGOLD | 是 | 317 | 是 |  |  |
| 194 | `AUTOADDGAMEGOLD` | 194 | sSC_AUTOADDGAMEGOLD | 是 | 318 | 是 |  |  |
| 195 | `AUTOSUBGAMEGOLD` | 195 | sSC_AUTOSUBGAMEGOLD | 是 | 319 | 是 |  |  |
| 196 | `CHANGENAMECOLOR` | 196 | sSC_CHANGENAMECOLOR | 是 | 320 | 是 |  |  |
| 197 | `CHANGESLAVENAMECOLOR` | 197 | sSC_CHANGESLAVENAMECOLOR | 是 | 469 | 是 |  |  |
| 198 | `CLEARPASSWORD` | 198 | sSC_CLEARPASSWORD | 是 | 321 | 是 |  |  |
| 199 | `RENEWLEVEL` | 199 | sSC_RENEWLEVEL | 是 | 322 | 是 |  |  |
| 200 | `KILLMONEXPRATE` | 200 | sSC_KILLMONEXPRATE | 是 | 323 | 是 |  |  |
| 201 | `POWERRATE` | 201 | sSC_POWERRATE | 是 | 324 | 是 |  |  |
| 202 | `CHANGEPERMISSION` | 202 | sSC_CHANGEPERMISSION | 是 | 326 | 是 |  |  |
| 203 | `KILL` | 203 | sSC_KILL | 是 | 327 | 是 |  |  |
| 204 | `KICK` | 204 | sKICK, sSC_KICK | 是 | 328 | 是 |  |  |
| 205 | `BONUSPOINT` | 205 | sSC_BONUSPOINT | 是 | 329 | 是 |  |  |
| 206 | `RESTRENEWLEVEL` | 206 | sSC_RESTRENEWLEVEL | 是 | 330 | 是 |  |  |
| 207 | `DELMARRY` | 207 | sSC_DELMARRY | 是 | 331 | 是 |  |  |
| 208 | `DELMASTER` | 208 | sSC_DELMASTER | 是 | 332 | 是 |  |  |
| 209 | `MASTER` | 209 | sSC_MASTER | 是 | 333 | 是 |  |  |
| 210 | `UNMASTER` | 210 | sSC_UNMASTER | 是 | 334 | 是 |  |  |
| 211 | `CREDITPOINT` | 211 | sSC_CREDITPOINT | 是 | 335 | 是 |  |  |
| 212 | `CLEARNEEDITEMS` | 212 | sSC_CLEARNEEDITEMS | 是 | 336 | 是 |  |  |
| 213 | `CLEARMAKEITEMS` | 213 | sSC_CLEARMAKEITEMS | 是 | 337 | 是 |  |  |
| 214 | `SETSENDMSGFLAG` | 214 | sSC_SETSENDMSGFLAG | 是 | 338 | 是 |  |  |
| 215 | `UPGRADEITEM` | 215 | sSC_UPGRADEITEMS | 是 | 339 | 是 |  |  |
| 216 | `UPGRADEITEMEX` | 216 | sSC_UPGRADEITEMSEX | 是 | 340 | 是 |  |  |
| 217 | `MONGENEX` | 217 | sSC_MONGENEX | 是 | 341 | 是 |  |  |
| 218 | `CLEARMAPMON` | 218 | sSC_CLEARMAPMON | 是 | 342 | 是 |  |  |
| 219 | `SETMPAMODE` | 219 | sSC_SETMAPMODE | 是 | 343 | 是 |  |  |
| 220 | `GAMEPOINT` | 220 | sSC_GAMEPOINT | 是 | 344 | 是 |  |  |
| 221 | `PKZONE` | 221 | sSC_PKZONE | 是 | 345 | 是 |  |  |
| 222 | `RESTBONUSPOINT` | 222 | sSC_RESTBONUSPOINT | 是 | 346 | 是 |  |  |
| 223 | `TAKECASTLEGOLD` | 223 | sSC_TAKECASTLEGOLD | 是 | 347 | 是 |  |  |
| 224 | `HUMANHP` | 224 | sSC_HUMANHP | 是 | 348 | 是 |  |  |
| 225 | `HUMANMP` | 225 | sSC_HUMANMP | 是 | 349 | 是 |  |  |
| 226 | `GUILDBUILDPOINT` | 226 | sSC_BUILDPOINT | 是 | 350 | 是 |  |  |
| 227 | `GUILDAURAEPOINT` | 227 | sSC_AURAEPOINT | 是 | 351 | 是 |  |  |
| 228 | `GUILDSTABILITYPOINT` | 228 | sSC_STABILITYPOINT | 是 | 352 | 是 |  |  |
| 229 | `GUILDFLOURISHPOINT` | 229 | sSC_FLOURISHPOINT | 是 | 353 | 是 |  |  |
| 230 | `OPENITEMBOX` | 230 | sSC_OPENMAGICBOX | 是 | 354 | 是 |  |  |
| 231 | `SETRANKLEVELNAME` | 231 | sSC_SETRANKLEVELNAME | 是 | 355 | 是 |  |  |
| 232 | `GMEXECUTE` | 232 | sSC_GMEXECUTE | 是 | 356 | 是 |  |  |
| 233 | `GUILDCHIEFITEMCOUNT` | 233 | sSC_GUILDCHIEFITEMCOUNT | 是 | 357 | 是 |  |  |
| 234 | `ADDNAMEDATELIST` | 234 | sSC_ADDNAMEDATELIST | 是 | 358 | 是 |  |  |
| 235 | `ADDNAMEDATETIMELIST` | 235 | sSC_ADDNAMEDATETIMELIST | 是 | 424 | 是 |  |  |
| 236 | `DELNAMEDATELIST` | 236 | sSC_DELNAMEDATELIST | 是 | 359 | 是 |  |  |
| 237 | `MOBFIREBURN` | 237 | sSC_MOBFIREBURN | 是 | 360 | 是 |  |  |
| 238 | `MESSAGEBOX` | 238 | sSC_MESSAGEBOX | 是 | 361 | 是 |  |  |
| 239 | `SETSCRIPTFLAG` | 239 | sSC_SETSCRIPTFLAG | 是 | 362 | 是 |  |  |
| 240 | `SETAUTOGETEXP` | 240 | sSC_SETAUTOGETEXP | 是 | 363 | 是 |  |  |
| 241 | `VAR` | 241 | sSC_VAR | 是 | 364 | 是 |  |  |
| 242 | `LOADVAR` | 242 | sSC_LOADVAR | 是 | 365 | 是 |  |  |
| 243 | `SAVEVAR` | 243 | sSC_SAVEVAR | 是 | 366 | 是 |  |  |
| 244 | `CALCVAR` | 244 | sSC_CALCVAR | 是 | 367 | 是 |  |  |
| 245 | `OFFLINEPLAY` | 245 | sSC_OFFLINEPLAY | 是 | 507 | 是 |  |  |
| 246 | `KICKOFFLINE` | 246 | sSC_KICKOFFLINE | 是 | 461 | 是 |  |  |
| 247 | `STARTTAKEGOLD` | 247 | sSC_STARTTAKEGOLD | 是 | 554 | 是 |  |  |
| 248 | `CLEARDELAYGOTO` | 248 | sCLEARDELAYGOTO, sSC_CLEARDELAYGOTO | 是 | 256 | 是 |  |  |
| 249 | `CHANGERECOMMENDGAMEGOLD` | 249 | sSC_CHANGERECOMMENDGAMEGOLD | 是 | 510 | 是 |  |  |
| 250 | `ANSIREPLACETEXT` | 250 | sSC_ANSIREPLACETEXT | 是 | 402 | 是 |  |  |
| 251 | `ENCODETEXT` | 251 | sSC_ENCODETEXT | 是 | 398 | 是 |  |  |
| 252 | `DECODETEXT` | 252 | sSC_DECODETEXT | 是 | 399 | 是 |  |  |
| 253 | `ADDTEXTLIST` | 253 | sSC_ADDTEXTLIST | 是 | 405 | 是 |  |  |
| 254 | `DELTEXTLIST` | 254 | sSC_DELTEXTLIST | 是 | 406 | 是 |  |  |
| 255 | `GROUPMAPMOVE` | 255 | sSC_GROUPMAPMOVE | 是 | 374 | 是 |  |  |
| 256 | `RECALLHUMAN` | 256 | sSC_RECALLHUMAN | 是 | 482 | 是 |  |  |
| 257 | `REGOTO` | 257 | sSC_REGOTO | 是 | 483 | 是 |  |  |
| 258 | `INTTOSTR` | 258 | sSC_INTTOSTR | 是 | 396 | 是 |  |  |
| 259 | `STRTOINT` | 259 | sSC_STRTOINT | 是 | 397 | 是 |  |  |
| 260 | `GUILDMOVE` | 260 | sSC_GUILDMOVE | 是 | 422 | 是 |  |  |
| 261 | `GUILDMAPMOVE` | 261 | sSC_GUILDMAPMOVE | 是 | 423 | 是 |  |  |
| 262 | `RANDOMMOVE` | 262 | sSC_RANDOMMOVE | 是 | 457 | 是 |  |  |
| 263 | `USEBONUSPOINT` | 263 | sSC_USEBONUSPOINT | 是 | 547 | 是 |  |  |
| 264 | `CHANGEHUMABILITY` | 264 | sSC_CHANGEHUMABILITY | 是 | 512 | 是 |  |  |
| 265 | `TAKEONITEM` | 265 | sSC_TAKEONITEM | 是 | 479 | 是 |  |  |
| 266 | `GETUSERITEMNAME` | 266 | sSC_GETUSERITEMNAME | 是 | 480 | 是 |  |  |
| 267 | `TAKEOFFITEM` | 267 | sSC_TAKEOFFITEM | 是 | 481 | 是 |  |  |
| 268 | `GIVEEX` | 268 | sSC_GIVEEX | 是 | 3 | 是 |  |  |
| 269 | `TIMEOPEN` | 269 | sSC_TIMEOPEN | 是 | 550 | 是 |  |  |
| 270 | `TIMECLOSE` | 270 | sSC_TIMECLOSE | 是 | 551 | 是 |  |  |
| 271 | `GUILDMEMBERMAXLIMIT` | 271 | sSC_GUILDMEMBERMAXLIMIT | 是 | 499 | 是 |  |  |
| 272 | `ADDGUILDNAMEDATELIST` | 272 | sSC_ADDGUILDNAMEDATELIST | 是 | 497 | 是 |  |  |
| 273 | `DELGUILDNAMEDATELIST` | 273 | sSC_DELGUILDNAMEDATELIST | 是 | 498 | 是 |  |  |
| 274 | `GOHOME` | 274 | sSC_GOHOME | 是 | 458 | 是 |  |  |
| 275 | `ADDBLOCKIPLIST` | 275 | sSC_ADDBLOCKIPLIST | 是 | 465 | 是 |  |  |
| 276 | `MOVEDATA` | 276 | 否 | 是 | 25 | 是 |  |  |
| 277 | `CREATEFILE` | 277 | sSC_CREATEFILE | 是 | 408 | 是 |  |  |
| 278 | `SENDCOLORMSG` | 278 | sSC_SENDCOLORMSG | 是 | 421 | 是 |  |  |
| 279 | `ADDRANDOMMAPGATE` | 279 | sSC_ADDRANDOMMAPGATE | 是 | 536 | 是 |  |  |
| 280 | `DELRANDOMMAPGATE` | 280 | sSC_DELRANDOMMAPGATE | 是 | 537 | 是 |  |  |
| 281 | `GETRANDOMMAPGATE` | 281 | sSC_GETRANDOMMAPGATE | 是 | 538 | 是 |  |  |
| 282 | `OPENBOOK` | 282 | sSC_OPENBOOK | 是 | 559 | 是 |  |  |
| 283 | `OPENBOX` | 283 | sSC_OPENBOX | 是 | 560 | 是 |  |  |
| 284 | `CHANGEITEMS` | 284 | sSC_CHANGEITEMS | 是 | 558 | 是 |  |  |
| 285 | `CLEARREMEMBER` | 285 | sSC_CLEARREMEMBER | 是 | 418 | 是 |  |  |
| 286 | `SENDMOVEMSG` | 286 | sSC_SENDMOVEMSG | 是 | 484 | 是 |  |  |
| 287 | `SETITEMSLIGHT` | 287 | sSC_SETITEMSLIGHT | 是 | 471 | 是 |  |  |
| 288 | `READRANDOMSTR` | 288 | sSC_READRANDOMSTR | 是 | 404 | 是 |  |  |
| 289 | `CHANGERANGEMONPOS` | 289 | sSC_CHANGERANGEMONPOS | 是 | 535 | 是 |  |  |
| 290 | `READ` | 290 | sSC_READ | 是 | 410 | 是 |  |  |
| 291 | `WRITE` | 291 | sSC_WRITE | 是 | 411 | 是 |  |  |
| 292 | `CHANGEITEMNEWADDVALUE` | 292 | sSC_CHANGEITEMNEWADDVALUE | 是 | 557 | 是 | no-op | 当前已接通 TUserItem.btValue[0..13] / DuraMax 写入；完整 32 项元素/扩展字段仍无承载字段 |
| 293 | `CLEARSTONEUPGRADE` | 293 | sSC_CLEARSTONEUPGRADE | 是 | 515 | 是 |  |  |
| 294 | `ADDFUNITEMDURA` | 294 | sSC_ADDFUNITEMDURA | 是 | 552 | 是 |  |  |
| 295 | `OPENHOMEPAGE` | 295 | sSC_OPENHOMEPAGE | 是 | 459 | 是 |  |  |
| 296 | `PKZONEX` | 296 | sSC_PKZONEX | 是 | 345 | 是 |  |  |
| 297 | `SETITEMSLIGHTEX` | 297 | sSC_SETITEMSLIGHTEX | 是 | 472 | 是 |  |  |
| 298 | `SPELL` | 298 | sSC_SPELL | 是 | 543 | 是 |  |  |
| 299 | `ADDMAPMAGICEVENT` | 299 | sSC_ADDMAPMAGICEVENT | 是 | 544 | 是 |  |  |
| 300 | `RANDOMADDMAPMAGICEVENT` | 300 | sSC_RANDOMADDMAPMAGICEVENT | 是 | 545 | 是 |  |  |
| 301 | `SNOW` | 301 | sSC_SNOW | 是 | 608 | 是 | no-op | 当前已接通地图雪状态、MapInfo 标志、DAYCHANGING 雪状态刷新和换图恢复 |
| 302 | `RANDOMUPGRADEITEM` | 302 | sSC_RANDOMUPGRADEITEM | 是 | 491 | 是 |  |  |
| 303 | `LOCK` | 303 | sSC_LOCK | 是 | 492 | 是 |  |  |
| 304 | `UNLOCK` | 304 | sSC_UNLOCK | 是 | 493 | 是 |  |  |
| 305 | `GETDUELITEMS` | 305 | sSC_GETDUELITEMS | 是 | 609 | 是 | no-op | 当前已接通进程内决斗奖池/押注物品登记、死亡/离图/下线结算和胜者领奖 |
| 306 | `CANUSEITEM` | 306 | sSC_CANUSEITEM | 是 | 487 | 是 |  |  |
| 307 | `AUTOGOTOXY` | 307 | sSC_AUTOGOTOXY | 是 | 530 | 是 |  |  |
| 308 | `CHANGENEWSTATUS` | 308 | sSC_CHANGENEWSTATUS | 是 | 511 | 是 |  |  |
| 309 | `SENDDELAYMSG` | 309 | sSC_SENDDELAYMSG | 是 | 504 | 是 |  |  |
| 310 | `ACTVARLIST` | 310 | sSC_ACTVARLIST | 是 | 516 | 是 |  |  |
| 311 | `SORTHUMVARTOLIST` | 311 | sSC_SORTHUMVARTOLIST | 是 | 517 | 是 |  |  |
| 312 | `SORTHUMVARTOLISTEX` | 312 | sSC_SORTHUMVARTOLISTEX | 是 | 518 | 是 |  |  |
| 313 | `SETMASKED` | 313 | sSC_SETMASKED | 是 | 456 | 是 |  |  |
| 314 | `SENDCENTERMSG` | 314 | sSC_SENDCENTERMSG | 是 | 415 | 是 |  |  |
| 315 | `CHANGEUSEITEMSTARSLEVEL` | 315 | sSC_CHANGEUSEITEMSTARSLEVEL | 是 | 513 | 是 |  |  |
| 316 | `CHANGEBAGITEMSTARSLEVEL` | 316 | sSC_CHANGEBAGITEMSTARSLEVEL | 是 | 514 | 是 |  |  |
| 317 | `BINDBAGITEM` | 317 | sSC_BINDBAGITEM | 是 | 490 | 是 |  |  |
| 318 | `SETONTIMER` | 318 | sSC_SETONTIMER | 是 | 419 | 是 |  |  |
| 319 | `SETOFFTIMER` | 319 | sSC_SETOFFTIMER | 是 | 420 | 是 |  |  |
| 320 | `PLAYSOUND` | 320 | sSC_PLAYSOUND | 是 | 610 | 是 | no-op | 当前已接通 SM_PLAYSOUND 音效路径下发、范围广播、循环/次数参数和日志 |
| 321 | `SHOWEFFECT` | 321 | sSC_SHOWEFFECT | 是 | 462 | 是 |  |  |
| 322 | `CHANGEITEMVALUE` | 322 | sSC_CHANGEITEMVALUE | 是 | 488 | 是 |  |  |
| 323 | `CHANGEITEMDURA` | 323 | sSC_CHANGEITEMDURA | 是 | 489 | 是 |  |  |
| 324 | `VIBRATION` | 324 | sSC_VIBRATION | 是 | 611 | 是 | no-op | 当前已接通 SM_VIBRATION 震动参数下发、范围广播和日志 |
| 325 | `OPENBIGDIALOGBOX` | 325 | sSC_OPENBIGDIALOGBOX | 是 | 508 | 是 |  |  |
| 326 | `CLOSEBIGDIALOGBOX` | 326 | sSC_CLOSEBIGDIALOGBOX | 是 | 509 | 是 |  |  |
| 327 | `TAGMAPMOVE` | 327 | sSC_TAGMAPMOVE | 是 | 417 | 是 |  |  |
| 328 | `TAGMAPINFO` | 328 | sSC_TAGMAPINFO | 是 | 416 | 是 |  |  |
| 329 | `AISTART` | 329 | sSC_AISTART | 是 | 526 | 是 |  |  |
| 330 | `AISTOP` | 330 | sSC_AISTOP | 是 | 527 | 是 |  |  |
| 331 | `CHANGEIPADDRESS` | 331 | sSC_CHANGEIPADDRESS | 是 | 466 | 是 |  |  |
| 332 | `CHANGEATTATCKMODE` | 332 | sSC_CHANGEATTATCKMODE | 是 | 395 | 是 |  |  |
| 333 | `AILOGON` | 333 | sSC_AILOGON | 是 | 520 | 是 |  |  |
| 334 | `AILOGONEX` | 334 | sSC_AILOGONEX | 是 | 521 | 是 |  |  |
| 335 | `KICKALL` | 335 | sSC_KICKALL | 是 | 460 | 是 |  |  |
| 336 | `TAKEITEMLIST` | 336 | sSC_TAKEITEMLIST | 是 | 486 | 是 |  |  |
| 337 | `SHOWRANKLEVLNAME` | 337 | sSC_SHOWRANKLEVLNAME | 是 | 500 | 是 |  |  |
| 338 | `LOADROBOTCONFIG` | 338 | sSC_LOADROBOTCONFIG | 是 | 501 | 是 |  |  |
| 339 | `DUMMYLOGON` | 339 | sSC_DUMMYLOGON | 是 | 519 | 是 |  |  |
| 340 | `SETDUMMYCONFIGFILENAME` | 340 | sSC_SETDUMMYCONFIGFILENAME | 是 | 522 | 是 |  |  |
| 341 | `LOADDUMMYCONFIGFILE` | 341 | sSC_LOADDUMMYCONFIGFILE | 是 | 523 | 是 |  |  |
| 342 | `GETDUMMYNAME` | 342 | sGETDUMMYNAME | 是 | 385 | 是 |  |  |
| 343 | `SETDUMMYHERONAME` | 343 | sSC_SETDUMMYHERONAME | 是 | 548 | 是 |  |  |
| 344 | `DUMMYSTART` | 344 | sSC_DUMMYSTART | 是 | 524 | 是 |  |  |
| 345 | `DUMMYSTOP` | 345 | sSC_DUMMYSTOP | 是 | 525 | 是 |  |  |
| 346 | `DUMMYAUTOTARGET` | 346 | sSC_DUMMYAUTOTARGET | 是 | 528 | 是 |  |  |
| 347 | `AUTOUSEMAGIC` | 347 | sSC_AUTOUSEMAGIC | 是 | 529 | 是 |  |  |
| 348 | `ACTMISSION` | 348 | sSC_ACTMISSION | 是 | 313 | 是 |  |  |
| 349 | `GUILDRECALL` | 349 | sSC_GUILDRECALL | 是 | 368 | 是 |  |  |
| 350 | `GROUPADDLIST` | 350 | sSC_GROUPADDLIST | 是 | 369 | 是 |  |  |
| 351 | `CLEARLIST` | 351 | sSC_CLEARLIST | 是 | 370 | 是 |  |  |
| 352 | `GROUPRECALL` | 352 | sSC_GROUPRECALL | 是 | 371 | 是 |  |  |
| 353 | `GROUPMOVEMAP` | 353 | sSC_GROUPMOVEMAP | 是 | 372 | 是 |  |  |
| 354 | `SAVESLAVES` | 354 | sSC_SAVESLAVES | 是 | 373 | 是 |  |  |
| 355 | `CHECKUSERDATE` | 355 | sCHECKUSERDATE | 是 | 375 | 是 | no-op | 执行态参考无业务语义，当前保持空动作且不计入迁移缺口；条件态已接通日期名单判断 |
| 356 | `ADDUSERDATE` | 356 | sADDUSERDATE | 是 | 376 | 是 |  |  |
| 357 | `DELUSERDATE` | 357 | sDELUSERDATE | 是 | 377 | 是 |  |  |
| 358 | `OFFLINE` | 358 | sSC_OffLine | 是 | 379 | 是 |  |  |
| 359 | `REPAIRALL` | 359 | sSC_REPAIRALL | 是 | 380 | 是 |  |  |
| 360 | `SETRANDOMNO` | 360 | sSC_SETRANDOMNO | 是 | 381 | 是 |  |  |
| 361 | `QUERYBAGITEMS` | 361 | sSC_QUERYBAGITEMS | 是 | 382 | 是 |  |  |
| 362 | `THROWITEM` | 362 | sTHROWITEM | 是 | 384 | 是 |  |  |
| 363 | `OPENYBDEAL` | 363 | sOPENYBDEAL | 是 | 252 | 是 |  |  |
| 364 | `QUERYYBSELL` | 364 | sQUERYYBSELL | 是 | 253 | 是 |  |  |
| 365 | `QUERYYBDEAL` | 365 | sQUERYYBDEAL | 是 | 254 | 是 |  |  |
| 366 | `DELAYGOTO` | 366 | sDELAYGOTO, sSC_DELAYGOTO | 是 | 255 | 是 |  |  |
| 367 | `DELAYCALL` | 367 | sDELAYCALL | 是 | 120 | 是 |  |  |
| 368 | `QUERYVALUE` | 368 | sSC_QUERYVALUE | 是 | 386 | 是 |  |  |
| 369 | `KILLSLAVENAME` | 369 | sSC_KILLSLAVENAME | 是 | 468 | 是 |  |  |
| 370 | `GETCALLMOB` | 370 | sSC_GETCALLMOB | 是 | 531 | 是 |  |  |
| 371 | `QUERYITEMDLG` | 371 | sSC_QUERYITEMDLG | 是 | 387 | 是 |  |  |
| 372 | `UPGRADEDLGITEM` | 372 | sSC_UPGRADEDLGITEM | 是 | 388 | 是 |  |  |
| 373 | `GETDLGITEMVALUE` | 373 | sSC_GETDLGITEMVALUE | 是 | 475 | 是 |  |  |
| 374 | `TAKEDLGITEM` | 374 | sSC_TAKEDLGITEM | 是 | 476 | 是 |  |  |
| 375 | `LINKPICKUPITEM` | 375 | sSC_LINKPICKUPITEM | 是 | 532 | 是 |  |  |
| 376 | `DELLINELIST` | 376 | sSC_DELLINELIST | 是 | 391 | 是 |  |  |
| 377 | `SENDSCROLLMSG` | 377 | sSC_SENDSCROLLMSG | 是 | 392 | 是 |  |  |
| 378 | `WEBBROWSER` | 378 | sSC_WEBBROWSER | 是 | 393 | 是 |  |  |
| 379 | `RECALLHERO` | 379 | sSC_RECALLHERO | 是 | 394 | 是 |  |  |
| 380 | `ABILITYADD` | 380 | sSC_ABILITYADD | 是 | 389 | 是 |  |  |
| 381 | `HORSERIDINGBAN` | 381 | sSC_HORSERIDINGBAN | 是 | 467 | 是 |  |  |
| 382 | `SETOFFLINEPLAY` | 382 | sSC_SETOFFLINEPLAY | 是 | 614 | 是 |  |  |
| 383 | `MAPKILLMONEXPRATE` | 383 | sSC_MAPKILLMONEXPRATE | 是 | 470 | 是 |  |  |
| 384 | `GETLISTSTRING` | 384 | sSC_GETLISTSTRING | 是 | 412 | 是 |  |  |
| 385 | `GETSTRINGPOS` | 385 | sSC_GETSTRINGPOS | 是 | 400 | 是 |  |  |
| 386 | `GETRANDOMTEXT` | 386 | sSC_GETRANDOMTEXT | 是 | 403 | 是 |  |  |
| 387 | `ADDTEXTLISTEX` | 387 | sSC_ADDTEXTLISTEX | 是 | 407 | 是 |  |  |
| 388 | `SETSTRINGBLANK` | 388 | sSC_SETSTRINGBLANK | 是 | 401 | 是 |  |  |
| 389 | `ADDGUILDMEMBER` | 389 | sSC_ADDGUILDMEMBER | 是 | 502 | 是 |  |  |
| 390 | `DELGUILDMEMBER` | 390 | sSC_DELGUILDMEMBER | 是 | 503 | 是 |  |  |
| 391 | `CHANGEGUILDMASTER` | 391 | sSC_CHANGEGUILDMASTER | 是 | 542 | 是 |  |  |
| 392 | `FORCEDIRECTORIES` | 392 | sSC_FORCEDIRECTORIES | 是 | 409 | 是 |  |  |
| 393 | `DELNPC` | 393 | sSC_DELNPC | 是 | 549 | 是 |  |  |
| 394 | `SETSHOWITEMMSG` | 394 | sSC_SETSHOWITEMMSG | 是 | 473 | 是 |  |  |
| 395 | `GETMAPROUTEINFO` | 395 | sSC_GETMAPROUTEINFO | 是 | 539 | 是 |  |  |
| 396 | `TAKEMINE` | 396 | sSC_TAKEMINE | 是 | 485 | 是 |  |  |
| 397 | `ENABLESENDSAY` | 397 | sSC_ENABLESENDSAY | 是 | 463 | 是 |  |  |
| 398 | `CHANGEHEARMSGCOLOR` | 398 | sSC_CHANGEHEARMSGCOLOR | 是 | 505 | 是 |  |  |
| 399 | `GIVEFOUNDRYITEM` | 399 | sSC_GIVEFOUNDRYITEM | 是 | 533 | 是 |  |  |
| 400 | `SHOWFOUNDRYITEM` | 400 | sSC_SHOWFOUNDRYITEM | 是 | 534 | 是 |  |  |
| 401 | `GETPOSENAME` | 401 | sSC_GETPOSENAME | 是 | 464 | 是 |  |  |
| 402 | `GETOPPOSITEHUMNAME` | 402 | sSC_GETOPPOSITEHUMNAME | 是 | 464 | 是 |  |  |
| 403 | `CREATEGROUPFAIL` | 403 | sSC_CREATEGROUPFAIL | 是 | 506 | 是 |  |  |
| 404 | `CHALLENGMAPMOVE` | 404 | sSC_CHALLENGMAPMOVE | 是 | 541 | 是 |  |  |
| 405 | `GETCHALLENGEBAKITEM` | 405 | sSC_GETCHALLENGEBAKITEM | 是 | 612 | 是 | no-op | 当前已接通挑战备份物品返还，CHALLENGMAPMOVE 会登记挑战态并在离图/下线时返还 |
| 406 | `OPENUPGRADEDLG` | 406 | sSC_OPENUPGRADEDLG | 是 | 477 | 是 |  |  |
| 407 | `OPENITEMBOXEX` | 407 | sSC_OPENITEMBOXEX | 是 | 478 | 是 |  |  |
| 408 | `RECLAIMITEM` | 408 | sSC_RECLAIMITEM | 是 | 540 | 是 |  |  |
| 409 | `GOTOLABEL` | 409 | sSC_GOTOLABEL | 是 | 494 | 是 |  |  |
| 410 | `GOTOLABELEX` | 410 | sSC_GOTOLABELEX | 是 | 495 | 是 |  |  |
| 411 | `SETITEMSTATE` | 411 | sSC_SETITEMSTATE | 是 | 413 | 是 |  |  |
| 412 | `GIVESTATEITEM` | 412 | sSC_GIVESTATEITEM | 是 | 414 | 是 |  |  |
| 413 | `HCALL` | 413 | sSC_HCALL | 是 | 496 | 是 |  |  |

## 条件命令逐项对照

| # | 参考命令 | 参考值 | M2Share 常量 | 原名解析 | 解析值 | NPC 分派 | 参考兼容 | 说明 |
|---:|---|---:|---|---|---|---|---|---|
| 1 | `CHECK` | 1 | sCHECK | 是 | 1 | 是 |  |  |
| 2 | `RANDOM` | 2 | sRANDOM | 是 | 2 | 是 |  |  |
| 3 | `GENDER` | 3 | sGENDER | 是 | 3 | 是 |  |  |
| 4 | `DAYTIME` | 4 | sDAYTIME | 是 | 4 | 是 |  |  |
| 5 | `CHECKOPEN` | 5 | sCHECKOPEN | 是 | 5 | 是 |  |  |
| 6 | `CHECKUNIT` | 6 | sCHECKUNIT | 是 | 6 | 是 |  |  |
| 7 | `CHECKLEVEL` | 7 | sCHECKLEVEL | 是 | 7 | 是 |  |  |
| 8 | `CHECKJOB` | 8 | sCHECKJOB | 是 | 8 | 是 |  |  |
| 9 | `CHECKBBCOUNT` | 9 | sCHECKBBCOUNT | 是 | 9 | 是 |  |  |
| 10 | `CHECKITEM` | 10 | sCHECKITEM | 是 | 20 | 是 |  |  |
| 11 | `CHECKITEMW` | 11 | sCHECKITEMW | 是 | 21 | 是 |  |  |
| 12 | `CHECKGOLD` | 12 | sCHECKGOLD | 是 | 22 | 是 |  |  |
| 13 | `ISTAKEITEM` | 13 | sISTAKEITEM | 是 | 23 | 是 |  |  |
| 14 | `CHECKDURA` | 14 | sCHECKDURA | 是 | 24 | 是 |  |  |
| 15 | `CHECKDURAEVA` | 15 | sCHECKDURAEVA | 是 | 25 | 是 |  |  |
| 16 | `DAYOFWEEK` | 16 | sDAYOFWEEK | 是 | 26 | 是 |  |  |
| 17 | `HOUR` | 17 | sHOUR | 是 | 27 | 是 |  |  |
| 18 | `MIN` | 18 | sMIN | 是 | 28 | 是 |  |  |
| 19 | `CHECKPKPOINT` | 19 | sCHECKPKPOINT | 是 | 29 | 是 |  |  |
| 20 | `CHECKLUCKYPOINT` | 20 | sCHECKLUCKYPOINT | 是 | 30 | 是 |  |  |
| 21 | `CHECKMONMAP` | 21 | sCHECKMONMAP | 是 | 31 | 是 |  |  |
| 22 | `CHECKMONAREA` | 22 | sCHECKMONAREA | 是 | 32 | 是 |  |  |
| 23 | `CHECKHUM` | 23 | sCHECKHUM | 是 | 33 | 是 |  |  |
| 24 | `CHECKBAGGAGE` | 24 | sCHECKBAGGAGE | 是 | 34 | 是 |  |  |
| 25 | `EQUAL` | 25 | sEQUAL | 是 | 35 | 是 |  |  |
| 26 | `LARGE` | 26 | sLARGE | 是 | 36 | 是 |  |  |
| 27 | `SMALL` | 27 | sSMALL | 是 | 37 | 是 |  |  |
| 28 | `CHECKMAGIC` | 28 | sSC_CHECKMAGIC | 是 | 38 | 是 |  |  |
| 29 | `CHKMAGICLEVEL` | 29 | sSC_CHKMAGICLEVEL | 是 | 207 | 是 |  |  |
| 30 | `CHECKMONRECALL` | 30 | sSC_CHECKMONRECALL | 是 | 40 | 是 |  |  |
| 31 | `CHECKHORSE` | 31 | sSC_CHECKHORSE | 是 | 41 | 是 |  |  |
| 32 | `CHECKRIDING` | 32 | sSC_CHECKRIDING | 是 | 42 | 是 |  |  |
| 33 | `STARTDAILYQUEST` | 33 | sSC_STARTDAILYQUEST | 是 | 45 | 是 | unsupported | 当前已接通每日任务启动判断，启动时同步 QuestUnitOpen |
| 34 | `CHECKDAILYQUEST` | 34 | sSC_CHECKDAILYQUEST | 是 | 46 | 是 | unsupported | 当前已接通每日任务状态判断，并同步 QuestUnit 完成位 |
| 35 | `RANDOMEX` | 35 | sSC_RANDOMEX | 是 | 47 | 是 |  |  |
| 36 | `CHECKNAMELIST` | 36 | sCHECKNAMELIST | 是 | 48 | 是 |  |  |
| 37 | `CHECKWEAPONLEVEL` | 37 | sSC_CHECKWEAPONLEVEL | 是 | 49 | 是 |  |  |
| 38 | `CHECKWEAPONATOM` | 38 | sSC_CHECKWEAPONATOM | 是 | 50 | 是 | unsupported | 当前已接通当前武器元素类型和强度判断 |
| 39 | `CHECKREFINEWEAPON` | 39 | sSC_CHECKREFINEWEAPON | 是 | 51 | 是 |  |  |
| 40 | `CHECKWEAPONMCTYPE` | 40 | sSC_CHECKWEAPONMCTYPE | 是 | 52 | 是 | unsupported | 当前已接通当前武器魔法类型判断 |
| 41 | `CHECKREFINEITEM` | 41 | sSC_CHECKREFINEITEM | 是 | 53 | 是 | unsupported |  |
| 42 | `HASWEAPONATOM` | 42 | sSC_HASWEAPONATOM | 是 | 54 | 是 | unsupported | 当前已接通当前武器元素存在判断 |
| 43 | `ISGUILDMASTER` | 43 | sSC_ISGUILDMASTER | 是 | 55 | 是 |  |  |
| 44 | `CANPROPOSECASTLEWAR` | 44 | sSC_CANPROPOSECASTLEWAR | 是 | 56 | 是 |  |  |
| 45 | `CANHAVESHOOTER` | 45 | sSC_CANHAVESHOOTER | 是 | 57 | 是 | unsupported |  |
| 46 | `CHECKFAME` | 46 | sSC_CHECKFAME | 是 | 58 | 是 |  |  |
| 47 | `ISONCASTLEWAR` | 47 | sSC_ISONCASTLEWAR | 是 | 59 | 是 |  |  |
| 48 | `ISONREADYCASTLEWAR` | 48 | sSC_ISONREADYCASTLEWAR | 是 | 60 | 是 |  |  |
| 49 | `ISCASTLEGUILD` | 49 | sSC_ISCASTLEGUILD | 是 | 61 | 是 |  |  |
| 50 | `ISATTACKGUILD` | 50 | sSC_ISATTACKGUILD | 是 | 63 | 是 |  |  |
| 51 | `ISDEFENSEGUILD` | 51 | sSC_ISDEFENSEGUILD | 是 | 65 | 是 |  |  |
| 52 | `CHECKSHOOTER` | 52 | sSC_CHECKSHOOTER | 是 | 66 | 是 | unsupported |  |
| 53 | `CHECKSAVEDSHOOTER` | 53 | sSC_CHECKSAVEDSHOOTER | 是 | 67 | 是 | unsupported |  |
| 54 | `HAVEGUILD` | 54 | sSC_HASGUILD | 是 | 68 | 是 |  |  |
| 55 | `CHECKCASTLEDOOR` | 55 | sSC_CHECKCASTLEDOOR | 是 | 69 | 是 |  |  |
| 56 | `CHECKCASTLEDOOROPEN` | 56 | sSC_CHECKCASTLEDOOROPEN | 是 | 69 | 是 |  |  |
| 57 | `CHECKPOS` | 57 | sSC_CHECKPOS | 是 | 71 | 是 |  |  |
| 58 | `CANCHARGESHOOTER` | 58 | sSC_CANCHARGESHOOTER | 是 | 72 | 是 | unsupported |  |
| 59 | `ISATTACKALLYGUILD` | 59 | sSC_ISATTACKALLYGUILD | 是 | 73 | 是 |  |  |
| 60 | `ISDEFENSEALLYGUILD` | 60 | sSC_ISDEFENSEALLYGUILD | 是 | 74 | 是 |  |  |
| 61 | `TESTTEAM` | 61 | sSC_TESTTEAM | 是 | 75 | 是 |  |  |
| 62 | `ISSYSOP` | 62 | sSC_ISSYSOP | 是 | 76 | 是 |  |  |
| 63 | `ISADMIN` | 63 | sSC_ISADMIN | 是 | 77 | 是 |  |  |
| 64 | `CHECKBONUS` | 64 | sSC_CHECKBONUS | 是 | 142 | 是 |  |  |
| 65 | `CHECKMARRIAGE` | 65 | sSC_CHECKMARRIAGE | 是 | 143 | 是 |  |  |
| 66 | `CHECKMARRIAGERING` | 66 | sSC_CHECKMARRIAGERING | 是 | 80 | 是 |  |  |
| 67 | `CHECKGMETERM` | 67 | sSC_CHECKGMETERM | 是 | 100 | 是 | unsupported |  |
| 68 | `CHECKOPENGME` | 68 | sSC_CHECKOPENGME | 是 | 101 | 是 | unsupported |  |
| 69 | `CHECKENTERGMEMAP` | 69 | sSC_CHECKENTERGMEMAP | 是 | 102 | 是 | unsupported |  |
| 70 | `CHECKSERVER` | 70 | sSC_CHECKSERVER | 是 | 103 | 是 |  |  |
| 71 | `ELARGE` | 71 | sSC_ELARGE | 是 | 104 | 是 |  |  |
| 72 | `ESMALL` | 72 | sSC_ESMALL | 是 | 105 | 是 |  |  |
| 73 | `CHECKGROUPCOUNT` | 73 | sSC_CHECKGROUPCOUNT | 是 | 106 | 是 |  |  |
| 74 | `CHECKACCESSORY` | 74 | sSC_CHECKACCESSORY | 是 | 107 | 是 |  |  |
| 75 | `ONERROR` | 75 | sSC_ONERROR | 是 | 108 | 是 | unsupported | 当前已接通最近脚本错误上下文判断、可选命令过滤、变量回写和默认清理；KEEP 可保留上下文 |
| 76 | `CHECKARMOR` | 76 | sSC_CHECKARMOR | 是 | 109 | 是 |  |  |
| 77 | `CHECKACCOUNTLIST` | 77 | sCHECKACCOUNTLIST | 是 | 135 | 是 |  |  |
| 78 | `CHECKIPLIST` | 78 | sCHECKIPLIST | 是 | 136 | 是 |  |  |
| 79 | `CHECKCREDITPOINT` | 79 | sCHECKCREDITPOINT, sSC_CHECKCREDITPOINT | 是 | 137, 166 | 是 |  |  |
| 80 | `CHECKPOSEDIR` | 80 | sSC_CHECKPOSEDIR | 是 | 138 | 是 |  |  |
| 81 | `CHECKPOSELEVEL` | 81 | sSC_CHECKPOSELEVEL | 是 | 139 | 是 |  |  |
| 82 | `CHECKPOSEGENDER` | 82 | sSC_CHECKPOSEGENDER | 是 | 140 | 是 |  |  |
| 83 | `CHECKLEVELEX` | 83 | sSC_CHECKLEVELEX | 是 | 141 | 是 |  |  |
| 84 | `CHECKBONUSPOINT` | 84 | sSC_CHECKBONUSPOINT | 是 | 142 | 是 |  |  |
| 85 | `CHECKMARRY` | 85 | sSC_CHECKMARRY | 是 | 143 | 是 |  |  |
| 86 | `CHECKPOSEMARRY` | 86 | sSC_CHECKPOSEMARRY | 是 | 144 | 是 |  |  |
| 87 | `CHECKMARRYCOUNT` | 87 | sSC_CHECKMARRYCOUNT | 是 | 145 | 是 |  |  |
| 88 | `CHECKMASTER` | 88 | sSC_CHECKMASTER | 是 | 146 | 是 |  |  |
| 89 | `HAVEMASTER` | 89 | sSC_HAVEMASTER | 是 | 147 | 是 |  |  |
| 90 | `CHECKPOSEMASTER` | 90 | sSC_CHECKPOSEMASTER | 是 | 148 | 是 |  |  |
| 91 | `POSEHAVEMASTER` | 91 | sSC_POSEHAVEMASTER | 是 | 149 | 是 |  |  |
| 92 | `CHECKPOSEISMASTER` | 92 | sSC_CHECKISMASTER | 是 | 150 | 是 |  |  |
| 93 | `CHECKISMASTER` | 93 | sSC_CHECKPOSEISMASTER | 是 | 151 | 是 |  |  |
| 94 | `CHECKNAMEIPLIST` | 94 | sSC_CHECKNAMEIPLIST | 是 | 152 | 是 |  |  |
| 95 | `CHECKACCOUNTIPLIST` | 95 | sSC_CHECKACCOUNTIPLIST | 是 | 153 | 是 |  |  |
| 96 | `CHECKSLAVECOUNT` | 96 | sSC_CHECKSLAVECOUNT | 是 | 154 | 是 |  |  |
| 97 | `ISCASTLEMASTER` | 97 | sSC_CHECKCASTLEMASTER | 是 | 155 | 是 |  |  |
| 98 | `ISNEWHUMAN` | 98 | sSC_ISNEWHUMAN | 是 | 156 | 是 |  |  |
| 99 | `CHECKMEMBERTYPE` | 99 | sSC_CHECKMEMBERTYPE | 是 | 157 | 是 |  |  |
| 100 | `CHECKMEMBERLEVEL` | 100 | sSC_CHECKMEMBERLEVEL | 是 | 158 | 是 |  |  |
| 101 | `CHECKGAMEGOLD` | 101 | sSC_CHECKGAMEGOLD | 是 | 159 | 是 |  |  |
| 102 | `CHECKGAMEPOINT` | 102 | sSC_CHECKGAMEPOINT | 是 | 160 | 是 |  |  |
| 103 | `CHECKGAMEGLORY` | 103 | sSC_CHECKGAMEGLORY | 是 | 427 | 是 |  |  |
| 104 | `CHECKNAMELISTPOSITION` | 104 | sSC_CHECKNAMELISTPOSITION | 是 | 161 | 是 |  |  |
| 105 | `CHECKGUILDLIST` | 105 | sSC_CHECKGUILDLIST | 是 | 162 | 是 |  |  |
| 106 | `CHECKRENEWLEVEL` | 106 | sSC_CHECKRENEWLEVEL | 是 | 163 | 是 |  |  |
| 107 | `CHECKSLAVELEVEL` | 107 | sSC_CHECKSLAVELEVEL | 是 | 164 | 是 |  |  |
| 108 | `CHECKSLAVENAME` | 108 | sSC_CHECKSLAVENAME | 是 | 165 | 是 |  |  |
| 109 | `CHECKOFGUILD` | 109 | sSC_CHECKOFGUILD | 是 | 167 | 是 |  |  |
| 110 | `CHECKPAYMENT` | 110 | sSC_CHECKPAYMENT | 是 | 168 | 是 |  |  |
| 111 | `CHECKUSEITEM` | 111 | sSC_CHECKUSEITEM | 是 | 169 | 是 |  |  |
| 112 | `CHECKBAGSIZE` | 112 | sSC_CHECKBAGSIZE | 是 | 170 | 是 |  |  |
| 113 | `CHECKLISTCOUNT` | 113 | sSC_CHECKLISTCOUNT | 是 | 171 | 是 |  |  |
| 114 | `CHECKDC` | 114 | sSC_CHECKDC | 是 | 172 | 是 |  |  |
| 115 | `CHECKMC` | 115 | sSC_CHECKMC | 是 | 173 | 是 |  |  |
| 116 | `CHECKSC` | 116 | sSC_CHECKSC | 是 | 174 | 是 |  |  |
| 117 | `CHECKHP` | 117 | sSC_CHECKHP | 是 | 175 | 是 |  |  |
| 118 | `CHECKMP` | 118 | sSC_CHECKMP | 是 | 176 | 是 |  |  |
| 119 | `CHECKITEMTYPE` | 119 | sSC_CHECKITEMTYPE | 是 | 180 | 是 |  |  |
| 120 | `CHECKEXP` | 120 | sSC_CHECKEXP | 是 | 181 | 是 |  |  |
| 121 | `CHECKCASTLEGOLD` | 121 | sSC_CHECKCASTLEGOLD | 是 | 182 | 是 |  |  |
| 122 | `PASSWORDERRORCOUNT` | 122 | sSC_PASSWORDERRORCOUNT | 是 | 183 | 是 |  |  |
| 123 | `ISLOCKPASSWORD` | 123 | sSC_ISLOCKPASSWORD | 是 | 184 | 是 |  |  |
| 124 | `ISLOCKSTORAGE` | 124 | sSC_ISLOCKSTORAGE | 是 | 185 | 是 |  |  |
| 125 | `CHECKGUILDBUILDPOINT` | 125 | sSC_CHECKBUILDPOINT | 是 | 186 | 是 |  |  |
| 126 | `CHECKGUILDAURAEPOINT` | 126 | sSC_CHECKAURAEPOINT | 是 | 187 | 是 |  |  |
| 127 | `CHECKGUILDSTABILITYPOINT` | 127 | sSC_CHECKSTABILITYPOINT | 是 | 188 | 是 |  |  |
| 128 | `CHECKGUILDFLOURISHPOINT` | 128 | sSC_CHECKFLOURISHPOINT | 是 | 189 | 是 |  |  |
| 129 | `CHECKCONTRIBUTION` | 129 | sSC_CHECKCONTRIBUTION | 是 | 190 | 是 |  |  |
| 130 | `CHECKRANGEMONCOUNT` | 130 | sSC_CHECKRANGEMONCOUNT | 是 | 191 | 是 |  |  |
| 131 | `CHECKITEMADDVALUE` | 131 | sSC_CHECKITEMADDVALUE | 是 | 192 | 是 |  |  |
| 132 | `CHECKINMAPRANGE` | 132 | sSC_CHECKINMAPRANGE | 是 | 193 | 是 |  |  |
| 133 | `CASTLECHANGEDAY` | 133 | sSC_CASTLECHANGEDAY | 是 | 194 | 是 |  |  |
| 134 | `CASTLEWARAY` | 134 | sSC_CASTLEWARDAY | 是 | 195 | 是 |  |  |
| 135 | `ONLINELONGMIN` | 135 | sSC_ONLINELONGMIN | 是 | 196 | 是 |  |  |
| 136 | `CHECKGUILDCHIEFITEMCOUNT` | 136 | sSC_CHECKGUILDCHIEFITEMCOUNT | 是 | 197 | 是 |  |  |
| 137 | `CHECKNAMEDATELIST` | 137 | sSC_CHECKNAMEDATELIST | 是 | 198 | 是 |  |  |
| 138 | `CHECKNAMEDATETIMELIST` | 138 | sSC_CHECKNAMEDATETIMELIST | 是 | 425 | 是 |  |  |
| 139 | `CHECKMAPHUMANCOUNT` | 139 | sSC_CHECKMAPHUMANCOUNT | 是 | 199 | 是 |  |  |
| 140 | `CHECKMAPMONCOUNT` | 140 | sSC_CHECKMAPMONCOUNT | 是 | 200 | 是 |  |  |
| 141 | `CHECKVAR` | 141 | sSC_CHECKVAR | 是 | 201 | 是 |  |  |
| 142 | `CHECKSERVERNAME` | 142 | sSC_CHECKSERVERNAME | 是 | 202 | 是 |  |  |
| 143 | `CHECKMAPNAME` | 143 | sSC_CHECKMAPNAME | 是 | 426 | 是 |  |  |
| 144 | `INSAFEZONE` | 144 | sSC_INSAFEZONE | 是 | 216 | 是 |  |  |
| 145 | `CHECKSKILL` | 145 | sSC_CHECKSKILL | 是 | 438 | 是 |  |  |
| 146 | `CHECKUSERDATE` | 146 | sCHECKUSERDATE | 是 | 375 | 是 |  | 执行态参考无业务语义，当前保持空动作且不计入迁移缺口；条件态已接通日期名单判断 |
| 147 | `CHECKCONTAINSTEXT` | 147 | sSC_CHECKCONTAINSTEXT | 是 | 231 | 是 |  |  |
| 148 | `COMPARETEXT` | 148 | sSC_COMPARETEXT | 是 | 230 | 是 |  |  |
| 149 | `CHECKTEXTLIST` | 149 | sSC_CHECKTEXTLIST | 是 | 234 | 是 |  |  |
| 150 | `ISGROUPMASTER` | 150 | sSC_ISGROUPMASTER | 是 | 217 | 是 |  |  |
| 151 | `CHECKCONTAINSTEXTLIST` | 151 | sSC_CHECKCONTAINSTEXTLIST | 是 | 232 | 是 |  |  |
| 152 | `CHECKONLINE` | 152 | sSC_CHECKONLINE | 是 | 218 | 是 |  |  |
| 153 | `CHECKTEXTLENGTH` | 153 | sSC_CHECKTEXTLENGTH | 是 | 235 | 是 |  |  |
| 154 | `ISDUPMODE` | 154 | sSC_ISDUPMODE | 是 | 222 | 是 |  |  |
| 155 | `ISOFFLINEMODE` | 155 | sSC_ISOFFLINEMODE | 是 | 228 | 是 |  |  |
| 156 | `CHECKSTATIONTIME` | 156 | sSC_CHECKSTATIONTIME | 是 | 445 | 是 |  |  |
| 157 | `CHECKSIGNMAP` | 157 | sSC_CHECKSIGNMAP | 是 | 428 | 是 |  |  |
| 158 | `CHECKGUILDMEMBERMAXLIMIT` | 158 | sSC_CHECKGUILDMEMBERMAXLIMIT | 是 | 434 | 是 |  |  |
| 159 | `CHECKGUILDNAMEDATELIST` | 159 | sSC_CHECKGUILDNAMEDATELIST | 是 | 441 | 是 |  |  |
| 160 | `CHECKRANGEROUPCOUNT` | 160 | sSC_CHECKRANGEROUPCOUNT | 是 | 446 | 是 |  |  |
| 161 | `CHECKONLINEPLAYCOUNT` | 161 | sSC_CHECKONLINEPLAYCOUNT | 是 | 219 | 是 |  |  |
| 162 | `CHECKITEMLIMIT` | 162 | sSC_CHECKITEMLIMIT | 是 | 250 | 是 | unsupported |  |
| 163 | `CHECKITEMLIMITCOUNT` | 163 | sSC_CHECKITEMLIMITCOUNT | 是 | 251 | 是 | unsupported |  |
| 164 | `CHECKMEMORYITEM` | 164 | sSC_CHECKMEMORYITEM | 是 | 452 | 是 |  |  |
| 165 | `CHECKUPGRADEITEMS` | 165 | sSC_CHECKUPGRADEITEMS | 是 | 247 | 是 |  |  |
| 166 | `CHECKIPUTTEM` | 166 | sSC_CHECKIPUTTEM | 是 | 451 | 是 |  |  |
| 167 | `CHECKDEATH` | 167 | sSC_CHECKDEATH | 是 | 429 | 是 |  |  |
| 168 | `ISUNDERWAR` | 168 | sSC_ISUNDERWAR | 是 | 433 | 是 |  |  |
| 169 | `CHECKPKPOINTEX` | 169 | sSC_CHECKPKPOINTEX | 是 | 437 | 是 |  |  |
| 170 | `CHECKUSEITEMBIND` | 170 | sSC_CHECKUSEITEMBIND | 是 | 246 | 是 |  |  |
| 171 | `CHECKITEMBIND` | 171 | sSC_CHECKITEMBIND | 是 | 245 | 是 |  |  |
| 172 | `CHECKITEMNEWADDVALUE` | 172 | sSC_CHECKITEMNEWADDVALUE | 是 | 555 | 是 | unsupported | 当前已接通 TUserItem.btValue[0..13] / DuraMax 判断 |
| 173 | `ISSPACELOCK` | 173 | sSC_ISSPACELOCK | 是 | 185 | 是 |  |  |
| 174 | `CHECKRANGEMAPMAGICEVENTCOUNT` | 174 | sSC_CHECKRANGEMAPMAGICEVENTCOUNT | 是 | 546 | 是 |  |  |
| 175 | `CHECKITEMNEWADDVALUECOUNT` | 175 | sSC_CHECKITEMNEWADDVALUECOUNT | 是 | 556 | 是 | unsupported | 当前已接通 TUserItem.btValue[0..13] 累计值判断 |
| 176 | `GETDUELMAP` | 176 | sSC_GETDUELMAP | 是 | 605 | 是 | unsupported | 当前已接通当前玩家或指定地图的决斗地图判断，并支持变量回写地图名 |
| 177 | `CHECKMAPDUELING` | 177 | sSC_CHECKMAPDUELING | 是 | 606 | 是 | unsupported | 当前已接通运行态地图决斗状态判断 |
| 178 | `CHECKHUMDUELING` | 178 | sSC_CHECKHUMDUELING | 是 | 607 | 是 | unsupported | 当前已接通运行态玩家决斗状态判断 |
| 179 | `CHECKCANUSEITEM` | 179 | sSC_CHECKCANUSEITEM | 是 | 244 | 是 |  |  |
| 180 | `CHECKINCURRRECT` | 180 | sSC_CHECKINCURRRECT | 是 | 431 | 是 |  |  |
| 181 | `CHECKGUILDMEMBER` | 181 | sSC_CHECKGUILDMEMBER | 是 | 440 | 是 |  |  |
| 182 | `INDEXOF` | 182 | sSC_INDEXOF | 是 | 439 | 是 |  |  |
| 183 | `CHECKMASKED` | 183 | sSC_CHECKMASKED | 是 | 443 | 是 |  |  |
| 184 | `CHECKUSEITEMSTARSLEVEL` | 184 | sSC_CHECKUSEITEMSTARSLEVEL | 是 | 247 | 是 |  |  |
| 185 | `CHECKBAGITEMSTARSLEVEL` | 185 | sSC_CHECKBAGITEMSTARSLEVEL | 是 | 415 | 是 |  |  |
| 186 | `CHECKITEMNAMECOLOR` | 186 | sSC_CHECKITEMNAMECOLOR | 是 | 248 | 是 |  |  |
| 187 | `CHECKHEROGROUP` | 187 | sSC_CHECKHEROGROUP | 是 | 444 | 是 |  |  |
| 188 | `CHECKPUTITEMTYPE` | 188 | sSC_CHECKPUTITEMTYPE | 是 | 236 | 是 |  |  |
| 189 | `CHECKSLAVERANGE` | 189 | sSC_CHECKSLAVERANGE | 是 | 447 | 是 |  |  |
| 190 | `ISAI` | 190 | sSC_ISAI | 是 | 227 | 是 |  |  |
| 191 | `CHECKBAGITEMINLIST` | 191 | sSC_CHECKBAGITEMINLIST | 是 | 442 | 是 |  |  |
| 192 | `INCASTLEWARAREA` | 192 | sSC_INCASTLEWARAREA | 是 | 430 | 是 |  |  |
| 193 | `ISONMAP` | 193 | sSC_ISONMAP | 是 | 213 | 是 |  |  |
| 194 | `CHECKISONMAP` | 194 | sSC_CHECKISONMAP | 是 | 213 | 是 |  |  |
| 195 | `REVIVESLAVES` | 195 | sSC_REVIVESLAVE | 是 | 206 | 是 |  |  |
| 196 | `CHECKMAGICLVL` | 196 | sSC_CHECKMAGICLVL | 是 | 207 | 是 |  |  |
| 197 | `CHECKGROUPCLASS` | 197 | sSC_CHECKGROUPCLASS | 是 | 208 | 是 |  |  |
| 198 | `ISHIGH` | 198 | sSC_ISHIGH | 是 | 383 | 是 |  |  |
| 199 | `CHECKDIEMON` | 199 | sCheckDiemon | 是 | 209 | 是 |  |  |
| 200 | `CHECKKILLPLAYMON` | 200 | scheckkillplaymon | 是 | 210 | 是 |  |  |
| 201 | `CHECKRANDOMNO` | 201 | sSC_CHECKRANDOMNO | 是 | 212 | 是 |  |  |
| 202 | `KILLBYHUM` | 202 | sSC_KILLBYHUM | 是 | 214 | 是 |  |  |
| 203 | `KILLBYMON` | 203 | sSC_KILLBYMON | 是 | 215 | 是 |  |  |
| 204 | `CHECKINSAFEZONE` | 204 | sSC_CHECKINSAFEZONE | 是 | 216 | 是 |  |  |
| 205 | `CHECKDLGITEMADDVALUE` | 205 | sSC_CHECKDLGITEMADDVALUE | 是 | 220 | 是 |  |  |
| 206 | `CHECKDLGITEMTYPE` | 206 | sSC_CHECKDLGITEMTYPE | 是 | 236 | 是 |  |  |
| 207 | `CHECKDLGITEMNAME` | 207 | sSC_CHECKDLGITEMNAME | 是 | 221 | 是 |  |  |
| 208 | `CHECKDEATHPLAYMON` | 208 | sSCHECKDEATHPLAYMON | 是 | 257 | 是 |  |  |
| 209 | `CHECKKILLMONNAME` | 209 | sSCHECKKILLMOBNAME | 是 | 258 | 是 |  |  |
| 210 | `CHECKKILLSLAVENAME` | 210 | sSC_CHECKKILLSLAVENAME | 是 | 259 | 是 |  |  |
| 211 | `CHECKMAP` | 211 | sSC_CHECKMAP | 是 | 203 | 是 |  |  |
| 212 | `ISSAMEGUILDONMAP` | 212 | sSC_ISSAMEGUILDONMAP | 是 | 223 | 是 |  |  |
| 213 | `ISDUMMY` | 213 | sSC_ISDUMMY | 是 | 226 | 是 |  |  |
| 214 | `CHECKITEMADDVALUEEX` | 214 | sSC_CHECKITEMADDVALUEEX | 是 | 453 | 是 |  |  |
| 215 | `MONTHOFYEAR` | 215 | sSC_MONTHOFYEAR | 是 | 224 | 是 |  |  |
| 216 | `DAYOFMONTH` | 216 | sSC_DAYOFMONTH | 是 | 225 | 是 |  |  |
| 217 | `CHECKHUMBAG` | 217 | sSC_CHECKHUMBAG | 是 | 448 | 是 |  |  |
| 218 | `CHECKRECALL` | 218 | sSC_CHECKRECALL | 是 | 432 | 是 |  |  |
| 219 | `CHECKCONTAINSTEXTLISTEX` | 219 | sSC_CHECKCONTAINSTEXTLISTEX | 是 | 233 | 是 |  |  |
| 220 | `CHECKDUMMYCOUNT` | 220 | sSC_CHECKDUMMYCOUNT | 是 | 449 | 是 |  |  |
| 221 | `CHECKMAPDUMMYCOUNT` | 221 | sSC_CHECKMAPDUMMYCOUNT | 是 | 450 | 是 |  |  |
| 222 | `CHECKMINE` | 222 | sSC_CHECKMINE | 是 | 454 | 是 |  |  |
| 223 | `CHECKMAPMOVE` | 223 | sSC_CHECKMAPMOVE | 是 | 435 | 是 |  |  |
| 224 | `CHECKATTACKMODE` | 224 | sSC_CHECKATTACKMODE | 是 | 229 | 是 |  |  |
| 225 | `CHECKITEMDURA` | 225 | sSC_CHECKITEMDURA | 是 | 249 | 是 |  |  |
| 226 | `CHECKFOUNDRYITEM` | 226 | sSC_CHECKFOUNDRYITEM | 是 | 455 | 是 |  |  |
| 227 | `CHECKTAKEONITEM` | 227 | sSC_CHECKTAKEONITEM | 是 | 238 | 是 |  |  |
| 228 | `CHECKTAKEOFFITEM` | 228 | sSC_CHECKTAKEOFFITEM | 是 | 239 | 是 |  |  |
| 229 | `CHECKCURRTARGETRACE` | 229 | sSC_CHECKCURRTARGETRACE | 是 | 436 | 是 |  |  |
| 230 | `CHECKITEMSTATE` | 230 | sSC_CHECKITEMSTATE | 是 | 237 | 是 |  |  |