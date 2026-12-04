param()

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$gobloonIndexPath = Join-Path $repoRoot 'src/DeviceInspector/Assets/DeviceCatalog/index.gob'
$sdlDatabasePath = Join-Path $repoRoot 'src/DeviceInspector/Assets/ReferenceData/gamecontrollerdb.txt'
$outputPath = Join-Path $repoRoot 'docs/SupportedDevices.md'

function Get-QuotedValue([string]$text, [string]$key) {
    $pattern = '(?m)^' + [regex]::Escape($key) + '\s*=\s*"([^"]*)"'
    $match = [regex]::Match($text, $pattern)
    if ($match.Success) { return $match.Groups[1].Value }
    return ''
}

function Format-DeviceId([string]$value) {
    if ([string]::IsNullOrWhiteSpace($value)) { return '' }
    $number = 0
    if ($value -match '^0x([0-9a-fA-F]+)$') {
        $number = [Convert]::ToInt32($Matches[1], 16)
    } elseif (-not [int]::TryParse($value, [ref]$number)) {
        return $value
    }
    return '0x{0:X4}' -f $number
}

function ConvertTo-TableCell([string]$value) {
    return ($value -replace '\|', '\|' -replace '\r?\n', ' ').Trim()
}

$indexText = [System.IO.File]::ReadAllText($gobloonIndexPath)
$deviceBlocks = [regex]::Matches($indexText, '(?ms)^\[\[device\]\]\s*(.*?)(?=^\[\[device\]\]|\z)')
$layoutRows = [System.Collections.Generic.List[string]]::new()
$activeProfileCount = 0
foreach ($record in $deviceBlocks) {
    $block = $record.Groups[1].Value
    $name = Get-QuotedValue $block 'name'
    $brand = Get-QuotedValue $block 'brand'
    $profilePath = Get-QuotedValue $block 'path'
    if (-not $name) { continue }

    $deviceFilePath = Join-Path (Join-Path $repoRoot 'src/DeviceInspector/Assets/DeviceCatalog') "$profilePath/device.gob"
    $controlCount = if (Test-Path $deviceFilePath) {
        [regex]::Matches([System.IO.File]::ReadAllText($deviceFilePath), '(?m)^\[\[control\]\]\s*$').Count
    } else { 0 }
    if ($controlCount -gt 0) {
        $profileStatus = "Built-in profile ($controlCount callouts)"
        $activeProfileCount++
    } else {
        $profileStatus = 'Reference only; live inventory fallback'
    }

    $matchBlocks = [regex]::Matches($block, '(?ms)^\[\[device\.match\]\]\s*(.*?)(?=^\[\[device\.(?:match|file)\]\]|\z)')
    $matchDescriptions = foreach ($deviceMatch in $matchBlocks) {
        $matchText = $deviceMatch.Groups[1].Value
        $vid = Format-DeviceId ([regex]::Match($matchText, '(?m)^vid\s*=\s*([^\s#]+)').Groups[1].Value)
        $productId = Format-DeviceId ([regex]::Match($matchText, '(?m)^pid\s*=\s*([^\s#]+)').Groups[1].Value)
        $matchName = Get-QuotedValue $matchText 'name'
        $ids = if ($productId) { "VID $vid / PID $productId" } elseif ($vid) { "VID $vid" } else { '' }
        $parts = @($ids, $matchName) | Where-Object { $_ }
        $parts -join '; '
    }
    $layoutRows.Add("| $(ConvertTo-TableCell $brand) | $(ConvertTo-TableCell $name) | $(ConvertTo-TableCell ($matchDescriptions -join '<br>')) | $profileStatus |")
}

$sdlRows = [System.Collections.Generic.List[object]]::new()
foreach ($rawLine in [System.IO.File]::ReadLines($sdlDatabasePath)) {
    $line = $rawLine.Trim()
    if (-not $line -or $line.StartsWith('#')) { continue }
    $parts = $line.Split(',')
    if ($parts.Length -lt 3 -or $parts[0].Length -ne 32) { continue }

    $vendorPart = [Convert]::ToUInt16($parts[0].Substring(8, 4), 16)
    $productPart = [Convert]::ToUInt16($parts[0].Substring(12, 4), 16)
    $vendor = (($vendorPart -shr 8) -bor (($vendorPart -band 0xff) -shl 8)).ToString('X4')
    $product = (($productPart -shr 8) -bor (($productPart -band 0xff) -shl 8)).ToString('X4')
    $platforms = @($parts | Where-Object { $_ -like 'platform:*' } | ForEach-Object { $_.Substring(9) })
    $sdlRows.Add([pscustomobject]@{
        Name = $parts[1]
        Id = "VID 0x$vendor / PID 0x$product"
        Platforms = if ($platforms.Count) { $platforms -join ', ' } else { 'Unspecified' }
    })
}

