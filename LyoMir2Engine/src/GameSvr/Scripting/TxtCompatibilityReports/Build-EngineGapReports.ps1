param(
    [string]$RootPath = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
)

$ErrorActionPreference = 'Stop'
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)

function New-NameSet {
    $set = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
    return ,$set
}

function Add-Name {
    param($Set, [string]$Name)
    if (-not [string]::IsNullOrWhiteSpace($Name)) {
        [void]$Set.Add($Name.Trim().ToUpperInvariant())
    }
}

function Has-Name {
    param($Set, [string]$Name)
    if ([string]::IsNullOrWhiteSpace($Name)) {
        return $false
    }
    return $Set.Contains($Name.Trim().ToUpperInvariant())
}

function Split-MarkdownTableRow {
    param([string]$Line)

    $cells = New-Object System.Collections.Generic.List[string]
    $buffer = New-Object System.Text.StringBuilder
    $inCode = $false
    for ($i = 0; $i -lt $Line.Length; $i++) {
        $ch = $Line[$i]
        if ($ch -eq '`') {
            $inCode = -not $inCode
            [void]$buffer.Append($ch)
            continue
        }
        $escaped = $i -gt 0 -and $Line[$i - 1] -eq '\'
        if ($ch -eq '|' -and -not $inCode -and -not $escaped) {
            $cells.Add($buffer.ToString().Trim())
            [void]$buffer.Clear()
            continue
        }
        [void]$buffer.Append($ch)
    }
    $cells.Add($buffer.ToString().Trim())
    if ($cells.Count -gt 0 -and $cells[0] -eq '') { $cells.RemoveAt(0) }
    if ($cells.Count -gt 0 -and $cells[$cells.Count - 1] -eq '') { $cells.RemoveAt($cells.Count - 1) }
    return ,$cells.ToArray()
}

function Remove-Code {
    param([string]$Value)
    if ($null -eq $Value) { return '' }
    $text = $Value.Trim()
    if ($text.StartsWith('`') -and $text.EndsWith('`') -and $text.Length -ge 2) {
        return $text.Substring(1, $text.Length - 2)
    }
    return $text
}

function Escape-MdCell {
    param([object]$Value)
    if ($null -eq $Value) { return '' }
    return ([string]$Value).Replace('|', '\|').Replace("`r", ' ').Replace("`n", ' ')
}

function Test-Kind {
    param([string]$Kind, [string]$KindName)

    switch ($KindName) {
        'Action' { return $Kind -match '\u6267\u884C|\u52A8\u4F5C' }
        'Condition' { return $Kind -match '\u6761\u4EF6|\u68C0\u6D4B' }
        'Variable' { return $Kind -match '\u53D8\u91CF|\u5360\u4F4D' }
        'Trigger' { return $Kind -match '\u89E6\u53D1|\u6807\u7B7E' }
        'Gm' { return $Kind -match 'GM' }
        'User' { return $Kind -match '\u7528\u6237' }
        'MapQuest' { return $Kind -match 'MapQuest' }
        'Example' { return $Kind -match '\u811A\u672C\u5B9E\u4F8B|\u8BED\u6CD5|\u793A\u4F8B|TXT\u76F8\u5173\u4E3B\u9898' }
    }

    return $false
}

function Get-M2ShareStringConstants {
    param([string]$Path)

    $map = @{}
    $lines = [System.IO.File]::ReadAllLines($Path, $utf8NoBom)
    foreach ($line in $lines) {
        if ($line -match 'const\s+string\s+(?<name>s[A-Za-z0-9_]+)\s*=\s*"(?<value>[^"]*)"') {
            $map[$matches['name']] = $matches['value'].ToUpperInvariant()
        }
    }
    return $map
}

function Get-BaselineCommands {
    param([string]$Path)

    $set = New-NameSet
    $rows = New-Object System.Collections.Generic.List[object]
    $lines = [System.IO.File]::ReadAllLines($Path, $utf8NoBom)
    $section = ''
    foreach ($line in $lines) {
        if ($line -match '^## .*\u6267\u884C') { $section = 'Action' }
        elseif ($line -match '^## .*\u6761\u4EF6') { $section = 'Condition' }
        elseif ($line -match '^\|\s*\d+\s*\|') {
            $cells = Split-MarkdownTableRow $line
            if ($cells.Count -ge 8) {
                $name = Remove-Code $cells[1]
                Add-Name $set $name
                $rows.Add([PSCustomObject]@{
                    Name = $name.ToUpperInvariant()
                    Section = $section
                    M2ShareConstant = $cells[3]
                    Parsed = $cells[4]
                    Dispatched = $cells[6]
                    Compatibility = $cells[7]
                    Note = if ($cells.Count -gt 8) { $cells[8] } else { '' }
                })
            }
        }
    }
    return [PSCustomObject]@{ Set = $set; Rows = $rows }
}

