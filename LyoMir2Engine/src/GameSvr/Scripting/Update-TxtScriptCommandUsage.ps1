param(
    [string]$EnvirRoot = '',
    [string]$OutputPath = (Join-Path $PSScriptRoot 'TxtScriptCommandUsage.md'),
    [switch]$FailOnCompatibilityHits,
    [switch]$FailOnUnwiredCommands
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$Root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$M2SharePath = Join-Path $Root 'src\GameSvr\M2Share.cs'
$ScriptSystemPath = Join-Path $Root 'src\GameSvr\ScriptSystem\ScriptSystem.cs'
$NormNpcGotoPath = Join-Path $Root 'src\GameSvr\Npcs\NormNpc.GotoLable.cs'

if ([string]::IsNullOrWhiteSpace($EnvirRoot)) {
    $EnvirRoot = Join-Path $PSScriptRoot '..\DataAssets\Envir'
    if (-not (Test-Path -LiteralPath $EnvirRoot)) {
        $EnvirRoot = Join-Path $PSScriptRoot '..\..\Envir'
    }
}

$ScriptDirectories = @(
    'MapQuest_def',
    'Market_Def',
    'Npc_Def',
    'QuestDiary',
    'Robot_def'
)

$NoOpActionCommands = @()

$UnsupportedConditionCommands = @()

$ReferenceNoBusinessActionCommands = @(
    'CHECKUSERDATE'
)

function ConvertTo-CommandName {
    param([string]$Value)

    return $Value.Trim().ToUpperInvariant()
}

function Add-CommandCount {
    param(
        [hashtable]$Map,
        [string]$CommandName
    )

    if ([string]::IsNullOrWhiteSpace($CommandName)) {
        return
    }

    $normalized = $CommandName.Trim().ToUpperInvariant()
    if (-not $Map.ContainsKey($normalized)) {
        $Map[$normalized] = 0
    }

    $Map[$normalized]++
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

function Get-FirstToken {
    param([string]$Line)

    $trimmed = if ($null -eq $Line) { '' } else { $Line.Trim() }
    if ($trimmed.Length -eq 0) {
        return ''
    }

    if ($trimmed.StartsWith(';') -or $trimmed.StartsWith('//')) {
        return ''
    }

    if ($trimmed -eq '{' -or $trimmed -eq '}' -or $trimmed.StartsWith('[')) {
        return ''
    }

    if ($trimmed.StartsWith('<') -and -not ($trimmed -match '^<[^>\s]+>\.[A-Za-z][A-Za-z0-9_]*(?:\s|$)')) {
        return ''
    }

    $parts = $trimmed.Split([char[]]@(' ', "`t"), [StringSplitOptions]::RemoveEmptyEntries)
    if ($parts.Length -eq 0) {
        return ''
    }

    return $parts[0]
}

function Get-EffectiveCommandToken {
    param([string]$Token)

    if ([string]::IsNullOrWhiteSpace($Token)) {
        return ''
    }

    $normalized = $Token.Trim()
    $dotIndex = $normalized.LastIndexOf('.')
    if ($dotIndex -ge 0 -and $dotIndex -lt $normalized.Length - 1) {
        return $normalized.Substring($dotIndex + 1)
    }

    return $normalized
}

function Test-CommandToken {
    param([string]$Token)

    if ([string]::IsNullOrWhiteSpace($Token)) {
        return $false
    }

    $normalized = $Token.Trim()
    return ($normalized -match '^[A-Za-z][A-Za-z0-9_.]*$' -or $normalized -match '^<[^>\s]+>\.[A-Za-z][A-Za-z0-9_]*$')
}

function ConvertTo-CommandRows {
    param([hashtable]$Map)

    return @(
        $Map.GetEnumerator() | Sort-Object @{ Expression = 'Value'; Descending = $true }, @{ Expression = 'Key'; Descending = $false } | ForEach-Object {
            [pscustomobject]@{
                Command = $_.Key
                Count   = $_.Value
            }
        }
    )
}

function ConvertTo-HitRows {
    param(
        [string[]]$CommandNames,
        [hashtable]$Map
    )

    return @(
        foreach ($command in $CommandNames) {
            if ($Map.ContainsKey($command)) {
                [pscustomobject]@{
                    Command = $command
                    Count   = $Map[$command]
                }
            }
        }
    )
}

function ConvertTo-LocationHitRows {
    param([object[]]$Locations)

    return @(
        $Locations | Group-Object Command | ForEach-Object {
            [pscustomobject]@{
                Command = $_.Name
                Count   = $_.Count
            }
        }
    )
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

function Join-Values {
    param($Values)

    $items = @($Values | Sort-Object -Unique)
    if ($items.Count -eq 0) {
        return ''
    }

    return ($items -join ', ')
}

function Get-UnwiredCommandRows {
    param(
        [object[]]$Rows,
        [hashtable]$ParserMap,
        [System.Collections.Generic.HashSet[int]]$DispatchCodes
    )

    return @(
        foreach ($row in $Rows) {
            $command = ConvertTo-CommandName $row.Command
            $parserCodes = @()
            if ($ParserMap.ContainsKey($command)) {
                $parserCodes = @(ConvertTo-CodeArray $ParserMap[$command])
            }

            $parsed = $parserCodes.Count -gt 0
            $dispatched = $false
            foreach ($code in $parserCodes) {
                if ($DispatchCodes.Contains([int]$code)) {
                    $dispatched = $true
                    break
                }
            }

            if (-not $parsed -or -not $dispatched) {
                [pscustomobject]@{
                    Command     = $command
                    Count       = $row.Count
                    Parsed      = $parsed
                    ParserCodes = Join-Values $parserCodes
                    Dispatch    = $dispatched
                }
            }
        }
    )
}

function New-CommandSet {
    param([string[]]$CommandNames)

    $set = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
    foreach ($command in $CommandNames) {
        if (-not [string]::IsNullOrWhiteSpace($command)) {
            [void]$set.Add($command.Trim().ToUpperInvariant())
        }
    }

    return ,$set
}

function Get-M2ShareMaps {
    $text = [IO.File]::ReadAllText($M2SharePath)
    $stringByConstant = @{}
    $intByConstant = @{}

    foreach ($match in [regex]::Matches($text, 'public\s+const\s+string\s+([A-Za-z0-9_]+)\s*=\s*"([^"]*)"')) {
        $stringByConstant[$match.Groups[1].Value] = ConvertTo-CommandName $match.Groups[2].Value
    }

    foreach ($match in [regex]::Matches($text, 'public\s+const\s+int\s+([A-Za-z0-9_]+)\s*=\s*(-?\d+)')) {
        $intByConstant[$match.Groups[1].Value] = [int]$match.Groups[2].Value
    }

    return [pscustomobject]@{
        StringByConstant = $stringByConstant
        IntByConstant    = $intByConstant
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

    return ConvertTo-CommandName $ConstantName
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
        [string]$CommandName,
        [Nullable[int]]$Code
    )

    if ([string]::IsNullOrWhiteSpace($CommandName) -or $null -eq $Code) {
        return
    }

    $name = ConvertTo-CommandName $CommandName
    if (-not $Map.ContainsKey($name)) {
        $Map[$name] = New-Object 'System.Collections.Generic.HashSet[int]'
    }
    [void]$Map[$name].Add([int]$Code)
}

function Flush-ParserPending {
    param(
        [System.Collections.Generic.List[string]]$PendingCommands,
        [Nullable[int]]$PendingCode,
        [hashtable]$Map
    )

    if ($PendingCommands.Count -gt 0 -and $null -ne $PendingCode) {
        foreach ($command in $PendingCommands) {
            Add-ParserMapping $Map $command $PendingCode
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
    $pendingCommands = New-Object 'System.Collections.Generic.List[string]'
    $pendingCode = $null

    foreach ($line in ($block -split "`r?`n")) {
        foreach ($match in [regex]::Matches($line, 'case\s+M2Share\.([A-Za-z0-9_]+)\s*:')) {
            if ($pendingCommands.Count -gt 0 -and $null -ne $pendingCode) {
                $pendingCode = Flush-ParserPending $pendingCommands $pendingCode $map
            }
            $pendingCommands.Add((Resolve-M2StringConstant $M2Maps.StringByConstant $match.Groups[1].Value))
        }

        foreach ($match in [regex]::Matches($line, 'case\s+"([A-Za-z0-9_.]+)"\s*:')) {
            if ($pendingCommands.Count -gt 0 -and $null -ne $pendingCode) {
                $pendingCode = Flush-ParserPending $pendingCommands $pendingCode $map
            }
            $pendingCommands.Add((ConvertTo-CommandName $match.Groups[1].Value))
        }

        foreach ($match in [regex]::Matches($line, 'sCmd\s*==\s*M2Share\.([A-Za-z0-9_]+)')) {
            if ($pendingCommands.Count -gt 0 -and $null -ne $pendingCode) {
                $pendingCode = Flush-ParserPending $pendingCommands $pendingCode $map
            }
            $pendingCommands.Add((Resolve-M2StringConstant $M2Maps.StringByConstant $match.Groups[1].Value))
        }

        foreach ($match in [regex]::Matches($line, 'sCmd\s*==\s+"([A-Za-z0-9_.]+)"')) {
            if ($pendingCommands.Count -gt 0 -and $null -ne $pendingCode) {
                $pendingCode = Flush-ParserPending $pendingCommands $pendingCode $map
            }
            $pendingCommands.Add((ConvertTo-CommandName $match.Groups[1].Value))
        }

        $codeMatch = [regex]::Match($line, 'nCMDCode\s*=\s*M2Share\.([A-Za-z0-9_]+)\s*;')
        if ($codeMatch.Success) {
            $resolvedCode = Resolve-M2IntConstant $M2Maps.IntByConstant $codeMatch.Groups[1].Value
            if ($null -ne $resolvedCode) {
                $pendingCode = [int]$resolvedCode
            }
        }

        if ($line -match 'goto\s+L001\s*;' -or $line -match '^\s*break\s*;') {
            $pendingCode = Flush-ParserPending $pendingCommands $pendingCode $map
        }
    }

    if ($pendingCommands.Count -gt 0) {
        [void](Flush-ParserPending $pendingCommands $pendingCode $map)
    }

    return $map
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

function Add-CompatibilityLocation {
    param(
        [System.Collections.Generic.List[object]]$Locations,
        [string]$CommandName,
        [string]$File,
        [int]$LineNumber,
        [string]$LineText
    )

    $text = ''
    if ($null -ne $LineText) {
        $text = $LineText.Trim()
    }

    [void]$Locations.Add([pscustomobject]@{
        Command = $CommandName.Trim().ToUpperInvariant()
        File    = $File
        Line    = $LineNumber
        Text    = $text
    })
}

function Add-UnwiredCommandTable {
    param(
        [System.Collections.Generic.List[string]]$Lines,
        [string]$Title,
        [object[]]$Rows,
        [int]$Limit = 200
    )

    $Lines.Add('')
    $Lines.Add("## $Title")
    $Lines.Add('')
    if ($Rows.Count -eq 0) {
        $Lines.Add('无。')
        return
    }

    $Lines.Add('| # | 有效命令 | 次数 | 原名解析 | 解析值 | NPC 分派 |')
    $Lines.Add('|---:|---|---:|---|---|---|')
    $index = 1
    foreach ($row in ($Rows | Select-Object -First $Limit)) {
        $parsed = if ($row.Parsed) { '是' } else { '否' }
        $dispatch = if ($row.Dispatch) { '是' } else { '否' }
        $Lines.Add(('| {0} | `{1}` | {2} | {3} | {4} | {5} |' -f $index, $row.Command, $row.Count, $parsed, $row.ParserCodes, $dispatch))
        $index++
    }
}

function Add-CommandTable {
    param(
        [System.Collections.Generic.List[string]]$Lines,
        [string]$Title,
        [object[]]$Rows,
        [int]$Limit = 50
    )

    $Lines.Add('')
    $Lines.Add("## $Title")
    $Lines.Add('')
    if ($Rows.Count -eq 0) {
        $Lines.Add('无。')
        return
    }

    $Lines.Add('| # | 命令 | 次数 |')
    $Lines.Add('|---:|---|---:|')
    $index = 1
    foreach ($row in ($Rows | Select-Object -First $Limit)) {
        $Lines.Add(('| {0} | `{1}` | {2} |' -f $index, $row.Command, $row.Count))
        $index++
    }
}

function Add-LocationTable {
    param(
        [System.Collections.Generic.List[string]]$Lines,
        [string]$Title,
        [object[]]$Rows,
        [int]$Limit = 200
    )

    $Lines.Add('')
    $Lines.Add("## $Title")
    $Lines.Add('')
    if ($Rows.Count -eq 0) {
        $Lines.Add('无。')
        return
    }

    $Lines.Add('| # | 命令 | 文件 | 行号 | 原始行 |')
    $Lines.Add('|---:|---|---|---:|---|')
    $index = 1
    foreach ($row in ($Rows | Select-Object -First $Limit)) {
        $escapedText = ($row.Text -replace '\|', '&#124;')
        $Lines.Add(('| {0} | `{1}` | `{2}` | {3} | `{4}` |' -f $index, $row.Command, $row.File, $row.Line, $escapedText))
        $index++
    }
}

function Get-RelativePath {
    param(
        [string]$Root,
        [string]$Path
    )

    $rootFull = [IO.Path]::GetFullPath($Root).TrimEnd('\', '/')
    $pathFull = [IO.Path]::GetFullPath($Path)
    if ($pathFull.StartsWith($rootFull, [StringComparison]::OrdinalIgnoreCase)) {
        return $pathFull.Substring($rootFull.Length).TrimStart('\', '/').Replace('\', '/')
    }

    return $pathFull.Replace('\', '/')
}

function Get-RowCountSum {
    param([object[]]$Rows)

    $sum = 0
    foreach ($row in $Rows) {
        $sum += [int]$row.Count
    }

    return $sum
}

$resolvedEnvirRoot = Resolve-Path -LiteralPath $EnvirRoot
$actionCounts = @{}
$conditionCounts = @{}
$effectiveActionCounts = @{}
$effectiveConditionCounts = @{}
$noOpActionCommandSet = New-CommandSet $NoOpActionCommands
$unsupportedConditionCommandSet = New-CommandSet $UnsupportedConditionCommands
$referenceNoBusinessActionCommandSet = New-CommandSet $ReferenceNoBusinessActionCommands
$noOpLocations = New-Object 'System.Collections.Generic.List[object]'
$unsupportedLocations = New-Object 'System.Collections.Generic.List[object]'
$referenceNoBusinessActionLocations = New-Object 'System.Collections.Generic.List[object]'
$scannedFiles = New-Object 'System.Collections.Generic.List[string]'
$scriptFiles = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)

foreach ($dir in $ScriptDirectories) {
    $path = Join-Path $resolvedEnvirRoot $dir
    if (-not (Test-Path -LiteralPath $path)) {
        continue
    }

    $files = Get-ChildItem -LiteralPath $path -Recurse -File -Include *.txt,*.ini,*.cfg -ErrorAction SilentlyContinue
    foreach ($file in $files) {
        $relative = Get-RelativePath $resolvedEnvirRoot $file.FullName
        $scannedFiles.Add($relative)
        $block = ''
        $fileHasScriptBlock = $false
        $lineNumber = 0

        foreach ($line in [IO.File]::ReadLines($file.FullName, [Text.Encoding]::Default)) {
            $lineNumber++
            $token = Get-FirstToken $line
            if ($token.Length -eq 0) {
                continue
            }

            if ($token.Equals('#IF', [StringComparison]::OrdinalIgnoreCase)) {
                $block = 'IF'
                $fileHasScriptBlock = $true
                continue
            }

            if ($token.Equals('#ACT', [StringComparison]::OrdinalIgnoreCase) -or $token.Equals('#ELSEACT', [StringComparison]::OrdinalIgnoreCase)) {
                $block = 'ACT'
                $fileHasScriptBlock = $true
                continue
            }

            if ($token.Equals('#SAY', [StringComparison]::OrdinalIgnoreCase) -or $token.Equals('#ELSESAY', [StringComparison]::OrdinalIgnoreCase)) {
                $block = 'SAY'
                continue
            }

            if ($token.StartsWith('#')) {
                continue
            }

            if (-not (Test-CommandToken $token)) {
                continue
            }

            $effectiveToken = Get-EffectiveCommandToken $token
            if ($block -eq 'IF') {
                Add-CommandCount $conditionCounts $token
                Add-CommandCount $effectiveConditionCounts $effectiveToken
                if ($unsupportedConditionCommandSet.Contains($effectiveToken)) {
                    Add-CompatibilityLocation $unsupportedLocations $effectiveToken $relative $lineNumber $line
                }
            }
            elseif ($block -eq 'ACT') {
                Add-CommandCount $actionCounts $token
                Add-CommandCount $effectiveActionCounts $effectiveToken
                if ($noOpActionCommandSet.Contains($effectiveToken)) {
                    Add-CompatibilityLocation $noOpLocations $effectiveToken $relative $lineNumber $line
                }
                if ($referenceNoBusinessActionCommandSet.Contains($effectiveToken)) {
                    Add-CompatibilityLocation $referenceNoBusinessActionLocations $effectiveToken $relative $lineNumber $line
                }
            }
        }

        if ($fileHasScriptBlock) {
            [void]$scriptFiles.Add($relative)
        }
    }
}

$actionRows = @(ConvertTo-CommandRows $actionCounts)
$conditionRows = @(ConvertTo-CommandRows $conditionCounts)
$effectiveActionRows = @(ConvertTo-CommandRows $effectiveActionCounts)
$effectiveConditionRows = @(ConvertTo-CommandRows $effectiveConditionCounts)
$noOpLocationRows = @($noOpLocations | Sort-Object Command, File, Line)
$unsupportedLocationRows = @($unsupportedLocations | Sort-Object Command, File, Line)
$referenceNoBusinessActionLocationRows = @($referenceNoBusinessActionLocations | Sort-Object Command, File, Line)
$noOpHits = @(ConvertTo-LocationHitRows $noOpLocationRows | Sort-Object @{ Expression = 'Count'; Descending = $true }, Command)
$unsupportedHits = @(ConvertTo-LocationHitRows $unsupportedLocationRows | Sort-Object @{ Expression = 'Count'; Descending = $true }, Command)
$referenceNoBusinessActionHits = @(ConvertTo-LocationHitRows $referenceNoBusinessActionLocationRows | Sort-Object @{ Expression = 'Count'; Descending = $true }, Command)
$m2Maps = Get-M2ShareMaps
$actionParserMap = Get-ParserMap 'LoadScriptFile_QuestAction' $m2Maps
$conditionParserMap = Get-ParserMap 'LoadScriptFile_QuestCondition' $m2Maps
$actionDispatchCodes = Get-DispatchCodes 'GotoLableQuestActionProcess' $m2Maps
$conditionDispatchCodes = Get-DispatchCodes 'GotoLableQuestCheckCondition' $m2Maps
$unwiredActionRows = @(Get-UnwiredCommandRows $effectiveActionRows $actionParserMap $actionDispatchCodes | Sort-Object @{ Expression = 'Count'; Descending = $true }, Command)
$unwiredConditionRows = @(Get-UnwiredCommandRows $effectiveConditionRows $conditionParserMap $conditionDispatchCodes | Sort-Object @{ Expression = 'Count'; Descending = $true }, Command)

$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Txt 脚本当前命令使用扫描')
$lines.Add('')
$lines.Add("> 生成时间：$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')")
$lines.Add('>')
$lines.Add('> 生成脚本：`src/GameSvr/Scripting/Update-TxtScriptCommandUsage.ps1`')
$lines.Add('')
$lines.Add('## 口径')
$lines.Add('')
$lines.Add('- 扫描当前运行资产 `src/GameSvr/DataAssets/Envir` 下的 `MapQuest_def`、`Market_Def`、`Npc_Def`、`QuestDiary`、`Robot_def`。')
$lines.Add('- 项目脚本运行模式只保留 `Txt` 与 `CSharp`，并通过 `[Scripts] Mode=Txt|CSharp` 互斥选择；本报告只描述当前 TXT 运行资产命中情况。')
$lines.Add('- 只统计 `#IF` 条件块、`#ACT` 和 `#ELSEACT` 动作块中的首个英文命令 token。')
$lines.Add('- 高频表保留 `H.GIVE`、`<$STR(S6)>.GAMEGOLD` 等原始前缀 token；兼容命中检测和汇总会按运行时解析规则剥离最后一个 `.` 前缀后再判断有效命令名。')
$lines.Add('- 名单、值表、商店数据等普通文本即使位于 `QuestDiary`，没有脚本块也不会计入。')
$lines.Add('- `CHECKUSERDATE` 在 `#IF` 条件块是已实现条件；执行态在参考引擎为 no-op，当前归类为“参考无业务语义”，只观测命中，不计入迁移缺口。')
$lines.Add('- 该报告用于判断当前数据链路命中情况，不代表既有 413/230 TXT 命令清单的全量业务实现完成。')
$lines.Add('')
$lines.Add('## 汇总')
$lines.Add('')
$lines.Add('| 扫描文件 | 含脚本块文件 | 动作命令种类 | 动作命令次数 | 条件命令种类 | 条件命令次数 | 未接动作命令种类 | 未接动作次数 | 未接条件命令种类 | 未接条件次数 | no-op 动作命令种类 | no-op 动作次数 | unsupported 条件命令种类 | unsupported 条件次数 | 参考无业务动作命令种类 | 参考无业务动作次数 |')
$lines.Add('|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|')
$lines.Add(('| {0} | {1} | {2} | {3} | {4} | {5} | {6} | {7} | {8} | {9} | {10} | {11} | {12} | {13} | {14} | {15} |' -f `
    $scannedFiles.Count,
    $scriptFiles.Count,
    $actionRows.Count,
    (Get-RowCountSum $actionRows),
    $conditionRows.Count,
    (Get-RowCountSum $conditionRows),
    $unwiredActionRows.Count,
    (Get-RowCountSum $unwiredActionRows),
    $unwiredConditionRows.Count,
    (Get-RowCountSum $unwiredConditionRows),
    $noOpHits.Count,
    (Get-RowCountSum $noOpHits),
    $unsupportedHits.Count,
    (Get-RowCountSum $unsupportedHits),
    $referenceNoBusinessActionHits.Count,
    (Get-RowCountSum $referenceNoBusinessActionHits)))

Add-UnwiredCommandTable $lines '当前数据未接动作命令' $unwiredActionRows 200
Add-UnwiredCommandTable $lines '当前数据未接条件命令' $unwiredConditionRows 200
Add-CommandTable $lines '剩余 no-op 动作命中' $noOpHits 100
Add-LocationTable $lines '剩余 no-op 动作出现位置' $noOpLocationRows 200
Add-CommandTable $lines '剩余 unsupported 条件命中' $unsupportedHits 100
Add-LocationTable $lines '剩余 unsupported 条件出现位置' $unsupportedLocationRows 200
Add-CommandTable $lines '参考无业务动作命中' $referenceNoBusinessActionHits 100
Add-LocationTable $lines '参考无业务动作出现位置' $referenceNoBusinessActionLocationRows 200
Add-CommandTable $lines '高频动作命令 Top 50' $actionRows 50
Add-CommandTable $lines '高频条件命令 Top 50' $conditionRows 50

$utf8NoBom = [Text.UTF8Encoding]::new($false)
$outputText = ($lines | ForEach-Object { $_.TrimEnd() }) -join "`n"
[IO.File]::WriteAllText($OutputPath, $outputText, $utf8NoBom)
Write-Host "Wrote $OutputPath"

if ($FailOnCompatibilityHits -and ($noOpLocationRows.Count -gt 0 -or $unsupportedLocationRows.Count -gt 0)) {
    throw ('Compatibility hits found: no-op actions={0}, unsupported conditions={1}' -f $noOpLocationRows.Count, $unsupportedLocationRows.Count)
}

if ($FailOnUnwiredCommands -and ($unwiredActionRows.Count -gt 0 -or $unwiredConditionRows.Count -gt 0)) {
    throw ('Unwired commands found: actions={0}, conditions={1}' -f $unwiredActionRows.Count, $unwiredConditionRows.Count)
}