$sdlGroups = $sdlRows | Group-Object Name | Sort-Object Name
$sdlTableRows = foreach ($group in $sdlGroups) {
    $entries = @($group.Group | Sort-Object Id, Platforms -Unique)
    $ids = @($entries | ForEach-Object { $_.Id } | Sort-Object -Unique) -join '<br>'
    $platforms = @($entries | ForEach-Object { $_.Platforms -split ', ' } | Sort-Object -Unique) -join ', '
    "| $(ConvertTo-TableCell $group.Name) | $ids | $platforms | $($group.Count) |"
}

$snapshotMetadata = [System.IO.File]::ReadAllText((Join-Path $repoRoot 'src/DeviceInspector/Assets/ReferenceData/README.md'))
$metadataSections = $snapshotMetadata -split '(?m)^## SDL_GameControllerDB\s*$', 2
$gobloonCommit = [regex]::Match($metadataSections[0], '(?m)^- Source commit: `([^`]+)`').Groups[1].Value
$sdlCommit = if ($metadataSections.Count -gt 1) { [regex]::Match($metadataSections[1], '(?m)^- Source commit: `([^`]+)`').Groups[1].Value } else { '' }
$snapshotDate = [regex]::Match($snapshotMetadata, '(?m)^- Snapshot date: `?([^`\r\n]+)`?').Groups[1].Value

$contentLines = [System.Collections.Generic.List[string]]::new()
@(
    '# Bundled device references',
    '',
    "Generated from the offline snapshots bundled with Input Device Inspector. Snapshot date: **$snapshotDate**. Refresh this file after updating the data by running ``pwsh -NoProfile -File scripts/Update-SupportedDevices.ps1`` from the repository root. Do not edit the generated tables by hand.",
    '',
    'These lists describe database records, not a guarantee that every hardware revision or firmware configuration will match. The app uses device IDs and reported names when choosing a physical reference.',
    '',
    '## Joystick Gobloon catalog records',
    '',
    "**$($layoutRows.Count) catalog records; $activeProfileCount currently load as built-in control profiles.** Other records are reference-only and the app falls back to live inventory because they have no control callouts. A matching built-in profile may require a reported name as well as the vendor ID; a product ID is included only where the source catalog provides one.",
    '',
    "Source snapshot commit: ``$gobloonCommit``.",
    '',
    '| Brand | Model | Match hints from catalog | Inspector status |',
    '| --- | --- | --- | --- |'
) | ForEach-Object { $contentLines.Add($_) }
$contentLines.AddRange($layoutRows)
@(
    '',
    '## SDL_GameControllerDB gamepad mappings',
    '',
    "**$($sdlRows.Count) device-ID mapping rows across $($sdlGroups.Count) distinct product names.** Two generic XInput template rows have no vendor/product IDs, so they are not listed here or used to identify a device. These SDL entries are standard gamepad label and input-mapping references only; they do not provide physical-layout images or prove a joystick profile is recognized. IDs and platforms show the database variants associated with each product name.",
    '',
    "Source snapshot commit: ``$sdlCommit``.",
    '',
    '| Product name | Vendor/product IDs | Platforms | Mapping rows |',
    '| --- | --- | --- | ---: |'
) | ForEach-Object { $contentLines.Add($_) }
$contentLines.AddRange([string[]]$sdlTableRows)
$contentLines.Add('')
$content = $contentLines -join "`n"

[System.IO.File]::WriteAllText($outputPath, $content, [System.Text.UTF8Encoding]::new($false))
Write-Output "Wrote $outputPath ($activeProfileCount active profiles from $($layoutRows.Count) catalog records; $($sdlRows.Count) SDL mappings across $($sdlGroups.Count) names)."
