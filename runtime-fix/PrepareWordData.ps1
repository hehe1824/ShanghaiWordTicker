$ErrorActionPreference = 'Stop'
$dataDir = Join-Path $PSScriptRoot 'Data'
New-Item -ItemType Directory -Force -Path $dataDir | Out-Null
$shPath = Join-Path $dataDir 'sh_gk.source.json'
$ecPath = Join-Path $dataDir 'ecdict.source.csv'
$outputPath = Join-Path $dataDir 'words.json'
$licensePath = Join-Path $dataDir 'ECDICT-LICENSE.txt'

function Normalize-Pos([string]$pos) {
    $p = $pos.Trim().ToLowerInvariant().TrimEnd('.')
    switch ($p) {
        { $_ -in @('a','adj') } { return 'adj.' }
        { $_ -in @('ad','adv') } { return 'adv.' }
        { $_ -in @('vt','vi','v') } { return 'v.' }
        default { if ($p) { return ($p + '.') } else { return '' } }
    }
}
function Normalize-Meaning([string]$meaning) {
    return ([regex]::Replace($meaning.Trim(), '\s+', ' '))
}
function Get-MeaningParts([string]$meaning) {
    $parts = [regex]::Split($meaning, '[；;]')
    $seen = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    foreach ($part in $parts) {
        $clean = Normalize-Meaning $part
        $key = [regex]::Replace($clean, '[，,。.!！？?\s]', '')
        if ($clean -and $seen.Add($key)) { $clean }
    }
}

Invoke-WebRequest -Uri 'https://raw.githubusercontent.com/Supercell023/wordbook/main/data/sh_gk.json' -OutFile $shPath
$source = Get-Content -Raw -Encoding UTF8 $shPath | ConvertFrom-Json
$headwords = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
$rows = [System.Collections.Generic.List[object]]::new()

foreach ($entry in $source.words) {
    if ([int]$entry[7] -ne 0) { continue }
    $word = ([string]$entry[1]).Trim()
    $zh = ([string]$entry[2]).Trim()
    if (-not $word -or -not $zh) { continue }
    [void]$headwords.Add($word)
    $m = [regex]::Match($zh, '^((?:n|v|vt|vi|adj|a|adv|ad|pron|prep|conj|num|int|art|aux|det|phr)\.)\s*(.*)$', 'IgnoreCase')
    if ($m.Success -and $m.Groups[2].Value.Trim()) {
        $pos = Normalize-Pos $m.Groups[1].Value
        $meaning = $m.Groups[2].Value.Trim()
    } else {
        $pos = ''
        $meaning = $zh
    }
    $rows.Add([pscustomobject]@{Word=$word;PartOfSpeech=$pos;Meaning=$meaning;Source='Shanghai'})
}
if ($headwords.Count -lt 6000) { throw "Shanghai core vocabulary invalid: $($headwords.Count) words." }

