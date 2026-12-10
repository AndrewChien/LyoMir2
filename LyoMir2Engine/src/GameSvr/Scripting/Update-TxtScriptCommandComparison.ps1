Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$Root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$ExecutionCodePath = Join-Path $Root 'src\GameSvr\ScriptSystem\ReferenceOpenMir2\ScriptEngine\Consts\ExecutionCode.cs'
$ConditionCodePath = Join-Path $Root 'src\GameSvr\ScriptSystem\ReferenceOpenMir2\ScriptEngine\Consts\ConditionCode.cs'
$ExecutionProcessingPath = Join-Path $Root 'src\GameSvr\ScriptSystem\ReferenceOpenMir2\ScriptEngine\Processings\ExecutionProcessingSys.cs'
$ConditionProcessingPath = Join-Path $Root 'src\GameSvr\ScriptSystem\ReferenceOpenMir2\ScriptEngine\Processings\ConditionProcessingSys.cs'
$M2SharePath = Join-Path $Root 'src\GameSvr\M2Share.cs'
$ScriptSystemPath = Join-Path $Root 'src\GameSvr\ScriptSystem\ScriptSystem.cs'
$NormNpcGotoPath = Join-Path $Root 'src\GameSvr\Npcs\NormNpc.GotoLable.cs'
$OutputPath = Join-Path $PSScriptRoot 'TxtScriptCommandComparison.md'

function ConvertTo-CommandName {
    param([string]$Value)

    return $Value.Trim().ToUpperInvariant()
}

function Get-MethodBlock {
    param(
        [string]$Text,
        [string]$MethodName
    )

    $methodMatch = [regex]::Match($Text, "(?m)^\s*(?:private|public|protected|internal)\s+[\w<>\[\],\s]+\s+$MethodName\s*\(")
    if (-not $methodMatch.Success) {
        throw "Method not found: $MethodName"
    }

    $brace = $Text.IndexOf('{', $methodMatch.Index)
    if ($brace -lt 0) {
        throw "Method has no body: $MethodName"
    }

    $depth = 0
    for ($i = $brace; $i -lt $Text.Length; $i++) {
        if ($Text[$i] -eq '{') {
            $depth++
        }
        elseif ($Text[$i] -eq '}') {
            $depth--
            if ($depth -eq 0) {
                return $Text.Substring($brace, $i - $brace + 1)
            }
        }
    }

    throw "Method body is not closed: $MethodName"
}

function Add-SetItem {
    param(
        [System.Collections.Generic.HashSet[string]]$Set,
        [string]$Value
    )

    if (-not [string]::IsNullOrWhiteSpace($Value)) {
        [void]$Set.Add((ConvertTo-CommandName $Value))
    }
}

function Get-ReferenceCommands {
    param([string]$Path)

    $commands = New-Object System.Collections.ArrayList
    $pendingName = $null
    $nextValue = 0

    foreach ($line in [IO.File]::ReadLines($Path)) {
        $nameMatch = [regex]::Match($line, '\[ScriptDefName\("([^"]+)"\)\]')
        if ($nameMatch.Success) {
            $pendingName = ConvertTo-CommandName $nameMatch.Groups[1].Value
            continue
        }

        if ($null -eq $pendingName) {
            continue
        }

        $memberMatch = [regex]::Match($line, '^\s*([A-Za-z_][A-Za-z0-9_]*)\s*(?:=\s*(-?\d+))?\s*,?')
        if (-not $memberMatch.Success) {
            continue
        }

        if ($memberMatch.Groups[2].Success) {
            $nextValue = [int]$memberMatch.Groups[2].Value
        }

        [void]$commands.Add([pscustomobject]@{
            Name   = $pendingName
            Member = $memberMatch.Groups[1].Value
            Code   = $nextValue
        })

        $nextValue++
        $pendingName = $null
    }

    return @($commands)
}

