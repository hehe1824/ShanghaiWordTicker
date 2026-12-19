$ErrorActionPreference = 'Stop'
$dataDir = Join-Path $PSScriptRoot 'Data'
New-Item -ItemType Directory -Force -Path $dataDir | Out-Null
$shPath = Join-Path $dataDir 'sh_gk.source.json'
$ecPath = Join-Path $dataDir 'ecdict.source.csv'
$outputPath = Join-Path $dataDir 'words.json'
$licensePath = Join-Path $dataDir 'ECDICT-LICENSE.txt'
Invoke-WebRequest -Uri 'https://raw.githubusercontent.com/Supercell023/wordbook/main/data/sh_gk.json' -OutFile $shPath
$source = Get-Content -Raw -Encoding UTF8 $shPath | ConvertFrom-Json
$items = [System.Collections.Generic.List[object]]::new()
$headwords = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
foreach ($entry in $source.words) {
    if ([int]$entry[7] -ne 0) { continue }
    $word = ([string]$entry[1]).Trim()
    $zh = ([string]$entry[2]).Trim()
    if ([string]::IsNullOrWhiteSpace($word) -or [string]::IsNullOrWhiteSpace($zh)) { continue }
    $m = [regex]::Match($zh, '^((?:n|v|vt|vi|adj|adv|pron|prep|conj|num|int|art|aux|det|phr)\.)\s*(.*)$', 'IgnoreCase')
    if ($m.Success -and $m.Groups[2].Value.Trim()) {
        $items.Add([pscustomobject]@{Word=$word;PartOfSpeech=$m.Groups[1].Value.ToLowerInvariant();Meaning=$m.Groups[2].Value.Trim()})
    } else {
        $items.Add([pscustomobject]@{Word=$word;PartOfSpeech='';Meaning=$zh})
    }
    [void]$headwords.Add($word)
}
if ($items.Count -lt 6000 -or $headwords.Count -lt 6000) { throw "Shanghai core vocabulary invalid: $($items.Count) rows / $($headwords.Count) words." }
Write-Host 'Downloading ECDICT to supplement missing parts of speech...'
Invoke-WebRequest -Uri 'https://raw.githubusercontent.com/skywind3000/ECDICT/master/ecdict.csv' -OutFile $ecPath
$added = 0
foreach ($row in (Import-Csv -Path $ecPath -Encoding UTF8)) {
    $word = ([string]$row.word).Trim()
    if (-not $headwords.Contains($word)) { continue }
    $translation = ([string]$row.translation).Replace('\n', [Environment]::NewLine).Replace('\r', '')
    foreach ($line in ($translation -split '\r?\n')) {
        $line = $line.Trim()
        $m = [regex]::Match($line, '^(n|v|vt|vi|adj|a|adv|ad|pron|prep|conj|num|int|art|aux|det|phr)\.\s*(.+)$', 'IgnoreCase')
        if (-not $m.Success) { continue }
        $pos = $m.Groups[1].Value.ToLowerInvariant()
        if ($pos -eq 'a') { $pos = 'adj' }
        if ($pos -eq 'ad') { $pos = 'adv' }
        $meaning = $m.Groups[2].Value.Trim()
        if ($meaning) { $items.Add([pscustomobject]@{Word=$word;PartOfSpeech=($pos + '.');Meaning=$meaning}); $added++ }
    }
}
$items = @($items | Sort-Object @{Expression={$_.Word.ToLowerInvariant()}},PartOfSpeech,Meaning -Unique)
$multiPos = @($items | Group-Object { $_.Word.ToLowerInvariant() } | Where-Object { (@($_.Group | ForEach-Object PartOfSpeech | Where-Object { $_ } | Sort-Object -Unique)).Count -ge 2 }).Count
if ($multiPos -lt 100) { throw "Multi-POS validation failed: only $multiPos headwords have multiple POS." }
$items | ConvertTo-Json -Depth 4 | Set-Content -Encoding UTF8 $outputPath
Invoke-WebRequest -Uri 'https://raw.githubusercontent.com/skywind3000/ECDICT/master/LICENSE' -OutFile $licensePath
$readmePath = Join-Path $PSScriptRoot 'README.md'
Add-Content -Path $readmePath -Value (([Environment]::NewLine * 2) + '## ECDICT license notice' + [Environment]::NewLine * 2 + (Get-Content -Raw -Encoding UTF8 $licensePath)) -Encoding UTF8
Remove-Item $shPath,$ecPath -Force
Write-Host ("Generated {0} definition rows; {1} core headwords; {2} multi-POS headwords; {3} ECDICT additions." -f $items.Count,$headwords.Count,$multiPos,$added)
