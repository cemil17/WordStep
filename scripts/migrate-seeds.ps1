param(
    [Parameter(Mandatory = $true)][string]$TargetLang,
    [Parameter(Mandatory = $true)][string]$LegacyNativeLang,
    [Parameter(Mandatory = $true)][string]$InputPath,
    [string]$BridgeLang = "en",
    [string]$OutRoot = "C:\Projects\WordStep\src\WordStep.Infrastructure\Data"
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$t = $TargetLang.ToLowerInvariant()
$n = $LegacyNativeLang.ToLowerInvariant()
$b = $BridgeLang.ToLowerInvariant()

$seedDir = Join-Path $OutRoot "Seeds"
$overlayDir = Join-Path $OutRoot "Overlays"
$reportDir = "C:\Projects\WordStep\artifacts\seed-migration"
New-Item -ItemType Directory -Force -Path $seedDir, $overlayDir, $reportDir | Out-Null

$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
$rawText = [System.IO.File]::ReadAllText($InputPath, [System.Text.Encoding]::UTF8)
$items = $rawText | ConvertFrom-Json

$seenIds = @{}
$seenGrid = @{}
$seeds = New-Object System.Collections.Generic.List[object]
$overlays = New-Object System.Collections.Generic.List[object]
$invalid = New-Object System.Collections.Generic.List[object]

function New-Slug([string]$s) {
    $norm = $s.Normalize([System.Text.NormalizationForm]::FormD)
    $sb = New-Object System.Text.StringBuilder
    foreach ($ch in $norm.ToCharArray()) {
        $cat = [System.Globalization.CharUnicodeInfo]::GetUnicodeCategory($ch)
        if ($cat -ne [System.Globalization.UnicodeCategory]::NonSpacingMark) {
            [void]$sb.Append($ch)
        }
    }
    $clean = ($sb.ToString().ToLowerInvariant() -replace '[^a-z0-9]+', '-').Trim('-')
    if ([string]::IsNullOrWhiteSpace($clean)) { return "item" }
    return $clean
}

$idx = 0
foreach ($item in $items) {
    $idx++
    $reasons = New-Object System.Collections.Generic.List[string]

    $text = if ($item.PSObject.Properties['text']) { ([string]$item.text).Normalize([System.Text.NormalizationForm]::FormC).Trim() } else { "" }
    $grid = if ($item.PSObject.Properties['normalizedGridText']) { ([string]$item.normalizedGridText).Trim().ToUpperInvariant() } else { "" }
    $level = if ($item.PSObject.Properties['level']) { ([string]$item.level).Trim().ToUpperInvariant() } else { "" }
    $category = if ($item.PSObject.Properties['category']) { ([string]$item.category).Trim() } else { "" }
    $phonetic = if ($item.PSObject.Properties['phonetic']) { ([string]$item.phonetic).Trim() } else { "" }
    $example = if ($item.PSObject.Properties['exampleSentence']) { ([string]$item.exampleSentence).Trim() } else { "" }
    $targetClue = if ($item.PSObject.Properties['targetClue']) { ([string]$item.targetClue).Trim() } else { "" }
    $bridgeClue = if ($item.PSObject.Properties['bridgeClue']) { ([string]$item.bridgeClue).Trim() } else { "" }
    $meaning = if ($item.PSObject.Properties['meaning']) { ([string]$item.meaning).Trim() } else { "" }

    if ([string]::IsNullOrWhiteSpace($text)) { $reasons.Add("missing_text") }
    if ($grid -notmatch '^[A-Z]{3,10}$') { $reasons.Add("invalid_grid:$grid") }
    if ($level -notin @("A1","A2","B1","B2","C1","C2")) { $reasons.Add("invalid_level:$level") }
    if ([string]::IsNullOrWhiteSpace($targetClue)) { $reasons.Add("missing_target_clue") }
    if ($example -notmatch '_____') { $reasons.Add("missing_blank_in_example") }

    $slug = New-Slug $text
    $id = "$t-$($level.ToLowerInvariant())-$slug"

    if ($seenIds.ContainsKey($id)) { $reasons.Add("duplicate_id:$id") }
    $gridKey = "$level|$grid"
    if (-not [string]::IsNullOrWhiteSpace($grid) -and $seenGrid.ContainsKey($gridKey)) {
        $reasons.Add("duplicate_grid:$gridKey")
    }

    if ($reasons.Count -gt 0) {
        $invalid.Add([pscustomobject]@{
            index = $idx
            id = $id
            text = $text
            grid = $grid
            reasons = $reasons
        })
        continue
    }

    $seenIds[$id] = $true
    $seenGrid[$gridKey] = $true

    $effectiveBridge = if ($t -eq $b -or [string]::Equals($bridgeClue, $targetClue, [System.StringComparison]::OrdinalIgnoreCase)) {
        $null
    } else {
        $bridgeClue
    }

    $seeds.Add([pscustomobject]@{
        id = $id
        text = $text
        normalizedGridText = $grid
        level = $level
        category = $category
        phonetic = $phonetic
        exampleSentence = $example
        clues = [pscustomobject]@{
            target = $targetClue
            bridge = $effectiveBridge
        }
    })

    $overlays.Add([pscustomobject]@{
        id = $id
        meaning = $meaning
        nativeClue = $null
    })
}

$seedOut = Join-Path $seedDir "seed_$t.json"
$overlayOut = Join-Path $overlayDir "overlay_${t}_${n}.json"
$invalidOut = Join-Path $reportDir "invalid_${t}.json"

[System.IO.File]::WriteAllText($seedOut, ($seeds | ConvertTo-Json -Depth 6), $utf8NoBom)
[System.IO.File]::WriteAllText($overlayOut, ($overlays | ConvertTo-Json -Depth 6), $utf8NoBom)
[System.IO.File]::WriteAllText($invalidOut, ($invalid | ConvertTo-Json -Depth 6), $utf8NoBom)

Write-Host "Done [$t]: valid=$($seeds.Count), invalid=$($invalid.Count)"