function Get-M2ShareMaps {
    $text = [IO.File]::ReadAllText($M2SharePath)
    $stringByConstant = @{}
    $constantByString = @{}
    $intByConstant = @{}
    $codeByString = @{}
    $constantByCode = @{}

    foreach ($match in [regex]::Matches($text, 'public\s+const\s+string\s+([A-Za-z0-9_]+)\s*=\s*"([^"]*)"')) {
        $constantName = $match.Groups[1].Value
        $literal = ConvertTo-CommandName $match.Groups[2].Value
        $stringByConstant[$constantName] = $literal
        if (-not $constantByString.ContainsKey($literal)) {
            $constantByString[$literal] = New-Object 'System.Collections.Generic.List[string]'
        }
        $constantByString[$literal].Add($constantName)
    }

    foreach ($match in [regex]::Matches($text, 'public\s+const\s+int\s+([A-Za-z0-9_]+)\s*=\s*(-?\d+)')) {
        $constantName = $match.Groups[1].Value
        $code = [int]$match.Groups[2].Value
        $intByConstant[$constantName] = $code
        if (-not $constantByCode.ContainsKey($code)) {
            $constantByCode[$code] = New-Object 'System.Collections.Generic.List[string]'
        }
        $constantByCode[$code].Add($constantName)
    }

    foreach ($entry in $stringByConstant.GetEnumerator()) {
        $suffix = $entry.Key.Substring(1)
        $candidate = 'n' + $suffix
        if ($intByConstant.ContainsKey($candidate)) {
            $literal = $entry.Value
            if (-not $codeByString.ContainsKey($literal)) {
                $codeByString[$literal] = New-Object 'System.Collections.Generic.List[int]'
            }
            if (-not $codeByString[$literal].Contains($intByConstant[$candidate])) {
                $codeByString[$literal].Add($intByConstant[$candidate])
            }
        }
    }

    return [pscustomobject]@{
        StringByConstant = $stringByConstant
        ConstantByString = $constantByString
        IntByConstant    = $intByConstant
        CodeByString     = $codeByString
        ConstantByCode   = $constantByCode
    }
}

function Resolve-M2StringConstant {
    param(
        [hashtable]$StringByConstant,
        [string]$ConstantName
    )

    if ($StringByConstant.ContainsKey($ConstantName)) {
        return $StringByConstant[$ConstantName]
    }

    return (ConvertTo-CommandName $ConstantName)
}

function Resolve-M2IntConstant {
    param(
        [hashtable]$IntByConstant,
        [string]$ConstantName
    )

    if ($IntByConstant.ContainsKey($ConstantName)) {
        return $IntByConstant[$ConstantName]
    }

    return $null
}

function Add-ParserMapping {
    param(
        [hashtable]$Map,
        [System.Collections.Generic.HashSet[string]]$CommandSet,
        [string]$CommandName,
        [Nullable[int]]$Code
    )

    if ([string]::IsNullOrWhiteSpace($CommandName) -or $null -eq $Code) {
        return
    }

    $name = ConvertTo-CommandName $CommandName
    Add-SetItem $CommandSet $name
    if (-not $Map.ContainsKey($name)) {
        $Map[$name] = New-Object 'System.Collections.Generic.HashSet[int]'
    }
    [void]$Map[$name].Add([int]$Code)
}

function Flush-ParserPending {
    param(
        [System.Collections.Generic.List[string]]$PendingCommands,
        [Nullable[int]]$PendingCode,
        [hashtable]$Map,
        [System.Collections.Generic.HashSet[string]]$CommandSet
    )

    if ($PendingCommands.Count -gt 0 -and $null -ne $PendingCode) {
        foreach ($command in $PendingCommands) {
            Add-ParserMapping $Map $CommandSet $command $PendingCode
        }
    }

    $PendingCommands.Clear()
    return $null
}

