param(
    [string]$RootPath = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
)

$ErrorActionPreference = 'Stop'
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)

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

    if ($cells.Count -gt 0 -and $cells[0] -eq '') {
        $cells.RemoveAt(0)
    }
    if ($cells.Count -gt 0 -and $cells[$cells.Count - 1] -eq '') {
        $cells.RemoveAt($cells.Count - 1)
    }

    return ,$cells.ToArray()
}

function Remove-MarkdownCode {
    param([string]$Value)

    if ($null -eq $Value) {
        return ''
    }

    $text = $Value.Trim()
    if ($text.StartsWith('`') -and $text.EndsWith('`') -and $text.Length -ge 2) {
        return $text.Substring(1, $text.Length - 2)
    }

    return $text
}

function Normalize-CommandName {
    param([string]$CommandName)

    return (Remove-MarkdownCode $CommandName).Trim().ToUpperInvariant()
}

function Get-EffectiveCommandName {
    param([string]$CommandName)

    $name = (Remove-MarkdownCode $CommandName).Trim()
    $lastDot = $name.LastIndexOf('.')
    if ($lastDot -gt 0 -and $lastDot -lt $name.Length - 1) {
        return $name.Substring($lastDot + 1)
    }

    return $name
}

function Get-Prefix {
    param([string]$CommandName)

    $name = (Remove-MarkdownCode $CommandName).Trim()
    $lastDot = $name.LastIndexOf('.')
    if ($lastDot -gt 0) {
        return $name.Substring(0, $lastDot)
    }

    return ''
}

function Infer-Context {
    param([string]$Text)

    $hits = New-Object System.Collections.Generic.List[string]
    if ($Text -match 'Hero|H\.') { $hits.Add('Hero') }
    if ($Text -match 'Slave|Pet|GamePet') { $hits.Add('Pet') }
    if ($Text -match 'Mon|Mob|Monster|M\.') { $hits.Add('Monster') }
    if ($Text -match 'Map') { $hits.Add('Map') }
    if ($Text -match 'Item|UseItem|Equip') { $hits.Add('ItemOrEquip') }
    if ($Text -match 'Guild') { $hits.Add('Guild') }
    if ($Text -match 'Castle') { $hits.Add('CastleWar') }
    if ($Text -match 'Client|Login') { $hits.Add('ClientOrLogin') }
    if ($Text -match 'GM') { $hits.Add('GM') }
    if ($hits.Count -eq 0) { return 'Unreviewed' }

    return ($hits | Select-Object -Unique) -join ','
}

function Infer-SideEffects {
    param([string]$Text)

    $hits = New-Object System.Collections.Generic.List[string]
    if ($Text -match 'GameGold|GamePoint|Money|Gold') { $hits.Add('Economy') }
    if ($Text -match 'Item|Give|Take|UseItem|Equip') { $hits.Add('Item') }
    if ($Text -match 'Map|Move|Goto') { $hits.Add('MapOrTeleport') }
    if ($Text -match 'Mob|Mon|Monster') { $hits.Add('Monster') }
    if ($Text -match 'Envir|Ini|Txt|\\') { $hits.Add('File') }
    if ($Text -match 'SQL|DB') { $hits.Add('Database') }
    if ($Text -match 'SendMsg|Msg|Notice') { $hits.Add('Message') }
    if ($hits.Count -eq 0) { return 'Unreviewed' }

    return ($hits | Select-Object -Unique) -join ','
}

function Get-DiscoveryFlags {
    param(
        [string]$CommandName,
        [string]$Basis,
        [string]$Syntax,
        [string]$TopicPath
    )

    $text = @($CommandName, $Basis, $Syntax, $TopicPath) -join ' '
    $flags = New-Object System.Collections.Generic.List[string]

    if ((Get-Prefix $CommandName) -ne '') { $flags.Add('PrefixedCommand') }
    if ($text -match '(^|[\s(])NOT([\s)]|$)|!') { $flags.Add('NegationSyntax') }
    if ($text -match '\[[0-9,\-\s]+\]') { $flags.Add('BatchOrRangeSyntax') }
    if ($text -match '[\u4e00-\u9fff]+') { $flags.Add('ChineseTextOrParameter') }
    if ($text -match '[A-Za-z]:\\|\\Envir\\|/|\.txt|\.ini') { $flags.Add('PathParameter') }
    if ($text -match '\bX\b|\bY\b') { $flags.Add('CoordinateParameter') }
    if ($text -match 'Color|RGB|255') { $flags.Add('ColorParameter') }
    if ($text -match 'Equip|UseItem|Dress|Weapon|Ring|ArmRing|Belt|Boots') { $flags.Add('EquipSlotParameter') }

    if ($Basis -match '\u811A\u672C\u793A\u4F8B') {
        $flags.Add('ExampleOnlyCandidate')
    }

    return ,(($flags | Select-Object -Unique) -as [string[]])
}

function Escape-MdCell {
    param([object]$Value)

    if ($null -eq $Value) {
        return ''
    }

    $text = [string]$Value
    return $text.Replace('|', '\|').Replace("`r", ' ').Replace("`n", ' ')
}