function Get-ParserCommandNames {
    param(
        [string]$Path,
        [hashtable]$StringConstants
    )

    $set = New-NameSet
    $text = [System.IO.File]::ReadAllText($Path, $utf8NoBom)
    foreach ($match in [regex]::Matches($text, 'M2Share\.(s[A-Za-z0-9_]+)')) {
        $constantName = $match.Groups[1].Value
        if ($StringConstants.ContainsKey($constantName)) {
            Add-Name $set $StringConstants[$constantName]
        }
    }
    return $set
}

function Resolve-IntConstantToName {
    param(
        [string]$IntConstant,
        [hashtable]$StringConstants
    )

    $candidates = New-Object System.Collections.Generic.List[string]
    if ($IntConstant.StartsWith('nSC_')) {
        $candidates.Add('sSC_' + $IntConstant.Substring(4))
    }
    elseif ($IntConstant.StartsWith('n')) {
        $candidates.Add('s' + $IntConstant.Substring(1))
        $candidates.Add('sSC_' + $IntConstant.Substring(1))
    }

    foreach ($candidate in $candidates) {
        if ($StringConstants.ContainsKey($candidate)) {
            return $StringConstants[$candidate]
        }
    }

    return ''
}

function Get-DispatchCommandNames {
    param(
        [string]$Path,
        [hashtable]$StringConstants
    )

    $set = New-NameSet
    $text = [System.IO.File]::ReadAllText($Path, $utf8NoBom)
    foreach ($match in [regex]::Matches($text, 'case\s+M2Share\.(n[A-Za-z0-9_]+)\s*:')) {
        $name = Resolve-IntConstantToName -IntConstant $match.Groups[1].Value -StringConstants $StringConstants
        Add-Name $set $name
    }
    return $set
}

function Get-VariableNames {
    param([string]$Path)

    $set = New-NameSet
    $text = [System.IO.File]::ReadAllText($Path, $utf8NoBom)
    foreach ($match in [regex]::Matches($text, 'case\s+"\$(?<name>[^"]+)"\s*:')) {
        Add-Name $set $match.Groups['name'].Value
        Add-Name $set ('$' + $match.Groups['name'].Value)
    }
    foreach ($match in [regex]::Matches($text, '<\$([A-Za-z0-9_]+)')) {
        Add-Name $set $match.Groups[1].Value
    }
    return $set
}

function Get-GameCommandNames {
    param([string]$Directory)

    $set = New-NameSet
    foreach ($file in Get-ChildItem -LiteralPath $Directory -Filter '*.cs' -File) {
        $text = [System.IO.File]::ReadAllText($file.FullName, $utf8NoBom)
        foreach ($match in [regex]::Matches($text, '\[GameCommand\("(?<name>[^"]+)"')) {
            Add-Name $set $match.Groups['name'].Value
        }
    }
    return $set
}