function Get-ParserMap {
    param(
        [string]$MethodName,
        [object]$M2Maps
    )

    $text = [IO.File]::ReadAllText($ScriptSystemPath)
    $block = Get-MethodBlock $text $MethodName
    $map = @{}
    $commandSet = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
    $pendingCommands = New-Object 'System.Collections.Generic.List[string]'
    $pendingCode = $null

    foreach ($line in ($block -split "`r?`n")) {
        $newCommand = $false

        foreach ($match in [regex]::Matches($line, 'case\s+M2Share\.([A-Za-z0-9_]+)\s*:')) {
            if ($pendingCommands.Count -gt 0 -and $null -ne $pendingCode) {
                $pendingCode = Flush-ParserPending $pendingCommands $pendingCode $map $commandSet
            }
            $pendingCommands.Add((Resolve-M2StringConstant $M2Maps.StringByConstant $match.Groups[1].Value))
            $newCommand = $true
        }

        foreach ($match in [regex]::Matches($line, 'case\s+"([A-Za-z0-9_.]+)"\s*:')) {
            if ($pendingCommands.Count -gt 0 -and $null -ne $pendingCode) {
                $pendingCode = Flush-ParserPending $pendingCommands $pendingCode $map $commandSet
            }
            $pendingCommands.Add((ConvertTo-CommandName $match.Groups[1].Value))
            $newCommand = $true
        }

        foreach ($match in [regex]::Matches($line, 'sCmd\s*==\s*M2Share\.([A-Za-z0-9_]+)')) {
            if ($pendingCommands.Count -gt 0 -and $null -ne $pendingCode) {
                $pendingCode = Flush-ParserPending $pendingCommands $pendingCode $map $commandSet
            }
            $pendingCommands.Add((Resolve-M2StringConstant $M2Maps.StringByConstant $match.Groups[1].Value))
            $newCommand = $true
        }

        foreach ($match in [regex]::Matches($line, 'sCmd\s*==\s+"([A-Za-z0-9_.]+)"')) {
            if ($pendingCommands.Count -gt 0 -and $null -ne $pendingCode) {
                $pendingCode = Flush-ParserPending $pendingCommands $pendingCode $map $commandSet
            }
            $pendingCommands.Add((ConvertTo-CommandName $match.Groups[1].Value))
            $newCommand = $true
        }

        if ($newCommand -and $null -eq $pendingCode) {
            # Keep accumulating stacked case labels until the code assignment arrives.
        }

        $codeMatch = [regex]::Match($line, 'nCMDCode\s*=\s*M2Share\.([A-Za-z0-9_]+)\s*;')
        if ($codeMatch.Success) {
            $resolvedCode = Resolve-M2IntConstant $M2Maps.IntByConstant $codeMatch.Groups[1].Value
            if ($null -ne $resolvedCode) {
                $pendingCode = [int]$resolvedCode
            }
        }

        if ($line -match 'goto\s+L001\s*;' -or $line -match '^\s*break\s*;') {
            $pendingCode = Flush-ParserPending $pendingCommands $pendingCode $map $commandSet
        }
    }

    if ($pendingCommands.Count -gt 0) {
        [void](Flush-ParserPending $pendingCommands $pendingCode $map $commandSet)
    }

    return [pscustomobject]@{
        Map = $map
        Commands = $commandSet
    }
}

function Get-DispatchCodes {
    param(
        [string]$MethodName,
        [object]$M2Maps
    )

    $text = [IO.File]::ReadAllText($NormNpcGotoPath)
    $block = Get-MethodBlock $text $MethodName
    $codes = New-Object 'System.Collections.Generic.HashSet[int]'

    foreach ($match in [regex]::Matches($block, 'case\s+M2Share\.([A-Za-z0-9_]+)\s*:')) {
        $resolvedCode = Resolve-M2IntConstant $M2Maps.IntByConstant $match.Groups[1].Value
        if ($null -ne $resolvedCode) {
            [void]$codes.Add([int]$resolvedCode)
        }
    }

    return ,$codes
}

function Get-ReferenceCompatibilityNames {
    param(
        [string]$Path,
        [string]$VariableName,
        [hashtable]$ReferenceNameByMember
    )

    $result = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
    $text = [IO.File]::ReadAllText($Path)
    $match = [regex]::Match($text, "(?s)$VariableName\s*=\s*(?:new\[\]\s*)?[\{\[](?<body>.*?)[\}\]];")
    if (-not $match.Success) {
        return ,$result
    }

    foreach ($enumMatch in [regex]::Matches($match.Groups['body'].Value, '(?:ExecutionCode|ConditionCode)\.([A-Za-z0-9_]+)')) {
        $member = $enumMatch.Groups[1].Value
        if ($ReferenceNameByMember.ContainsKey($member)) {
            [void]$result.Add($ReferenceNameByMember[$member])
        }
    }

    return ,$result
}

function ConvertTo-YesNo {
    param([bool]$Value)

    if ($Value) {
        return '是'
    }

    return '否'
}

function Join-Values {
    param($Values)

    $items = @($Values | Sort-Object -Unique)
    if ($items.Count -eq 0) {
        return ''
    }

    return ($items -join ', ')
}

function ConvertTo-CodeArray {
    param($Value)

    if ($null -eq $Value) {
        return @()
    }

    if ($Value -is [System.Collections.IEnumerable] -and -not ($Value -is [string])) {
        $items = New-Object System.Collections.ArrayList
        foreach ($item in $Value) {
            [void]$items.Add([int]$item)
        }

        return @($items)
    }

    return @([int]$Value)
}