function Get-CompatibilitySourceDirectory {
    param([string]$ProjectRoot)

    $groups = Get-ChildItem -LiteralPath $ProjectRoot -Recurse -Filter '*.CHM' -File |
        Group-Object DirectoryName |
        Sort-Object Count -Descending

    foreach ($group in $groups) {
        if ($group.Count -ge 4) {
            return $group.Name
        }
    }

    throw 'Cannot locate CHM source directory.'
}

function Get-SourceTables {
    param([string]$SourceDirectory)

    $chms = Get-ChildItem -LiteralPath $SourceDirectory -Filter '*.CHM' -File
    $markdownFiles = Get-ChildItem -LiteralPath $SourceDirectory -Filter '*.md' -File
    $tables = New-Object System.Collections.Generic.List[object]

    foreach ($file in $markdownFiles) {
        $firstLine = [System.IO.File]::ReadLines($file.FullName, $utf8NoBom) | Select-Object -First 1
        if ($firstLine -notmatch 'TXT') {
            continue
        }

        if ($file.Name -match 'ApexM2') {
            $engine = 'ApexM2'
            $sourceChm = ($chms | Where-Object { $_.Name -match 'ApexM2' } | Select-Object -First 1).Name
        }
        elseif ($file.Name -match 'GeeM2') {
            $engine = 'GeeM2'
            $sourceChm = ($chms | Where-Object { $_.Name -match 'GeeM2' } | Select-Object -First 1).Name
        }
        elseif ($file.Name -match 'HAOM2') {
            $engine = 'LingFengHaom2'
            $sourceChm = ($chms | Where-Object { $_.Name -match 'HAOM2' } | Select-Object -First 1).Name
        }
        else {
            $engine = 'LingFeng'
            $sourceChm = ($chms | Where-Object { $_.Name -notmatch 'ApexM2|GeeM2|HAOM2' } | Select-Object -First 1).Name
        }

        $relativeTable = $file.FullName.Substring($RootPath.Length + 1)
        $tables.Add([PSCustomObject]@{
            Engine = $engine
            SourceFile = $sourceChm
            TablePath = $file.FullName
            RelativeTable = $relativeTable
        })
    }

    return ,($tables | Sort-Object Engine)
}

$sourceDirectory = Get-CompatibilitySourceDirectory -ProjectRoot $RootPath
$sourceTables = Get-SourceTables -SourceDirectory $sourceDirectory

$entries = New-Object System.Collections.Generic.List[object]

foreach ($table in $sourceTables) {
    $lines = [System.IO.File]::ReadAllLines($table.TablePath, $utf8NoBom)
    $rowIndex = 0

    for ($lineIndex = 0; $lineIndex -lt $lines.Length; $lineIndex++) {
        $line = $lines[$lineIndex]
        if ($line -notmatch '^\|\s*\d+\s*\|') {
            continue
        }

        $cells = Split-MarkdownTableRow $line
        if ($cells.Count -lt 8) {
            continue
        }

        $rowIndex++
        $originalCommand = Remove-MarkdownCode $cells[2]
        $effectiveCommand = Get-EffectiveCommandName $originalCommand
        $prefix = Get-Prefix $originalCommand
        $combinedText = @($originalCommand, $cells[1], $cells[3], $cells[4], $cells[5], $cells[6]) -join ' '
        $flags = Get-DiscoveryFlags -CommandName $originalCommand -Basis $cells[3] -Syntax $cells[5] -TopicPath $cells[6]

        $entry = [ordered]@{
            InventoryId = ('{0}-{1:000000}' -f $table.Engine, $rowIndex)
            Engine = $table.Engine
            SourceFile = $table.SourceFile
            SourceCompleteTable = $table.RelativeTable
            SourceRowNumber = $lineIndex + 1
            TopicPath = $cells[6]
            PageFile = Remove-MarkdownCode $cells[7]
            Title = $cells[4]
            CommandName = $originalCommand
            NormalizedCommandName = Normalize-CommandName $originalCommand
            EffectiveCommandName = $effectiveCommand
            EffectiveNormalizedCommandName = Normalize-CommandName $effectiveCommand
            Prefix = $prefix
            Aliases = @()
            CommandFamily = 'Txt'
            TxtKind = $cells[1]
            ExtractBasis = $cells[3]
            Syntax = $cells[5]
            Parameters = @([ordered]@{ Raw = ''; Status = 'PendingStructure' })
            Context = Infer-Context $combinedText
            SideEffects = Infer-SideEffects $combinedText
            ReturnValue = 'Unreviewed'
            Examples = if ($flags -contains 'ExampleOnlyCandidate') { @($cells[5]) } else { @() }
            DiscoveryFlags = $flags
            ImplementationStatus = 'Unreviewed'
            GameSvrEntry = ''
            TestFixture = ''
        }

        $entries.Add([PSCustomObject]$entry)
    }
}