function Get-Status {
    param(
        $Entry,
        $Facts
    )

    $name = $Entry.EffectiveNormalizedCommandName
    $raw = (($Entry.CommandName, $Entry.Syntax, $Entry.Title, $Entry.TopicPath, $Entry.TxtKind) -join ' ')
    $isVariable = Test-Kind $Entry.TxtKind 'Variable'
    $isTrigger = Test-Kind $Entry.TxtKind 'Trigger'
    $isExample = Test-Kind $Entry.TxtKind 'Example'
    $isGm = Test-Kind $Entry.TxtKind 'Gm'
    $isUser = Test-Kind $Entry.TxtKind 'User'
    $isMapQuest = Test-Kind $Entry.TxtKind 'MapQuest'

    if ($raw -match 'Client|Login|VerifyCode|Button|Dialog|Browser|OpenUrl|UI|Resolution') {
        return [PSCustomObject]@{ Status = 'NeedsProtocol'; Reason = 'Depends on client/login/UI protocol or client-side capability.' }
    }

    if ($raw -match 'SQL|DB|Database|Idx|MakeIndex|NewValue|AddValue|Flute|Stone|Nation|Hero|BoxItem|ItemState|DressEffect|Attribute|ItemLimit|TrainingCount|Poison|Gem|GME|Shooter') {
        return [PSCustomObject]@{ Status = 'NeedsDataModel'; Reason = 'Depends on extra data model, item extension fields, hero/nation state, or persisted runtime state.' }
    }

    if ($isVariable) {
        if ((Has-Name $Facts.VariableNames $name) -or (Has-Name $Facts.VariableNames ('$' + $name))) {
            return [PSCustomObject]@{ Status = 'ParameterVariant'; Reason = 'Variable name exists in NormNpc.Var; four-engine semantics still need review.' }
        }
        return [PSCustomObject]@{ Status = 'NewImplementation'; Reason = 'Variable placeholder is not present in the current variable replacement table.' }
    }

    if ($isTrigger) {
        return [PSCustomObject]@{ Status = 'NewImplementation'; Reason = 'Trigger/label needs an explicit event context and dispatch entry.' }
    }

    if ((Has-Name $Facts.BaselineNames $name) -or ((Has-Name $Facts.ParserNames $name) -and (Has-Name $Facts.DispatchNames $name))) {
        return [PSCustomObject]@{ Status = 'ParameterVariant'; Reason = 'Name is parsed and dispatched by the current TXT baseline; parameters and edge behavior still need source review.' }
    }

    if (Has-Name $Facts.ParserNames $name) {
        return [PSCustomObject]@{ Status = 'BehaviorPartial'; Reason = 'Name is accepted by ScriptSystem but no matching NPC dispatch was found.' }
    }

    if ((Has-Name $Facts.M2ShareNames $name) -or (Has-Name $Facts.GameCommandNames $name) -or $isGm -or $isUser) {
        return [PSCustomObject]@{ Status = 'AliasOnly'; Reason = 'Existing constant or GameCommand name can likely be bridged through TXT parsing/dispatch.' }
    }

    if ($isMapQuest) {
        return [PSCustomObject]@{ Status = 'NewImplementation'; Reason = 'MapQuest event syntax needs a dedicated map-event parser/bridge.' }
    }

    if ($isExample -or ($Entry.DiscoveryFlags -contains 'ExampleOnlyCandidate')) {
        return [PSCustomObject]@{ Status = 'UnsupportedWithReason'; Reason = 'Low-confidence topic/example token; review source page before implementing.' }
    }

    if ($raw -match 'NoOp|Deprecated|Reserved') {
        return [PSCustomObject]@{ Status = 'NoOpCompatible'; Reason = 'Candidate appears reserved or behavior-free; keep observable no-op if confirmed.' }
    }

    return [PSCustomObject]@{ Status = 'NewImplementation'; Reason = 'No matching TXT parser, NPC dispatch, variable branch, or GameCommand bridge was found.' }
}

function Get-TargetEntry {
    param($Entry, [string]$Status)

    if (Test-Kind $Entry.TxtKind 'Variable') { return 'src/GameSvr/Npcs/NormNpc.Var.cs' }
    if (Test-Kind $Entry.TxtKind 'Trigger') { return 'src/GameSvr/Npcs/NormNpc.GotoLable.cs + event caller' }
    if (Test-Kind $Entry.TxtKind 'Condition') { return 'M2Share + ScriptSystem + NormNpc.Condition.cs + NormNpc.GotoLable.cs' }
    if (Test-Kind $Entry.TxtKind 'Action') { return 'M2Share + ScriptSystem + NormNpc.Action.cs + NormNpc.GotoLable.cs' }
    if (Test-Kind $Entry.TxtKind 'MapQuest') { return 'MapQuest parser/bridge + script event dispatch' }
    if (Test-Kind $Entry.TxtKind 'Gm' -or Test-Kind $Entry.TxtKind 'User') { return 'TXT bridge to src/GameSvr/Command/Commands' }
    return 'TxtCompatibility adapter or explicit unsupported record'
}