$currentImplementationNotes = @{
    'HAIRCOLOR'                  = '当前已接通角色发色字段、持久化和外观颜色刷新消息'
    'WEARCOLOR'                  = '当前已接通角色衣服颜色字段、持久化和外观颜色刷新消息'
    'HAIRRNDCOL'                 = '当前已复用角色发色字段实现随机发色、持久化和刷新'
    'RANDSETDAILYQUEST'          = '当前已接通每日任务随机池选择、玩家每日记录和持久化'
    'ENABLECMD'                  = '当前已接通玩家级 NPC 命令标签启停、门禁和持久化'
    'ENTER_OK'                   = '当前已接通最近一次 NPC 命令确认成功上下文的分支跳转'
    'ENTER_FAIL'                 = '当前已接通最近一次 NPC 命令确认失败上下文的分支跳转'
    'MONADDITEM'                 = '当前已接通指定地图/范围或当前地图最近匹配怪物的携带物品挂接，死亡沿用怪物包裹散落'
    'CHANGEWEAPONATOM'           = '当前已接通武器元素类型、强度、魔法类型写入和持久化'
    'CHANGEUSERNAME'             = '当前已接通在线当前玩家改名、数据库事务、在线刷新和失败回滚'
    'SNOW'                       = '当前已接通地图雪状态、MapInfo 标志、DAYCHANGING 雪状态刷新和换图恢复'
    'PLAYSOUND'                  = '当前已接通 SM_PLAYSOUND 音效路径下发、范围广播、循环/次数参数和日志'
    'VIBRATION'                  = '当前已接通 SM_VIBRATION 震动参数下发、范围广播和日志'
    'GETDUELITEMS'               = '当前已接通进程内决斗奖池/押注物品登记、死亡/离图/下线结算和胜者领奖'
    'GETCHALLENGEBAKITEM'        = '当前已接通挑战备份物品返还，CHALLENGMAPMOVE 会登记挑战态并在离图/下线时返还'
    'SETITEMEVENT'               = '当前已接通脚本物品事件注册表、状态保存、物品/地图/NPC/玩家上下文和标签触发'
    'REMOVEITEMEVENT'            = '当前已接通按 key、物品名或 ALL 移除脚本物品事件并保存状态'
    'CHECKUSERDATE'              = '执行态参考无业务语义，当前保持空动作且不计入迁移缺口；条件态已接通日期名单判断'
    'STARTDAILYQUEST'            = '当前已接通每日任务启动判断，启动时同步 QuestUnitOpen'
    'CHECKDAILYQUEST'            = '当前已接通每日任务状态判断，并同步 QuestUnit 完成位'
    'CHECKWEAPONATOM'            = '当前已接通当前武器元素类型和强度判断'
    'CHECKWEAPONMCTYPE'          = '当前已接通当前武器魔法类型判断'
    'HASWEAPONATOM'              = '当前已接通当前武器元素存在判断'
    'GETDUELMAP'                 = '当前已接通当前玩家或指定地图的决斗地图判断，并支持变量回写地图名'
    'CHECKMAPDUELING'            = '当前已接通运行态地图决斗状态判断'
    'CHECKHUMDUELING'            = '当前已接通运行态玩家决斗状态判断'
    'ONERROR'                    = '当前已接通最近脚本错误上下文判断、可选命令过滤、变量回写和默认清理；KEEP 可保留上下文'
    'CHANGEITEMNEWADDVALUE'      = '当前已接通 TUserItem.btValue[0..13] / DuraMax 写入；完整 32 项元素/扩展字段仍无承载字段'
    'CHECKITEMNEWADDVALUE'       = '当前已接通 TUserItem.btValue[0..13] / DuraMax 判断'
    'CHECKITEMNEWADDVALUECOUNT'  = '当前已接通 TUserItem.btValue[0..13] 累计值判断'
}