$groupedEntries = $entries | Group-Object -Property EffectiveNormalizedCommandName, TxtKind, Context
foreach ($group in $groupedEntries) {
    $coveredEngines = @($group.Group.Engine | Select-Object -Unique)
    foreach ($entry in $group.Group) {
        $entry | Add-Member -NotePropertyName CanonicalKey -NotePropertyValue ($group.Name -replace ', ', '|') -Force
        $entry | Add-Member -NotePropertyName CoveredEngines -NotePropertyValue $coveredEngines -Force
        $entry | Add-Member -NotePropertyName VariantKey -NotePropertyValue ('{0}|{1}|{2}|{3}|{4}' -f $entry.EffectiveNormalizedCommandName, $entry.TxtKind, $entry.Context, $entry.Title, $entry.Syntax) -Force
    }
}

$outDir = Join-Path $RootPath 'src\GameSvr\Scripting\TxtCompatibilityReports'
$jsonPath = Join-Path $outDir 'EngineCommandInventory.json'
$mdPath = Join-Path $outDir 'EngineCommandInventory.md'

$json = $entries | ConvertTo-Json -Depth 10
[System.IO.File]::WriteAllText($jsonPath, $json, $utf8NoBom)

$builder = New-Object System.Text.StringBuilder
[void]$builder.AppendLine('# Four-engine TXT command inventory')
[void]$builder.AppendLine()
[void]$builder.AppendLine('Generated: 2026-07-03')
[void]$builder.AppendLine()
[void]$builder.AppendLine('Source: `*TXT*.md` complete tables under the CHM source directory. This inventory standardizes fields and migration flags; implementation status is updated by later gap-analysis phases.')
[void]$builder.AppendLine()
[void]$builder.AppendLine('## Summary')
[void]$builder.AppendLine()
[void]$builder.AppendLine('| Item | Count |')
[void]$builder.AppendLine('|---|---:|')
[void]$builder.AppendLine(('| Records | {0} |' -f $entries.Count))
[void]$builder.AppendLine(('| Canonical keys | {0} |' -f (($entries | Select-Object -ExpandProperty CanonicalKey -Unique).Count)))
[void]$builder.AppendLine(('| Example-only candidates | {0} |' -f (($entries | Where-Object { $_.DiscoveryFlags -contains 'ExampleOnlyCandidate' }).Count)))
[void]$builder.AppendLine(('| Prefixed command candidates | {0} |' -f (($entries | Where-Object { $_.DiscoveryFlags -contains 'PrefixedCommand' }).Count)))
[void]$builder.AppendLine()
[void]$builder.AppendLine('## Engine Statistics')
[void]$builder.AppendLine()
[void]$builder.AppendLine('| Engine | Records | Canonical keys |')
[void]$builder.AppendLine('|---|---:|---:|')
foreach ($engineGroup in ($entries | Group-Object Engine | Sort-Object Name)) {
    $canonicalCount = ($engineGroup.Group | Select-Object -ExpandProperty CanonicalKey -Unique).Count
    [void]$builder.AppendLine(('| {0} | {1} | {2} |' -f (Escape-MdCell $engineGroup.Name), $engineGroup.Count, $canonicalCount))
}

[void]$builder.AppendLine()
[void]$builder.AppendLine('## Kind Statistics')
[void]$builder.AppendLine()
[void]$builder.AppendLine('| Engine | TXT kind | Records |')
[void]$builder.AppendLine('|---|---|---:|')
foreach ($kindGroup in ($entries | Group-Object Engine, TxtKind | Sort-Object Name)) {
    $parts = $kindGroup.Name -split ', ', 2
    [void]$builder.AppendLine(('| {0} | {1} | {2} |' -f (Escape-MdCell $parts[0]), (Escape-MdCell $parts[1]), $kindGroup.Count))
}

[void]$builder.AppendLine()
[void]$builder.AppendLine('## Details')
[void]$builder.AppendLine()
[void]$builder.AppendLine('| # | Engine | TXT kind | Name | Effective name | Status | Flags | Source title | Page |')
[void]$builder.AppendLine('|---:|---|---|---|---|---|---|---|---|')
$index = 0
foreach ($entry in $entries) {
    $index++
    [void]$builder.AppendLine(('| {0} | {1} | {2} | `{3}` | `{4}` | {5} | {6} | {7} | `{8}` |' -f $index, (Escape-MdCell $entry.Engine), (Escape-MdCell $entry.TxtKind), (Escape-MdCell $entry.CommandName), (Escape-MdCell $entry.EffectiveCommandName), (Escape-MdCell $entry.ImplementationStatus), (Escape-MdCell (($entry.DiscoveryFlags -join ', '))), (Escape-MdCell $entry.Title), (Escape-MdCell $entry.PageFile)))
}

[System.IO.File]::WriteAllText($mdPath, $builder.ToString(), $utf8NoBom)

[PSCustomObject]@{
    JsonPath = $jsonPath
    MarkdownPath = $mdPath
    Records = $entries.Count
    CanonicalKeys = ($entries | Select-Object -ExpandProperty CanonicalKey -Unique).Count
}