function Get-TestPlan {
    param($Entry, [string]$Status)

    if ($Status -eq 'UnsupportedWithReason') { return 'Source-page review record plus parser regression that it is not silently executed.' }
    if ($Status -eq 'NeedsProtocol') { return 'Protocol capability test or explicit compatibility no-op diagnostic.' }
    if ($Status -eq 'NeedsDataModel') { return 'Data model fixture plus script command regression after field/state support lands.' }
    if (Test-Kind $Entry.TxtKind 'Variable') { return 'Variable replacement unit/integration fixture.' }
    if (Test-Kind $Entry.TxtKind 'Condition') { return '#IF branch regression fixture.' }
    if (Test-Kind $Entry.TxtKind 'Action') { return '#ACT/#ELSEACT side-effect regression fixture.' }
    return 'TXT parser and dispatch regression fixture.'
}

function Test-HighRisk {
    param($Row)

    $text = (($Row.CommandName, $Row.Syntax, $Row.Title, $Row.TopicPath, $Row.SideEffects, $Row.Status) -join ' ')
    return $text -match 'SQL|DB|Database|File|Envir|Ini|Txt|Path|Map|Move|Teleport|Gold|GameGold|Money|Permission|Admin|GM|Login|Client|IP|MAC|Anti|Plug|Castle|Guild|Nation|Hero|Item|MakeIndex|Idx'
}

function Write-GapReport {
    param(
        [string]$Path,
        [string]$Title,
        [object[]]$Rows
    )

    $builder = New-Object System.Text.StringBuilder
    [void]$builder.AppendLine('# ' + $Title)
    [void]$builder.AppendLine()
    [void]$builder.AppendLine('Generated: 2026-07-03')
    [void]$builder.AppendLine()
    [void]$builder.AppendLine('Status is conservative: existing name coverage is treated as `ParameterVariant` until four-engine parameters and side effects are verified.')
    [void]$builder.AppendLine()
    [void]$builder.AppendLine('## Summary')
    [void]$builder.AppendLine()
    [void]$builder.AppendLine('| Status | Count |')
    [void]$builder.AppendLine('|---|---:|')
    foreach ($group in ($Rows | Group-Object Status | Sort-Object Name)) {
        [void]$builder.AppendLine(('| {0} | {1} |' -f (Escape-MdCell $group.Name), $group.Count))
    }
    [void]$builder.AppendLine()
    [void]$builder.AppendLine('## Details')
    [void]$builder.AppendLine()
    [void]$builder.AppendLine('| # | Name | TXT kind | Engines | Status | Target entry | Reason | Test plan | Source title |')
    [void]$builder.AppendLine('|---:|---|---|---|---|---|---|---|---|')
    $i = 0
    foreach ($row in ($Rows | Sort-Object Status, Name)) {
        $i++
        [void]$builder.AppendLine(('| {0} | `{1}` | {2} | {3} | {4} | {5} | {6} | {7} | {8} |' -f $i, (Escape-MdCell $row.Name), (Escape-MdCell $row.TxtKind), (Escape-MdCell ($row.Engines -join ', ')), (Escape-MdCell $row.Status), (Escape-MdCell $row.TargetEntry), (Escape-MdCell $row.Reason), (Escape-MdCell $row.TestPlan), (Escape-MdCell $row.Title)))
    }
    [System.IO.File]::WriteAllText($Path, $builder.ToString(), $utf8NoBom)
}

$reportDir = Join-Path $RootPath 'src\GameSvr\Scripting\TxtCompatibilityReports'
$inventoryPath = Join-Path $reportDir 'EngineCommandInventory.json'
$inventory = Get-Content -LiteralPath $inventoryPath -Raw -Encoding UTF8 | ConvertFrom-Json

$m2SharePath = Join-Path $RootPath 'src\GameSvr\M2Share.cs'
$scriptSystemPath = Join-Path $RootPath 'src\GameSvr\ScriptSystem\ScriptSystem.cs'
$gotoLabelPath = Join-Path $RootPath 'src\GameSvr\Npcs\NormNpc.GotoLable.cs'
$varPath = Join-Path $RootPath 'src\GameSvr\Npcs\NormNpc.Var.cs'
$comparisonPath = Join-Path $RootPath 'src\GameSvr\Scripting\TxtScriptCommandComparison.md'
$commandsDir = Join-Path $RootPath 'src\GameSvr\Command\Commands'