function Get-ComparableRows {
    param(
        [object[]]$ReferenceCommands,
        [object]$Parser,
        [System.Collections.Generic.HashSet[int]]$DispatchCodes,
        [System.Collections.Generic.HashSet[string]]$CompatibilityNames,
        [string]$CompatibilityLabel,
        [hashtable]$CurrentImplementationNotes,
        [object]$M2Maps
    )

    $rows = New-Object System.Collections.ArrayList
    $index = 1

    foreach ($command in ($ReferenceCommands | Sort-Object Code, Name)) {
        $name = $command.Name
        $hasConstant = $M2Maps.ConstantByString.ContainsKey($name)
        $constantNames = if ($hasConstant) { Join-Values $M2Maps.ConstantByString[$name] } else { '' }
        $parserCodes = New-Object System.Collections.ArrayList
        if ($Parser.Map.ContainsKey($name)) {
            foreach ($code in (ConvertTo-CodeArray $Parser.Map[$name])) {
                [void]$parserCodes.Add([int]$code)
            }
        }

        $parsedOriginal = $parserCodes.Count -gt 0
        $inferredCodes = New-Object System.Collections.ArrayList
        if ($M2Maps.CodeByString.ContainsKey($name)) {
            foreach ($code in (ConvertTo-CodeArray $M2Maps.CodeByString[$name])) {
                [void]$inferredCodes.Add([int]$code)
            }
        }
        $codesToCheck = if ($parsedOriginal) { $parserCodes } else { $inferredCodes }
        $dispatch = $false
        foreach ($code in $codesToCheck) {
            if ($DispatchCodes.Contains([int]$code)) {
                $dispatch = $true
                break
            }
        }
        $compatibility = if ($null -ne $CompatibilityNames -and $CompatibilityNames.Contains($name)) { $CompatibilityLabel } else { '' }
        $noteItems = New-Object 'System.Collections.Generic.List[string]'
        if (-not $parsedOriginal -and $dispatch) {
            $noteItems.Add('有分派但原名未解析')
        }
        if (-not $parsedOriginal -and -not $dispatch -and $compatibility) {
            $noteItems.Add("参考$CompatibilityLabel")
        }
        elseif (-not $parsedOriginal -and -not $dispatch) {
            $noteItems.Add('待补解析/分派核验')
        }
        elseif ($parsedOriginal -and -not $dispatch) {
            $noteItems.Add('已解析但未见 NPC 分派 case')
        }
        if ($null -ne $CurrentImplementationNotes -and $CurrentImplementationNotes.ContainsKey($name)) {
            $noteItems.Add($CurrentImplementationNotes[$name])
        }

        [void]$rows.Add([pscustomobject]@{
            Index          = $index
            Name           = $name
            Member         = $command.Member
            ReferenceCode  = $command.Code
            HasConstant    = $hasConstant
            ConstantNames  = $constantNames
            ParsedOriginal = $parsedOriginal
            ParserCodes    = Join-Values $parserCodes
            Dispatch       = $dispatch
            Compatibility  = $compatibility
            Notes          = ($noteItems -join '; ')
        })
        $index++
    }

    return @($rows)
}