Write-Host 'Downloading ECDICT to enrich meanings and filter basic words...'
Invoke-WebRequest -Uri 'https://raw.githubusercontent.com/skywind3000/ECDICT/master/ecdict.csv' -OutFile $ecPath
$ecRows = Import-Csv -Path $ecPath -Encoding UTF8
$basicWords = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
foreach ($row in $ecRows) {
    $word = ([string]$row.word).Trim()
    if (-not $headwords.Contains($word)) { continue }
    $tags = ([string]$row.tag).ToLowerInvariant() -split '\s+'
    $hasHigherExamTag = @($tags | Where-Object { $_ -in @('cet4','cet6','toefl','ielts','gre','ky') }).Count -gt 0
    $isOxfordCore = ([string]$row.oxford).Trim() -in @('1','true')
    $frq = 0
    [void][int]::TryParse(([string]$row.frq), [ref]$frq)
    if ($isOxfordCore -and $frq -gt 0 -and $frq -le 500 -and -not $hasHigherExamTag) {
        [void]$basicWords.Add($word)
    }
}
foreach ($word in $basicWords) { [void]$headwords.Remove($word) }
$filteredRows = @($rows | Where-Object { $headwords.Contains($_.Word) })
$rows = [System.Collections.Generic.List[object]]::new()
foreach ($filteredRow in $filteredRows) { $rows.Add($filteredRow) }
$added = 0
foreach ($row in $ecRows) {
    $word = ([string]$row.word).Trim()
    if (-not $headwords.Contains($word)) { continue }
    $translation = ([string]$row.translation).Replace('\n', [Environment]::NewLine).Replace('\r', '')
    foreach ($line in ($translation -split '\r?\n')) {
        $line = $line.Trim()
        $m = [regex]::Match($line, '^(n|v|vt|vi|adj|a|adv|ad|pron|prep|conj|num|int|art|aux|det|phr)\.\s*(.+)$', 'IgnoreCase')
        if (-not $m.Success) { continue }
        $pos = Normalize-Pos $m.Groups[1].Value
        $meaning = $m.Groups[2].Value.Trim()
        if ($meaning) {
            $rows.Add([pscustomobject]@{Word=$word;PartOfSpeech=$pos;Meaning=$meaning;Source='ECDICT'})
            $added++
        }
    }
}

# Merge Shanghai and ECDICT meanings for each word/POS; Shanghai definitions are listed first.
$final = [System.Collections.Generic.List[object]]::new()
foreach ($group in ($rows | Group-Object { $_.Word.ToLowerInvariant() + '|' + $_.PartOfSpeech })) {
    $sourceRows = @($group.Group | Sort-Object @{Expression={ if ($_.Source -eq 'Shanghai') { 0 } else { 1 } }})
    $seen = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    $meanings = [System.Collections.Generic.List[string]]::new()
    foreach ($r in $sourceRows) {
        foreach ($part in (Get-MeaningParts ([string]$r.Meaning))) {
            $key = [regex]::Replace($part, '[，,。.!！？?\s]', '')
            if ($seen.Add($key)) { $meanings.Add($part) }
        }
    }
    if ($meanings.Count -gt 0) {
        $final.Add([pscustomobject]@{
            Word = $sourceRows[0].Word
            PartOfSpeech = $sourceRows[0].PartOfSpeech
            Meaning = ($meanings -join '；')
        })
    }
}
$final = @($final | Sort-Object @{Expression={$_.Word.ToLowerInvariant()}},PartOfSpeech -Unique)
$multiPos = @($final | Group-Object { $_.Word.ToLowerInvariant() } | Where-Object { (@($_.Group | ForEach-Object PartOfSpeech | Where-Object { $_ } | Sort-Object -Unique)).Count -ge 2 }).Count
if ($final.Count -lt 5000 -or $multiPos -lt 100) { throw "Vocabulary validation failed: $($final.Count) rows / $multiPos multi-POS headwords." }
$final | ConvertTo-Json -Depth 4 | Set-Content -Encoding UTF8 $outputPath
Invoke-WebRequest -Uri 'https://raw.githubusercontent.com/skywind3000/ECDICT/master/LICENSE' -OutFile $licensePath
$readmePath = Join-Path $PSScriptRoot 'README.md'
$notice = ([Environment]::NewLine * 2) + '## ECDICT license notice' + [Environment]::NewLine * 2 + (Get-Content -Raw -Encoding UTF8 $licensePath)
$readme = Get-Content -Raw -Encoding UTF8 $readmePath
if ($readme -notmatch 'ECDICT license notice') { Add-Content -Path $readmePath -Value $notice -Encoding UTF8 }
Remove-Item $shPath,$ecPath -Force
Write-Host ("Generated {0} word/POS entries; {1} retained headwords; {2} removed basic headwords; {3} multi-POS headwords; {4} ECDICT meaning additions." -f $final.Count,$headwords.Count,$basicWords.Count,$multiPos,$added)