$m2ShareStrings = Get-M2ShareStringConstants -Path $m2SharePath
$m2ShareNames = New-NameSet
foreach ($value in $m2ShareStrings.Values) { Add-Name $m2ShareNames $value }
$baseline = Get-BaselineCommands -Path $comparisonPath
$parserNames = Get-ParserCommandNames -Path $scriptSystemPath -StringConstants $m2ShareStrings
$dispatchNames = Get-DispatchCommandNames -Path $gotoLabelPath -StringConstants $m2ShareStrings
$variableNames = Get-VariableNames -Path $varPath
$gameCommandNames = Get-GameCommandNames -Directory $commandsDir

$facts = [PSCustomObject]@{
    M2ShareNames = $m2ShareNames
    BaselineNames = $baseline.Set
    ParserNames = $parserNames
    DispatchNames = $dispatchNames
    VariableNames = $variableNames
    GameCommandNames = $gameCommandNames
}

$rows = New-Object System.Collections.Generic.List[object]
foreach ($group in ($inventory | Group-Object CanonicalKey)) {
    $first = $group.Group | Select-Object -First 1
    $statusInfo = Get-Status -Entry $first -Facts $facts
    $target = Get-TargetEntry -Entry $first -Status $statusInfo.Status
    $testPlan = Get-TestPlan -Entry $first -Status $statusInfo.Status
    $engines = @($group.Group.Engine | Select-Object -Unique)
    $titles = @($group.Group.Title | Select-Object -Unique)
    $pages = @($group.Group.PageFile | Select-Object -Unique)

    $row = [PSCustomObject]@{
        CanonicalKey = $group.Name
        Name = $first.EffectiveNormalizedCommandName
        OriginalName = $first.EffectiveCommandName
        TxtKind = $first.TxtKind
        Engines = $engines
        Status = $statusInfo.Status
        Reason = $statusInfo.Reason
        TargetEntry = $target
        TestPlan = $testPlan
        Title = ($titles | Select-Object -First 1)
        Pages = $pages
        Syntax = $first.Syntax
        SideEffects = $first.SideEffects
        DiscoveryFlags = $first.DiscoveryFlags
    }
    $rows.Add($row)
}

$jsonPath = Join-Path $reportDir 'EngineCommandGapReport.json'
$gapJson = $rows | ConvertTo-Json -Depth 8
[System.IO.File]::WriteAllText($jsonPath, $gapJson, $utf8NoBom)

Write-GapReport -Path (Join-Path $reportDir 'EngineCommandGapReport.md') -Title 'Four-engine TXT command gap report' -Rows $rows

$engineReports = @(
    @{ Engine = 'ApexM2'; File = 'ApexM2GapReport.md'; Title = 'ApexM2 gap report' },
    @{ Engine = 'GeeM2'; File = 'GeeM2GapReport.md'; Title = 'GeeM2 gap report' },
    @{ Engine = 'LingFeng'; File = 'LingFengGapReport.md'; Title = 'LingFeng gap report' },
    @{ Engine = 'LingFengHaom2'; File = 'LingFengHaom2GapReport.md'; Title = 'LingFeng HAOM2 gap report' }
)

foreach ($engineReport in $engineReports) {
    $engineRows = @($rows | Where-Object { $_.Engines -contains $engineReport.Engine })
    Write-GapReport -Path (Join-Path $reportDir $engineReport.File) -Title $engineReport.Title -Rows $engineRows
}

$highRiskRows = @($rows | Where-Object { Test-HighRisk $_ })
Write-GapReport -Path (Join-Path $reportDir 'HighRiskCommands.md') -Title 'High-risk TXT command candidates' -Rows $highRiskRows

$aliasRows = @($rows | Where-Object { $_.Status -eq 'AliasOnly' })
Write-GapReport -Path (Join-Path $reportDir 'QuickAliasCandidates.md') -Title 'Quick alias candidates' -Rows $aliasRows

$dataModelRows = @($rows | Where-Object { $_.Status -eq 'NeedsDataModel' })
Write-GapReport -Path (Join-Path $reportDir 'DataModelRequired.md') -Title 'Data model required commands' -Rows $dataModelRows

[PSCustomObject]@{
    Total = $rows.Count
    M2ShareNames = $m2ShareNames.Count
    BaselineNames = $baseline.Set.Count
    ParserNames = $parserNames.Count
    DispatchNames = $dispatchNames.Count
    VariableNames = $variableNames.Count
    GameCommands = $gameCommandNames.Count
    HighRisk = $highRiskRows.Count
    AliasOnly = $aliasRows.Count
    DataModelRequired = $dataModelRows.Count
}