function Add-Table {
    param(
        [System.Collections.Generic.List[string]]$Lines,
        [string]$Title,
        [object[]]$Rows
    )

    $Lines.Add("")
    $Lines.Add("## $Title")
    $Lines.Add("")
    $Lines.Add('| # | 参考命令 | 参考值 | M2Share 常量 | 原名解析 | 解析值 | NPC 分派 | 参考兼容 | 说明 |')
    $Lines.Add('|---:|---|---:|---|---|---|---|---|---|')
    foreach ($row in $Rows) {
        $constantNames = if ($row.ConstantNames) { $row.ConstantNames } else { '否' }
        $parserCodes = if ($row.ParserCodes) { $row.ParserCodes } else { '' }
        $Lines.Add(('| {0} | `{1}` | {2} | {3} | {4} | {5} | {6} | {7} | {8} |' -f `
            $row.Index,
            $row.Name,
            $row.ReferenceCode,
            $constantNames,
            (ConvertTo-YesNo $row.ParsedOriginal),
            $parserCodes,
            (ConvertTo-YesNo $row.Dispatch),
            $row.Compatibility,
            $row.Notes))
    }
}

$m2Maps = Get-M2ShareMaps
$executionCommands = @(Get-ReferenceCommands $ExecutionCodePath)
$conditionCommands = @(Get-ReferenceCommands $ConditionCodePath)
$executionParser = Get-ParserMap 'LoadScriptFile_QuestAction' $m2Maps
$conditionParser = Get-ParserMap 'LoadScriptFile_QuestCondition' $m2Maps
$actionDispatchCodes = Get-DispatchCodes 'GotoLableQuestActionProcess' $m2Maps
$conditionDispatchCodes = Get-DispatchCodes 'GotoLableQuestCheckCondition' $m2Maps
$executionNameByMember = @{}
$conditionNameByMember = @{}
foreach ($command in $executionCommands) { $executionNameByMember[$command.Member] = $command.Name }
foreach ($command in $conditionCommands) { $conditionNameByMember[$command.Member] = $command.Name }
$noOpExecutionNames = Get-ReferenceCompatibilityNames $ExecutionProcessingPath 'noOpCommands' $executionNameByMember
$unsupportedConditionNames = Get-ReferenceCompatibilityNames $ConditionProcessingPath 'unsupportedConditions' $conditionNameByMember

$executionRows = @(Get-ComparableRows $executionCommands $executionParser $actionDispatchCodes $noOpExecutionNames 'no-op' $currentImplementationNotes $m2Maps)
$conditionRows = @(Get-ComparableRows $conditionCommands $conditionParser $conditionDispatchCodes $unsupportedConditionNames 'unsupported' $currentImplementationNotes $m2Maps)

$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Txt 脚本命令对照表')
$lines.Add('')
$lines.Add("> 生成时间：$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')")
$lines.Add('>')
$lines.Add('> 生成脚本：`src/GameSvr/Scripting/Update-TxtScriptCommandComparison.ps1`')
$lines.Add('')
$lines.Add('## 口径')
$lines.Add('')
$lines.Add('- `参考命令` 来自 `ReferenceOpenMir2/ScriptEngine/Consts/ExecutionCode.cs` 与 `ConditionCode.cs` 的 `ScriptDefName`。')
$lines.Add('- `M2Share 常量` 表示当前项目存在同名字面命令常量；这不等价于解析或业务实现完成。')
$lines.Add('- `原名解析` 表示 `src/GameSvr/ScriptSystem/ScriptSystem.cs` 当前 txt 解析入口接受参考命令原名。')
$lines.Add('- `NPC 分派` 表示 `src/GameSvr/Npcs/NormNpc.GotoLable.cs` 当前 NPC 条件/动作执行 switch 存在对应数值 case。')
$lines.Add('- `参考兼容` 标记来自参考处理器中的 no-op / unsupported 注册，只说明参考引擎也没有真实业务实现。')
$lines.Add('- `说明` 可补充当前项目已承载的部分真实行为；若当前结构缺少完整字段、协议或状态闭环，仍不能据此判定全量业务迁移完成。')
$lines.Add('')
$lines.Add('## 汇总')
$lines.Add('')
$lines.Add('| 类别 | 参考定义 | 原名可解析 | 原名未解析 | 已解析且有 NPC 分派 | 已解析但无 NPC 分派 | 常量/分派存在但原名未解析 | 参考兼容缺口 |')
$lines.Add('|---|---:|---:|---:|---:|---:|---:|---:|')
$lines.Add(('| 执行动作 | {0} | {1} | {2} | {3} | {4} | {5} | {6} |' -f `
    $executionRows.Count,
    @($executionRows | Where-Object ParsedOriginal).Count,
    @($executionRows | Where-Object { -not $_.ParsedOriginal }).Count,
    @($executionRows | Where-Object { $_.ParsedOriginal -and $_.Dispatch }).Count,
    @($executionRows | Where-Object { $_.ParsedOriginal -and -not $_.Dispatch }).Count,
    @($executionRows | Where-Object { -not $_.ParsedOriginal -and $_.Dispatch }).Count,
    @($executionRows | Where-Object Compatibility).Count))
$lines.Add(('| 条件判断 | {0} | {1} | {2} | {3} | {4} | {5} | {6} |' -f `
    $conditionRows.Count,
    @($conditionRows | Where-Object ParsedOriginal).Count,
    @($conditionRows | Where-Object { -not $_.ParsedOriginal }).Count,
    @($conditionRows | Where-Object { $_.ParsedOriginal -and $_.Dispatch }).Count,
    @($conditionRows | Where-Object { $_.ParsedOriginal -and -not $_.Dispatch }).Count,
    @($conditionRows | Where-Object { -not $_.ParsedOriginal -and $_.Dispatch }).Count,
    @($conditionRows | Where-Object Compatibility).Count))

Add-Table $lines '执行命令逐项对照' $executionRows
Add-Table $lines '条件命令逐项对照' $conditionRows

$utf8NoBom = [Text.UTF8Encoding]::new($false)
$cleanLines = $lines | ForEach-Object { $_.TrimEnd() }
$outputText = $cleanLines -join "`n"
[IO.File]::WriteAllText($OutputPath, $outputText, $utf8NoBom)
Write-Host "Wrote $OutputPath"
